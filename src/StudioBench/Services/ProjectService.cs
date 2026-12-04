using System.Globalization;
using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Data.Repositories;
using StudioBench.Models;
using StudioBench.Services.Validation;

namespace StudioBench.Services;

/// <summary>
/// Stage 1 + Stage 2 project lifecycle, deliverables checklist, and revision tracking service.
/// </summary>
public sealed class ProjectService : IProjectService
{
    private readonly ProjectRepository _projectRepository;
    private readonly DeliverableRepository _deliverableRepository;
    private readonly IEventBus _eventBus;
    private readonly IDateProvider _dateProvider;
    private readonly IAppLogger? _logger;

    public ProjectService(
        ProjectRepository projectRepository,
        DeliverableRepository deliverableRepository,
        IEventBus eventBus,
        IDateProvider dateProvider,
        IAppLogger? logger = null)
    {
        _projectRepository = projectRepository ?? throw new ArgumentNullException(nameof(projectRepository));
        _deliverableRepository = deliverableRepository ?? throw new ArgumentNullException(nameof(deliverableRepository));
        _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        _dateProvider = dateProvider ?? throw new ArgumentNullException(nameof(dateProvider));
        _logger = logger;
    }

    public ServiceResult<IReadOnlyList<Project>> ListProjects(ProjectStatus? status = null, int? clientId = null)
    {
        try
        {
            var projects = _projectRepository.ListProjects(status, clientId);
            return ServiceResult<IReadOnlyList<Project>>.Ok(projects);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError("SQLite database locked listing projects.", ex);
            return ServiceResult<IReadOnlyList<Project>>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError("SQLite error listing projects.", ex);
            return ServiceResult<IReadOnlyList<Project>>.Fail(
                ErrorCodes.StorageIo,
                "Unable to list projects.");
        }
    }

    public ServiceResult<Project> CreateProject(CreateProjectRequest request)
    {
        if (request is null)
        {
            return ServiceResult<Project>.Fail(
                ErrorCodes.ValidationFailed,
                "Project payload is required.");
        }

        var sanitized = InputSanitizer.Sanitize(request);
        var errors = ProjectValidators.ValidateProjectRequest(sanitized);
        if (errors.Count > 0)
        {
            return ServiceResult<Project>.Fail(
                ErrorCodes.ValidationFailed,
                "Validation failed.",
                errors);
        }

        try
        {
            var outcome = _projectRepository.CreateProject(sanitized);
            if (outcome.ClientNotFound)
            {
                return ServiceResult<Project>.Fail(
                    ErrorCodes.NotFound,
                    $"Client {sanitized.ClientId} was not found.");
            }

            if (outcome.ClientArchived)
            {
                return ServiceResult<Project>.Fail(
                    ErrorCodes.InvalidStateTransition,
                    "Projects cannot be created for an archived client.");
            }

            var created = outcome.Project!;
            _eventBus.Publish(BuildProjectRecordEvent(DomainEventTypes.ProjectRecordCreated, created));
            return ServiceResult<Project>.Ok(created);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError("SQLite database locked creating project.", ex);
            return ServiceResult<Project>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError("SQLite error creating project.", ex);
            return ServiceResult<Project>.Fail(
                ErrorCodes.StorageIo,
                "Unable to save project record.");
        }
    }

    public ServiceResult<Project> GetProjectById(int projectId)
    {
        try
        {
            var project = _projectRepository.GetById(projectId);
            if (project is null)
            {
                return ServiceResult<Project>.Fail(
                    ErrorCodes.NotFound,
                    $"Project {projectId} was not found.");
            }

            return ServiceResult<Project>.Ok(project);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError($"SQLite database locked loading project {projectId}.", ex);
            return ServiceResult<Project>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError($"SQLite error loading project {projectId}.", ex);
            return ServiceResult<Project>.Fail(
                ErrorCodes.StorageIo,
                "Unable to load project record.");
        }
    }

