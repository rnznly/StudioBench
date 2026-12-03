# Validation Requirements — Stage 2 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE2-VALIDATION` |
| **Contract Version** | `1.0.2-stage2` |
| **Extends** | `STAGE1-VALIDATION` (`1.0.2-stage1`) |
| **Design System Reference** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] (monochrome `ErrorProvider` validation & QuestPDF branding) |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

All Stage 1 field rules and invariants remain enforced in Stage 2 (summarized below alongside Stage 2 reconciliations), plus the Stage 2 persistence, restore, voiding, and concurrency validation rules.

## Global Persistence & Formatting Rules (Stage 1 + Stage 2)
- **Database Engine:** Raw `Microsoft.Data.Sqlite` executing `Data/schema.sql` with `PRAGMA foreign_keys = ON;` and `PRAGMA user_version;` on every connection (zero EF Core).
- **String Trimming:** Trim leading/trailing whitespace on all incoming string fields before validation and persistence. Required text fields that are empty/whitespace-only fail `REQUIRED` or `MIN_LENGTH`; optional nullable strings that are empty/whitespace-only normalize to `null`.
- **Dates & Timestamps:** Persist UTC ISO-8601 timestamps (`YYYY-MM-DDTHH:MM:SSZ`) for audit/event timestamps and `YYYY-MM-DD` (`date`) for `issueDate`, `dueDate`, and `paymentDate`.
- **Monetary Math & Currency:** Use C# `decimal` rounded to 2 decimal places with `MidpointRounding.AwayFromZero` (`>= 0.00`). Default `StudioProfile.currencySymbol` is `"₱"`.

## Stage 1 Rules & Invariants (1–5, Reconciled for Stage 2)
- **Entity Constraints (aligned with [[Contracts/Stage 2/openapi_stage_2|openapi_stage_2.md]]):**
  - `StudioProfile` (singleton `id = 1`): `studioName` (`2..100`), `ownerName` (`2..100`), `email` (email, max `150`, nullable), `phone` (max `30`, `^[0-9 +\-()]+$`, nullable), `logoPath` (`\.(png|PNG|jpg|JPG|jpeg|JPEG)$`, nullable; missing file on disk falls back gracefully to text header in WinForms & QuestPDF per [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]), `paymentInstructions` (max `500`, nullable), `currencySymbol` (`1..5`, default `"₱"`).
  - `Client`: `fullName` (`2..100`), `companyName` (max `120`, nullable), `email` (email, max `150`, nullable), `phone` (max `30`, `^[0-9 +\-()]+$`, nullable), `notes` (max `1000`, nullable), `isArchived` (`boolean`).
  - `Project`: active non-archived `clientId`, `title` (`3..150`), `category` (max `60`, nullable), `status` (`Lead | InProgress | ForReview | Completed | Archived`; app/UI default `Lead`), `agreedRate` (`0..9999999.99`), `maxRevisions` (`0..99`; app/UI default `3`), `dueDate` (`date`, nullable).
    - **Allowed `Project.status` Transition Matrix (`PATCH /projects/{projectId}/status`):** `Lead -> {InProgress, Archived}`; `InProgress -> {ForReview, Completed, Archived}`; `ForReview -> {InProgress, Completed, Archived}`; `Completed -> {InProgress, Archived}`; `Archived -> {Lead, InProgress}`. Self-transitions or unlisted jumps return `409 ERR_INVALID_STATE_TRANSITION`.
  - `Deliverable`: `title` (`2..150`), `isCompleted` (`boolean`).
  - `Invoice` & `InvoiceItem`: `invoiceNumber` (`^INV-\d{4}-\d{3,}$`, server-generated sequential per calendar year `YYYY` with rollover), `dueDate >= issueDate` (`DATE_ORDER`), `items` (`minItems: 1` on create, `MIN_ITEMS`), item `description` (`2..200`), `quantity` (`1..9999`), `unitPrice` (`0..9999999.99`).
  - `Payment`: allowed only when invoice is `Unpaid`, `Partial`, or `Overdue` (rejected on `Draft`, `Paid`, `Void` with `409 ERR_INVALID_STATE_TRANSITION`), `0 < amountPaid <= remainingBalance` (`ERR_OVERPAYMENT_NOT_ALLOWED`), `paymentMethod` (`Cash | BankTransfer | EWallet | Check | Other`), `referenceNo` (max `80`, nullable).
  - `DashboardSummary`: active projects = `status` in `{InProgress, ForReview}`; `upcomingDeadlines` = active projects with `dueDate` in the next 7 local days (`today <= dueDate <= today + 7 days`).
