# Events Schema Specification — Stage 1 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE1-EVENTS-SCHEMA` |
| **Contract Version** | `1.0.3-stage1` |
| **Working Project** | `StudioBench` |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

Standardized JSON Schema (Draft 2020-12) for the `DomainEventEnvelope` published over the local in-process C# `IEventBus` (`InMemoryEventBus`). Every event (21 total) listed in [[Contracts/Stage 1/events|events.md]] must conform to this envelope and its event-specific payload schema.

> **Version Disambiguation Note:** `DomainEventEnvelope.schemaVersion` is the string `"1.0"` identifying the Stage 1 event contract envelope, distinct from SQLite's integer `PRAGMA user_version` database schema version.

## Canonical Event Envelope Schema

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://contracts.local/stage1/domain-event-envelope.schema.json",
  "title": "DomainEventEnvelope",
  "description": "Standardized envelope for all internal StudioBench C# IEventBus (InMemoryEventBus) domain events in Stage 1.",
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
        "client.record.unarchived",
        "project.record.created",
        "project.record.updated",
        "project.status.changed",
        "project.revision.logged",
        "project.revision.limit_exceeded",
        "project.deliverable.created",
        "project.deliverable.toggled",
        "invoice.record.created",
        "invoice.record.updated",
        "invoice.status.issued",
        "invoice.status.overdue_detected",
        "invoice.payment.recorded",
        "invoice.status.paid_in_full",
        "invoice.pdf.exported"
      ],
      "description": "Canonical Stage 1 event name (<domain>.<entity>.<action>, 21 total)."
    },
    "schemaVersion": {
      "type": "string",
      "const": "1.0",
      "description": "Event envelope contract version string ('1.0' in Stage 1), distinct from SQLite PRAGMA user_version integer."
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
      "type": ["string", "null"],
      "format": "uuid",
      "description": "Optional nullable ID linking a user UI action to cascading events."
    },
    "payload": {
      "type": "object",
      "description": "Event-specific data object whose field schema is defined per eventType in events.md."
    }
  }
}
```

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Peer Stage 1:** [[Contracts/Stage 1/events|events.md]], [[Contracts/Stage 1/examples|examples.md]], [[Contracts/Stage 1/contracts_stage_1|contracts_stage_1.md]]
- **Upstream Docs:** [[Docs/backend_architecture|backend_architecture.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]]
- **Downstream Stage 2:** [[Contracts/Stage 2/events_schema_stage_2|events_schema_stage_2.md]]
- **Original Archive:** [[Original/Contracts/Stage 1/events_schema|Original Pre-Reconciliation Snapshot]]
