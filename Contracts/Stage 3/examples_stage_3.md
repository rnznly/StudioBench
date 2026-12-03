# Contract & Event Examples — Stage 3 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE3-EXAMPLES` |
| **Contract Version** | `1.0.3-stage3` |
| **Extends** | `STAGE2-EXAMPLES` (`1.0.3-stage2`) |
| **Working Project** | `StudioBench` |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

Concrete Stage 3 JSON examples aligned with [[Contracts/Stage 3/openapi_stage_3|openapi_stage_3.md]], [[Contracts/Stage 3/validation_requirements_stage_3|validation_requirements_stage_3.md]], [[Contracts/Stage 3/events_stage_3|events_stage_3.md]], and [[Contracts/Stage 3/events_schema_stage_3|events_schema_stage_3.md]]. Note that `schemaVersion` in Examples #1 and #6 is the integer SQLite `PRAGMA user_version`, whereas `schemaVersion` in Examples #6, #7, and #8 event envelopes is the `"3.0"` `DomainEventEnvelope` string. Local Windows user segments (`%USERPROFILE%` / `%LocalAppData%`) in paths below are anonymized (`<redacted>`).

## 1. Response Example — App Version Info (`GET /system/version`)
```json
{
  "appName": "StudioBench",
  "appVersion": "1.0.0",
  "runtimeTarget": "win-x64",
  "deploymentMode": "self-contained",
  "schemaVersion": 2,
  "databasePath": "C:\\Users\\<redacted>\\AppData\\Local\\StudioBench\\studio.db"
}
```

## 2. Response Example — First-Launch Zero-Setup Verification (`POST /system/first-launch/verify`)
```json
{
  "passed": true,
  "databaseFileCreated": true,
  "foreignKeysEnabled": true,
  "integrityCheckOk": true,
  "tableCount": 8,
  "studioProfileSeeded": true
}
```

## 3. Request Example — Export Revenue CSV (`POST /reports/revenue/export-csv`)
```json
{
  "fromDate": "2026-11-01",
  "toDate": "2026-11-30",
  "outputPath": "C:\\Users\\<redacted>\\Documents\\revenue-2026-11.csv",
  "includeVoided": false
}
```

## 4. Request & Response Example — Export Diagnostics Bundle (`POST /system/diagnostics/export`)
```json
{
  "outputPath": "C:\\Users\\<redacted>\\Documents\\studiobench-diagnostics.zip",
  "bytesWritten": 4820,
  "rowCount": null
}
```

## 5. Error Example — Invalid Date Range (`422 Unprocessable Entity`)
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

## 6. Event Example — Diagnostics Bundle Exported (`system.diagnostics.exported`)
```json
{
  "eventId": "7c6d5e4f-1122-4333-8444-556677889900",
  "eventType": "system.diagnostics.exported",
  "schemaVersion": "3.0",
  "occurredAt": "2026-11-30T10:48:00Z",
  "source": "AppLogger",
  "payload": {
    "outputPath": "C:\\Users\\<redacted>\\Documents\\studiobench-diagnostics.zip",
    "bytesWritten": 4820,
    "includesAppLog": true,
    "schemaVersion": 2,
    "format": "zip"
  }
}
```

## 7. Event Example — First Launch Verified (`system.first_launch.verified`)
```json
{
  "eventId": "11223344-5566-4777-8888-99990000aaaa",
  "eventType": "system.first_launch.verified",
  "schemaVersion": "3.0",
  "occurredAt": "2026-11-30T10:50:00Z",
  "source": "DatabaseInitializer",
  "payload": {
    "databasePath": "C:\\Users\\<redacted>\\AppData\\Local\\StudioBench\\studio.db",
    "tableCount": 8,
    "studioProfileSeeded": true
  }
}
```

## 8. Event Example — Revenue CSV Exported (`report.revenue_csv.exported`)
```json
{
  "eventId": "bbbb0000-9999-4888-8777-665544332211",
  "eventType": "report.revenue_csv.exported",
  "schemaVersion": "3.0",
  "occurredAt": "2026-11-30T10:52:15Z",
  "source": "ReportExportService",
  "payload": {
    "outputPath": "C:\\Users\\<redacted>\\Documents\\revenue-2026-11.csv",
    "fromDate": "2026-11-01",
    "toDate": "2026-11-30",
    "rowCount": 14,
    "totalCollected": 64500.00
  }
}
```

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream Stage 2:** [[Contracts/Stage 2/examples_stage_2|Stage 2 Examples]]
- **Peer Stage 3:** [[Contracts/Stage 3/openapi_stage_3|openapi_stage_3.md]], [[Contracts/Stage 3/events_stage_3|events_stage_3.md]], [[Contracts/Stage 3/events_schema_stage_3|events_schema_stage_3.md]], [[Contracts/Stage 3/validation_requirements_stage_3|validation_requirements_stage_3.md]], [[Contracts/Stage 3/contracts_stage_3|contracts_stage_3.md]]
- **Downstream Stage 4:** [[Contracts/Stage 4/examples_stage_4|Stage 4 Examples]]
- **Specs & Guides:** [[Docs/trd|trd.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]]
- **Original Archive:** [[Original/Contracts/Stage 3/examples_stage_3|Original Pre-Reconciliation Snapshot]]
