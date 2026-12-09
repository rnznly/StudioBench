namespace StudioBench.Data;

/// <summary>
/// Immutable SQLite forward schema migration step tracked by <see cref="Services.MigrationService"/>.
/// </summary>
public sealed record SchemaMigrationDefinition(int Version, string Name, string Sql)
{
    public string Checksum => DatabaseInitializer.ComputeSchemaChecksum(Sql);
}