- **Invariants 1–5:**
  1. **No Orphan Hard Deletes:** Referenced clients/invoices cannot be deleted (`409 ERR_ENTITY_IN_USE`); use archive/void workflows.
  2. **Non-Empty Issued/Exported Invoice:** `minItems: 1` on creation; issuing (`Draft -> Unpaid` or `Overdue` if `today > dueDate`) or PDF export requires `totalAmount > 0.00` (`422 ERR_INVOICE_EMPTY`); PDF export rejects `Draft` or `Void` invoices with `409 ERR_INVALID_STATE_TRANSITION`.
  3. **Deterministic Balance & Overdue Recalculation:** `totalAmount = SUM(lineTotal)`, `remainingBalance = totalAmount - amountPaid`; `0` paid + `today > dueDate` -> `Overdue` (`isOverdue = true`); `0` paid + `today <= dueDate` -> `Unpaid` (`isOverdue = false`); `0 < paid < total` -> `Partial` (`isOverdue = today > dueDate`); `paid == total` -> `Paid` (`isOverdue = false`).
  4. **Overpayment Guard:** Reject `amountPaid > remainingBalance` with `422 ERR_OVERPAYMENT_NOT_ALLOWED`.
  5. **Post-Increment Revision Limit Trigger:** Logging a revision (`POST /projects/{projectId}/revisions`) remains allowed when pre-increment `revisionsUsed >= maxRevisions`, and emits `project.revision.limit_exceeded` whenever **post-increment** `revisionsUsed > maxRevisions`.

## Stage 2 Additional Request & Entity Rules

### `RestoreDatabaseRequest` (`POST /studio/restore`)

| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `sourceBackupPath` | `string` | Yes | Existing local file ending in `.db` or `.sqlite` (case-insensitive matching `\.(db|DB|sqlite|SQLITE)$`); must pass SQLite header check, `PRAGMA integrity_check`, `PRAGMA user_version` compatibility check, and contain all 7 required tables (`StudioProfile`, `Clients`, `Projects`, `Deliverables`, `Invoices`, `InvoiceItems`, `Payments`) |

### `VoidInvoice` (`POST /invoices/{invoiceId}/void`)

| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `reason` | `string` | Optional (`nullable`) | Trimmed; max `200` chars (`MAX_LENGTH`); blank/whitespace-only normalized to `null`; persisted on `Invoice.voidReason` (`INVOICES.VoidReason`) |

### `Invoice.status` & `Invoice.voidReason` (Stage 2 Extended Schema)

* Allowed `Invoice.status` values: `Draft`, `Unpaid`, `Partial`, `Paid`, `Overdue`, `Void`.
* `Invoice.voidReason`: optional nullable `string` (`maxLength: 200`), populated when voided with a non-empty reason; `null` otherwise.
* **`Void` Exclusion Rule:** `Void` invoices always have `isOverdue = false` and are excluded from **all** `DashboardSummary` (`totalUnpaidAmount`, `overdueInvoicesCount`, `overdueInvoices`) and `ClientFinancialSummary` (`totalBilledAmount`, `totalPaidAmount`, `totalUnpaidBalance`) metrics.

## Stage 2 Business Logic Invariants (6–8)

6. **Safe Invoice Voiding:** An invoice may transition to `Void` only when `Status` is `Draft`, `Unpaid`, or `Overdue` AND `AmountPaid == 0.00`. Voiding persists optional trimmed `voidReason` (max 200 chars), sets `isOverdue = false`, and excludes the invoice from all Dashboard and Client Financial Summary metrics. Voiding a `Partial`, `Paid`, or already `Void` invoice is rejected with `409 ERR_INVALID_STATE_TRANSITION`.

