# Contract & Event Examples — Stage 3 (Finalized)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE3-EXAMPLES` |
| **Contract Version** | `1.0.2-stage3` |
| **Extends** | `STAGE2-EXAMPLES` (`1.0.2-stage2`) |
| **Status** | Finalized |

Concrete Stage 3 JSON examples aligned with `openapi-stage-3.md`, `validation-requirements-stage-3.md`, and `events-schema-stage-3.md`.

## 1. Response Example — App Version Info (`GET /system/version`)
```json
{
  "appName": "StudioWorkspace",
  "appVersion": "1.0.0",
  "runtimeTarget": "win-x64",
  "deploymentMode": "self-contained",
  "schemaVersion": 2,
  "databasePath": "C:\\Users\\Owner\\AppData\\Local\\StudioWorkspace\\studio.db"
}
```

## 2. Response Example — First-Launch Zero-Setup Verification (`POST /system/first-launch/verify`)
```json
{
  "passed": true,
  "databaseFileCreated": true,
  "foreignKeysEnabled": true,
  "integrityCheckOk": true,
  "tableCount": 7,
  "studioProfileSeeded": true
}
```

## 3. Request Example — Export Revenue CSV (`POST /reports/revenue/export-csv`)
```json
{
  "fromDate": "2026-11-01",
  "toDate": "2026-11-30",
  "outputPath": "C:\\Users\\Owner\\Documents\\revenue-2026-11.csv",
  "includeVoided": false
}
```

## 4. Error Example — Invalid Date Range (`422 Unprocessable Entity`)
```json
{
  "errorCode": "ERR_INVALID_DATE_RANGE",
  "message": "Revenue export date range is invalid.",
  "fieldErrors": [
    {
      "field": "toDate",
      "rule": "DATE_ORDER",
      "message": "End date (toDate) cannot be earlier than start date (fromDate)."
    }
  ]
}
```

## 5. Event Example — First Launch Verified (`system.first_launch.verified`)
```json
{
  "eventId": "11223344-5566-4777-8888-99990000aaaa",
  "eventType": "system.first_launch.verified",
  "schemaVersion": "3.0",
  "occurredAt": "2026-11-30T10:50:00Z",
  "source": "DatabaseInitializer",
  "payload": {
    "databasePath": "C:\\Users\\Owner\\AppData\\Local\\StudioWorkspace\\studio.db",
    "tableCount": 7,
    "studioProfileSeeded": true
  }
}
```

## 6. Event Example — Revenue CSV Exported (`report.revenue_csv.exported`)
```json
{
  "eventId": "bbbb0000-9999-4888-8777-665544332211",
  "eventType": "report.revenue_csv.exported",
  "schemaVersion": "3.0",
  "occurredAt": "2026-11-30T10:52:15Z",
  "source": "ReportExportService",
  "payload": {
    "outputPath": "C:\\Users\\Owner\\Documents\\revenue-2026-11.csv",
    "fromDate": "2026-11-01",
    "toDate": "2026-11-30",
    "rowCount": 14,
    "totalCollected": 64500.00
  }
}
```


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 3/examples_stage_3|Updated Version]].