using System.Globalization;
using Microsoft.Data.Sqlite;
using StudioBench.Data;

namespace StudioBench.Services;

/// <summary>
/// Executes ordered forward SQLite migration steps inside a write transaction.
/// </summary>
internal static class SchemaMigrationRunner
{
    public static int ApplySteps(
        SqliteConnection connection,
        SqliteTransaction transaction,
        IReadOnlyList<SchemaMigrationDefinition> steps,
        DateTimeOffset appliedAtUtc,
        out SchemaMigrationDefinition? failedStep)
    {
        failedStep = null;
        var lastVersion = 0;

        foreach (var step in steps)
        {
            failedStep = step;

            using (var ddl = connection.CreateCommand())
            {
                ddl.Transaction = transaction;
                ddl.CommandText = step.Sql;
                ddl.ExecuteNonQuery();
            }

            using (var record = connection.CreateCommand())
            {
                record.Transaction = transaction;
                record.CommandText = @"
                    INSERT INTO SchemaMigrations (Version, Name, AppliedAt, Checksum)
                    VALUES (@version, @name, @appliedAt, @checksum);";
                record.Parameters.AddWithValue("@version", step.Version);
                record.Parameters.AddWithValue("@name", step.Name);
                record.Parameters.AddWithValue(
                    "@appliedAt",
                    appliedAtUtc.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture));
                record.Parameters.AddWithValue("@checksum", step.Checksum);
                record.ExecuteNonQuery();
            }

            using (var verCmd = connection.CreateCommand())
            {
                verCmd.Transaction = transaction;
                verCmd.CommandText = $"PRAGMA user_version = {step.Version};";
                verCmd.ExecuteNonQuery();
            }

            lastVersion = step.Version;
        }

        failedStep = null;
        return lastVersion;
    }
}
