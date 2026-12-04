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
        "eventType": {"const": "system.migration.applied"},
        "source": {"const": "MigrationService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["fromVersion", "toVersion", "preMigrationBackupPath"],
          "properties": {
            "fromVersion": {"type": "integer", "minimum": 0},
            "toVersion": {"type": "integer", "minimum": 1},
            "preMigrationBackupPath": {"type": "string"}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "system.migration.failed"},
        "source": {"const": "MigrationService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["fromVersion", "targetVersion", "failedMigrationName", "preMigrationBackupPath", "rolledBack", "errorMessage"],
          "properties": {
            "fromVersion": {"type": "integer", "minimum": 0},
            "targetVersion": {"type": "integer", "minimum": 1},
            "failedMigrationName": {"type": "string"},
            "preMigrationBackupPath": {"type": "string"},
            "rolledBack": {"type": "boolean"},
            "errorMessage": {"type": "string"}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "system.demo_data.seeded"},
        "source": {"const": "DemoSeedService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["clientsSeeded", "projectsSeeded", "invoicesSeeded", "paymentsSeeded"],
          "properties": {
            "clientsSeeded": {"type": "integer", "minimum": 0},
            "projectsSeeded": {"type": "integer", "minimum": 0},
            "invoicesSeeded": {"type": "integer", "minimum": 0},
            "paymentsSeeded": {"type": "integer", "minimum": 0}
          }
        }
      }
    },
    {
      "properties": {
        "eventType": {"const": "system.demo_data.cleared"},
        "source": {"const": "DemoSeedService"},
        "payload": {
          "type": "object",
          "additionalProperties": false,
          "required": ["clientsDeleted", "projectsDeleted", "invoicesDeleted", "paymentsDeleted"],
          "properties": {
            "clientsDeleted": {"type": "integer", "minimum": 0},
            "projectsDeleted": {"type": "integer", "minimum": 0},
            "invoicesDeleted": {"type": "integer", "minimum": 0},
            "paymentsDeleted": {"type": "integer", "minimum": 0},
            "studioProfilePreserved": {"type": "boolean"}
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
            "agreedRate": {"type": "number", "multipleOf": 0.01, "minimum": 0},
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
