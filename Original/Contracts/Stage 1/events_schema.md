# Events Schema Specification — Stage 1 (Finalized)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE1-EVENTS-SCHEMA` |
| **Contract Version** | `1.0.2-stage1` |
| **Status** | Finalized |

Standardized JSON Schema (Draft 2020-12) for the `DomainEventEnvelope` published over the local in-process C# `IEventBus`. Every event listed in `events.md` must conform to this envelope.

## Canonical Event Envelope Schema

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://contracts.local/stage1/domain-event-envelope.schema.json",
  "title": "DomainEventEnvelope",
  "description": "Standardized envelope for all internal C# IEventBus domain events in Stage 1.",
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
        "studio.profile.updated",
        "studio.backup.created",
        "client.record.created",
        "client.record.updated",
        "client.record.archived",
        "project.record.created",
        "project.status.changed",
        "project.revision.logged",
        "project.revision.limit_exceeded",
        "project.deliverable.toggled",
        "invoice.record.created",
        "invoice.status.issued",
        "invoice.status.overdue_detected",
        "invoice.payment.recorded",
        "invoice.status.paid_in_full",
        "invoice.pdf.exported"
      ],
      "description": "Canonical Stage 1 event name (<domain>.<entity>.<action>)."
    },
    "schemaVersion": {
      "type": "string",
      "const": "1.0"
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
      "description": "Event-specific data object defined in events.md."
    }
  }
}
```


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 1/events_schema|Updated Version]].