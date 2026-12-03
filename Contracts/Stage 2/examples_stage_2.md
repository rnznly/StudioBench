# Contract & Event Examples — Stage 2 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE2-EXAMPLES` |
| **Contract Version** | `1.0.3-stage2` |
| **Extends** | `STAGE1-EXAMPLES` (`1.0.3-stage1`) |
| **Working Project** | `StudioBench` |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

Concrete Stage 2 JSON examples aligned with [[Contracts/Stage 2/openapi_stage_2|openapi_stage_2.md]], [[Contracts/Stage 2/validation_requirements_stage_2|validation_requirements_stage_2.md]], [[Contracts/Stage 2/events_stage_2|events_stage_2.md]], and [[Contracts/Stage 2/events_schema_stage_2|events_schema_stage_2.md]]. OS user segments in illustrative local paths are anonymized (`<redacted>`).

## 1. Response Example — Client Financial Summary (`GET /clients/4/summary`)
> Note: All monetary totals exclude both `Draft` and `Void` invoices (`totalUnpaidBalance` sums `remainingBalance` over `Unpaid`, `Partial`, and `Overdue` invoices).

```json
{
  "clientId": 4,
  "fullName": "Elena Reyes",
  "companyName": "Cebu Craft Coffee Co.",
  "totalProjectsCount": 3,
  "activeProjectsCount": 1,
  "totalBilledAmount": 28500.00,
  "totalPaidAmount": 22500.00,
  "totalUnpaidBalance": 6000.00
}
```

## 2. Request & Response Example — Backup & Restore (`POST /studio/restore`)
```json
{
  "sourceBackupPath": "D:\\Backups\\studio-2026-11-29.db"
}
```

## 3. Response Example — Local System Health (`GET /system/health`)
> Note: `schemaVersion: 2` here is the integer SQLite `PRAGMA user_version`, distinct from `DomainEventEnvelope.schemaVersion: "2.0"` below; `tableCount: 8` covers all `7` core domain tables plus `SchemaMigrations`.

```json
{
  "status": "Healthy",
  "databasePath": "C:\\Users\\<redacted>\\AppData\\Local\\StudioBench\\studio.db",
  "schemaVersion": 2,
  "foreignKeysEnabled": true,
  "tableCount": 8
}
```

## 4. Error Example — Invalid Backup File (`422 Unprocessable Entity`)
```json
{
  "errorCode": "ERR_INVALID_BACKUP_FILE",
  "message": "The selected file is not a valid StudioBench SQLite backup.",
  "fieldErrors": [
    {
      "field": "sourceBackupPath",
      "rule": "REQUIRED_TABLES",
      "message": "Backup database is missing required tables: Invoices, Payments."
    }
  ]
}
```

## 5. Error Example — SQLite Database Locked (`503 Service Unavailable`)
```json
{
  "errorCode": "ERR_DATABASE_LOCKED",
  "message": "The local workspace database remained locked beyond the 5-second timeout. Please retry your action."
}
```

## 6. Response Example — Voided Invoice (`POST /invoices/28/void`)
> Shows persisted `status: "Void"`, `voidReason`, `currencySymbol`, and cleared `isOverdue: false`.

```json
{
  "id": 28,
  "invoiceNumber": "INV-2026-028",
  "clientId": 4,
  "projectId": 12,
  "issueDate": "2026-11-15",
  "dueDate": "2026-11-25",
  "status": "Void",
  "voidReason": "Client canceled duplicate order",
  "currencySymbol": "₱",
  "totalAmount": 6000.00,
  "amountPaid": 0.00,
  "remainingBalance": 6000.00,
  "isOverdue": false,
  "items": [
    {
      "id": 41,
      "description": "Packaging Illustration Concept",
      "quantity": 1,
      "unitPrice": 6000.00,
      "lineTotal": 6000.00
    }
  ]
}
```

## 7. Event Example — Invoice Voided (`invoice.status.voided`)
> Applies to `Draft`, `Unpaid`, or `Overdue` invoices with `amountPaid == 0.00`; `reason` is persisted on `Invoice.voidReason`.

```json
{
  "eventId": "9a8b7c6d-1234-4567-89ab-cdef01234567",
  "eventType": "invoice.status.voided",
  "schemaVersion": "2.0",
  "occurredAt": "2026-11-30T10:15:00Z",
  "source": "InvoiceService",
  "payload": {
    "invoiceId": 28,
    "invoiceNumber": "INV-2026-028",
    "previousStatus": "Unpaid",
    "newStatus": "Void",
    "reason": "Client canceled duplicate order"
  }
}
```

## 8. Event Example — Database Restored (`studio.database.restored`)
```json
{
  "eventId": "3f4e5d6c-9876-4321-abcd-ef0123456789",
  "eventType": "studio.database.restored",
  "schemaVersion": "2.0",
  "occurredAt": "2026-11-30T10:20:30Z",
  "source": "StudioService",
  "payload": {
    "sourceBackupPath": "D:\\Backups\\studio-2026-11-29.db",
    "restoredTableCount": 8,
    "schemaVersion": 2
  }
}
```

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream (Stage 1):** [[Contracts/Stage 1/examples|Stage 1 examples.md]]
- **Peer (Stage 2):** [[Contracts/Stage 2/contracts_stage_2|contracts_stage_2.md]], [[Contracts/Stage 2/openapi_stage_2|openapi_stage_2.md]], [[Contracts/Stage 2/validation_requirements_stage_2|validation_requirements_stage_2.md]], [[Contracts/Stage 2/events_stage_2|events_stage_2.md]], [[Contracts/Stage 2/events_schema_stage_2|events_schema_stage_2.md]]
- **Downstream (Stage 3):** [[Contracts/Stage 3/examples_stage_3|examples_stage_3.md]]
- **Architecture & Design Docs:** [[Docs/database_schema|database_schema.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]]
- **Original Archive:** [[Original/Contracts/Stage 2/examples_stage_2|Original Pre-Reconciliation Snapshot]]
