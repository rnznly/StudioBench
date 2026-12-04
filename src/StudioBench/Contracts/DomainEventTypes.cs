namespace StudioBench.Contracts;

/// <summary>
/// Canonical Stage 1 domain event names published via <c>IEventBus</c>.
/// </summary>
public static class DomainEventTypes
{
    public const string SystemDatabaseInitialized = "system.database.initialized";
    public const string StudioProfileUpdated = "studio.profile.updated";
    public const string StudioBackupCreated = "studio.backup.created";
    public const string ClientRecordCreated = "client.record.created";
    public const string ClientRecordUpdated = "client.record.updated";
    public const string ClientRecordArchived = "client.record.archived";
    public const string ClientRecordUnarchived = "client.record.unarchived";
    public const string ProjectRecordCreated = "project.record.created";
    public const string ProjectRecordUpdated = "project.record.updated";
    public const string ProjectStatusChanged = "project.status.changed";
    public const string ProjectRevisionLogged = "project.revision.logged";
    public const string ProjectRevisionLimitExceeded = "project.revision.limit_exceeded";
    public const string ProjectDeliverableCreated = "project.deliverable.created";
    public const string ProjectDeliverableToggled = "project.deliverable.toggled";
    /// <summary>
    /// Stage 2 / P3A deliverable deletion event (added to <see cref="All"/> during P3B Stage 2 cutover).
    /// </summary>
    public const string ProjectDeliverableDeleted = "project.deliverable.deleted";
    public const string InvoiceRecordCreated = "invoice.record.created";
    public const string InvoiceRecordUpdated = "invoice.record.updated";
    public const string InvoiceStatusIssued = "invoice.status.issued";
    public const string InvoiceStatusOverdueDetected = "invoice.status.overdue_detected";
    public const string InvoicePaymentRecorded = "invoice.payment.recorded";
    public const string InvoiceStatusPaidInFull = "invoice.status.paid_in_full";
    public const string InvoicePdfExported = "invoice.pdf.exported";

    public static readonly IReadOnlyList<string> All =
    [
        SystemDatabaseInitialized,
        StudioProfileUpdated,
        StudioBackupCreated,
        ClientRecordCreated,
        ClientRecordUpdated,
        ClientRecordArchived,
        ClientRecordUnarchived,
        ProjectRecordCreated,
        ProjectRecordUpdated,
        ProjectStatusChanged,
        ProjectRevisionLogged,
        ProjectRevisionLimitExceeded,
        ProjectDeliverableCreated,
        ProjectDeliverableToggled,
        InvoiceRecordCreated,
        InvoiceRecordUpdated,
        InvoiceStatusIssued,
        InvoiceStatusOverdueDetected,
        InvoicePaymentRecorded,
        InvoiceStatusPaidInFull,
        InvoicePdfExported
    ];
}