    public ServiceResult<Project> UpdateProject(int projectId, CreateProjectRequest request)
    {
        if (request is null)
        {
            return ServiceResult<Project>.Fail(
                ErrorCodes.ValidationFailed,
                "Project payload is required.");
        }

        var sanitized = InputSanitizer.Sanitize(request);
        var errors = ProjectValidators.ValidateProjectRequest(sanitized);
        if (errors.Count > 0)
        {
            return ServiceResult<Project>.Fail(
                ErrorCodes.ValidationFailed,
                "Validation failed.",
                errors);
        }

        try
        {
            var outcome = _projectRepository.UpdateProject(projectId, sanitized, ProjectValidators.IsTransitionAllowed);
            if (outcome.ProjectNotFound)
            {
                return ServiceResult<Project>.Fail(
                    ErrorCodes.NotFound,
                    $"Project {projectId} was not found.");
            }

            if (outcome.ClientNotFound)
            {
                return ServiceResult<Project>.Fail(
                    ErrorCodes.NotFound,
                    $"Client {sanitized.ClientId} was not found.");
            }

            if (outcome.ClientArchived)
            {
                return ServiceResult<Project>.Fail(
                    ErrorCodes.InvalidStateTransition,
                    "Projects cannot be reassigned to an archived client.");
            }

            if (outcome.InvalidStatusTransition)
            {
                return ServiceResult<Project>.Fail(
                    ErrorCodes.InvalidStateTransition,
                    $"Project status cannot transition from {outcome.PreviousStatus} to {sanitized.Status}.");
            }

            var updated = outcome.Project!;
            _eventBus.Publish(BuildProjectRecordEvent(DomainEventTypes.ProjectRecordUpdated, updated));

            if (outcome.PreviousStatus.HasValue && outcome.PreviousStatus.Value != updated.Status)
            {
                _eventBus.Publish(BuildStatusChangedEvent(outcome.PreviousStatus.Value, updated));
            }

            return ServiceResult<Project>.Ok(updated);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError($"SQLite database locked updating project {projectId}.", ex);
            return ServiceResult<Project>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError($"SQLite error updating project {projectId}.", ex);
            return ServiceResult<Project>.Fail(
                ErrorCodes.StorageIo,
                "Unable to update project record.");
        }
    }

    public ServiceResult<Project> UpdateProjectStatus(int projectId, ProjectStatus status)
    {
        if (!Enum.IsDefined(typeof(ProjectStatus), status))
        {
            return ServiceResult<Project>.Fail(
                ErrorCodes.ValidationFailed,
                "Validation failed.",
                [
                    new FieldError
                    {
                        Field = "status",
                        Rule = ValidationRuleCodes.Range,
                        Message = "Project status is invalid."
                    }
                ]);
        }

        try
        {
            var outcome = _projectRepository.UpdateProjectStatus(projectId, status, ProjectValidators.IsTransitionAllowed);
            if (outcome.ProjectNotFound)
            {
                return ServiceResult<Project>.Fail(
                    ErrorCodes.NotFound,
                    $"Project {projectId} was not found.");
            }

            if (outcome.InvalidStatusTransition)
            {
                return ServiceResult<Project>.Fail(
                    ErrorCodes.InvalidStateTransition,
                    $"Project status cannot transition from {outcome.PreviousStatus} to {status}.");
            }

            var updated = outcome.Project!;
            _eventBus.Publish(BuildStatusChangedEvent(outcome.PreviousStatus!.Value, updated));
            return ServiceResult<Project>.Ok(updated);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError($"SQLite database locked updating status for project {projectId}.", ex);
            return ServiceResult<Project>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError($"SQLite error updating status for project {projectId}.", ex);
            return ServiceResult<Project>.Fail(
                ErrorCodes.StorageIo,
                "Unable to update project status.");
        }
    }