7. **Backup Integrity & `schemaVersion` Gate:** Before overwriting `%LocalAppData%\StudioBench\studio.db` during restore, the service opens the candidate file in read-only mode via `Microsoft.Data.Sqlite`, verifies `PRAGMA integrity_check` returns `ok`, confirms all 7 required tables exist, and inspects SQLite `PRAGMA user_version` (`schemaVersion`):
   - Reject missing/corrupt files, `user_version < 1`, or unsupported future versions (`user_version > currentAppSchemaVersion`) with `422 ERR_INVALID_BACKUP_FILE` without touching the active database.
   - Older compatible versions (`1 <= user_version < currentAppSchemaVersion`) run deterministic idempotent schema verification/upgrade before swap.
   - **Version Field Disambiguation:** `SystemHealth.schemaVersion` (backed by SQLite `PRAGMA user_version`) is an **integer** (`>= 1`, e.g., `2`), distinct from `DomainEventEnvelope.schemaVersion` (which is the **string** `"2.0"`).

8. **SQLite Busy / Lock Protection:** Set `CommandTimeout = 5` and `PRAGMA busy_timeout = 5000;` on every connection; if a write still hits `SQLITE_BUSY` / `SQLITE_LOCKED`, roll back cleanly and return `503 ERR_DATABASE_LOCKED`.

## Canonical `fieldErrors[].rule` Catalog
Validation errors (`422`) populate `fieldErrors[]` using canonical rule codes: `REQUIRED`, `MIN_LENGTH`, `MAX_LENGTH`, `RANGE`, `PATTERN`, `DATE_ORDER`, `MIN_ITEMS`, `REQUIRED_TABLES`, `EMPTY_DATASET` (reserved for dataset-export validations in later stages).

## Standardized Error Codes (10 Total: 8 Stage 1 + 2 Stage 2)

| Error Code | Stage | Service Status | Meaning |
| :--- | :--- | :--- | :--- |
| `ERR_VALIDATION_FAILED` | Stage 1 | `422` | One or more field constraints failed |
| `ERR_NOT_FOUND` | Stage 1 | `404` | Target entity ID does not exist |
| `ERR_DUPLICATE_INVOICE_NO` | Stage 1 | `409` | Generated or supplied invoice number already exists |
| `ERR_ENTITY_IN_USE` | Stage 1 | `409` | Cannot delete record referenced by active child records |
| `ERR_INVOICE_EMPTY` | Stage 1 | `422` | Cannot issue or export an invoice with zero line items or zero total |
| `ERR_OVERPAYMENT_NOT_ALLOWED` | Stage 1 | `422` | Payment exceeds remaining invoice balance |
| `ERR_INVALID_STATE_TRANSITION` | Stage 1 | `409` | Requested status change or export violates lifecycle rules (including voiding `Partial`/`Paid`/`Void` invoices, exporting `Draft`/`Void` PDFs, or invalid project status transitions) |
| `ERR_INVALID_BACKUP_FILE` | **Stage 2** | `422` | Backup file is corrupt, non-SQLite, incompatible `PRAGMA user_version`, or missing required tables |
| `ERR_DATABASE_LOCKED` | **Stage 2** | `503` | SQLite database remained locked beyond `busy_timeout` |
| `ERR_STORAGE_IO` | Stage 1 | `500` | SQLite write, backup, restore, or PDF file export I/O error |

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream (Stage 1):** [[Contracts/Stage 1/validation_requirements|Stage 1 validation_requirements.md]]
- **Peer (Stage 2):** [[Contracts/Stage 2/contracts_stage_2|contracts_stage_2.md]], [[Contracts/Stage 2/openapi_stage_2|openapi_stage_2.md]], [[Contracts/Stage 2/examples_stage_2|examples_stage_2.md]], [[Contracts/Stage 2/events_stage_2|events_stage_2.md]]
- **Downstream (Stage 3):** [[Contracts/Stage 3/validation_requirements_stage_3|validation_requirements_stage_3.md]]
- **Architecture & Design Docs:** [[Docs/database_schema|database_schema.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]]
- **Original Archive:** [[Original/Contracts/Stage 2/validation_requirements_stage_2|Original Pre-Reconciliation Snapshot]] 
