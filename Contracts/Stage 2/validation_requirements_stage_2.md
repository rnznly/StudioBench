# Validation Requirements — Stage 2 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE2-VALIDATION` |
| **Contract Version** | `1.0.3-stage2` |
| **Extends** | `STAGE1-VALIDATION` (`1.0.3-stage1`) |
| **Working Project** | `StudioBench` |
| **Design System Reference** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] (monochrome `ErrorProvider` validation & QuestPDF branding) |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

All Stage 1 field rules and invariants remain enforced in Stage 2 (summarized below alongside Stage 2 reconciliations), plus the Stage 2 persistence, restore, voiding, and concurrency validation rules.

## Global Persistence & Formatting Rules (Stage 1 + Stage 2)
- **Database Engine:** Raw `Microsoft.Data.Sqlite` executing `Data/schema.sql` with `PRAGMA foreign_keys = ON;` and `PRAGMA user_version;` (keeping `PRAGMA user_version` out of `Data/schema.sql`; `DatabaseInitializer.Initialize()` inspects and initializes `user_version` + `'001_InitialSchema'` in `SchemaMigrations` inside a transaction) on every connection (zero EF Core).
- **String Trimming:** Trim leading/trailing whitespace on all incoming string fields before validation and persistence. Required text fields that are empty/whitespace-only fail `REQUIRED` or `MIN_LENGTH`; optional nullable strings that are empty/whitespace-only normalize to `null`.
- **Dates & Timestamps:** Persist UTC ISO-8601 timestamps (`YYYY-MM-DDTHH:MM:SSZ`) for audit/event timestamps and `YYYY-MM-DD` (`date`) for `issueDate`, `dueDate`, and `paymentDate`.
- **Monetary Math & Currency:** Compute, multiply, sum, and compare all monetary values strictly in C# `decimal` rounded per line (`Round(quantity * unitPrice, 2, AwayFromZero)`) and total (`SUM(lineTotal)`) with `MidpointRounding.AwayFromZero` (`>= 0.00`, `multipleOf: 0.01`); **forbid** SQLite-side `SUM`, `*`, `-`, or `=` arithmetic on `NUMERIC` money columns. Default `StudioProfile.currencySymbol` is `"₱"`, snapshotted onto `Invoice.currencySymbol` (`Invoices.CurrencySymbol`).

