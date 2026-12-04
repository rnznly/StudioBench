using System.Globalization;
using Microsoft.Data.Sqlite;
using StudioBench.Models;

namespace StudioBench.Data.Repositories;

/// <summary>
/// Parameterized SQLite repository for project <c>Deliverables</c> checklist items.
/// </summary>
public sealed class DeliverableRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;

    public DeliverableRepository(SqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
    }

    public IReadOnlyList<Deliverable>? ListDeliverables(int projectId)
    {
        using var conn = _connectionFactory.OpenConnection();
        if (!ProjectExists(conn, null, projectId))
        {
            return null;
        }

        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT Id, ProjectId, Title, IsCompleted
            FROM Deliverables
            WHERE ProjectId = @projectId
            ORDER BY Id ASC;";
        cmd.Parameters.AddWithValue("@projectId", projectId);

        var items = new List<Deliverable>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            items.Add(ReadDeliverable(reader));
        }

        return items;
    }

    public Deliverable? AddDeliverable(int projectId, string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        using var conn = _connectionFactory.OpenConnection();
        using var tx = conn.BeginTransaction();

        if (!ProjectExists(conn, tx, projectId))
        {
            return null;
        }

        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"
            INSERT INTO Deliverables (ProjectId, Title, IsCompleted)
            VALUES (@projectId, @title, 0);
            SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("@projectId", projectId);
        cmd.Parameters.AddWithValue("@title", title);

        var newId = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
        tx.Commit();

        return new Deliverable
        {
            Id = newId,
            ProjectId = projectId,
            Title = title,
            IsCompleted = false
        };
    }

    public Deliverable? ToggleDeliverable(int deliverableId, bool isCompleted)
    {
        using var conn = _connectionFactory.OpenConnection();
        using var tx = conn.BeginTransaction();

        using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = @"
                UPDATE Deliverables
                SET IsCompleted = @isCompleted
                WHERE Id = @id;";
            cmd.Parameters.AddWithValue("@isCompleted", isCompleted ? 1 : 0);
            cmd.Parameters.AddWithValue("@id", deliverableId);

            if (cmd.ExecuteNonQuery() == 0)
            {
                return null;
            }
        }

        var updated = GetByIdCore(conn, tx, deliverableId);
        tx.Commit();
        return updated;
    }

    public Deliverable? DeleteDeliverable(int deliverableId)
    {
        using var conn = _connectionFactory.OpenConnection();
        using var tx = conn.BeginTransaction();

        var existing = GetByIdCore(conn, tx, deliverableId);
        if (existing is null)
        {
            return null;
        }

        using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "DELETE FROM Deliverables WHERE Id = @id;";
            cmd.Parameters.AddWithValue("@id", deliverableId);
            cmd.ExecuteNonQuery();
        }

        tx.Commit();
        return existing;
    }

    private static bool ProjectExists(SqliteConnection conn, SqliteTransaction? tx, int projectId)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT 1 FROM Projects WHERE Id = @projectId;";
        cmd.Parameters.AddWithValue("@projectId", projectId);
        var result = cmd.ExecuteScalar();
        return result is not null && result is not DBNull;
    }

    private static Deliverable? GetByIdCore(SqliteConnection conn, SqliteTransaction? tx, int deliverableId)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"
            SELECT Id, ProjectId, Title, IsCompleted
            FROM Deliverables
            WHERE Id = @id;";
        cmd.Parameters.AddWithValue("@id", deliverableId);

        using var reader = cmd.ExecuteReader();
        return reader.Read() ? ReadDeliverable(reader) : null;
    }

    private static Deliverable ReadDeliverable(SqliteDataReader reader) =>
        new()
        {
            Id = reader.GetInt32(0),
            ProjectId = reader.GetInt32(1),
            Title = reader.GetString(2),
            IsCompleted = reader.GetInt32(3) == 1
        };
}
