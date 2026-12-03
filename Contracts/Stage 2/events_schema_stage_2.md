# Events Schema Specification — Stage 2 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE2-EVENTS-SCHEMA` |
| **Contract Version** | `1.0.2-stage2` |
| **Extends** | `STAGE1-EVENTS-SCHEMA` (`1.0.2-stage1`) |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

Standardized JSON Schema (Draft 2020-12) for the `DomainEventEnvelope` published over the local in-process C# `IEventBus` (implemented by `InMemoryEventBus`) in Stage 2. Includes all 17 Stage 1 events plus 4 Stage 2 operational events (`21` total).

> **Version Field Disambiguation:** `DomainEventEnvelope.schemaVersion` is the **string** `"2.0"` identifying this event envelope contract. It is distinct from `SystemHealth.schemaVersion` (an **integer** backed by SQLite `PRAGMA user_version`).

## Canonical Stage 2 Event Envelope Schema

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://contracts.local/stage2/domain-event-envelope.schema.json",
  "title": "DomainEventEnvelopeStage2",
  "description": "Standardized envelope for all internal C# IEventBus (InMemoryEventBus) domain and operational events in Stage 2.",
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
      "const": "2.0",
      "description": "Event envelope schema version string (distinct from integer SQLite PRAGMA user_version)."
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
      "description": "Event-specific data object defined in events_stage_2.md."
    }
  }
}
```

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream (Stage 1):** [[Contracts/Stage 1/events_schema|Stage 1 events_schema.md]]
- **Peer (Stage 2):** [[Contracts/Stage 2/contracts_stage_2|contracts_stage_2.md]], [[Contracts/Stage 2/events_stage_2|events_stage_2.md]], [[Contracts/Stage 2/examples_stage_2|examples_stage_2.md]], [[Contracts/Stage 2/openapi_stage_2|openapi_stage_2.md]]
- **Downstream (Stage 3):** [[Contracts/Stage 3/events_schema_stage_3|events_schema_stage_3.md]]
- **Architecture & Design Docs:** [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Original Archive:** [[Original/Contracts/Stage 2/events_schema_stage_2|Original Pre-Reconciliation Snapshot]]
