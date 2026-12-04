# Validation Requirements — Stage 3 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE3-VALIDATION` |
| **Contract Version** | `1.0.3-stage3` |
| **Extends** | `STAGE2-VALIDATION` (`1.0.3-stage2`) |
| **Working Project** | `StudioBench` |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

All Stage 1 ([[Contracts/Stage 1/validation_requirements|validation_requirements.md]]) and Stage 2 ([[Contracts/Stage 2/validation_requirements_stage_2|validation_requirements_stage_2.md]]) validation rules remain enforced in Stage 3, together with the reconciled Stage 1–2 clarifications and Stage 3 release-verification, diagnostics, and CSV revenue export rules below.

> **Note on `schemaVersion`:** Integer `schemaVersion >= 1` in `SystemHealth` and `AppVersionInfo` ([[Contracts/Stage 3/openapi_stage_3|openapi_stage_3.md]]) denotes the SQLite `PRAGMA user_version`, whereas string `schemaVersion: "3.0"` in [[Contracts/Stage 3/events_schema_stage_3|events_schema_stage_3.md]] denotes the `DomainEventEnvelope` contract version.

## Carried-Forward Stage 1–2 Baseline Rules & Reconciliations
- **Profile, Client & Project Input Rules:** `UpdateStudioProfileRequest` (`PUT /studio/profile`) enforces `studioName` (`2..100`) and `ownerName` (`2..100`), whereas unconfigured `StudioProfile` (`GET /studio/profile` seed) permits `ownerName` `minLength: 0` with read-only `isConfigured = false`. `logoPath` validates `\.(?:[pP][nN][gG]|[jJ][pP][eE]?[gG])$` with graceful missing/corrupt-image fallback. `CreateClientRequest.phone` (when non-null) matches `^[0-9 +\-()]+$` (`maxLength: 30`, rule `PATTERN`); `Client.activeProjectsCount` counts `InProgress` + `ForReview` projects, and `POST /clients/{clientId}/unarchive` restores soft-archived clients. `CreateProjectRequest` defaults `status` to `Lead` and `maxRevisions` to `3`. Both `PUT /projects/{projectId}` and `PATCH /projects/{projectId}/status` validate allowed `Project.status` transitions and reject invalid transitions with `409 ERR_INVALID_STATE_TRANSITION`.
- **Post-Increment Revision Limit Rule (Stage 1 Invariant #5):** Logging a revision (`POST /projects/{projectId}/revisions`) is permitted even when pre-increment `revisionsUsed >= maxRevisions`; `project.revision.limit_exceeded` is emitted whenever post-increment `revisionsUsed > maxRevisions`.
- **Invoices, Draft Edits, Voiding, Payments & PDF Export Guard (Stage 1–2):**
  - `POST /invoices` (`createInvoice`) and `PUT /invoices/{invoiceId}` (`updateDraftInvoice`, Draft-only) enforce active non-archived `Client.isArchived == false` (`409 ERR_INVALID_STATE_TRANSITION`), cap computed invoice totals at `99,999,999,999.99` (`422 ERR_VALIDATION_FAILED`, `items`, `RANGE`) before allocating numbers/writing rows, lock `StudioProfile.currencySymbol` once the first project or invoice exists (`409 ERR_INVALID_STATE_TRANSITION` on `PUT /studio/profile` currency change via persistence-internal `CurrencyLocked`), snapshot `Invoice.currencySymbol` and persistence-internal `Invoices.IssuedPresentationJson` at issuance (preserving issued PDF branding/header/footer across subsequent profile edits), and generate gap-free yearly `INV-YYYY-NNN` inside `BEGIN IMMEDIATE` (`Invoices` rows are never hard-deleted; uniqueness collisions return `409 ERR_DUPLICATE_INVOICE_NO`). (`InvoiceItem.invoiceId` is database-FK-only.)
  - `POST /invoices/{invoiceId}/void` permits voiding `Draft`, `Unpaid`, or `Overdue` invoices with `amountPaid == 0.00` and persists optional `Invoice.voidReason` (`maxLength: 200`); `Partial`/`Paid`/`Void` fail with `409 ERR_INVALID_STATE_TRANSITION`. `POST /invoices/{invoiceId}/export-pdf` requires `outputPath` matching `\.(?:[pP][dD][fF])$` (`422 ERR_VALIDATION_FAILED`), writes via unique sibling temp file + atomic replacement, returns unified `ExportResult`, and rejects `Draft` or `Void` invoices with `409 ERR_INVALID_STATE_TRANSITION`.
  - `RecordPaymentRequest.amountPaid` uses `minimum: 0` + `exclusiveMinimum: true`, `multipleOf: 0.01`, and `maximum: 99999999999.99` (`0 < amountPaid <= min(remainingBalance, 99999999999.99)`).
- **Metrics, C#-Only Monetary Math & Overdue Deduplication:** Compute, multiply, sum, and compare all money strictly in C# `decimal` (`Round(qty * unitPrice, 2, AwayFromZero)` -> `SUM(lineTotal)`) with `multipleOf: 0.01`; **forbid** SQLite-side `SUM`/`*`/`-`/`=` on `INTEGER` minor-unit money columns. `DashboardSummary.totalUnpaidAmount` sums `remainingBalance` across `Unpaid | Partial | Overdue` (excluding `Draft`, `Paid`, `Void`), and `ClientFinancialSummary` excludes `Draft` and `Void` across all fields. Past-due `Partial` retains `Status = Partial` + `isOverdue = true`; `IInvoiceService.RefreshOverdueStatuses()` deduplicates `invoice.status.overdue_detected` per `(invoiceId, localDate)` via `Invoices.LastOverdueAlertDate`. Default `StudioProfile.currencySymbol` is `"₱"`.
- **Backup & Restore Safety Gate (Stage 1–2):** Keep `PRAGMA user_version` out of `Data/schema.sql`; initialize `user_version = 1` + `'001_InitialSchema'` in `SchemaMigrations` inside a `DatabaseInitializer.Initialize()` transaction (`8` tables = `7` core + `SchemaMigrations`). `POST /studio/backup` rejects resolving `destinationPath` (`\.(?:[dD][bB]|[sS][qQ][lL][iI][tT][eE])$`) onto active `%LocalAppData%\StudioBench\studio.db` (or live `-wal`/`-shm` files) (`422 ERR_VALIDATION_FAILED`), exports via `SqliteConnection.BackupDatabase` using a temp file, and returns `ExportResult`. `POST /studio/restore` follows [[Docs/database_schema#6. Backup, Restore & Schema Evolution]] (live-volume staging, reference-DDL table/trigger/`index_list`/`index_xinfo`/`SchemaMigrations` checks, cross-table client/currency/snapshot verification, `PRAGMA user_version` compatibility, same-volume `File.Replace` swap with durable marker, and automatic startup rollback returning `500 ERR_STORAGE_IO` if post-swap verification fails).

## Stage 3 Additional Request Rules

### `ExportRevenueCsvRequest` (`POST /reports/revenue/export-csv`)

| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `fromDate` | `date` | Yes | Valid `YYYY-MM-DD` date |
| `toDate` | `date` | Yes | Valid `YYYY-MM-DD` date; must satisfy `toDate >= fromDate` (`ERR_INVALID_DATE_RANGE`, rule `DATE_ORDER`) |
| `outputPath` | `string` | Yes | Writable local file path ending in `.csv` (ECMA-262 case-insensitive; OpenAPI pattern `\.(?:[cC][sS][vV])$`, rule `PATTERN`) |
| `includeVoided` | `bool` | Optional | Default `false`. When `false`, excludes `Void` invoices from the exported dataset and totals; when `true`, includes `Void` invoices as exported rows (`AmountPaid = 0.00`) |

**CSV Dataset, Invoice-Cohort Filtering, Column Order & Totals Contract:**
- **Date Filtering (`Invoice.issueDate` Cohort Semantics):** Inclusive filter on **`Invoice.issueDate`** (`fromDate <= Invoice.issueDate <= toDate`) — NOT filtered by `Payment.paymentDate`. Consequently, `totalCollected` represents cumulative paid amounts on invoices **issued within `[fromDate, toDate]`** rather than cash-basis payment receipts inside `[fromDate, toDate]`.
- **Exact Column Order:** `InvoiceNumber,IssueDate,DueDate,ClientName,ProjectTitle,Status,TotalAmount,AmountPaid,RemainingBalance,ClientNotes`
- **Nullable Cell Formatting & C# Money Math:** When `Invoice.projectId` is `null` or `Client.notes` is `null`, `ProjectTitle` / `ClientNotes` serialize as empty string `""`. Numeric currency columns (`TotalAmount`, `AmountPaid`, `RemainingBalance`) are calculated and summed in C# `decimal` rounded to 2 decimal places (`MidpointRounding.AwayFromZero`).
- **Total Collected Calculation:** `totalCollected` (emitted in `report.revenue_csv.exported`) equals C#-computed `SUM(AmountPaid)` across exported cohort rows.

### `ExportDiagnosticsBundleRequest` (`POST /system/diagnostics/export`)

| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `outputPath` | `string` | Yes | Writable local file path ending in `.txt`, `.log`, or `.zip` (ECMA-262 case-insensitive; OpenAPI pattern `\.(?:[tT][xX][tT]\|[lL][oO][gG]\|[zZ][iI][pP])$`, rule `PATTERN`) |

**Bundle Contents & PII Path Redaction:** Exports a sanitized `SystemHealth` + `AppVersionInfo` JSON summary (no client PII, notes, or financial records, **and redacts `%USERPROFILE%` / `%LocalAppData%` OS username segments** in `databasePath` and `app.log` lines — e.g., `C:\Users\<redacted>\AppData\Local\StudioBench\studio.db`) paired with redacted `app.log` entries (written as combined plain text for `.txt`/`.log`, or packaged as `health.json` + `app.log` inside `.zip`). Emits `system.diagnostics.exported` with `outputPath`, `bytesWritten`, `includesAppLog`, integer `schemaVersion` (`PRAGMA user_version`), and optional `format`.

## Stage 3 Release & Export Invariants (9–11)

 9. **Date-Range & Non-Empty Export Guard:** Revenue CSV exports reject `toDate < fromDate` with `422 ERR_INVALID_DATE_RANGE` (`fieldErrors[].rule = "DATE_ORDER"`) and reject date ranges containing zero matching invoices on `Invoice.issueDate` — **including date ranges containing only `Void` invoices when `includeVoided: false`** — with `422 ERR_EMPTY_EXPORT_DATASET` (`fieldErrors[].rule = "EMPTY_DATASET"`), rather than silently writing an empty header-only file.

10. **OWASP CSV Formula-Injection Sanitization:** Any text cell (`ClientName`, `ProjectTitle`, `ClientNotes`, and any free-text cell) starting with `=`, `+`, `-`, `@`, `\t`, or `\r` must first be prefixed with a leading single quote (`'`), **and then** wrapped using standard RFC 4180 CSV quoting (enclosing in `"` when containing `,`, `"`, `\r`, `\n`, or neutralization prefix, with embedded `"` escaped as `""`). RFC 4180 quoting alone without the leading `'` prefix is insufficient.

11. **Zero-Manual-Setup Gate:** `POST /system/first-launch/verify` returns HTTP `200` (`FirstLaunchVerificationResult`) with `passed: true` only when `databaseFileCreated`, `foreignKeysEnabled`, `integrityCheckOk`, `tableCount == 8` (`7` core + `SchemaMigrations`, `'001_InitialSchema'`), and `studioProfileSeeded` are all `true` (and emits `system.first_launch.verified`). If any of those 5 checks fails without an unhandled I/O error or lock timeout, the endpoint returns HTTP `200` with `passed: false` and suppresses `system.first_launch.verified`. It returns `500 ERR_STORAGE_IO` only on unhandled disk/I/O failures and `503 ERR_DATABASE_LOCKED` if SQLite remains locked past `busy_timeout`.

## Canonical `fieldErrors[].rule` Catalog

| Rule Code | Trigger Condition |
| :--- | :--- |
| `REQUIRED` | Required field is missing, `null`, or empty/whitespace-only after trimming |
| `MIN_LENGTH` | Trimmed string length is below schema `minLength` |
| `MAX_LENGTH` | String length exceeds schema `maxLength` |
| `RANGE` | Numeric value falls outside schema `minimum`/`exclusiveMinimum`..`maximum` or `multipleOf` bounds |
| `PATTERN` | String fails regex format (`email`, `phone`, `logoPath`, `outputPath`, `destinationPath`, `sourceBackupPath`) |
| `DATE_ORDER` | End date precedes start/issue date (`dueDate < issueDate`, `toDate < fromDate`) |
| `MIN_ITEMS` | Array contains fewer items than `minItems` (e.g., `CreateInvoiceRequest.items`) |
| `REQUIRED_TABLES` | Backup SQLite file lacks one or more of the 8 required tables, expected triggers/`index_xinfo` signatures, `SchemaMigrations` history, `PRAGMA foreign_key_check`/cross-table invariants, or `PRAGMA user_version` compatibility |
| `EMPTY_DATASET` | Export query returns zero matching records (`ERR_EMPTY_EXPORT_DATASET`) |

## Standardized Error Codes (12 Total: 8 Stage 1 + 2 Stage 2 + 2 Stage 3)

| Error Code | Stage | Service Status | Meaning |
| :--- | :--- | :--- | :--- |
| `ERR_VALIDATION_FAILED` | Stage 1 | `422` | One or more field constraints failed (including backup self-overwrite or an invoice total outside the permitted range) |
| `ERR_NOT_FOUND` | Stage 1 | `404` | Target entity ID does not exist |
| `ERR_DUPLICATE_INVOICE_NO` | Stage 1 | `409` | Generated invoice number already exists (uniqueness conflict) |
| `ERR_ENTITY_INUSE` | Stage 1 | `409` | `[Reserved — SQLite ON DELETE RESTRICT safety guard; entity lifecycle uses ArchiveClient/VoidInvoice]` |
| `ERR_INVOICE_EMPTY` | Stage 1 | `422` | Cannot issue or export an invoice with zero line items or zero total |
| `ERR_OVERPAYMENT_NOT_ALLOWED` | Stage 1 | `422` | Payment exceeds remaining invoice balance |
| `ERR_INVALID_STATE_TRANSITION` | Stage 1 | `409` | Requested status change or operation violates entity lifecycle rules (including `createInvoice`/`updateDraftInvoice` on archived clients, editing non-`Draft` invoices via `PUT /invoices/{invoiceId}`, changing profile currency after first project/invoice, voiding `Partial`/`Paid`/`Void`, exporting `Draft`/`Void` PDFs, or invalid project status transitions) |
| `ERR_INVALID_BACKUP_FILE` | Stage 2 | `422` | Backup file is corrupt, non-SQLite, fails FK/cross-table/schema checks, incompatible `PRAGMA user_version`, or missing required tables |
| `ERR_DATABASE_LOCKED` | Stage 2 | `503` | SQLite database remained locked beyond `busy_timeout` |
| `ERR_INVALID_DATE_RANGE` | **Stage 3** | `422` | Requested export `toDate` is earlier than `fromDate` |
| `ERR_EMPTY_EXPORT_DATASET` | **Stage 3** | `422` | No matching records exist for the requested CSV export range |
| `ERR_STORAGE_IO` | Stage 1 | `500` | Unhandled SQLite write, backup, restore swap/rollback, first-launch verification, CSV, diagnostics, or PDF file export I/O error |

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream Stages:** [[Contracts/Stage 1/validation_requirements|Stage 1 Validation Requirements]], [[Contracts/Stage 2/validation_requirements_stage_2|Stage 2 Validation Requirements]]
- **Peer Stage 3:** [[Contracts/Stage 3/openapi_stage_3|openapi_stage_3.md]], [[Contracts/Stage 3/examples_stage_3|examples_stage_3.md]], [[Contracts/Stage 3/events_stage_3|events_stage_3.md]], [[Contracts/Stage 3/contracts_stage_3|contracts_stage_3.md]]
- **Downstream Stage 4:** [[Contracts/Stage 4/validation_requirements_stage_4|Stage 4 Validation Requirements]], [[Contracts/Stage 4/boundary_tests_stage_4|Stage 4 Boundary Tests]]
- **Schema & Design:** [[Docs/trd|trd.md]], [[Docs/database_schema|database_schema.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]]
- **Original Archive:** [[Original/Contracts/Stage 3/validation_requirements_stage_3|Original Pre-Reconciliation Snapshot]]
