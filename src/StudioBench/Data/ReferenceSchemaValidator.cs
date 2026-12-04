using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;

namespace StudioBench.Data;

/// <summary>
/// Validates an existing initialized SQLite workspace against the canonical reference DDL,
/// index signatures, triggers, migration history, and cross-table integrity invariants.
/// </summary>
internal static partial class ReferenceSchemaValidator
{
    public const int ExpectedSchemaVersion = 1;
    public const int ExpectedTableCount = 8;

    private static readonly string[] ExpectedTables =
    [
        "StudioProfile",
        "Clients",
        "Projects",
        "Deliverables",
        "Invoices",
        "InvoiceItems",
        "Payments",
        "SchemaMigrations"
    ];

    public static (bool IsValid, string? FailureReason) ValidateExistingVersion1(
        SqliteConnection target,
        string referenceSchemaSql,
        string expectedSchemaChecksum)
    {
        if (!CheckIntegrity(target))
        {
            return (false, "SQLite integrity_check failed.");
        }

        if (HasAnyRows(target, "PRAGMA foreign_key_check;"))
        {
            return (false, "SQLite foreign_key_check reported constraint violations.");
        }

        using var reference = new SqliteConnection("Data Source=:memory:;Pooling=False");
        reference.Open();
        using (var initRef = reference.CreateCommand())
        {
            initRef.CommandText = referenceSchemaSql;
            initRef.ExecuteNonQuery();
        }

        var actualTables = ReadSchemaObjects(target, "table");
        var expectedTables = ReadSchemaObjects(reference, "table");

        if (actualTables.Count != ExpectedTableCount ||
            !actualTables.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(ExpectedTables))
        {
            return (false, "Database does not match the canonical 8 StudioBench tables.");
        }

        foreach (var table in ExpectedTables)
        {
            if (!expectedTables.TryGetValue(table, out var expectedSql) ||
                !actualTables.TryGetValue(table, out var actualSql) ||
                !string.Equals(NormalizeSql(actualSql), NormalizeSql(expectedSql), StringComparison.Ordinal))
            {
                return (false, $"Table definition mismatch for {table}.");
            }

            if (!ColumnsMatch(reference, target, table))
            {
                return (false, $"Column metadata mismatch for {table}.");
            }

            if (!ForeignKeysMatch(reference, target, table))
            {
                return (false, $"Foreign key metadata mismatch for {table}.");
            }
        }

        var actualTriggers = ReadSchemaObjects(target, "trigger");
        var expectedTriggers = ReadSchemaObjects(reference, "trigger");
        if (actualTriggers.Count != expectedTriggers.Count ||
            !actualTriggers.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(expectedTriggers.Keys))
        {
            return (false, "Trigger definitions do not match the canonical schema.");
        }

        foreach (var kv in expectedTriggers)
        {
            if (!actualTriggers.TryGetValue(kv.Key, out var actualTriggerSql) ||
                !string.Equals(NormalizeSql(actualTriggerSql), NormalizeSql(kv.Value), StringComparison.Ordinal))
            {
                return (false, $"Trigger definition mismatch for {kv.Key}.");
            }
        }

        if (!IndexesMatch(reference, target))
        {
            return (false, "Index signatures do not match the canonical schema.");
        }

        if (ReadSchemaObjects(target, "view").Count > 0)
        {
            return (false, "Unexpected view objects found in database schema.");
        }

        if (!CheckMigrationAndSingletonState(target, expectedSchemaChecksum))
        {
            return (false, "SchemaMigrations or singleton StudioProfile invariants failed.");
        }

        if (!CheckDomainConsistency(target))
        {
            return (false, "Cross-table invoice/client/currency/snapshot consistency failed.");
        }

        return (true, null);
    }

    internal static bool CheckIntegrity(SqliteConnection conn) =>
        CheckScalarText(conn, "PRAGMA integrity_check;", "ok");

