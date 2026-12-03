# Events Schema Specification — Stage 2 (Finalized)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE2-EVENTS-SCHEMA` |
| **Contract Version** | `1.0.2-stage2` |
| **Extends** | `STAGE1-EVENTS-SCHEMA` (`1.0.2-stage1`) |
| **Status** | Finalized |

Standardized JSON Schema (Draft 2020-12) for the `DomainEventEnvelope` published over the local in-process C# `IEventBus` in Stage 2. Includes all 17 Stage 1 events plus 4 Stage 2 operational events (`21` total).

## Canonical Stage 2 Event Envelope Schema

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://contracts.local/stage2/domain-event-envelope.schema.json",
  "title": "DomainEventEnvelopeStage2",
  "description": "Standardized envelope for all internal C# IEventBus domain and operational events in Stage 2.",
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
        "system.error.logged",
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
        "invoice.pdf.exported"
      ],
      "description": "Canonical Stage 2 event name (<domain>.<entity>.<action>)."
    },
    "schemaVersion": {
      "type": "string",
      "const": "2.0"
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
        "AppLogger",
        "StudioService",
        "ClientService",
        "ProjectService",
        "InvoiceService",
        "PdfExportService"
      ]
    },
    "correlationId": {
      "type": "string",
      "format": "uuid",
      "description": "Optional ID linking a user UI action to cascading events."
    },
    "payload": {
      "type": "object",
      "description": "Event-specific data object defined in events-stage-2.md."
    }
  }
}
```


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 2/events_schema_stage_2|Updated Version]].