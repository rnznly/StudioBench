using StudioBench.Models;

namespace StudioBench.Contracts;

/// <summary>
/// Stage 1 Project lifecycle, revision tracking, and deliverable checklist service contract.
/// </summary>
public interface IProjectService
{
    ServiceResult<IReadOnlyList<Project>> ListProjects(ProjectStatus? status = null, int? clientId = null);

    ServiceResult<Project> CreateProject(CreateProjectRequest request);

    ServiceResult<Project> GetProjectById(int projectId);

    ServiceResult<Project> UpdateProject(int projectId, CreateProjectRequest request);

    ServiceResult<Project> UpdateProjectStatus(int projectId, ProjectStatus status);

    ServiceResult<Project> LogRevision(int projectId);

    ServiceResult<IReadOnlyList<Deliverable>> ListDeliverables(int projectId);

    ServiceResult<Deliverable> AddDeliverable(int projectId, string title);

    ServiceResult<Deliverable> ToggleDeliverable(int deliverableId, bool isCompleted);

    ServiceResult DeleteDeliverable(int deliverableId);
}