    private static bool CheckScalarText(SqliteConnection conn, string sql, string expected)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        var rows = new List<string>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            rows.Add(reader.IsDBNull(0) ? string.Empty : reader.GetString(0));
        }

        return rows.Count == 1 && string.Equals(rows[0], expected, StringComparison.OrdinalIgnoreCase);
    }

    private static bool HasAnyRows(SqliteConnection conn, string sql)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        using var reader = cmd.ExecuteReader();
        return reader.Read();
    }

    private static Dictionary<string, string> ReadSchemaObjects(SqliteConnection conn, string type)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        using var cmd = conn.CreateCommand();
        cmd.CommandText =
            "SELECT name, COALESCE(sql, '') FROM sqlite_schema " +
            "WHERE type = @type AND name NOT LIKE 'sqlite_%';";
        cmd.Parameters.AddWithValue("@type", type);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            map[reader.GetString(0)] = reader.GetString(1);
        }

        return map;
    }

    private static bool ColumnsMatch(SqliteConnection reference, SqliteConnection target, string table)
    {
        var refCols = ReadTableInfo(reference, table);
        var actCols = ReadTableInfo(target, table);
        return refCols.SequenceEqual(actCols);
    }

    private static List<string> ReadTableInfo(SqliteConnection conn, string table)
    {
        var list = new List<string>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"PRAGMA table_info(\"{table}\");";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var cid = reader.GetInt32(0);
            var name = reader.GetString(1);
            var type = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);
            var notNull = reader.GetInt32(3);
            var dflt = reader.IsDBNull(4) ? "<NULL>" : reader.GetString(4);
            var pk = reader.GetInt32(5);
            list.Add($"{cid}|{name}|{type}|{notNull}|{dflt}|{pk}");
        }

        return list;
    }

    private static bool ForeignKeysMatch(SqliteConnection reference, SqliteConnection target, string table)
    {
        var refFks = ReadForeignKeyList(reference, table);
        var actFks = ReadForeignKeyList(target, table);
        return refFks.SequenceEqual(actFks);
    }

    private static List<string> ReadForeignKeyList(SqliteConnection conn, string table)
    {
        var list = new List<string>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"PRAGMA foreign_key_list(\"{table}\");";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(
                $"{reader.GetInt32(0)}|{reader.GetInt32(1)}|{reader.GetString(2)}|{reader.GetString(3)}|" +
                $"{(reader.IsDBNull(4) ? string.Empty : reader.GetString(4))}|" +
                $"{reader.GetString(5)}|{reader.GetString(6)}|{reader.GetString(7)}");
        }

        return list;
    }

    private static bool IndexesMatch(SqliteConnection reference, SqliteConnection target)
    {
        var expected = ReadIndexSignatures(reference);
        var actual = ReadIndexSignatures(target);
        if (expected is null || actual is null || expected.Count != actual.Count)
        {
            return false;
        }

        foreach (var kv in expected)
        {
            if (!actual.TryGetValue(kv.Key, out var actualSig) ||
                !string.Equals(actualSig, kv.Value, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static Dictionary<string, string>? ReadIndexSignatures(SqliteConnection conn)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var table in ExpectedTables)
        {
            var indexes = new List<(string Name, int Unique, string Origin, int Partial)>();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT name, \"unique\", origin, partial FROM pragma_index_list(@table);";
                cmd.Parameters.AddWithValue("@table", table);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    indexes.Add((
                        reader.GetString(0),
                        reader.GetInt32(1),
                        reader.GetString(2),
                        reader.GetInt32(3)));
                }
            }

            foreach (var idx in indexes)
            {
                if (!string.Equals(idx.Origin, "c", StringComparison.Ordinal))
                {
                    continue;
                }

                if (idx.Partial != 0)
                {
                    return null;
                }

                var keyParts = new List<string>();
                using var xinfo = conn.CreateCommand();
                xinfo.CommandText =
                    "SELECT name, \"desc\", coll FROM pragma_index_xinfo(@idx) WHERE key ORDER BY seqno;";
                xinfo.Parameters.AddWithValue("@idx", idx.Name);
                using var xr = xinfo.ExecuteReader();
                while (xr.Read())
                {
                    var colName = xr.IsDBNull(0) ? "<EXPR>" : xr.GetString(0);
                    var desc = xr.GetInt32(1);
                    var coll = xr.GetString(2);
                    if (desc != 0 || !string.Equals(coll, "BINARY", StringComparison.Ordinal))
                    {
                        return null;
                    }

                    keyParts.Add($"{colName}:{desc}:{coll}");
                }

                result[idx.Name] = $"{table}|{idx.Unique}|{string.Join(",", keyParts)}";
            }
        }

        return result;
    }

    private static bool CheckMigrationAndSingletonState(
        SqliteConnection target,
        string expectedSchemaChecksum)
    {
        using (var spCmd = target.CreateCommand())
        {
            spCmd.CommandText = "SELECT count(*), COALESCE(MAX(Id), 0) FROM StudioProfile;";
            using var r = spCmd.ExecuteReader();
            if (!r.Read() || r.GetInt32(0) != 1 || r.GetInt32(1) != 1)
            {
                return false;
            }
        }

        using var migCmd = target.CreateCommand();
        migCmd.CommandText = "SELECT Version, Name, AppliedAt, Checksum FROM SchemaMigrations ORDER BY Version;";
        var count = 0;
        using var mr = migCmd.ExecuteReader();
        while (mr.Read())
        {
            count++;
            if (count > 1)
            {
                return false;
            }

            var version = mr.GetInt32(0);
            var name = mr.GetString(1);
            var appliedAt = mr.GetString(2);
            var checksum = mr.GetString(3);
            if (version != ExpectedSchemaVersion ||
                !string.Equals(name, "001_InitialSchema", StringComparison.Ordinal) ||
                string.IsNullOrWhiteSpace(appliedAt) ||
                !HexSha256Regex().IsMatch(checksum) ||
                !string.Equals(checksum, expectedSchemaChecksum, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return count == 1;
    }

    private static bool CheckDomainConsistency(SqliteConnection target)
    {
        using (var cmd = target.CreateCommand())
        {
            cmd.CommandText = @"
                SELECT EXISTS(
                    SELECT 1 FROM Invoices i
                    JOIN Projects p ON p.Id = i.ProjectId
                    WHERE i.ProjectId IS NOT NULL AND i.ClientId <> p.ClientId
                ) OR EXISTS(
                    SELECT 1 FROM Invoices i
                    JOIN StudioProfile sp ON sp.Id = 1
                    WHERE i.CurrencySymbol <> sp.CurrencySymbol
                ) OR EXISTS(
                    SELECT 1 FROM StudioProfile sp
                    WHERE sp.Id = 1 AND sp.CurrencyLocked = 0 AND
                          (EXISTS(SELECT 1 FROM Projects) OR EXISTS(SELECT 1 FROM Invoices))
                );";
            if (Convert.ToInt64(cmd.ExecuteScalar()) != 0L)
            {
                return false;
            }
        }

        using var invCmd = target.CreateCommand();
        invCmd.CommandText = "SELECT Status, IssuedPresentationJson FROM Invoices;";
        using var reader = invCmd.ExecuteReader();
        while (reader.Read())
        {
            var status = reader.GetString(0);
            var json = reader.IsDBNull(1) ? null : reader.GetString(1);
            if (!string.Equals(status, "Draft", StringComparison.Ordinal) &&
                !string.Equals(status, "Void", StringComparison.Ordinal))
            {
                if (string.IsNullOrWhiteSpace(json))
                {
                    return false;
                }

                try
                {
                    using var doc = JsonDocument.Parse(json);
                    if (doc.RootElement.ValueKind != JsonValueKind.Object)
                    {
                        return false;
                    }
                }
                catch (JsonException)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static string NormalizeSql(string sql) =>
        WhitespaceRegex().Replace(sql.Replace("\r\n", "\n", StringComparison.Ordinal), " ").Trim();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"^[a-fA-F0-9]{64}$")]
    private static partial Regex HexSha256Regex();
}
