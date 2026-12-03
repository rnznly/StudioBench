# Events Schema Specification — Stage 3 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE3-EVENTS-SCHEMA` |
| **Contract Version** | `1.0.3-stage3` |
| **Extends** | `STAGE2-EVENTS-SCHEMA` (`1.0.3-stage2`) |
| **Working Project** | `StudioBench` |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

Standardized JSON Schema (Draft 2020-12) for the `DomainEventEnvelope` published over the local in-process C# `IEventBus` (`InMemoryEventBus`) in `StudioBench` Stage 3. Includes all 25 Stage 2 events plus 3 Stage 3 release/reporting events (`28` total). Explicit per-`eventType` `source` coupling and `payload` field schemas for all 28 events plus bus delivery semantics are defined in [[Contracts/Stage 3/events_stage_3|events_stage_3.md]].

> **Note on `schemaVersion`:** `DomainEventEnvelope.schemaVersion` is the string literal `"3.0"` representing the Stage 3 event contract envelope version, distinct from the SQLite `PRAGMA user_version` integer (`schemaVersion >= 1`) exposed in `SystemHealth` and `AppVersionInfo` ([[Contracts/Stage 3/openapi_stage_3|openapi_stage_3.md]]).

## Canonical Stage 3 Event Envelope Schema

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://contracts.local/stage3/domain-event-envelope.schema.json",
  "title": "DomainEventEnvelopeStage3",
  "description": "Standardized envelope for all internal StudioBench C# IEventBus (InMemoryEventBus) domain, operational, and release events in Stage 3.",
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
      "description": "Canonical Stage 3 event name (<domain>.<entity>.<action>)."
    },
    "schemaVersion": {
      "type": "string",
      "const": "3.0",
      "description": "Stage 3 DomainEventEnvelope contract version string (distinct from integer SQLite PRAGMA user_version)."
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
        "PdfExportService",
        "ReportExportService"
      ],
      "description": "Producing C# component; must match the canonical Producer mapping for eventType in events_stage_3.md."
    },
    "correlationId": {
      "type": ["string", "null"],
      "format": "uuid",
      "description": "Optional nullable ID linking a user UI action to cascading events (null values are omitted on JSON serialization when unset)."
    },
    "payload": {
      "type": "object",
      "description": "Event-specific data object whose exact required and optional fields are defined per eventType in events_stage_3.md."
    }
  }
}
```

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream Stage 2:** [[Contracts/Stage 2/events_schema_stage_2|Stage 2 Event Envelope Schema]]
- **Peer Stage 3:** [[Contracts/Stage 3/events_stage_3|events_stage_3.md]], [[Contracts/Stage 3/examples_stage_3|examples_stage_3.md]], [[Contracts/Stage 3/contracts_stage_3|contracts_stage_3.md]]
- **Downstream Stage 4:** [[Contracts/Stage 4/events_schema_stage_4|Stage 4 Event Envelope Schema]]
- **Architecture & Contracts:** [[Docs/trd|trd.md]], [[Docs/backend_architecture|backend_architecture.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]]
- **Original Archive:** [[Original/Contracts/Stage 3/events_schema_stage_3|Original Pre-Reconciliation Snapshot]]
