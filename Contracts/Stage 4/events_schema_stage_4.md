# Events Schema Specification — Stage 4 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE4-EVENTS-SCHEMA` |
| **Contract Version** | `1.0.2-stage4` |
| **Extends** | `STAGE3-EVENTS-SCHEMA` (`1.0.2-stage3`) |
| **Working Project** | `StudioBench` (`InMemoryEventBus` implementing `IEventBus`) |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

Standardized JSON Schema (Draft 2020-12) for the `DomainEventEnvelope` published over the local in-process C# `IEventBus` (`InMemoryEventBus`) in `StudioBench` Stage 4. Includes all 24 Stage 3 events plus 3 Stage 4 migration/demo events (`27` total).

> **Version Disambiguation:** `DomainEventEnvelope.schemaVersion` is the string `"4.0"` identifying this Stage 4 event envelope contract. It is distinct from the SQLite database `PRAGMA user_version` integer returned as `schemaVersion` in `SystemHealth` / `AppVersionInfo` and `currentSchemaVersion` in `MigrationStatusResponse` ([[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]]).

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
        "studio.profile.updated",
        "studio.backup.created",
        "studio.database.restored",
        "client.record.created",
        "client.record.updated",
        "client.record.archived",
        "project.record.created",
        "project.status.changed",
        "project.revision.logged",
        "project.revision.limit_exceeded",
        "project.deliverable.toggled",
        "project.deliverable.deleted",
        "invoice.record.created",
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
      "type": "string",
      "format": "uuid",
      "description": "Optional ID linking a user UI action to cascading events."
    },
    "payload": {
      "type": "object",
      "description": "Event-specific data object defined in events_stage_4.md."
    }
  }
}
```


## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream Stage 3:** [[Contracts/Stage 3/events_schema_stage_3|events_schema_stage_3.md]]
- **Peer Stage 4:** [[Contracts/Stage 4/contracts_stage_4|contracts_stage_4.md]], [[Contracts/Stage 4/events_stage_4|events_stage_4.md]], [[Contracts/Stage 4/examples_stage_4|examples_stage_4.md]], [[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]], [[Contracts/Stage 4/handoff_stage_4|handoff_stage_4.md]]
- **Docs:** [[Docs/trd|trd.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]]
- **Original Archive:** [[Original/Contracts/Stage 4/events_schema_stage_4|Original Pre-Reconciliation Snapshot]]