    public ServiceResult<Project> LogRevision(int projectId)
    {
        try
        {
            var updated = _projectRepository.LogRevision(projectId);
            if (updated is null)
            {
                return ServiceResult<Project>.Fail(
                    ErrorCodes.NotFound,
                    $"Project {projectId} was not found.");
            }

            var isOverLimit = updated.RevisionsUsed > updated.MaxRevisions;
            _eventBus.Publish(new DomainEventEnvelope
            {
                EventId = Guid.NewGuid(),
                EventType = DomainEventTypes.ProjectRevisionLogged,
                OccurredAt = _dateProvider.UtcNow,
                Source = DomainEventSources.ProjectService,
                Payload = new Dictionary<string, object?>
                {
                    ["projectId"] = updated.Id,
                    ["revisionsUsed"] = updated.RevisionsUsed,
                    ["maxRevisions"] = updated.MaxRevisions,
                    ["isOverLimit"] = isOverLimit,
                    ["projectTitle"] = updated.Title
                }
            });

            if (isOverLimit)
            {
                _eventBus.Publish(new DomainEventEnvelope
                {
                    EventId = Guid.NewGuid(),
                    EventType = DomainEventTypes.ProjectRevisionLimitExceeded,
                    OccurredAt = _dateProvider.UtcNow,
                    Source = DomainEventSources.ProjectService,
                    Payload = new Dictionary<string, object?>
                    {
                        ["projectId"] = updated.Id,
                        ["projectTitle"] = updated.Title,
                        ["clientId"] = updated.ClientId,
                        ["revisionsUsed"] = updated.RevisionsUsed,
                        ["maxRevisions"] = updated.MaxRevisions
                    }
                });
            }

            return ServiceResult<Project>.Ok(updated);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError($"SQLite database locked logging revision for project {projectId}.", ex);
            return ServiceResult<Project>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError($"SQLite error logging revision for project {projectId}.", ex);
            return ServiceResult<Project>.Fail(
                ErrorCodes.StorageIo,
                "Unable to log project revision.");
        }
    }

    public ServiceResult<IReadOnlyList<Deliverable>> ListDeliverables(int projectId)
    {
        try
        {
            var items = _deliverableRepository.ListDeliverables(projectId);
            if (items is null)
            {
                return ServiceResult<IReadOnlyList<Deliverable>>.Fail(
                    ErrorCodes.NotFound,
                    $"Project {projectId} was not found.");
            }

            return ServiceResult<IReadOnlyList<Deliverable>>.Ok(items);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError($"SQLite database locked listing deliverables for project {projectId}.", ex);
            return ServiceResult<IReadOnlyList<Deliverable>>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError($"SQLite error listing deliverables for project {projectId}.", ex);
            return ServiceResult<IReadOnlyList<Deliverable>>.Fail(
                ErrorCodes.StorageIo,
                "Unable to list deliverables.");
        }
    }

    public ServiceResult<Deliverable> AddDeliverable(int projectId, string title)
    {
        var trimmedTitle = InputSanitizer.TrimRequired(title);
        var errors = ProjectValidators.ValidateDeliverableTitle(trimmedTitle);
        if (errors.Count > 0)
        {
            return ServiceResult<Deliverable>.Fail(
                ErrorCodes.ValidationFailed,
                "Validation failed.",
                errors);
        }

        try
        {
            var created = _deliverableRepository.AddDeliverable(projectId, trimmedTitle);
            if (created is null)
            {
                return ServiceResult<Deliverable>.Fail(
                    ErrorCodes.NotFound,
                    $"Project {projectId} was not found.");
            }

            _eventBus.Publish(new DomainEventEnvelope
            {
                EventId = Guid.NewGuid(),
                EventType = DomainEventTypes.ProjectDeliverableCreated,
                OccurredAt = _dateProvider.UtcNow,
                Source = DomainEventSources.ProjectService,
                Payload = new Dictionary<string, object?>
                {
                    ["deliverableId"] = created.Id,
                    ["projectId"] = created.ProjectId,
                    ["title"] = created.Title,
                    ["isCompleted"] = created.IsCompleted
                }
            });

            return ServiceResult<Deliverable>.Ok(created);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError($"SQLite database locked adding deliverable to project {projectId}.", ex);
            return ServiceResult<Deliverable>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError($"SQLite error adding deliverable to project {projectId}.", ex);
            return ServiceResult<Deliverable>.Fail(
                ErrorCodes.StorageIo,
                "Unable to add deliverable.");
        }
    }

