# Validation Requirements — Stage 3 (Finalized)

| Field | Value | 
| ----- | ----- | 
| **Document ID** | `STAGE3-VALIDATION` | 
| **Contract Version** | `1.0.2-stage3` | 
| **Extends** | `STAGE2-VALIDATION` (`1.0.2-stage2`) | 
| **Status** | Finalized | 

All Stage 1 and Stage 2 validation rules remain enforced in Stage 3, plus the following release-verification, diagnostics, and CSV revenue export rules.

## Stage 3 Additional Request Rules

### `ExportRevenueCsvRequest` (`POST /reports/revenue/export-csv`)

| Field | Type | Required | Validation Rule | 
| ----- | ----- | ----- | ----- | 
| `fromDate` | `date` | Yes | Valid `YYYY-MM-DD` date | 
| `toDate` | `date` | Yes | Valid `YYYY-MM-DD` date; must satisfy `toDate >= fromDate` (`ERR_INVALID_DATE_RANGE`) | 
| `outputPath` | `string` | Yes | Writable local file path ending in `.csv` | 
| `includeVoided` | `bool` | Optional | Default `false` (excludes `Void` invoices from revenue totals) | 

### `ExportDiagnosticsBundle` (`POST /system/diagnostics/export`)

| Field | Type | Required | Validation Rule | 
| ----- | ----- | ----- | ----- | 
| `outputPath` | `string` | Yes | Writable local file path ending in `.txt`, `.log`, or `.zip` | 

## Stage 3 Release & Export Invariants (9–11)

 9. **Date-Range & Non-Empty Export Guard:** Revenue CSV exports reject `toDate < fromDate` with `ERR_INVALID_DATE_RANGE` and reject date ranges containing zero matching invoices with `ERR_EMPTY_EXPORT_DATASET` (rather than writing an empty header-only file silently).

10. **CSV Formula-Injection Sanitization:** Any text cell (`ClientName`, `ProjectTitle`, `Notes`) starting with `=`, `+`, `-`, or `@` must be prefixed with a leading single quote (`'`) or safely quoted before writing to `.csv` so Excel does not execute formulas.

11. **Zero-Manual-Setup Gate:** `POST /system/first-launch/verify` returns `passed: true` only when `databaseFileCreated`, `foreignKeysEnabled`, `integrityCheckOk`, `tableCount == 7`, and `studioProfileSeeded` are all `true`.

## Standardized Error Codes (12 Total: 8 Stage 1 + 2 Stage 2 + 2 Stage 3)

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
| `ERR_INVALID_DATE_RANGE` | **Stage 3** | `422` | Requested export `toDate` is earlier than `fromDate` | 
| `ERR_EMPTY_EXPORT_DATASET` | **Stage 3** | `422` | No matching records exist for the requested CSV export range | 
| `ERR_STORAGE_IO` | Stage 1 | `500` | SQLite write, backup, restore, CSV, diagnostics, or PDF file export I/O error | 


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 3/validation_requirements_stage_3|Updated Version]].