## Stage 1 Rules & Invariants (1–5, Reconciled for Stage 2)
- **Entity Constraints (aligned with [[Contracts/Stage 2/openapi_stage_2|openapi_stage_2.md]]):**
  - `StudioProfile` (singleton `id = 1`, returned on `GET /studio/profile` and `PUT` `200` with read-only `isConfigured`) vs. `UpdateStudioProfileRequest` (`PUT /studio/profile` strict input): `studioName` (`2..100`), `ownerName` (`minLength: 0` on unconfigured first-launch `StudioProfile`, `2..100` required on `UpdateStudioProfileRequest`), `email` (email, max `150`, nullable), `phone` (max `30`, `^[0-9 +\-()]+$`, nullable), `logoPath` (`\.(?:[pP][nN][gG]|[jJ][pP][eE]?[gG])$`, nullable; missing/corrupt file on disk falls back gracefully to text header in WinForms & QuestPDF per [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]), `paymentInstructions` (max `500`, nullable), `currencySymbol` (`1..5`, default `"₱"`).
  - `Client`: `fullName` (`2..100`), `companyName` (max `120`, nullable), `email` (email, max `150`, nullable), `phone` (max `30`, `^[0-9 +\-()]+$`, nullable), `notes` (max `1000`, nullable), `isArchived` (`boolean`, toggled via `POST /clients/{clientId}/archive` and `POST /clients/{clientId}/unarchive`), `activeProjectsCount` (`integer >= 0`, read-only count of `InProgress` + `ForReview` projects).
  - `Project`: active non-archived `clientId`, `title` (`3..150`), `category` (max `60`, nullable), `status` (`Lead | InProgress | ForReview | Completed | Archived`; OpenAPI & UI default `Lead`), `agreedRate` (`0..9999999.99`, `multipleOf: 0.01`), `maxRevisions` (`0..99`; OpenAPI & UI default `3`), `dueDate` (`date`, nullable).
    - **Allowed `Project.status` Transition Matrix (`PATCH /projects/{projectId}/status` & `PUT /projects/{projectId}`):** `Lead -> {InProgress, Archived}`; `InProgress -> {ForReview, Completed, Archived}`; `ForReview -> {InProgress, Completed, Archived}`; `Completed -> {InProgress, Archived}`; `Archived -> {Lead, InProgress}`. Self-transitions or unlisted jumps return `409 ERR_INVALID_STATE_TRANSITION`.
  - `Deliverable`: `title` (`2..150`), `isCompleted` (`boolean`).
  - `Invoice` & `InvoiceItem`: `invoiceNumber` (`^INV-\d{4}-\d{3,}$`, server-generated gapless sequential per calendar year `YYYY` inside `BEGIN IMMEDIATE`, rejecting uniqueness collisions with `409 ERR_DUPLICATE_INVOICE_NO`; `Invoices` rows are never hard-deleted), active non-archived `clientId` enforced on `createInvoice` (`POST /invoices`) and `updateDraftInvoice` (`PUT /invoices/{invoiceId}`, Draft-only), `dueDate >= issueDate` (`DATE_ORDER`), `items` (`minItems: 1`, `MIN_ITEMS`), item `description` (`2..200`), `quantity` (`1..9999`), `unitPrice` (`0..9999999.99`, `multipleOf: 0.01`), `currencySymbol` (`1..5`, read-only snapshot). (`InvoiceItem.invoiceId` is database-FK-only in SQLite `InvoiceItems`.)
  - `Payment`: allowed only when invoice is `Unpaid`, `Partial`, or `Overdue` (rejected on `Draft`, `Paid`, `Void` with `409 ERR_INVALID_STATE_TRANSITION`), `0 < amountPaid <= min(remainingBalance, 99999999999.99)` (`minimum: 0` + `exclusiveMinimum: true`, `multipleOf: 0.01`, `ERR_OVERPAYMENT_NOT_ALLOWED`), `paymentMethod` (`Cash | BankTransfer | EWallet | Check | Other`), `referenceNo` (max `80`, nullable).
  - `DashboardSummary`: active projects = `status` in `{InProgress, ForReview}`; `upcomingDeadlines` = active projects with `dueDate` in the next 7 local days (`today <= dueDate <= today + 7 days`); `totalUnpaidAmount` sums `remainingBalance` across `Unpaid | Partial | Overdue` (excluding `Draft`, `Paid`, and `Void`).
- **Invariants 1–5:**
  1. **No Orphan Hard Deletes (`ERR_ENTITY_INUSE` Reserved):** `409 ERR_ENTITY_INUSE` is `[Reserved — SQLite ON DELETE RESTRICT safety guard; entity lifecycle uses ArchiveClient/VoidInvoice]` because public APIs expose no client/project/invoice hard-delete routes; `Invoices` rows are never hard-deleted (`Draft` edits use `PUT /invoices/{invoiceId}`, cancellations use `POST /invoices/{invoiceId}/void`).
  2. **Non-Empty Issued/Exported Invoice:** `minItems: 1` on creation and draft edits (`PUT /invoices/{invoiceId}`); issuing (`Draft -> Unpaid` or `Overdue` if `today > dueDate`) or PDF export (`\.(?:[pP][dD][fF])$`, returning unified `ExportResult`) requires `totalAmount > 0.00` (`422 ERR_INVOICE_EMPTY`); PDF export rejects `Draft` or `Void` invoices with `409 ERR_INVALID_STATE_TRANSITION`.
  3. **Deterministic Balance & Overdue Recalculation:** `lineTotal = Round(quantity * unitPrice, 2, AwayFromZero)`, `totalAmount = SUM(lineTotal)`, `remainingBalance = totalAmount - amountPaid`; `0` paid + `today > dueDate` -> `Overdue` (`isOverdue = true`); `0` paid + `today <= dueDate` -> `Unpaid` (`isOverdue = false`); `0 < paid < total` -> `Partial` (`isOverdue = today > dueDate`; past-due `Partial` retains `Status = Partial` + `isOverdue = true`); `paid == total` -> `Paid` (`isOverdue = false`). `IInvoiceService.RefreshOverdueStatuses()` persists daily overdue alert deduplication per `(invoiceId, localDate)` via `Invoices.LastOverdueAlertDate`.
  4. **Overpayment Guard:** Reject `amountPaid > remainingBalance` with `422 ERR_OVERPAYMENT_NOT_ALLOWED`.
  5. **Post-Increment Revision Limit Trigger:** Logging a revision (`POST /projects/{projectId}/revisions`) remains allowed when pre-increment `revisionsUsed >= maxRevisions`, and emits `project.revision.limit_exceeded` whenever **post-increment** `revisionsUsed > maxRevisions`.

