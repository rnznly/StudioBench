# Validation Requirements — Stage 4 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE4-VALIDATION` |
| **Contract Version** | `1.0.3-stage4` |
| **Extends** | `STAGE3-VALIDATION` (`1.0.3-stage3`) |
| **Working Project** | `StudioBench` (`%LocalAppData%\StudioBench\studio.db`) |
| **UI & Print Design Spec** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] (adapted from `https://github.com/bryllim/bryl-minimal-design`) |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

All Stage 1, Stage 2, and Stage 3 validation rules and carried-forward reconciliations remain enforced in Stage 4, plus the schema migration, demo seeding, workspace clearing, install-time release manifest, and 33 boundary test rules (`29` core + `4` variant cases) specified below.

## Global Persistence, Formatting & Carried-Forward Stage 1–3 Rules

- **Database Engine & Schema:** `StudioBench` uses raw `Microsoft.Data.Sqlite` with `Data/schema.sql`, `PRAGMA foreign_keys = ON;`, `PRAGMA busy_timeout = 5000;`, `PRAGMA user_version;` (read and updated transactionally by `DatabaseInitializer` / `MigrationService`, never hardcoded inside `Data/schema.sql`), and `8` total SQLite tables (`StudioProfile`, `Clients`, `Projects`, `Deliverables`, `Invoices`, `InvoiceItems`, `Payments`, and `SchemaMigrations` with baseline `'001_InitialSchema'`). Zero `EF Core` or EF migrations are used.
- **String Trimming (`BT-STR-01`, `BT-ST4-09`):** Trim all leading/trailing whitespace **before** enforcing `REQUIRED`, `MIN_LENGTH`, `MAX_LENGTH`, or `PATTERN` checks. Whitespace-only inputs (e.g., `"   "`) trim to `""` and must fail with `422 ERR_VALIDATION_FAILED` (`MIN_LENGTH` or `REQUIRED`). Unconfigured `GET /studio/profile` allows empty `StudioProfile.ownerName` (`minLength: 0`, `isConfigured: false`) on first launch, whereas `PUT /studio/profile` (`UpdateStudioProfileRequest`) strictly requires `2..100` trimmed characters for both `studioName` and `ownerName`.
- **Money & Currency (C# `decimal` Only + Currency Lock):** Calculate, compare, sum, and round all monetary values strictly in C# `decimal` with `MidpointRounding.AwayFromZero` to 2 decimal places (`lineTotal = decimal.Round(quantity * unitPrice, 2, MidpointRounding.AwayFromZero)`, `totalAmount = sum(lineTotals)`). SQLite stores money columns as integer cents (`Int64`, read/`GetInt64 / 100m`, rejecting sub-cent input before conversion); SQLite-side `SUM`, `*`, `-`, and `=` arithmetic on `INTEGER` minor-unit money columns is forbidden. All monetary DTO properties carry `multipleOf: 0.01`, `RecordPaymentRequest.amountPaid` uses `minimum: 0` with `exclusiveMinimum: true` up to `99999999999.99`, and `StudioProfile.currencySymbol` / read-only `Invoice.currencySymbol` default to `"₱"` (`1..5` chars). Persistence-internal `StudioProfile.CurrencyLocked` locks workspace currency upon inserting the first project or invoice (`409 ERR_INVALID_STATE_TRANSITION` on `PUT /studio/profile` currency changes thereafter).
- **Phone & Branding ([[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]):** Both `UpdateStudioProfileRequest.phone` / `StudioProfile.phone` and `CreateClientRequest.phone` validate against `^[0-9 +\-()]+$` (`maxLength: 30`, nullable). `logoPath` enforces ECMA-262 case-insensitive `\.(?:[pP][nN][gG]|[jJ][pP][eE]?[gG])$` (`BT-FMT-02`) and must decode safely with exception-safe fallback (text header without crash) in WinForms UI and QuestPDF A4 export ([[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]) if the image file is missing or unreadable.
- **Clients (`Unarchive` & Active Count):** `POST /clients/{clientId}/archive` sets `IsArchived = true`; `POST /clients/{clientId}/unarchive` restores `IsArchived = false` (`client.record.unarchived`). `Client.activeProjectsCount` (`readOnly`, `>= 0`) counts linked `Projects` with `Status IN ('InProgress', 'ForReview')`.
- **Projects, Transitions & Revisions:**
  - `CreateProjectRequest` defaults: `status = "Lead"`, `maxRevisions = 3`. `Project.status` uses PascalCase values `[Lead, InProgress, ForReview, Completed, Archived]`. `PUT /projects/{projectId}` updates metadata without disallowed status jumps (`project.record.updated`); `POST /projects/{projectId}/deliverables` emits `project.deliverable.created`.
  - Allowed `Project.status` transitions (`PATCH /projects/{projectId}/status`): `Lead -> {InProgress, Archived}`, `InProgress -> {ForReview, Completed, Archived}`, `ForReview -> {InProgress, Completed, Archived}`, `Completed -> {InProgress, Archived}`, `Archived -> {Lead, InProgress}`. Disallowed transitions reject with `409 ERR_INVALID_STATE_TRANSITION`.
  - **Post-Increment Revision Trigger (`BT-NUM-05`):** `POST /projects/{projectId}/revisions` is permitted even when pre-increment `revisionsUsed >= maxRevisions`, and emits `project.revision.limit_exceeded` whenever post-increment `revisionsUsed > maxRevisions`.
- **Invoices, Draft Edits, Overdue, Voiding & Dashboard Metrics:**
  - `Invoice.invoiceNumber` follows `^INV-\d{4}-\d{3,}$`, generated gap-free sequentially per calendar year starting at `001` inside `BEGIN IMMEDIATE` (hard-delete on `Invoices` is forbidden; Drafts edit via `PUT /invoices/{invoiceId}` and cancellations use `Void`). Validate lines, sum rounded lines, and reject computed totals `> 99999999999.99` (`422 ERR_VALIDATION_FAILED`, `items`, `RANGE`) before allocating a number or modifying rows. Both `POST /invoices` (`createInvoice`) and `PUT /invoices/{invoiceId}` (`updateDraftInvoice`) require `Client.isArchived == false` (rejecting archived clients or non-`Draft` edits with `409 ERR_INVALID_STATE_TRANSITION`; numbering conflicts return `409 ERR_DUPLICATE_INVOICE_NO`) and enforce `Invoice.CurrencySymbol == StudioProfile.CurrencySymbol`. Upon entering any issued status (`Unpaid`, `Partial`, `Paid`, `Overdue`), persist persistence-internal `Invoices.IssuedPresentationJson` in the same write transaction and keep it + `Invoice.CurrencySymbol` immutable across subsequent branding edits.
  - `Invoice.dueDate >= Invoice.issueDate` is mandatory (`BT-DAT-01`); violating `dueDate < issueDate` rejects with `422 ERR_VALIDATION_FAILED` (`fieldErrors[].rule = "DATE_ORDER"`).
  - **Overdue Boundary & Deduplication (`BT-DAT-02`, `BT-ST4-08`):** Startup and midnight/on-demand `IInvoiceService.RefreshOverdueStatuses()` detect `today > dueDate` (local calendar date): `Unpaid` invoices (`amountPaid == 0.00`) transition to `Overdue` (`isOverdue: true`); `Partial` invoices (`0 < amountPaid < totalAmount`) preserve `status: "Partial"` (`isOverdue: true`). `Invoices.LastOverdueAlertDate` persists the detection date so `invoice.status.overdue_detected` emits at most once per `(invoiceId, localDate)`. On `today == dueDate`, `isOverdue` remains `false`.
  - **Safe Invoice Voiding (`voidReason`):** `POST /invoices/{invoiceId}/void` permits voiding `Draft`, `Unpaid`, or `Overdue` invoices only when `amountPaid == 0.00` (otherwise `409 ERR_INVALID_STATE_TRANSITION`). Optional `reason` (`maxLength: 200`, nullable) is persisted on `Invoice.voidReason` and rejects `> 200` chars with `422 ERR_VALIDATION_FAILED`.
  - **PDF Export (`POST /invoices/{invoiceId}/export-pdf`):** `outputPath` must match `\.(?:[pP][dD][fF])$` (`422 ERR_VALIDATION_FAILED`), rejects `Draft` or `Void` invoices with `409 ERR_INVALID_STATE_TRANSITION`, renders A4 monochrome layout strictly from `Invoices.IssuedPresentationJson` + `Invoice.CurrencySymbol` per [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]], writes to a unique sibling temp file + atomic replacement (preserving any previous destination on cancellation or failure), and returns `ExportResult` (`200`).
  - **Dashboard & Client Summary Scope:** `DashboardSummary.activeProjectsCount` counts `InProgress` and `ForReview` projects; `upcomingDeadlines` lists `InProgress | ForReview` projects with `today <= dueDate <= today + 7 days` (local date). **Both `Draft` and `Void` invoices** are excluded from all `DashboardSummary` (`totalUnpaidAmount`, `overdueInvoicesCount`, `overdueInvoices`) and `ClientFinancialSummary` (`totalBilledAmount`, `totalPaidAmount`, `totalUnpaidBalance`) totals/lists (`Paid` contributes `0.00` to `totalUnpaidAmount`).
- **Backup & Restore Safety (`POST /studio/backup`, `POST /studio/restore`):**
  - `destinationPath` (`POST /studio/backup`) and `sourceBackupPath` (`POST /studio/restore`) require ECMA-262 `\.(?:[dD][bB]|[sS][qQ][lL][iI][tT][eE])$` (`BT-FMT-03`, `422 ERR_VALIDATION_FAILED`). Backup rejects overwriting the active `studio.db` path (`422`), executes `SqliteConnection.BackupDatabase` to a temp path before atomic move, and returns `ExportResult` (`200`).
  - Restore follows [[Docs/database_schema#6. Backup, Restore & Schema Evolution]], including version-specific schema, trigger and unique-index checks, same-volume atomic replacement and startup rollback before initialization.
- **First-Launch Self-Check (`POST /system/first-launch/verify`):** Verifies all `8` tables (`7` core + `SchemaMigrations`), FKs, integrity check, and seed; returns `200` with `passed: false` if any check fails (suppressing `system.first_launch.verified`), `500 ERR_STORAGE_IO` only on unhandled I/O failure (`503 ERR_DATABASE_LOCKED` on lock timeout).
- **Diagnostics Bundle (`POST /system/diagnostics/export`):** Uses `ExportDiagnosticsBundleRequest` (`outputPath` matching `\.(?:[tT][xX][tT]|[lL][oO][gG]|[zZ][iI][pP])$`) to export sanitized `SystemHealth` JSON (no PII/client records) + `app.log` with `%USERPROFILE%` and `%LocalAppData%` username segments redacted (no raw `C:\Users\<username>` leaks).
- **CSV Revenue Export (`POST /reports/revenue/export-csv` via `IReportExportService`):**
  - Exact CSV column order: `InvoiceNumber,IssueDate,DueDate,ClientName,ProjectTitle,Status,TotalAmount,AmountPaid,RemainingBalance,ClientNotes` (`outputPath` matches `\.(?:[cC][sS][vV])$`).
  - Inclusive filter on `Invoice.issueDate` (`fromDate <= issueDate <= toDate`); `Draft` invoices are always excluded, and `Void` invoices are excluded unless `includeVoided: true`. `toDate < fromDate` rejects with `422 ERR_INVALID_DATE_RANGE` (`rule: "DATE_ORDER"`, `BT-DAT-03`). `totalCollected` sums `AmountPaid` in C# `decimal` across exported rows.
  - Zero matching invoices—including date ranges containing only `Void` invoices when `includeVoided: false`—reject with `422 ERR_EMPTY_EXPORT_DATASET` (`rule: "EMPTY_DATASET"`, `BT-DAT-04`), writing no empty CSV file.
  - **OWASP CSV Formula Neutralization & Atomic Placement (`BT-ST4-05`, `BT-ST4-09B`):** Prefix any cell value beginning with `=`, `+`, `-`, `@`, `\t`, or `\r` with `'`, then apply RFC 4180 quoting and write via unique sibling temp file + atomic replacement (preserving any prior destination on failure) before returning `ExportResult` and emitting `report.revenue_csv.exported`.

## Stage 4 Additional Request & Metadata Rules

### `SeedDemoRequest` & `ClearDemoResult` (`POST /system/demo-data/seed`, `POST /system/demo-data/clear`)

| Field / Endpoint | Type | Required | Validation & Preservation Rule |
| :--- | :--- | :--- | :--- |
| `SeedDemoRequest.forceReset` | `bool` | Yes | Default `false`; if `false` and operational rows in the isolated demo database (`Clients` or `Invoices`) have `> 0` rows, reject with `409 ERR_WORKSPACE_NOT_EMPTY` (`BT-ST4-01`). When `true`, deletes operational rows in the isolated demo database while preserving `SchemaMigrations` and `StudioProfile (Id = 1)` (`BT-ST4-10`) |
| `SeedDemoRequest.includeOverdueSample` | `bool` | Optional | Default `true` (creates at least 1 overdue sample invoice for Dashboard demo) |
| `POST /system/demo-data/clear` | `ClearDemoResult` | No body | Deletes operational rows in the isolated demo database (`Payments`, `InvoiceItems`, `Invoices`, `Deliverables`, `Projects`, `Clients`), returns deletion counts (`>= 0`), emits `system.demo_data.cleared`, and preserves `SchemaMigrations` and `StudioProfile (Id = 1)` (`BT-ST4-10`) |

### `ReleaseManifest` (`GET /system/release/manifest`)

Written to `release-manifest.json` by Inno Setup **at install time** (stamping `installedAt`, `installerFileName`, `appVersion`, `releaseTag`, and the CI-published `.sha256` digest passed externally rather than hashing the installer `.exe` inside itself):

| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `appVersion` | `string` | Yes | SemVer `^\d+\.\d+\.\d+$` |
| `installerFileName` | `string` | Yes | Installer binary pattern `^StudioBench-Setup-v\d+\.\d+\.\d+\.exe$` |
| `sha256Checksum` | `string` | Yes | 64-character hex SHA-256 digest (`^[a-fA-F0-9]{64}$`, `BT-FMT-04`) |
| `releaseTag` | `string` | Yes | Tag pattern `^v\d+\.\d+\.\d+$` (`BT-FMT-05`) |
| `installedAt` | `string` | Yes | UTC ISO-8601 `date-time` timestamp (`YYYY-MM-DDTHH:MM:SSZ`) |

### `MigrationStatusResponse`, `MigrationRecord` & Version Bounds (`GET /system/migrations`, `POST /system/migrations/apply`)

| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `SystemHealth.schemaVersion` / `AppVersionInfo.schemaVersion` | `int` | Yes | SQLite `PRAGMA user_version` integer `>= 1` on initialized DB (`minimum: 1`) |
| `MigrationStatusResponse.currentSchemaVersion` | `int` | Yes | SQLite `PRAGMA user_version` integer `>= 0` (allows `0` strictly on uninitialized DB) |
| `pendingCount` | `int` | Yes | Integer `>= 0`; `0` triggers idempotent no-op on `apply` (`BT-ST4-03`) |
| `appliedMigrations` | `array` | Yes | Ordered list of `MigrationRecord` rows from `SchemaMigrations` |
| `MigrationRecord.version` | `int` | Yes | Positive integer `>= 1` (`Version` PK in `SchemaMigrations`) |
| `MigrationRecord.name` | `string` | Yes | Non-empty trimmed migration identifier (baseline `'001_InitialSchema'`) |
| `MigrationRecord.appliedAt` | `string` | Yes | UTC ISO-8601 `date-time` timestamp |
| `MigrationRecord.checksum` | `string` | Yes | 64-character hex SHA-256 digest (`^[a-fA-F0-9]{64}$`) |

## Stage 4 Maintenance & Defense Invariants (12–13)

12. **Pre-Migration Automatic Backup & Idempotent No-Op (`BT-ST4-03`, `BT-ST4-04`):** When `pendingCount > 0`, `POST /system/migrations/apply` must create an online backup copy under `%LocalAppData%\StudioBench\backups\pre-v{target}.db` before executing any DDL statements. If any migration step fails, roll back the SQLite transaction, leave the pre-migration backup intact, emit `system.migration.failed`, and return `500 ERR_MIGRATION_FAILED`. When `pendingCount == 0`, return `200` idempotently without creating a duplicate backup or emitting `system.migration.applied`.
13. **Demo isolation.** Seed and clear take no database path. Open only the application-owned `demo.db` through a dedicated connection factory. Verify its file identity differs from the live database (including linked paths) before mutation. If that check fails, return `500 ERR_STORAGE_IO` without opening a write transaction. Seed, confirmed force-reset and clear each run in one transaction. Preserve the demo profile and migration history. An empty or absent demo workspace clears idempotently with zero counts. A populated demo workspace requires explicit confirmation before reset. Live clients, invoices, their numbering, payments and settings survive every operation. The UI displays a persistent Demo banner while browsing this disposable workspace and restores the live connection on exit.

## Canonical `fieldErrors[].rule` Catalog

`ErrorResponse.fieldErrors[].rule` uses the following canonical identifiers (aligned with [[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]] and [[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]]):

| Rule Code | Trigger Condition |
| :--- | :--- |
| `REQUIRED` | Missing required property or empty string after trim |
| `MIN_LENGTH` | Trimmed string shorter than `minLength` (e.g., `BT-STR-01`, `BT-ST4-09`) |
| `MAX_LENGTH` | Trimmed string longer than `maxLength` (e.g., `BT-STR-03`) |
| `RANGE` | Numeric value outside `[minimum, maximum]` or `(exclusiveMinimum, maximum]` / non-`0.01` money increment (e.g., `BT-NUM-01..04`) |
| `PATTERN` | String fails regex format (`invoiceNumber`, `phone`, file extension, `sha256Checksum`, `releaseTag`, `installerFileName`, `MigrationRecord.checksum`) |
| `DATE_ORDER` | `dueDate < issueDate` (`BT-DAT-01`) or `toDate < fromDate` (`BT-DAT-03`) |
| `MIN_ITEMS` | Array contains fewer items than `minItems` (e.g., empty `Invoice.items`) |
| `REQUIRED_TABLES` | Restored SQLite backup missing required tables/columns, or failing `PRAGMA integrity_check` / `PRAGMA foreign_key_check;` / cross-table check (`BT-ST4-07`) |
| `EMPTY_DATASET` | Export range matches zero non-excluded invoices (`BT-DAT-04`) |

## Standardized Error Codes (14 Total: 8 Stage 1 + 2 Stage 2 + 2 Stage 3 + 2 Stage 4)

| Error Code | Stage | Service Status | Meaning |
| :--- | :--- | :--- | :--- |
| `ERR_VALIDATION_FAILED` | Stage 1 | `422` | One or more field constraints failed |
| `ERR_NOT_FOUND` | Stage 1 | `404` | Target entity ID or required local resource (e.g., install-time `release-manifest.json` on `GET /system/release/manifest`) does not exist |
| `ERR_DUPLICATE_INVOICE_NO` | Stage 1 | `409` | Generated invoice number already exists inside `BEGIN IMMEDIATE` allocation |
| `ERR_ENTITY_IN_USE` | Stage 1 | `409` | `[Reserved — SQLite ON DELETE RESTRICT safety guard; entity lifecycle uses ArchiveClient/VoidInvoice instead of hard deletes]` |
| `ERR_INVOICE_EMPTY` | Stage 1 | `422` | Cannot issue or export an invoice with zero line items or zero total |
| `ERR_OVERPAYMENT_NOT_ALLOWED` | Stage 1 | `422` | Payment exceeds remaining invoice balance |
| `ERR_INVALID_STATE_TRANSITION` | Stage 1 | `409` | Requested status change or lifecycle action (e.g., invalid project transition, PDF export of `Draft`/`Void`, voiding paid/partial invoice, `createInvoice`/`updateDraftInvoice` on archived client, editing non-`Draft` invoice, changing `currencySymbol` after first project/invoice) violates rules |
| `ERR_INVALID_BACKUP_FILE` | Stage 2 | `422` | Backup file is corrupt, non-SQLite, incompatible schema, missing required `8` tables/columns, or fails `PRAGMA foreign_key_check;` / cross-table check |
| `ERR_DATABASE_LOCKED` | Stage 2 | `503` | SQLite database remained locked beyond `busy_timeout` (`BT-ST4-06`) |
| `ERR_INVALID_DATE_RANGE` | Stage 3 | `422` | Requested export `toDate` is earlier than `fromDate` |
| `ERR_EMPTY_EXPORT_DATASET` | Stage 3 | `422` | No matching records exist for the requested CSV export range |
| `ERR_WORKSPACE_NOT_EMPTY` | **Stage 4** | `409` | Demo seeding blocked because the demo database already contains sample records and `forceReset` is `false` |
| `ERR_MIGRATION_FAILED` | **Stage 4** | `500` | SQLite schema migration failed and was rolled back cleanly |
| `ERR_STORAGE_IO` | Stage 1 | `500` | SQLite write, backup, restore, CSV, diagnostics, or PDF file export I/O error |

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream Stage 3:** [[Contracts/Stage 3/validation_requirements_stage_3|validation_requirements_stage_3.md]]
- **Peer Stage 4:** [[Contracts/Stage 4/contracts_stage_4|contracts_stage_4.md]], [[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]], [[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]], [[Contracts/Stage 4/examples_stage_4|examples_stage_4.md]], [[Contracts/Stage 4/events_stage_4|events_stage_4.md]], [[Contracts/Stage 4/events_schema_stage_4|events_schema_stage_4.md]], [[Contracts/Stage 4/handoff_stage_4|handoff_stage_4.md]]
- **Docs:** [[Docs/prd|prd.md]], [[Docs/trd|trd.md]], [[Docs/database_schema|database_schema.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Original Archive:** [[Original/Contracts/Stage 4/validation_requirements_stage_4|Original Pre-Reconciliation Snapshot]]
