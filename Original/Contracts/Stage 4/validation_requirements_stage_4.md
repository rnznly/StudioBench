# Validation Requirements — Stage 4 (Finalized)

| Field | Value | 
| ----- | ----- | 
| **Document ID** | `STAGE4-VALIDATION` | 
| **Contract Version** | `1.0.2-stage4` | 
| **Extends** | `STAGE3-VALIDATION` (`1.0.2-stage3`) | 
| **Status** | Finalized | 

All Stage 1, Stage 2, and Stage 3 validation rules remain enforced in Stage 4, plus the following schema migration, demo seeding, and release manifest rules.

## Stage 4 Additional Request & Metadata Rules

### `SeedDemoRequest` (`POST /system/demo-data/seed`)

| Field | Type | Required | Validation Rule | 
| ----- | ----- | ----- | ----- | 
| `forceReset` | `bool` | Yes | Default `false`; if `false` and `Clients` or `Invoices` has `> 0` rows, reject with `ERR_WORKSPACE_NOT_EMPTY` | 
| `includeOverdueSample` | `bool` | Optional | Default `true` (creates at least 1 overdue sample invoice for Dashboard demo) | 

### `ReleaseManifest` (`GET /system/release/manifest`)

| Field | Type | Required | Validation Rule | 
| ----- | ----- | ----- | ----- | 
| `appVersion` | `string` | Yes | SemVer `^\d+\.\d+\.\d+$` | 
| `releaseTag` | `string` | Yes | Tag pattern `^v\d+\.\d+\.\d+$` | 
| `sha256Checksum` | `string` | Yes | 64-character hex SHA-256 digest (`^[a-fA-F0-9]{64}$`) | 

## Stage 4 Maintenance & Defense Invariants (12–13)

12. **Pre-Migration Automatic Backup:** `POST /system/migrations/apply` must create an online backup copy under `%LocalAppData%\[ProjectName]\backups\pre-v{target}.db` before executing any DDL statements. If any migration step fails, roll back the SQLite transaction, emit `system.migration.failed`, and return `ERR_MIGRATION_FAILED`.

13. **Non-Destructive Demo Seeding:** `POST /system/demo-data/seed` must never overwrite existing user data unless `forceReset: true` is explicitly confirmed by the user in a warning dialog (`ERR_WORKSPACE_NOT_EMPTY`).

## Standardized Error Codes (14 Total: 8 Stage 1 + 2 Stage 2 + 2 Stage 3 + 2 Stage 4)

| Error Code | Stage | Service Status | Meaning | 
| ----- | ----- | ----- | ----- | 
| `ERR_VALIDATION_FAILED` | Stage 1 | `422` | One or more field constraints failed | 
| `ERR_NOT_FOUND` | Stage 1 | `404` | Target entity ID does not exist | 
| `ERR_DUPLICATE_INVOICE_NO` | Stage 1 | `409` | Generated or supplied invoice number already exists | 
| `ERR_ENTITY_IN_USE` | Stage 1 | `409` | Cannot delete record referenced by active child records | 
| `ERR_INVOICE_EMPTY` | Stage 1 | `422` | Cannot issue or export an invoice with zero line items or zero total | 
| `ERR_OVERPAYMENT_NOT_ALLOWED` | Stage 1 | `422` | Payment exceeds remaining invoice balance | 
| `ERR_INVALID_STATE_TRANSITION` | Stage 1 | `409` | Requested status change violates lifecycle rules | 
| `ERR_INVALID_BACKUP_FILE` | Stage 2 | `422` | Backup file is corrupt, non-SQLite, or missing required tables | 
| `ERR_DATABASE_LOCKED` | Stage 2 | `503` | SQLite database remained locked beyond `busy_timeout` | 
| `ERR_INVALID_DATE_RANGE` | Stage 3 | `422` | Requested export `toDate` is earlier than `fromDate` | 
| `ERR_EMPTY_EXPORT_DATASET` | Stage 3 | `422` | No matching records exist for the requested CSV export range | 
| `ERR_WORKSPACE_NOT_EMPTY` | **Stage 4** | `409` | Demo seeding blocked because existing records exist and `forceReset` is `false` | 
| `ERR_MIGRATION_FAILED` | **Stage 4** | `500` | SQLite schema migration failed and was rolled back cleanly | 
| `ERR_STORAGE_IO` | Stage 1 | `500` | SQLite write, backup, restore, CSV, diagnostics, or PDF file export I/O error | 


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 4/validation_requirements_stage_4|Updated Version]].