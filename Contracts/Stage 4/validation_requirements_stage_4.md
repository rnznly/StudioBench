# Validation Requirements — Stage 4 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE4-VALIDATION` |
| **Contract Version** | `1.0.2-stage4` |
| **Extends** | `STAGE3-VALIDATION` (`1.0.2-stage3`) |
| **Working Project** | `StudioBench` (`%LocalAppData%\StudioBench\studio.db`) |
| **UI & Print Design Spec** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] (adapted from `https://github.com/bryllim/bryl-minimal-design`) |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

All Stage 1, Stage 2, and Stage 3 validation rules and carried-forward reconciliations remain enforced in Stage 4, plus the schema migration, demo seeding, release manifest, and boundary test rules specified below.

## Global Persistence, Formatting & Carried-Forward Stage 1–3 Rules

- **Database Engine & Schema:** `StudioBench` uses raw `Microsoft.Data.Sqlite` with `Data/schema.sql`, `PRAGMA foreign_keys = ON;`, `PRAGMA busy_timeout = 5000;`, `PRAGMA user_version;`, and the `SchemaMigrations` table (`Version` PK, `Name`, `AppliedAt`, `Checksum`). No `EF Core` or EF migrations are used.
- **String Trimming (`BT-STR-01`):** Trim all leading/trailing whitespace **before** enforcing `REQUIRED`, `MIN_LENGTH`, `MAX_LENGTH`, or `PATTERN` checks. Whitespace-only inputs (e.g., `"   "`) trim to `""` and must fail with `422 ERR_VALIDATION_FAILED` (`MIN_LENGTH` or `REQUIRED`).
- **Money & Currency:** Calculate and persist monetary fields using C# `decimal` rounded to 2 decimal places with `MidpointRounding.AwayFromZero`. Default `StudioProfile.currencySymbol` is `"₱"`.
- **Phone & Branding ([[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]):** Both `StudioProfile.phone` and `CreateClientRequest.phone` validate against `^[0-9 +\-()]+$` (`maxLength: 30`, nullable). `StudioProfile.logoPath` enforces `\.(png|PNG|jpg|JPG|jpeg|JPEG)$` (`BT-FMT-02`) and must fall back gracefully (text header without crash) in WinForms UI and QuestPDF A4 export ([[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]) if the image file is missing on disk.
- **Projects, Transitions & Revisions:**
  - `CreateProjectRequest` defaults: `status = "Lead"`, `maxRevisions = 3`. `Project.status` uses PascalCase values `[Lead, InProgress, ForReview, Completed, Archived]`.
  - Allowed `Project.status` transitions (`PATCH /projects/{projectId}/status`): `Lead -> {InProgress, Archived}`, `InProgress -> {ForReview, Completed, Archived}`, `ForReview -> {InProgress, Completed, Archived}`, `Completed -> {InProgress, Archived}`, `Archived -> {Lead, InProgress}`. Disallowed transitions reject with `409 ERR_INVALID_STATE_TRANSITION`.
  - **Post-Increment Revision Trigger (`BT-NUM-05`):** `POST /projects/{projectId}/revisions` is permitted even when pre-increment `revisionsUsed >= maxRevisions`, and emits `project.revision.limit_exceeded` whenever post-increment `revisionsUsed > maxRevisions`.
- **Invoices, Overdue, Voiding & Dashboard Metrics:**
  - `Invoice.invoiceNumber` follows `^INV-\d{4}-\d{3,}$`, generated sequentially per calendar year starting at `001` on each year rollover.
  - `Invoice.dueDate >= Invoice.issueDate` is mandatory (`BT-DAT-01`); violating `dueDate < issueDate` rejects with `422 ERR_VALIDATION_FAILED` and `fieldErrors[].rule = "DATE_ORDER"`.
  - **Overdue Boundary (`BT-DAT-02`):** When `today > dueDate` (local calendar date), `Unpaid` invoices (`amountPaid == 0.00`) transition to `Overdue` with `isOverdue: true`; `Partial` invoices (`0 < amountPaid < totalAmount`) preserve `status: "Partial"` with `isOverdue: true`. On `today == dueDate`, `isOverdue` remains `false`.
  - **Safe Invoice Voiding (`voidReason`):** `POST /invoices/{invoiceId}/void` permits voiding `Draft`, `Unpaid`, or `Overdue` invoices only when `amountPaid == 0.00` (otherwise `409 ERR_INVALID_STATE_TRANSITION`). Optional `reason` (`maxLength: 200`, nullable) is persisted on `Invoice.voidReason` and rejects `> 200` chars with `422 ERR_VALIDATION_FAILED`.
  - **PDF Export (`POST /invoices/{invoiceId}/export-pdf`):** `outputPath` must match `\.(pdf|PDF)$` (`422 ERR_VALIDATION_FAILED`), rejects `Draft` or `Void` invoices with `409 ERR_INVALID_STATE_TRANSITION`, renders A4 monochrome layout per [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]], and returns `ExportResult` (`200`).
  - **Dashboard & Client Summary Scope:** `DashboardSummary.activeProjectsCount` counts `InProgress` and `ForReview` projects; `upcomingDeadlines` lists `InProgress | ForReview` projects with `today <= dueDate <= today + 7 days` (local date). `Void` invoices are excluded from all `DashboardSummary` (`totalUnpaidAmount`, `overdueInvoicesCount`, `overdueInvoices`) and `ClientFinancialSummary` (`totalBilledAmount`, `totalPaidAmount`, `totalUnpaidBalance`) totals/lists.
- **Backup & Restore (`POST /studio/backup`, `POST /studio/restore`):**
  - `destinationPath` (`POST /studio/backup`) and `sourceBackupPath` (`POST /studio/restore`) require case-insensitive `\.(db|DB|sqlite|SQLITE)$` (`BT-FMT-03`, `422 ERR_VALIDATION_FAILED`). `POST /studio/backup` returns `ExportResult` (`200`).
  - Restore rejects corrupt, non-SQLite, `PRAGMA integrity_check != ok`, incompatible `PRAGMA user_version` / `SchemaMigrations`, or missing-table files (`StudioProfile`, `Clients`, `Projects`, `Deliverables`, `Invoices`, `InvoiceItems`, `Payments`) with `422 ERR_INVALID_BACKUP_FILE` (`rule: "REQUIRED_TABLES"`), and disposes active SQLite connections cleanly before replacing `studio.db`.
- **First-Launch Self-Check (`POST /system/first-launch/verify`):** Returns `200` with `passed: false` if any check fails (suppressing `system.first_launch.verified`); returns `500 ERR_STORAGE_IO` only on unhandled I/O failure (`503 ERR_DATABASE_LOCKED` on lock timeout).
- **Diagnostics Bundle (`POST /system/diagnostics/export`):** Uses `ExportDiagnosticsBundleRequest` (`outputPath` matching `\.(txt|TXT|log|LOG|zip|ZIP)$`) to export sanitized `SystemHealth` JSON (no PII/client records) + redacted `app.log`.
- **CSV Revenue Export (`POST /reports/revenue/export-csv`):**
  - Exact CSV column order: `InvoiceNumber,IssueDate,DueDate,ClientName,ProjectTitle,Status,TotalAmount,AmountPaid,RemainingBalance,ClientNotes`.
  - Inclusive filter on `Invoice.issueDate` (`fromDate <= issueDate <= toDate`); `toDate < fromDate` rejects with `422 ERR_INVALID_DATE_RANGE` (`rule: "DATE_ORDER"`, `BT-DAT-03`). `totalCollected = SUM(AmountPaid)` across exported rows.
  - Zero matching invoices—including date ranges containing only `Void` invoices when `includeVoided: false`—reject with `422 ERR_EMPTY_EXPORT_DATASET` (`rule: "EMPTY_DATASET"`, `BT-DAT-04`), writing no empty CSV file.
  - **OWASP CSV Formula Neutralization (`BT-ST4-05`):** Prefix any cell value beginning with `=`, `+`, `-`, `@`, `\t`, or `\r` with `'`, then apply RFC 4180 quoting before writing `.csv`.

## Stage 4 Additional Request & Metadata Rules

### `SeedDemoRequest` (`POST /system/demo-data/seed`)

| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `forceReset` | `bool` | Yes | Default `false`; if `false` and `Clients` or `Invoices` has `> 0` rows, reject with `409 ERR_WORKSPACE_NOT_EMPTY` (`BT-ST4-01`) |
| `includeOverdueSample` | `bool` | Optional | Default `true` (creates at least 1 overdue sample invoice for Dashboard demo) |

### `ReleaseManifest` (`GET /system/release/manifest`)

| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `appVersion` | `string` | Yes | SemVer `^\d+\.\d+\.\d+$` |
| `installerFileName` | `string` | Yes | Installer binary pattern `^StudioBench-Setup-v\d+\.\d+\.\d+\.exe$` |
| `sha256Checksum` | `string` | Yes | 64-character hex SHA-256 digest (`^[a-fA-F0-9]{64}$`, `BT-FMT-04`) |
| `releaseTag` | `string` | Yes | Tag pattern `^v\d+\.\d+\.\d+$` (`BT-FMT-05`) |
| `installedAt` | `string` | Yes | UTC ISO-8601 `date-time` timestamp (`YYYY-MM-DDTHH:MM:SSZ`) |

### `MigrationStatusResponse` & `MigrationRecord` (`GET /system/migrations`, `POST /system/migrations/apply`)

| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `currentSchemaVersion` | `int` | Yes | SQLite `PRAGMA user_version` integer `>= 0` (allows `0` on uninitialized DB) |
| `pendingCount` | `int` | Yes | Integer `>= 0`; `0` triggers idempotent no-op on `apply` (`BT-ST4-03`) |
| `appliedMigrations` | `array` | Yes | Ordered list of `MigrationRecord` rows from `SchemaMigrations` |
| `MigrationRecord.version` | `int` | Yes | Positive integer `>= 1` (`Version` PK in `SchemaMigrations`) |
| `MigrationRecord.name` | `string` | Yes | Non-empty trimmed migration identifier (e.g., `001_initial_7_tables`) |
| `MigrationRecord.appliedAt` | `string` | Yes | UTC ISO-8601 `date-time` timestamp |
| `MigrationRecord.checksum` | `string` | Yes | Hex digest `^[a-fA-F0-9]{12,64}$` |

## Stage 4 Maintenance & Defense Invariants (12–13)

12. **Pre-Migration Automatic Backup & Idempotent No-Op (`BT-ST4-03`, `BT-ST4-04`):** When `pendingCount > 0`, `POST /system/migrations/apply` must create an online backup copy under `%LocalAppData%\StudioBench\backups\pre-v{target}.db` before executing any DDL statements. If any migration step fails, roll back the SQLite transaction, leave the pre-migration backup intact, emit `system.migration.failed`, and return `500 ERR_MIGRATION_FAILED`. When `pendingCount == 0`, return `200` idempotently without creating a duplicate backup or emitting `system.migration.applied`.
13. **Non-Destructive Demo Seeding (`BT-ST4-01`, `BT-ST4-02`):** `POST /system/demo-data/seed` must never overwrite existing user data (`Clients > 0` or `Invoices > 0`) unless `forceReset: true` is explicitly confirmed by the user in a warning dialog ([[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]] monochrome modal); otherwise reject with `409 ERR_WORKSPACE_NOT_EMPTY`.

## Canonical `fieldErrors[].rule` Catalog

`ErrorResponse.fieldErrors[].rule` uses the following canonical identifiers (aligned with [[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]] and [[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]]):

| Rule Code | Trigger Condition |
| :--- | :--- |
| `REQUIRED` | Missing required property or empty string after trim |
| `MIN_LENGTH` | Trimmed string shorter than `minLength` (e.g., `BT-STR-01`) |
| `MAX_LENGTH` | Trimmed string longer than `maxLength` (e.g., `BT-STR-03`) |
| `RANGE` | Numeric value outside `[minimum, maximum]` or `(exclusiveMinimum, maximum]` (e.g., `BT-NUM-01..04`) |
| `PATTERN` | String fails regex format (`invoiceNumber`, `phone`, file extension, `sha256Checksum`, `releaseTag`, `installerFileName`) |
| `DATE_ORDER` | `dueDate < issueDate` (`BT-DAT-01`) or `toDate < fromDate` (`BT-DAT-03`) |
| `MIN_ITEMS` | Array contains fewer items than `minItems` (e.g., empty `Invoice.items`) |
| `REQUIRED_TABLES` | Restored SQLite backup missing required tables or failing `PRAGMA integrity_check` |
| `EMPTY_DATASET` | Export range matches zero non-excluded invoices (`BT-DAT-04`) |

## Standardized Error Codes (14 Total: 8 Stage 1 + 2 Stage 2 + 2 Stage 3 + 2 Stage 4)

| Error Code | Stage | Service Status | Meaning |
| :--- | :--- | :--- | :--- |
| `ERR_VALIDATION_FAILED` | Stage 1 | `422` | One or more field constraints failed |
| `ERR_NOT_FOUND` | Stage 1 | `404` | Target entity ID or required local resource (e.g., embedded `release-manifest.json` on `GET /system/release/manifest`) does not exist |
| `ERR_DUPLICATE_INVOICE_NO` | Stage 1 | `409` | Generated or supplied invoice number already exists |
| `ERR_ENTITY_IN_USE` | Stage 1 | `409` | Cannot delete record referenced by active child records |
| `ERR_INVOICE_EMPTY` | Stage 1 | `422` | Cannot issue or export an invoice with zero line items or zero total |
| `ERR_OVERPAYMENT_NOT_ALLOWED` | Stage 1 | `422` | Payment exceeds remaining invoice balance |
| `ERR_INVALID_STATE_TRANSITION` | Stage 1 | `409` | Requested status change or lifecycle action (e.g., invalid project status transition, PDF export of `Draft`/`Void`, voiding paid/partial invoice) violates rules |
| `ERR_INVALID_BACKUP_FILE` | Stage 2 | `422` | Backup file is corrupt, non-SQLite, incompatible schema, or missing required tables |
| `ERR_DATABASE_LOCKED` | Stage 2 | `503` | SQLite database remained locked beyond `busy_timeout` |
| `ERR_INVALID_DATE_RANGE` | Stage 3 | `422` | Requested export `toDate` is earlier than `fromDate` |
| `ERR_EMPTY_EXPORT_DATASET` | Stage 3 | `422` | No matching records exist for the requested CSV export range |
| `ERR_WORKSPACE_NOT_EMPTY` | **Stage 4** | `409` | Demo seeding blocked because existing records exist and `forceReset` is `false` |
| `ERR_MIGRATION_FAILED` | **Stage 4** | `500` | SQLite schema migration failed and was rolled back cleanly |
| `ERR_STORAGE_IO` | Stage 1 | `500` | SQLite write, backup, restore, CSV, diagnostics, or PDF file export I/O error |

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream Stage 3:** [[Contracts/Stage 3/validation_requirements_stage_3|validation_requirements_stage_3.md]]
- **Peer Stage 4:** [[Contracts/Stage 4/contracts_stage_4|contracts_stage_4.md]], [[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]], [[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]], [[Contracts/Stage 4/examples_stage_4|examples_stage_4.md]], [[Contracts/Stage 4/events_stage_4|events_stage_4.md]]
- **Docs:** [[Docs/prd|prd.md]], [[Docs/trd|trd.md]], [[Docs/database_schema|database_schema.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Original Archive:** [[Original/Contracts/Stage 4/validation_requirements_stage_4|Original Pre-Reconciliation Snapshot]]