    public ServiceResult<Deliverable> ToggleDeliverable(int deliverableId, bool isCompleted)
    {
        try
        {
            var updated = _deliverableRepository.ToggleDeliverable(deliverableId, isCompleted);
            if (updated is null)
            {
                return ServiceResult<Deliverable>.Fail(
                    ErrorCodes.NotFound,
                    $"Deliverable {deliverableId} was not found.");
            }

            _eventBus.Publish(new DomainEventEnvelope
            {
                EventId = Guid.NewGuid(),
                EventType = DomainEventTypes.ProjectDeliverableToggled,
                OccurredAt = _dateProvider.UtcNow,
                Source = DomainEventSources.ProjectService,
                Payload = new Dictionary<string, object?>
                {
                    ["deliverableId"] = updated.Id,
                    ["projectId"] = updated.ProjectId,
                    ["isCompleted"] = updated.IsCompleted,
                    ["title"] = updated.Title
                }
            });

            return ServiceResult<Deliverable>.Ok(updated);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError($"SQLite database locked toggling deliverable {deliverableId}.", ex);
            return ServiceResult<Deliverable>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError($"SQLite error toggling deliverable {deliverableId}.", ex);
            return ServiceResult<Deliverable>.Fail(
                ErrorCodes.StorageIo,
                "Unable to update deliverable state.");
        }
    }

    public ServiceResult DeleteDeliverable(int deliverableId)
    {
        try
        {
            var deleted = _deliverableRepository.DeleteDeliverable(deliverableId);
            if (deleted is null)
            {
                return ServiceResult.Fail(
                    ErrorCodes.NotFound,
                    $"Deliverable {deliverableId} was not found.");
            }

            _eventBus.Publish(new DomainEventEnvelope
            {
                EventId = Guid.NewGuid(),
                EventType = DomainEventTypes.ProjectDeliverableDeleted,
                OccurredAt = _dateProvider.UtcNow,
                Source = DomainEventSources.ProjectService,
                Payload = new Dictionary<string, object?>
                {
                    ["deliverableId"] = deleted.Id,
                    ["projectId"] = deleted.ProjectId,
                    ["title"] = deleted.Title
                }
            });

            return ServiceResult.Ok();
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError($"SQLite database locked deleting deliverable {deliverableId}.", ex);
            return ServiceResult.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError($"SQLite error deleting deliverable {deliverableId}.", ex);
            return ServiceResult.Fail(
                ErrorCodes.StorageIo,
                "Unable to delete deliverable.");
        }
    }

    private DomainEventEnvelope BuildProjectRecordEvent(string eventType, Project project) =>
        new()
        {
            EventId = Guid.NewGuid(),
            EventType = eventType,
            OccurredAt = _dateProvider.UtcNow,
            Source = DomainEventSources.ProjectService,
            Payload = new Dictionary<string, object?>
            {
                ["projectId"] = project.Id,
                ["clientId"] = project.ClientId,
                ["title"] = project.Title,
                ["status"] = project.Status.ToString(),
                ["maxRevisions"] = project.MaxRevisions,
                ["category"] = project.Category,
                ["dueDate"] = project.DueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            }
        };

    private DomainEventEnvelope BuildStatusChangedEvent(ProjectStatus previousStatus, Project updated) =>
        new()
        {
            EventId = Guid.NewGuid(),
            EventType = DomainEventTypes.ProjectStatusChanged,
            OccurredAt = _dateProvider.UtcNow,
            Source = DomainEventSources.ProjectService,
            Payload = new Dictionary<string, object?>
            {
                ["projectId"] = updated.Id,
                ["previousStatus"] = previousStatus.ToString(),
                ["newStatus"] = updated.Status.ToString(),
                ["projectTitle"] = updated.Title
            }
        };
}
