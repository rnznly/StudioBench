namespace StudioBench.Contracts;

/// <summary>
/// Canonical Stage 1–4 domain and operational event names published via <c>IEventBus</c>.
/// </summary>
public static class DomainEventTypes
{
    public const string SystemDatabaseInitialized = "system.database.initialized";
    public const string SystemFirstLaunchVerified = "system.first_launch.verified";
    public const string SystemDiagnosticsExported = "system.diagnostics.exported";
    public const string SystemErrorLogged = "system.error.logged";
    public const string SystemMigrationApplied = "system.migration.applied";
    public const string SystemMigrationFailed = "system.migration.failed";
    public const string SystemDemoDataSeeded = "system.demo_data.seeded";
    public const string SystemDemoDataCleared = "system.demo_data.cleared";
    public const string StudioProfileUpdated = "studio.profile.updated";
    public const string StudioBackupCreated = "studio.backup.created";
    public const string StudioDatabaseRestored = "studio.database.restored";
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
    public const string ProjectDeliverableDeleted = "project.deliverable.deleted";
    public const string InvoiceRecordCreated = "invoice.record.created";
    public const string InvoiceRecordUpdated = "invoice.record.updated";
    public const string InvoiceStatusIssued = "invoice.status.issued";
    public const string InvoiceStatusVoided = "invoice.status.voided";
    public const string InvoiceStatusOverdueDetected = "invoice.status.overdue_detected";
    public const string InvoicePaymentRecorded = "invoice.payment.recorded";
    public const string InvoiceStatusPaidInFull = "invoice.status.paid_in_full";
    public const string InvoicePdfExported = "invoice.pdf.exported";
    public const string ReportRevenueCsvExported = "report.revenue_csv.exported";

    public static readonly IReadOnlyList<string> All =
    [
        SystemDatabaseInitialized,
        SystemFirstLaunchVerified,
        SystemDiagnosticsExported,
        SystemErrorLogged,
        SystemMigrationApplied,
        SystemMigrationFailed,
        SystemDemoDataSeeded,
        SystemDemoDataCleared,
        StudioProfileUpdated,
        StudioBackupCreated,
        StudioDatabaseRestored,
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
        ProjectDeliverableDeleted,
        InvoiceRecordCreated,
        InvoiceRecordUpdated,
        InvoiceStatusIssued,
        InvoiceStatusVoided,
        InvoiceStatusOverdueDetected,
        InvoicePaymentRecorded,
        InvoiceStatusPaidInFull,
        InvoicePdfExported,
        ReportRevenueCsvExported
    ];
}
