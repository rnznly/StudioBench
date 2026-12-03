# Validation Requirements — Stage 2 (Finalized)

| Field | Value | 
| ----- | ----- | 
| **Document ID** | `STAGE2-VALIDATION` | 
| **Contract Version** | `1.0.2-stage2` | 
| **Extends** | `STAGE1-VALIDATION` (`1.0.2-stage1`) | 
| **Status** | Finalized | 

All Stage 1 field rules and invariants remain enforced in Stage 2, plus the following Stage 2 persistence, restore, voiding, and concurrency validation rules.

## Stage 2 Additional Request & Entity Rules

### `RestoreDatabaseRequest` (`POST /studio/restore`)

| Field | Type | Required | Validation Rule | 
| ----- | ----- | ----- | ----- | 
| `sourceBackupPath` | `string` | Yes | Existing local file ending in `.db` or `.sqlite`; must pass SQLite header check and contain all 7 required tables (`StudioProfile`, `Clients`, `Projects`, `Deliverables`, `Invoices`, `InvoiceItems`, `Payments`) | 

### `VoidInvoice` (`POST /invoices/{invoiceId}/void`)

| Field | Type | Required | Validation Rule | 
| ----- | ----- | ----- | ----- | 
| `reason` | `string` | Optional | Max 200 chars | 

### `Invoice.status` (Stage 2 Extended Enum)

* Allowed values: `Draft`, `Unpaid`, `Partial`, `Paid`, `Overdue`, `Void`.

* `Void` invoices are excluded from `DashboardSummary.totalUnpaidAmount`, `overdueInvoices`, and `ClientFinancialSummary.totalBilledAmount`.

## Stage 2 Business Logic Invariants (6–8)

6. **Safe Invoice Voiding:** An invoice may transition to `Void` only when `Status` is `Draft`, `Unpaid`, or `Overdue` AND `AmountPaid == 0.00`. Voiding a `Partial` or `Paid` invoice is rejected with `ERR_INVALID_STATE_TRANSITION`.

7. **Backup Integrity Gate:** Before overwriting `%LocalAppData%\[ProjectName]\studio.db` during restore, the service opens the candidate file in read-only mode, verifies `PRAGMA integrity_check` returns `ok`, and confirms all 7 tables exist; otherwise it rejects with `ERR_INVALID_BACKUP_FILE` without touching the active database.

8. **SQLite Busy / Lock Protection:** Set `CommandTimeout = 5` and `PRAGMA busy_timeout = 5000;` on every connection; if a write still hits `SQLITE_BUSY` / `SQLITE_LOCKED`, roll back cleanly and return `ERR_DATABASE_LOCKED`.

## Standardized Error Codes (10 Total: 8 Stage 1 + 2 Stage 2)

| Error Code | Stage | Service Status | Meaning | 
| ----- | ----- | ----- | ----- | 
| `ERR_VALIDATION_FAILED` | Stage 1 | `422` | One or more field constraints failed | 
| `ERR_NOT_FOUND` | Stage 1 | `404` | Target entity ID does not exist | 
| `ERR_DUPLICATE_INVOICE_NO` | Stage 1 | `409` | Generated or supplied invoice number already exists | 
| `ERR_ENTITY_IN_USE` | Stage 1 | `409` | Cannot delete record referenced by active child records | 
| `ERR_INVOICE_EMPTY` | Stage 1 | `422` | Cannot issue or export an invoice with zero line items or zero total | 
| `ERR_OVERPAYMENT_NOT_ALLOWED` | Stage 1 | `422` | Payment exceeds remaining invoice balance | 
| `ERR_INVALID_STATE_TRANSITION` | Stage 1 | `409` | Requested status change violates lifecycle rules (including voiding paid invoices) | 
| `ERR_INVALID_BACKUP_FILE` | **Stage 2** | `422` | Backup file is corrupt, non-SQLite, or missing required tables | 
| `ERR_DATABASE_LOCKED` | **Stage 2** | `503` | SQLite database remained locked beyond `busy_timeout` | 
| `ERR_STORAGE_IO` | Stage 1 | `500` | SQLite write, backup, restore, or PDF file export I/O error | 


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 2/validation_requirements_stage_2|Updated Version]].