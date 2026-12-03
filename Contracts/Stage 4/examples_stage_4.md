# Contract & Event Examples — Stage 4 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE4-EXAMPLES` |
| **Contract Version** | `1.0.3-stage4` |
| **Extends** | `STAGE3-EXAMPLES` (`1.0.3-stage3`) |
| **Working Project** | `StudioBench` (`%LocalAppData%\StudioBench\studio.db`) |
| **UI & Print Design Spec** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] (adapted from `https://github.com/bryllim/bryl-minimal-design`) |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

Concrete Stage 4 JSON examples aligned with [[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]], [[Contracts/Stage 4/validation_requirements_stage_4|validation_requirements_stage_4.md]], [[Contracts/Stage 4/events_stage_4|events_stage_4.md]], and [[Contracts/Stage 4/events_schema_stage_4|events_schema_stage_4.md]]. UI walkthroughs and monochrome warning modals triggered by demo seeding, workspace clearing, or migration failures follow [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]].

## 1. Response Example — Schema Migrations History (`GET /system/migrations`)
```json
{
  "currentSchemaVersion": 2,
  "pendingCount": 0,
  "appliedMigrations": [
    {
      "version": 1,
      "name": "001_InitialSchema",
      "appliedAt": "2026-11-30T08:00:00Z",
      "checksum": "9d342284c26e641a6dde84759d013ab1f9e66d110971f78305b4c2e4672cf553"
    },
    {
      "version": 2,
      "name": "002_add_void_invoice_status",
      "appliedAt": "2026-11-30T11:05:00Z",
      "checksum": "012e14a292fb5678cb94f5bca8ef16c8164deb7ba91b9abd44a328144783b2f0"
    }
  ]
}
```

## 2. Request & Response Example — Seed Defense Demo Data (`POST /system/demo-data/seed` -> `SeedDemoResult`)

Request:
```json
{
  "forceReset": false,
  "includeOverdueSample": true
}
```

Response (`200 OK`):
```json
{
  "clientsSeeded": 3,
  "projectsSeeded": 4,
  "invoicesSeeded": 5,
  "paymentsSeeded": 3
}
```

## 3. Response & Event Example — Clear Demo Workspace (`POST /system/demo-data/clear` -> `ClearDemoResult`)

Response (`200 OK`, preserving `SchemaMigrations` and singleton `StudioProfile (Id = 1)`):
```json
{
  "clientsDeleted": 3,
  "projectsDeleted": 4,
  "invoicesDeleted": 5,
  "paymentsDeleted": 3
}
```

Domain Event (`system.demo_data.cleared`):
```json
{
  "eventId": "77778888-9999-4aaa-8bbb-ccccddddeeee",
  "eventType": "system.demo_data.cleared",
  "schemaVersion": "4.0",
  "occurredAt": "2026-11-30T11:20:00Z",
  "source": "DemoSeedService",
  "correlationId": null,
  "payload": {
    "clientsDeleted": 3,
    "projectsDeleted": 4,
    "invoicesDeleted": 5,
    "paymentsDeleted": 3,
    "studioProfilePreserved": true
  }
}
```

## 4. Response Example — Install-Time Release Manifest (`GET /system/release/manifest`)
```json
{
  "appVersion": "1.0.0",
  "installerFileName": "StudioBench-Setup-v1.0.0.exe",
  "sha256Checksum": "894dc53c10e2f14f1dd65db927239139a7184ef324ac4c90038b7c998017ef9f",
  "releaseTag": "v1.0.0",
  "installedAt": "2026-11-30T07:59:30Z"
}
```

## 5. Response Example — Unified Stage 4 Export Result (`POST /studio/backup` -> `ExportResult`)
```json
{
  "outputPath": "C:\\Users\\<redacted>\\Documents\\StudioBench\\backups\\studio-2026-11-30.db",
  "bytesWritten": 98304,
  "rowCount": 8
}
```

## 6. Error Example — Workspace Not Empty (`409 Conflict`)
```json
{
  "errorCode": "ERR_WORKSPACE_NOT_EMPTY",
  "message": "Cannot seed demo data because existing client or invoice records were found. Pass forceReset=true only on a test machine."
}
```

## 7. Error & Event Example — Migration Rollback Failure (`500 ERR_MIGRATION_FAILED` & `system.migration.failed`)

Response (`500 Internal Server Error`):
```json
{
  "errorCode": "ERR_MIGRATION_FAILED",
  "message": "Migration 003_AddClientTaxColumn failed and rolled back cleanly. Pre-migration backup retained."
}
```

Domain Event (`system.migration.failed`):
```json
{
  "eventId": "aaaabbbb-cccc-4ddd-8eee-ffff00001111",
  "eventType": "system.migration.failed",
  "schemaVersion": "4.0",
  "occurredAt": "2026-11-30T11:15:00Z",
  "source": "MigrationService",
  "correlationId": null,
  "payload": {
    "fromVersion": 2,
    "targetVersion": 3,
    "failedMigrationName": "003_AddClientTaxColumn",
    "preMigrationBackupPath": "C:\\Users\\<redacted>\\AppData\\Local\\StudioBench\\backups\\pre-v3.db",
    "rolledBack": true,
    "errorMessage": "duplicate column name: TaxId"
  }
}
```

## 8. Event Example — Schema Migration Applied (`system.migration.applied`)
```json
{
  "eventId": "55556666-7777-4888-9999-aaaabbbbcccc",
  "eventType": "system.migration.applied",
  "schemaVersion": "4.0",
  "occurredAt": "2026-11-30T11:05:00Z",
  "source": "MigrationService",
  "payload": {
    "fromVersion": 1,
    "toVersion": 2,
    "preMigrationBackupPath": "C:\\Users\\<redacted>\\AppData\\Local\\StudioBench\\backups\\pre-v2.db"
  }
}
```

## 9. Event Example — Demo Data Seeded (`system.demo_data.seeded`)
```json
{
  "eventId": "ddddeeee-ffff-4111-8222-333344445555",
  "eventType": "system.demo_data.seeded",
  "schemaVersion": "4.0",
  "occurredAt": "2026-11-30T11:10:00Z",
  "source": "DemoSeedService",
  "payload": {
    "clientsSeeded": 3,
    "projectsSeeded": 4,
    "invoicesSeeded": 5,
    "paymentsSeeded": 3
  }
}
```


## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream Stage 3:** [[Contracts/Stage 3/examples_stage_3|examples_stage_3.md]]
- **Peer Stage 4:** [[Contracts/Stage 4/contracts_stage_4|contracts_stage_4.md]], [[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]], [[Contracts/Stage 4/events_stage_4|events_stage_4.md]], [[Contracts/Stage 4/events_schema_stage_4|events_schema_stage_4.md]], [[Contracts/Stage 4/validation_requirements_stage_4|validation_requirements_stage_4.md]], [[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]], [[Contracts/Stage 4/handoff_stage_4|handoff_stage_4.md]]
- **Docs:** [[Docs/trd|trd.md]], [[Docs/database_schema|database_schema.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Original Archive:** [[Original/Contracts/Stage 4/examples_stage_4|Original Pre-Reconciliation Snapshot]]
