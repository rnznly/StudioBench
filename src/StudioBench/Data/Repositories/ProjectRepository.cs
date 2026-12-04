using System.Globalization;
using System.Text;
using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Models;

namespace StudioBench.Data.Repositories;

internal readonly record struct ProjectWriteOutcome(
    bool ProjectNotFound,
    bool ClientNotFound,
    bool ClientArchived,
    bool InvalidStatusTransition,
    ProjectStatus? PreviousStatus,
    Project? Project);

/// <summary>
/// Parameterized SQLite repository for <c>Projects</c> queries, lifecycle transitions, and revision tracking.
/// </summary>
public sealed class ProjectRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly IDateProvider _dateProvider;

    public ProjectRepository(SqliteConnectionFactory connectionFactory, IDateProvider dateProvider)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _dateProvider = dateProvider ?? throw new ArgumentNullException(nameof(dateProvider));
    }

    public IReadOnlyList<Project> ListProjects(ProjectStatus? status = null, int? clientId = null)
    {
        using var conn = _connectionFactory.OpenConnection();
        using var cmd = conn.CreateCommand();

        var sql = new StringBuilder(@"
            SELECT Id, ClientId, Title, Category, Status, AgreedRate, RevisionsUsed, MaxRevisions, DueDate, CreatedAt
            FROM Projects
            WHERE 1 = 1");

        if (status.HasValue)
        {
            sql.Append(" AND Status = @status");
            cmd.Parameters.AddWithValue("@status", status.Value.ToString());
        }

        if (clientId.HasValue)
        {
            sql.Append(" AND ClientId = @clientId");
            cmd.Parameters.AddWithValue("@clientId", clientId.Value);
        }

        sql.Append(" ORDER BY CASE WHEN DueDate IS NULL THEN 1 ELSE 0 END ASC, DueDate ASC, Id ASC;");
        cmd.CommandText = sql.ToString();

        var projects = new List<Project>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            projects.Add(ReadProject(reader));
        }

        return projects;
    }

    public Project? GetById(int projectId)
    {
        using var conn = _connectionFactory.OpenConnection();
        return GetByIdCore(conn, null, projectId);
    }

    internal ProjectWriteOutcome CreateProject(CreateProjectRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var agreedRateCents = MoneyConverter.ToCents(request.AgreedRate, MoneyConverter.MaxItemOrRateCents);
        var createdAt = _dateProvider.UtcNow.ToUniversalTime();
        var createdAtText = createdAt.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

        using var conn = _connectionFactory.OpenConnection();
        using var tx = conn.BeginTransaction();

        var clientArchived = ReadClientArchivedState(conn, tx, request.ClientId);
        if (clientArchived is null)
        {
            return new ProjectWriteOutcome(false, true, false, false, null, null);
        }

        if (clientArchived.Value)
        {
            return new ProjectWriteOutcome(false, false, true, false, null, null);
        }

        using var insertCmd = conn.CreateCommand();
        insertCmd.Transaction = tx;
        insertCmd.CommandText = @"
            INSERT INTO Projects (ClientId, Title, Category, Status, AgreedRate, RevisionsUsed, MaxRevisions, DueDate, CreatedAt)
            VALUES (@clientId, @title, @category, @status, @agreedRate, 0, @maxRevisions, @dueDate, @createdAt);
            SELECT last_insert_rowid();";
        insertCmd.Parameters.AddWithValue("@clientId", request.ClientId);
        insertCmd.Parameters.AddWithValue("@title", request.Title);
        insertCmd.Parameters.AddWithValue("@category", request.Category ?? string.Empty);
        insertCmd.Parameters.AddWithValue("@status", request.Status.ToString());
        insertCmd.Parameters.AddWithValue("@agreedRate", agreedRateCents);
        insertCmd.Parameters.AddWithValue("@maxRevisions", request.MaxRevisions);
        insertCmd.Parameters.AddWithValue("@dueDate", request.DueDate.HasValue
            ? request.DueDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : DBNull.Value);
        insertCmd.Parameters.AddWithValue("@createdAt", createdAtText);

        var newId = Convert.ToInt32(insertCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
        tx.Commit();

        return new ProjectWriteOutcome(
            false,
            false,
            false,
            false,
            null,
            new Project
            {
                Id = newId,
                ClientId = request.ClientId,
                Title = request.Title,
                Category = request.Category,
                Status = request.Status,
                AgreedRate = MoneyConverter.FromCents(agreedRateCents),
                RevisionsUsed = 0,
                MaxRevisions = request.MaxRevisions,
                DueDate = request.DueDate,
                CreatedAt = createdAt
            });
    }

    internal ProjectWriteOutcome UpdateProject(
        int projectId,
        CreateProjectRequest request,
        Func<ProjectStatus, ProjectStatus, bool> isTransitionAllowed)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(isTransitionAllowed);

        var agreedRateCents = MoneyConverter.ToCents(request.AgreedRate, MoneyConverter.MaxItemOrRateCents);

        using var conn = _connectionFactory.OpenConnection();
        using var tx = conn.BeginTransaction();

        var existing = GetByIdCore(conn, tx, projectId);
        if (existing is null)
        {
            return new ProjectWriteOutcome(true, false, false, false, null, null);
        }

        if (request.Status != existing.Status && !isTransitionAllowed(existing.Status, request.Status))
        {
            return new ProjectWriteOutcome(false, false, false, true, existing.Status, null);
        }

        var clientArchived = ReadClientArchivedState(conn, tx, request.ClientId);
        if (clientArchived is null)
        {
            return new ProjectWriteOutcome(false, true, false, false, existing.Status, null);
        }

        if (clientArchived.Value && request.ClientId != existing.ClientId)
        {
            return new ProjectWriteOutcome(false, false, true, false, existing.Status, null);
        }

        using (var updateCmd = conn.CreateCommand())
        {
            updateCmd.Transaction = tx;
            updateCmd.CommandText = @"
                UPDATE Projects
                SET ClientId = @clientId,
                    Title = @title,
                    Category = @category,
                    Status = @status,
                    AgreedRate = @agreedRate,
                    MaxRevisions = @maxRevisions,
                    DueDate = @dueDate
                WHERE Id = @id;";
            updateCmd.Parameters.AddWithValue("@clientId", request.ClientId);
            updateCmd.Parameters.AddWithValue("@title", request.Title);
            updateCmd.Parameters.AddWithValue("@category", request.Category ?? string.Empty);
            updateCmd.Parameters.AddWithValue("@status", request.Status.ToString());
            updateCmd.Parameters.AddWithValue("@agreedRate", agreedRateCents);
            updateCmd.Parameters.AddWithValue("@maxRevisions", request.MaxRevisions);
            updateCmd.Parameters.AddWithValue("@dueDate", request.DueDate.HasValue
                ? request.DueDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : DBNull.Value);
            updateCmd.Parameters.AddWithValue("@id", projectId);
            updateCmd.ExecuteNonQuery();
        }

        var updated = GetByIdCore(conn, tx, projectId);
        tx.Commit();

        return new ProjectWriteOutcome(false, false, false, false, existing.Status, updated);
    }

    internal ProjectWriteOutcome UpdateProjectStatus(
        int projectId,
        ProjectStatus newStatus,
        Func<ProjectStatus, ProjectStatus, bool> isTransitionAllowed)
    {
        ArgumentNullException.ThrowIfNull(isTransitionAllowed);

        using var conn = _connectionFactory.OpenConnection();
        using var tx = conn.BeginTransaction();

        var existing = GetByIdCore(conn, tx, projectId);
        if (existing is null)
        {
            return new ProjectWriteOutcome(true, false, false, false, null, null);
        }

        if (!isTransitionAllowed(existing.Status, newStatus))
        {
            return new ProjectWriteOutcome(false, false, false, true, existing.Status, null);
        }

        using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = @"
                UPDATE Projects
                SET Status = @status
                WHERE Id = @id;";
            cmd.Parameters.AddWithValue("@status", newStatus.ToString());
            cmd.Parameters.AddWithValue("@id", projectId);
            cmd.ExecuteNonQuery();
        }

        var updated = GetByIdCore(conn, tx, projectId);
        tx.Commit();

        return new ProjectWriteOutcome(false, false, false, false, existing.Status, updated);
    }

    public Project? LogRevision(int projectId)
    {
        using var conn = _connectionFactory.OpenConnection();
        using var tx = conn.BeginTransaction();

        using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = @"
                UPDATE Projects
                SET RevisionsUsed = RevisionsUsed + 1
                WHERE Id = @id;";
            cmd.Parameters.AddWithValue("@id", projectId);

            if (cmd.ExecuteNonQuery() == 0)
            {
                return null;
            }
        }

        var updated = GetByIdCore(conn, tx, projectId);
        tx.Commit();
        return updated;
    }

    private static bool? ReadClientArchivedState(SqliteConnection conn, SqliteTransaction tx, int clientId)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT IsArchived FROM Clients WHERE Id = @clientId;";
        cmd.Parameters.AddWithValue("@clientId", clientId);

        var scalar = cmd.ExecuteScalar();
        if (scalar is null || scalar is DBNull)
        {
            return null;
        }

        return Convert.ToInt32(scalar, CultureInfo.InvariantCulture) == 1;
    }

    private static Project? GetByIdCore(SqliteConnection conn, SqliteTransaction? tx, int projectId)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"
            SELECT Id, ClientId, Title, Category, Status, AgreedRate, RevisionsUsed, MaxRevisions, DueDate, CreatedAt
            FROM Projects
            WHERE Id = @id;";
        cmd.Parameters.AddWithValue("@id", projectId);

        using var reader = cmd.ExecuteReader();
        return reader.Read() ? ReadProject(reader) : null;
    }

    private static Project ReadProject(SqliteDataReader reader)
    {
        var category = reader.GetString(3);
        var status = Enum.Parse<ProjectStatus>(reader.GetString(4), ignoreCase: false);
        var dueDate = reader.IsDBNull(8)
            ? (DateOnly?)null
            : DateOnly.ParseExact(reader.GetString(8), "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var createdAt = DateTimeOffset.Parse(
            reader.GetString(9),
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

        return new Project
        {
            Id = reader.GetInt32(0),
            ClientId = reader.GetInt32(1),
            Title = reader.GetString(2),
            Category = string.IsNullOrEmpty(category) ? null : category,
            Status = status,
            AgreedRate = MoneyConverter.FromCents(reader.GetInt64(5)),
            RevisionsUsed = reader.GetInt32(6),
            MaxRevisions = reader.GetInt32(7),
            DueDate = dueDate,
            CreatedAt = createdAt
        };
    }
}
