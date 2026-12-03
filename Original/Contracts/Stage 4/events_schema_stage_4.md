# Events Schema Specification — Stage 4 (Finalized)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE4-EVENTS-SCHEMA` |
| **Contract Version** | `1.0.2-stage4` |
| **Extends** | `STAGE3-EVENTS-SCHEMA` (`1.0.2-stage3`) |
| **Status** | Finalized |

Standardized JSON Schema (Draft 2020-12) for the `DomainEventEnvelope` published over the local in-process C# `IEventBus` in Stage 4. Includes all 24 Stage 3 events plus 3 Stage 4 migration/demo events (`27` total).

## Canonical Stage 4 Event Envelope Schema

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://contracts.local/stage4/domain-event-envelope.schema.json",
  "title": "DomainEventEnvelopeStage4",
  "description": "Standardized envelope for all internal C# IEventBus events in Stage 4.",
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
      "const": "4.0"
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
      ]
    },
    "correlationId": {
      "type": "string",
      "format": "uuid",
      "description": "Optional ID linking a user UI action to cascading events."
    },
    "payload": {
      "type": "object",
      "description": "Event-specific data object defined in events-stage-4.md."
    }
  }
}
```


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 4/events_schema_stage_4|Updated Version]].