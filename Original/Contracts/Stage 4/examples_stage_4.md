# Contract & Event Examples — Stage 4 (Finalized)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE4-EXAMPLES` |
| **Contract Version** | `1.0.2-stage4` |
| **Extends** | `STAGE3-EXAMPLES` (`1.0.2-stage3`) |
| **Status** | Finalized |

Concrete Stage 4 JSON examples aligned with `openapi-stage-4.md`, `validation-requirements-stage-4.md`, and `events-schema-stage-4.md`.

## 1. Response Example — Schema Migrations History (`GET /system/migrations`)
```json
{
  "currentSchemaVersion": 2,
  "pendingCount": 0,
  "appliedMigrations": [
    {
      "version": 1,
      "name": "001_initial_7_tables",
      "appliedAt": "2026-11-30T08:00:00Z",
      "checksum": "a1b2c3d4e5f6"
    },
    {
      "version": 2,
      "name": "002_add_void_invoice_status",
      "appliedAt": "2026-11-30T08:00:01Z",
      "checksum": "f6e5d4c3b2a1"
    }
  ]
}
```

## 2. Request Example — Seed Defense Demo Data (`POST /system/demo-data/seed`)
```json
{
  "forceReset": false,
  "includeOverdueSample": true
}
```

## 3. Response Example — Release Manifest (`GET /system/release/manifest`)
```json
{
  "appVersion": "1.0.0",
  "installerFileName": "StudioWorkspace-Setup-v1.0.0.exe",
  "sha256Checksum": "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855",
  "releaseTag": "v1.0.0",
  "installedAt": "2026-11-30T08:00:00Z"
}
```

## 4. Error Example — Workspace Not Empty (`409 Conflict`)
```json
{
  "errorCode": "ERR_WORKSPACE_NOT_EMPTY",
  "message": "Cannot seed demo data because existing client or invoice records were found. Pass forceReset=true only on a test machine."
}
```

## 5. Event Example — Schema Migration Applied (`system.migration.applied`)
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
    "preMigrationBackupPath": "C:\\Users\\Owner\\AppData\\Local\\StudioWorkspace\\backups\\pre-v2.db"
  }
}
```

## 6. Event Example — Demo Data Seeded (`system.demo_data.seeded`)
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


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 4/examples_stage_4|Updated Version]].