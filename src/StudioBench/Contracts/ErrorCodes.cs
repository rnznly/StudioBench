namespace StudioBench.Contracts;

/// <summary>
/// Canonical Stage 1–4 error codes returned via <c>ErrorResponse.ErrorCode</c>.
/// </summary>
public static class ErrorCodes
{
    public const string ValidationFailed = "ERR_VALIDATION_FAILED";
    public const string NotFound = "ERR_NOT_FOUND";
    public const string DuplicateInvoiceNo = "ERR_DUPLICATE_INVOICE_NO";

    /// <summary>
    /// [Reserved — SQLite ON DELETE RESTRICT safety guard; entity lifecycle uses ArchiveClient/VoidInvoice].
    /// </summary>
    public const string EntityInUse = "ERR_ENTITY_IN_USE";
    public const string InvoiceEmpty = "ERR_INVOICE_EMPTY";
    public const string OverpaymentNotAllowed = "ERR_OVERPAYMENT_NOT_ALLOWED";
    public const string InvalidStateTransition = "ERR_INVALID_STATE_TRANSITION";
    public const string InvalidBackupFile = "ERR_INVALID_BACKUP_FILE";
    public const string DatabaseLocked = "ERR_DATABASE_LOCKED";
    public const string InvalidDateRange = "ERR_INVALID_DATE_RANGE";
    public const string EmptyExportDataset = "ERR_EMPTY_EXPORT_DATASET";
    public const string WorkspaceNotEmpty = "ERR_WORKSPACE_NOT_EMPTY";
    public const string MigrationFailed = "ERR_MIGRATION_FAILED";
    public const string StorageIo = "ERR_STORAGE_IO";

    public static readonly IReadOnlyList<string> All =
    [
        ValidationFailed,
        NotFound,
        DuplicateInvoiceNo,
        EntityInUse,
        InvoiceEmpty,
        OverpaymentNotAllowed,
        InvalidStateTransition,
        InvalidBackupFile,
        DatabaseLocked,
        InvalidDateRange,
        EmptyExportDataset,
        WorkspaceNotEmpty,
        MigrationFailed,
        StorageIo
    ];
}
