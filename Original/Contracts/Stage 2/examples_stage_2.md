# Contract & Event Examples — Stage 2 (Finalized)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE2-EXAMPLES` |
| **Contract Version** | `1.0.2-stage2` |
| **Extends** | `STAGE1-EXAMPLES` (`1.0.2-stage1`) |
| **Status** | Finalized |

Concrete Stage 2 JSON examples aligned with `openapi-stage-2.md`, `validation-requirements-stage-2.md`, and `events-schema-stage-2.md`.

## 1. Response Example — Client Financial Summary (`GET /clients/4/summary`)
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

## 2. Request Example — Restore Local Database (`POST /studio/restore`)
```json
{
  "sourceBackupPath": "D:\\Backups\\studio-2026-11-29.db"
}
```

## 3. Response Example — Local System Health (`GET /system/health`)
```json
{
  "status": "Healthy",
  "databasePath": "C:\\Users\\Owner\\AppData\\Local\\StudioWorkspace\\studio.db",
  "schemaVersion": 2,
  "foreignKeysEnabled": true,
  "tableCount": 7
}
```

## 4. Error Example — Invalid Backup File (`422 Unprocessable Entity`)
```json
{
  "errorCode": "ERR_INVALID_BACKUP_FILE",
  "message": "The selected file is not a valid StudioWorkspace SQLite backup.",
  "fieldErrors": [
    {
      "field": "sourceBackupPath",
      "rule": "REQUIRED_TABLES",
      "message": "Backup database is missing required tables: Invoices, Payments."
    }
  ]
}
```

## 5. Event Example — Invoice Voided (`invoice.status.voided`)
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

## 6. Event Example — Database Restored (`studio.database.restored`)
```json
{
  "eventId": "3f4e5d6c-9876-4321-abcd-ef0123456789",
  "eventType": "studio.database.restored",
  "schemaVersion": "2.0",
  "occurredAt": "2026-11-30T10:20:30Z",
  "source": "StudioService",
  "payload": {
    "sourceBackupPath": "D:\\Backups\\studio-2026-11-29.db",
    "restoredTableCount": 7
  }
}
```


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 2/examples_stage_2|Updated Version]].