## Stage 2 Additional Request & Entity Rules

### `ExportDatabaseBackup` (`POST /studio/backup`)

| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `destinationPath` | `string` | Yes | Writable local file path matching `\.(?:[dD][bB]\|[sS][qQ][lL][iI][tT][eE])$`; **must not** resolve (`Path.GetFullPath`, case-insensitive on Windows) to the active database `%LocalAppData%\StudioBench\studio.db` (`422 ERR_VALIDATION_FAILED`, prevents SQLite self-overwrite); exported via `SqliteConnection.BackupDatabase` using a temp file returning `ExportResult` |

### `RestoreDatabaseRequest` (`POST /studio/restore`)

| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `sourceBackupPath` | `string` | Yes | Existing local file ending in `.db` or `.sqlite` (ECMA-262 case-insensitive `\.(?:[dD][bB]\|[sS][qQ][lL][iI][tT][eE])$`, must not resolve to active `studio.db`); validated in an isolated temp staging copy (`PRAGMA integrity_check == ok`, `PRAGMA foreign_key_check;` returning `0` rows, `PRAGMA table_info` expected columns across all `8` tables — `7` core + `SchemaMigrations`, `SchemaMigrations` row integrity, `Invoices.ClientId == Projects.ClientId` cross-table consistency, and `PRAGMA user_version` compatibility) |

### `VoidInvoice` (`POST /invoices/{invoiceId}/void`)

| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `reason` | `string` | Optional (`nullable`) | Trimmed; max `200` chars (`MAX_LENGTH`); blank/whitespace-only normalized to `null`; persisted on `Invoice.voidReason` (`INVOICES.VoidReason`) |

### `Invoice.status` & `Invoice.voidReason` (Stage 2 Extended Schema)

* Allowed `Invoice.status` values: `Draft`, `Unpaid`, `Partial`, `Paid`, `Overdue`, `Void`.
* `Invoice.voidReason`: optional nullable `string` (`maxLength: 200`), populated when voided with a non-empty reason; `null` otherwise.
* **`Draft` & `Void` Metric Exclusion Rule:** `Void` invoices always have `isOverdue = false` and, together with unissued `Draft` invoices, are excluded from **all** `DashboardSummary` (`totalUnpaidAmount`, `overdueInvoicesCount`, `overdueInvoices` — also excluding `Paid` from `totalUnpaidAmount`) and `ClientFinancialSummary` (`totalBilledAmount`, `totalPaidAmount`, `totalUnpaidBalance` — `Draft` and `Void` excluded).

## Stage 2 Business Logic Invariants (6–8)

6. **Safe Invoice Voiding:** An invoice may transition to `Void` only when `Status` is `Draft`, `Unpaid`, or `Overdue` AND `AmountPaid == 0.00`. Voiding persists optional trimmed `voidReason` (max 200 chars), sets `isOverdue = false`, and excludes the invoice from all Dashboard and Client Financial Summary metrics. Voiding a `Partial`, `Paid`, or already `Void` invoice is rejected with `409 ERR_INVALID_STATE_TRANSITION`.

7. **Backup Integrity, Staging & `schemaVersion` Gate:** Backup (`POST /studio/backup`) forbids overwriting active `studio.db` in-place and uses `SqliteConnection.BackupDatabase` via a temporary path before atomic file placement. Restore (`POST /studio/restore`) copies the candidate file to a temporary staging file, opens it read-only via `Microsoft.Data.Sqlite`, verifies `PRAGMA integrity_check == ok`, `PRAGMA foreign_key_check;` returns `0` rows, confirms expected `PRAGMA table_info` columns across all `8` tables (`StudioProfile`, `Clients`, `Projects`, `Deliverables`, `Invoices`, `InvoiceItems`, `Payments`, `SchemaMigrations`), validates `SchemaMigrations` integrity (`'001_InitialSchema'`), verifies cross-table `Invoices.ClientId == Projects.ClientId` consistency, and inspects SQLite `PRAGMA user_version` (`schemaVersion`):
   - Reject missing/corrupt files, foreign-key/cross-table/schema violations, `user_version < 1`, or unsupported future versions (`user_version > currentAppSchemaVersion`) with `422 ERR_INVALID_BACKUP_FILE` without touching the active database.
   - Older compatible versions (`1 <= user_version < currentAppSchemaVersion`) run deterministic idempotent upgrades on the staging copy first.
   - After staging passes, acquire the single-writer mutex, call `SqliteConnection.ClearAllPools()`, atomically swap the staged DB into active `studio.db` preserving a `.bak` rollback copy, run `DatabaseInitializer.Initialize()`, and automatically restore `.bak` if post-swap initialization fails (`500 ERR_STORAGE_IO`).
   - **Version Field Disambiguation:** `SystemHealth.schemaVersion` (backed by SQLite `PRAGMA user_version`) is an **integer** (`>= 1`, e.g., `2`), distinct from `DomainEventEnvelope.schemaVersion` (which is the **string** `"2.0"`).

