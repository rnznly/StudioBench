# Events Schema Specification — Stage 4 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE4-EVENTS-SCHEMA` |
| **Contract Version** | `1.0.3-stage4` |
| **Extends** | `STAGE3-EVENTS-SCHEMA` (`1.0.3-stage3`) |
| **Working Project** | `StudioBench` (`InMemoryEventBus` implementing `IEventBus`) |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

Standardized JSON Schema (Draft 2020-12) for the `DomainEventEnvelope` published over the local in-process C# `IEventBus` (`InMemoryEventBus`) in `StudioBench` Stage 4. Includes all 28 Stage 3 events plus 4 Stage 4 migration/demo events (`32` total).

> **Version Disambiguation:** `DomainEventEnvelope.schemaVersion` is the string `"4.0"` identifying this Stage 4 event envelope contract. It is distinct from the SQLite database `PRAGMA user_version` integer returned as `schemaVersion` (`minimum: 1` when initialized) in `SystemHealth` / `AppVersionInfo` and `currentSchemaVersion` (`minimum: 0` when uninitialized) in `MigrationStatusResponse` ([[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]]).

## Canonical Stage 4 Event Envelope Schema

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://contracts.local/stage4/domain-event-envelope.schema.json",
  "title": "DomainEventEnvelopeStage4",
  "description": "Standardized envelope for all internal StudioBench C# IEventBus (InMemoryEventBus) events in Stage 4.",
  "type": "object",
  "required": [
    "eventId",
    "eventType",
    "schemaVersion",
    "occurredAt",
    "source",
    "payload"
  ],
  "additionalProperties": false,
  "properties": {
    "eventId": {
      "type": "string",
      "format": "uuid",
      "description": "Unique identifier for this event instance."
    },
    "eventType": {
      "type": "string",
      "pattern": "^[a-z]+\\.[a-z_]+\\.[a-z_]+$",
      "enum": [
        "system.database.initialized",
        "system.first_launch.verified",
        "system.diagnostics.exported",
        "system.error.logged",
        "system.migration.applied",
        "system.migration.failed",
        "system.demo_data.seeded",
        "system.demo_data.cleared",
        "studio.profile.updated",
        "studio.backup.created",
        "studio.database.restored",
        "client.record.created",
        "client.record.updated",
        "client.record.archived",
        "client.record.unarchived",
        "project.record.created",
        "project.record.updated",
        "project.status.changed",
        "project.revision.logged",
        "project.revision.limit_exceeded",
        "project.deliverable.created",
        "project.deliverable.toggled",
        "project.deliverable.deleted",
        "invoice.record.created",
        "invoice.record.updated",
        "invoice.status.issued",
        "invoice.status.voided",
        "invoice.status.overdue_detected",
        "invoice.payment.recorded",
        "invoice.status.paid_in_full",
        "invoice.pdf.exported",
        "report.revenue_csv.exported"
      ],
      "description": "Canonical Stage 4 event name (<domain>.<entity>.<action>)."
    },
    "schemaVersion": {
      "type": "string",
      "const": "4.0",
      "description": "Event envelope schema version string ('4.0'); distinct from SQLite PRAGMA user_version integer."
    },
    "occurredAt": {
      "type": "string",
      "format": "date-time",
      "description": "UTC ISO-8601 timestamp when the event was emitted."
    },
    "source": {
      "type": "string",
      "enum": [
        "DatabaseInitializer",
        "MigrationService",
        "DemoSeedService",
        "AppLogger",
        "StudioService",
        "ClientService",
        "ProjectService",
        "InvoiceService",
        "PdfExportService",
        "ReportExportService"
      ],
      "description": "Emitting StudioBench service class (MigrationService delegates DDL steps to SchemaMigrationRunner)."
    },
    "correlationId": {
      "type": [
        "string",
        "null"
      ],
      "format": "uuid",
      "description": "Optional ID linking a user UI action to cascading events (null or omitted when unlinked)."
    },
    "payload": {
      "type": "object",
      "description": "Event-specific data object defined in events_stage_4.md and coupled to eventType below."
    }
  }
}
```

## EventType, Producer Source & Payload Coupling Rules

Each `eventType` in `DomainEventEnvelopeStage4` is strictly bound to one authoritative `source` class and its typed `payload` contract in [[Contracts/Stage 4/events_stage_4|events_stage_4.md]]. Publishers must construct envelopes through service-owned helpers so cross-domain spoofing (e.g., `ClientService` emitting an `invoice.*` event) cannot occur:

| Producer `source` | Allowed `eventType` Values (`32` Total) | Required `payload` Contract Anchor |
| :--- | :--- | :--- |
| `DatabaseInitializer` | `system.database.initialized`, `system.first_launch.verified` | Database path, `schemaVersion` / integrity / FK checks, `tableCount == 8` |
| `MigrationService` | `system.migration.applied`, `system.migration.failed` | `fromVersion`, `toVersion` / `targetVersion`, `preMigrationBackupPath` (and `failedMigrationName`, `rolledBack`, `errorMessage` on failure) |
| `DemoSeedService` | `system.demo_data.seeded`, `system.demo_data.cleared` | Entity counters (`clientsSeeded`/`Deleted`, `projectsSeeded`/`Deleted`, `invoicesSeeded`/`Deleted`, `paymentsSeeded`/`Deleted`) |
| `AppLogger` | `system.diagnostics.exported`, `system.error.logged` | Exported bundle `outputPath`/`bytesWritten`/`includesAppLog`/`schemaVersion` or redacted `logPath`/`operation`/`message`/`exceptionType` |
| `StudioService` | `studio.profile.updated`, `studio.backup.created`, `studio.database.restored` | Profile settings, `destinationPath`/`bytesWritten` (`tableCount`), or `sourceBackupPath`/`restoredTableCount` (`>= 8`) |
| `ClientService` | `client.record.created`, `client.record.updated`, `client.record.archived`, `client.record.unarchived` | `clientId`, `fullName` (`isArchived: true` on archived, `false` on unarchived) |
| `ProjectService` | `project.record.created`, `project.record.updated`, `project.status.changed`, `project.revision.logged`, `project.revision.limit_exceeded`, `project.deliverable.created`, `project.deliverable.toggled`, `project.deliverable.deleted` | `projectId` (and `deliverableId` for deliverable events), status/revision/title fields per [[Contracts/Stage 4/events_stage_4\|events_stage_4.md]] |
| `InvoiceService` | `invoice.record.created`, `invoice.record.updated`, `invoice.status.issued`, `invoice.status.voided`, `invoice.status.overdue_detected`, `invoice.payment.recorded`, `invoice.status.paid_in_full` | `invoiceId`, `invoiceNumber`, decimal-exact amounts/balances, `status`/`newStatus`, and `paymentId`/`amountPaid` on payments |
| `PdfExportService` | `invoice.pdf.exported` | `invoiceId`, `invoiceNumber`, `outputPath`, `bytesWritten` |
| `ReportExportService` | `report.revenue_csv.exported` | `outputPath`, `fromDate`, `toDate`, `rowCount`, `totalCollected` |

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream Stage 3:** [[Contracts/Stage 3/events_schema_stage_3|events_schema_stage_3.md]]
- **Peer Stage 4:** [[Contracts/Stage 4/contracts_stage_4|contracts_stage_4.md]], [[Contracts/Stage 4/events_stage_4|events_stage_4.md]], [[Contracts/Stage 4/examples_stage_4|examples_stage_4.md]], [[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]], [[Contracts/Stage 4/validation_requirements_stage_4|validation_requirements_stage_4.md]], [[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]], [[Contracts/Stage 4/handoff_stage_4|handoff_stage_4.md]]
- **Docs:** [[Docs/trd|trd.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]]
- **Original Archive:** [[Original/Contracts/Stage 4/events_schema_stage_4|Original Pre-Reconciliation Snapshot]]
