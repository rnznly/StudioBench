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
            "tableCount": {"type": "integer", "minimum": 0},
            "isFirstLaunch": {"type": "boolean"},
            "foreignKeysEnabled": {"type": "boolean"}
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
            "logoPath": {"type": ["string", "null"]}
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
            "tableCount": {"type": "integer", "minimum": 0}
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
    }
  ]
}
```

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Peer Stage 1:** [[Contracts/Stage 1/events|events.md]], [[Contracts/Stage 1/examples|examples.md]], [[Contracts/Stage 1/contracts_stage_1|contracts_stage_1.md]]
- **Upstream Docs:** [[Docs/backend_architecture|backend_architecture.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]]
- **Downstream Stage 2:** [[Contracts/Stage 2/events_schema_stage_2|events_schema_stage_2.md]]
- **Original Archive:** [[Original/Contracts/Stage 1/events_schema|Original Pre-Reconciliation Snapshot]]