8. **SQLite Busy / Lock Protection:** Set `CommandTimeout = 5` and `PRAGMA busy_timeout = 5000;` on every connection; if a write still hits `SQLITE_BUSY` / `SQLITE_LOCKED`, roll back cleanly and return `503 ERR_DATABASE_LOCKED`.

## Canonical `fieldErrors[].rule` Catalog
Validation errors (`422`) populate `fieldErrors[]` using canonical rule codes: `REQUIRED`, `MIN_LENGTH`, `MAX_LENGTH`, `RANGE`, `PATTERN`, `DATE_ORDER`, `MIN_ITEMS`, `REQUIRED_TABLES`, `EMPTY_DATASET` (reserved for dataset-export validations in later stages).

## Standardized Error Codes (10 Total: 8 Stage 1 + 2 Stage 2)

| Error Code | Stage | Service Status | Meaning |
| :--- | :--- | :--- | :--- |
| `ERR_VALIDATION_FAILED` | Stage 1 | `422` | One or more field constraints failed (including backup self-overwrite or archived client on invoice create/edit) |
| `ERR_NOT_FOUND` | Stage 1 | `404` | Target entity ID does not exist |
| `ERR_DUPLICATE_INVOICE_NO` | Stage 1 | `409` | Generated invoice number already exists (uniqueness conflict) |
| `ERR_ENTITY_INUSE` | Stage 1 | `409` | `[Reserved — SQLite ON DELETE RESTRICT safety guard; entity lifecycle uses ArchiveClient/VoidInvoice]` |
| `ERR_INVOICE_EMPTY` | Stage 1 | `422` | Cannot issue or export an invoice with zero line items or zero total |
| `ERR_OVERPAYMENT_NOT_ALLOWED` | Stage 1 | `422` | Payment exceeds remaining invoice balance |
| `ERR_INVALID_STATE_TRANSITION` | Stage 1 | `409` | Requested status change or export violates lifecycle rules (including editing non-`Draft` invoices via `PUT /invoices/{invoiceId}`, voiding `Partial`/`Paid`/`Void` invoices, exporting `Draft`/`Void` PDFs, or invalid project status transitions) |
| `ERR_INVALID_BACKUP_FILE` | **Stage 2** | `422` | Backup file is corrupt, non-SQLite, fails FK/cross-table/schema checks, incompatible `PRAGMA user_version`, or missing required tables |
| `ERR_DATABASE_LOCKED` | **Stage 2** | `503` | SQLite database remained locked beyond `busy_timeout` |
| `ERR_STORAGE_IO` | Stage 1 | `500` | SQLite write, backup, restore swap/rollback, or PDF file export I/O error |

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream (Stage 1):** [[Contracts/Stage 1/validation_requirements|Stage 1 validation_requirements.md]]
- **Peer (Stage 2):** [[Contracts/Stage 2/contracts_stage_2|contracts_stage_2.md]], [[Contracts/Stage 2/openapi_stage_2|openapi_stage_2.md]], [[Contracts/Stage 2/examples_stage_2|examples_stage_2.md]], [[Contracts/Stage 2/events_stage_2|events_stage_2.md]]
- **Downstream (Stage 3):** [[Contracts/Stage 3/validation_requirements_stage_3|validation_requirements_stage_3.md]]
- **Architecture & Design Docs:** [[Docs/database_schema|database_schema.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]]
- **Original Archive:** [[Original/Contracts/Stage 2/validation_requirements_stage_2|Original Pre-Reconciliation Snapshot]]
