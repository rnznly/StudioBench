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
  },
  "oneOf": [
    {
      "properties": {
        "eventType": {"const": "system.database.initialized"},
        "source": {"const": "DatabaseInitializer"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["databasePath", "schemaVersion", "tableCount", "isFirstLaunch", "foreignKeysEnabled"],
          "properties": {
            "databasePath": {"type": "string"},
            "schemaVersion": {"type": "integer", "minimum": 1},
            "tableCount": {"type": "integer", "const": 8},
            "isFirstLaunch": {"type": "boolean"},
            "foreignKeysEnabled": {"type": "boolean"}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "system.first_launch.verified"},
        "source": {"const": "DatabaseInitializer"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["databasePath", "tableCount", "studioProfileSeeded"],
          "properties": {
            "databasePath": {"type": "string"},
            "tableCount": {"type": "integer", "const": 8},
            "studioProfileSeeded": {"type": "boolean"},
            "foreignKeysEnabled": {"type": "boolean"},
            "integrityCheckOk": {"type": "boolean"}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "system.diagnostics.exported"},
        "source": {"const": "AppLogger"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["outputPath", "bytesWritten", "includesAppLog", "schemaVersion"],
          "properties": {
            "outputPath": {"type": "string"},
            "bytesWritten": {"type": "integer", "minimum": 0},
            "includesAppLog": {"type": "boolean"},
            "schemaVersion": {"type": "integer", "minimum": 1},
            "format": {"type": "string", "enum": ["txt", "log", "zip"]}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "system.error.logged"},
        "source": {"const": "AppLogger"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["logPath", "operation", "message", "exceptionType"],
          "properties": {
            "logPath": {"type": "string"},
            "operation": {"type": "string"},
            "message": {"type": "string"},
            "exceptionType": {"type": "string"},
            "errorCode": {"type": ["string", "null"]}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "studio.profile.updated"},
        "source": {"const": "StudioService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["studioName", "ownerName", "currencySymbol"],
          "properties": {
            "studioName": {"type": "string"},
            "ownerName": {"type": "string"},
            "currencySymbol": {"type": "string"},
            "logoPath": {"type": ["string", "null"]},
            "isConfigured": {"type": "boolean"}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "studio.backup.created"},
        "source": {"const": "StudioService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["destinationPath", "bytesWritten"],
          "properties": {
            "destinationPath": {"type": "string"},
            "bytesWritten": {"type": "integer", "minimum": 0},
            "tableCount": {"type": "integer", "minimum": 8}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "studio.database.restored"},
        "source": {"const": "StudioService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["sourceBackupPath", "restoredTableCount"],
          "properties": {
            "sourceBackupPath": {"type": "string"},
            "restoredTableCount": {"type": "integer", "minimum": 8},
            "schemaVersion": {"type": "integer", "minimum": 1}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "client.record.created"},
        "source": {"const": "ClientService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["clientId", "fullName"],
          "properties": {
            "clientId": {"type": "integer"},
            "fullName": {"type": "string"},
            "companyName": {"type": ["string", "null"]}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "client.record.updated"},
        "source": {"const": "ClientService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["clientId", "fullName"],
          "properties": {
            "clientId": {"type": "integer"},
            "fullName": {"type": "string"},
            "companyName": {"type": ["string", "null"]}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "client.record.archived"},
        "source": {"const": "ClientService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["clientId", "fullName", "isArchived"],
          "properties": {
            "clientId": {"type": "integer"},
            "fullName": {"type": "string"},
            "isArchived": {"type": "boolean", "const": true}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "client.record.unarchived"},
        "source": {"const": "ClientService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["clientId", "fullName", "isArchived"],
          "properties": {
            "clientId": {"type": "integer"},
            "fullName": {"type": "string"},
            "isArchived": {"type": "boolean", "const": false}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "project.record.created"},
        "source": {"const": "ProjectService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["projectId", "clientId", "title", "status", "maxRevisions"],
          "properties": {
            "projectId": {"type": "integer"},
            "clientId": {"type": "integer"},
            "title": {"type": "string"},
            "status": {"type": "string", "enum": ["Lead", "InProgress", "ForReview", "Completed", "Archived"]},
            "maxRevisions": {"type": "integer", "minimum": 0, "maximum": 99},
            "category": {"type": ["string", "null"]},
            "dueDate": {"type": ["string", "null"], "format": "date"}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "project.record.updated"},
        "source": {"const": "ProjectService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["projectId", "clientId", "title", "status", "maxRevisions"],
          "properties": {
            "projectId": {"type": "integer"},
            "clientId": {"type": "integer"},
            "title": {"type": "string"},
            "status": {"type": "string", "enum": ["Lead", "InProgress", "ForReview", "Completed", "Archived"]},
            "maxRevisions": {"type": "integer", "minimum": 0, "maximum": 99},
            "category": {"type": ["string", "null"]},
            "dueDate": {"type": ["string", "null"], "format": "date"}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "project.status.changed"},
        "source": {"const": "ProjectService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["projectId", "previousStatus", "newStatus"],
          "properties": {
            "projectId": {"type": "integer"},
            "previousStatus": {"type": "string", "enum": ["Lead", "InProgress", "ForReview", "Completed", "Archived"]},
            "newStatus": {"type": "string", "enum": ["Lead", "InProgress", "ForReview", "Completed", "Archived"]},
            "projectTitle": {"type": "string"}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "project.revision.logged"},
        "source": {"const": "ProjectService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["projectId", "revisionsUsed", "maxRevisions", "isOverLimit"],
          "properties": {
            "projectId": {"type": "integer"},
            "revisionsUsed": {"type": "integer", "minimum": 1},
            "maxRevisions": {"type": "integer", "minimum": 0, "maximum": 99},
            "isOverLimit": {"type": "boolean"},
            "projectTitle": {"type": "string"}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "project.revision.limit_exceeded"},
        "source": {"const": "ProjectService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["projectId", "projectTitle", "clientId", "revisionsUsed", "maxRevisions"],
          "properties": {
            "projectId": {"type": "integer"},
            "projectTitle": {"type": "string"},
            "clientId": {"type": "integer"},
            "revisionsUsed": {"type": "integer", "minimum": 1},
            "maxRevisions": {"type": "integer", "minimum": 0, "maximum": 99}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "project.deliverable.created"},
        "source": {"const": "ProjectService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["deliverableId", "projectId", "title", "isCompleted"],
          "properties": {
            "deliverableId": {"type": "integer"},
            "projectId": {"type": "integer"},
            "title": {"type": "string"},
            "isCompleted": {"type": "boolean", "const": false}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "project.deliverable.toggled"},
        "source": {"const": "ProjectService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["deliverableId", "projectId", "isCompleted"],
          "properties": {
            "deliverableId": {"type": "integer"},
            "projectId": {"type": "integer"},
            "isCompleted": {"type": "boolean"},
            "title": {"type": "string"}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "project.deliverable.deleted"},
        "source": {"const": "ProjectService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["deliverableId", "projectId", "title"],
          "properties": {
            "deliverableId": {"type": "integer"},
            "projectId": {"type": "integer"},
            "title": {"type": "string"}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "invoice.record.created"},
        "source": {"const": "InvoiceService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["invoiceId", "invoiceNumber", "clientId", "status", "totalAmount", "dueDate"],
          "properties": {
            "invoiceId": {"type": "integer"},
            "invoiceNumber": {"type": "string", "pattern": "^INV-\\d{4}-\\d{3,}$"},
            "clientId": {"type": "integer"},
            "status": {"type": "string", "enum": ["Draft", "Unpaid", "Overdue"]},
            "totalAmount": {"type": "number", "multipleOf": 0.01, "minimum": 0},
            "dueDate": {"type": "string", "format": "date"},
            "projectId": {"type": ["integer", "null"]}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "invoice.record.updated"},
        "source": {"const": "InvoiceService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["invoiceId", "invoiceNumber", "clientId", "status", "totalAmount", "dueDate"],
          "properties": {
            "invoiceId": {"type": "integer"},
            "invoiceNumber": {"type": "string", "pattern": "^INV-\\d{4}-\\d{3,}$"},
            "clientId": {"type": "integer"},
            "status": {"type": "string", "enum": ["Draft", "Unpaid", "Overdue"]},
            "totalAmount": {"type": "number", "multipleOf": 0.01, "minimum": 0},
            "dueDate": {"type": "string", "format": "date"},
            "projectId": {"type": ["integer", "null"]}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "invoice.status.issued"},
        "source": {"const": "InvoiceService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["invoiceId", "invoiceNumber", "previousStatus", "newStatus", "totalAmount"],
          "properties": {
            "invoiceId": {"type": "integer"},
            "invoiceNumber": {"type": "string", "pattern": "^INV-\\d{4}-\\d{3,}$"},
            "previousStatus": {"type": "string", "const": "Draft"},
            "newStatus": {"type": "string", "enum": ["Unpaid", "Overdue"]},
            "totalAmount": {"type": "number", "multipleOf": 0.01, "exclusiveMinimum": 0},
            "dueDate": {"type": "string", "format": "date"}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "invoice.status.voided"},
        "source": {"const": "InvoiceService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["invoiceId", "invoiceNumber", "previousStatus", "newStatus"],
          "properties": {
            "invoiceId": {"type": "integer"},
            "invoiceNumber": {"type": "string", "pattern": "^INV-\\d{4}-\\d{3,}$"},
            "previousStatus": {"type": "string", "enum": ["Draft", "Unpaid", "Overdue"]},
            "newStatus": {"type": "string", "const": "Void"},
            "reason": {"type": ["string", "null"]}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "invoice.status.overdue_detected"},
        "source": {"const": "InvoiceService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["invoiceId", "invoiceNumber", "clientId", "dueDate", "remainingBalance"],
          "properties": {
            "invoiceId": {"type": "integer"},
            "invoiceNumber": {"type": "string", "pattern": "^INV-\\d{4}-\\d{3,}$"},
            "clientId": {"type": "integer"},
            "dueDate": {"type": "string", "format": "date"},
            "remainingBalance": {"type": "number", "multipleOf": 0.01, "exclusiveMinimum": 0},
            "status": {"type": "string", "enum": ["Partial", "Overdue"]},
            "detectedOnDate": {"type": "string", "format": "date"}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "invoice.payment.recorded"},
        "source": {"const": "InvoiceService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["paymentId", "invoiceId", "invoiceNumber", "amountPaid", "remainingBalance", "newStatus", "isOverdue", "paymentMethod"],
          "properties": {
            "paymentId": {"type": "integer"},
            "invoiceId": {"type": "integer"},
            "invoiceNumber": {"type": "string", "pattern": "^INV-\\d{4}-\\d{3,}$"},
            "amountPaid": {"type": "number", "multipleOf": 0.01, "exclusiveMinimum": 0},
            "remainingBalance": {"type": "number", "multipleOf": 0.01, "minimum": 0},
            "newStatus": {"type": "string", "enum": ["Partial", "Paid"]},
            "isOverdue": {"type": "boolean"},
            "paymentMethod": {"type": "string", "enum": ["Cash", "BankTransfer", "EWallet", "Check", "Other"]},
            "referenceNo": {"type": ["string", "null"]},
            "paymentDate": {"type": "string", "format": "date"},
            "totalAmountPaid": {"type": "number", "multipleOf": 0.01, "minimum": 0}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "invoice.status.paid_in_full"},
        "source": {"const": "InvoiceService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["invoiceId", "invoiceNumber", "totalAmount", "paidAtDate"],
          "properties": {
            "invoiceId": {"type": "integer"},
            "invoiceNumber": {"type": "string", "pattern": "^INV-\\d{4}-\\d{3,}$"},
            "totalAmount": {"type": "number", "multipleOf": 0.01, "exclusiveMinimum": 0},
            "paidAtDate": {"type": "string", "format": "date"},
            "clientId": {"type": "integer"}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "invoice.pdf.exported"},
        "source": {"const": "PdfExportService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["invoiceId", "invoiceNumber", "outputPath", "bytesWritten"],
          "properties": {
            "invoiceId": {"type": "integer"},
            "invoiceNumber": {"type": "string", "pattern": "^INV-\\d{4}-\\d{3,}$"},
            "outputPath": {"type": "string"},
            "bytesWritten": {"type": "integer", "minimum": 0}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "report.revenue_csv.exported"},
        "source": {"const": "ReportExportService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["outputPath", "fromDate", "toDate", "rowCount", "totalCollected"],
          "properties": {
            "outputPath": {"type": "string"},
            "fromDate": {"type": "string", "format": "date"},
            "toDate": {"type": "string", "format": "date"},
            "rowCount": {"type": "integer", "minimum": 1},
            "totalCollected": {"type": "number", "multipleOf": 0.01, "minimum": 0},
            "includeVoided": {"type": "boolean"}
          }
        }
      }
    }
  ]
}
```

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream Stage 2:** [[Contracts/Stage 2/events_schema_stage_2|Stage 2 Event Envelope Schema]]
- **Peer Stage 3:** [[Contracts/Stage 3/events_stage_3|events_stage_3.md]], [[Contracts/Stage 3/examples_stage_3|examples_stage_3.md]], [[Contracts/Stage 3/contracts_stage_3|contracts_stage_3.md]]
- **Downstream Stage 4:** [[Contracts/Stage 4/events_schema_stage_4|Stage 4 Event Envelope Schema]]
- **Architecture & Contracts:** [[Docs/trd|trd.md]], [[Docs/backend_architecture|backend_architecture.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]]
- **Original Archive:** [[Original/Contracts/Stage 3/events_schema_stage_3|Original Pre-Reconciliation Snapshot]]
