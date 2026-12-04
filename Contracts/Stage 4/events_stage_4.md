# Domain Events Catalog — Stage 4 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE4-EVENTS` |
| **Contract Version** | `1.0.3-stage4` |
| **Extends** | `STAGE3-EVENTS` (`1.0.3-stage3`) |
| **Working Project** | `StudioBench` (`IEventBus` implemented by `InMemoryEventBus`) |
| **UI & Print Design Spec** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] (adapted from `https://github.com/bryllim/bryl-minimal-design`) |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

All 32 internal events below conform to the envelope defined in [[Contracts/Stage 4/events_schema_stage_4|events_schema_stage_4.md]] (`schemaVersion: "4.0"`) and are published over the local in-process C# `IEventBus` (`InMemoryEventBus`).

> **Version Disambiguation:** `DomainEventEnvelope.schemaVersion` is the string `"4.0"` identifying this Stage 4 event contract. It is distinct from the SQLite database `PRAGMA user_version` integer reported by `GET /system/health`, `GET /system/version`, and `GET /system/migrations`.

## Canonical Event Catalog (32 Events: 21 Stage 1 + 4 Stage 2 + 3 Stage 3 + 4 Stage 4)

| Event Type | Stage | Producer | Trigger Condition | Primary Subscribers / UI Effects |
| :--- | :--- | :--- | :--- | :--- |
| `system.database.initialized` | Stage 1 | `DatabaseInitializer` | App startup completes `Microsoft.Data.Sqlite` `Data/schema.sql` check & `001_InitialSchema` (`8` total tables) | `MainShellForm` enables navigation & loads `DashboardView` |
| `system.first_launch.verified` | Stage 3 | `DatabaseInitializer` | First-launch zero-setup self-check passes all `8` tables, FKs, integrity & seed (`passed == true`; suppressed if any check fails) | Updates About/Health status chip to `Verified` ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) |
| `system.diagnostics.exported` | Stage 3 | `AppLogger` | Local sanitized diagnostics bundle (`SystemHealth` + redacted `app.log`) written to disk | Displays confirmation toast with bundle path |
| `system.error.logged` | Stage 2 | `AppLogger` | Unexpected I/O or runtime error written to `%LocalAppData%\StudioBench\app.log` | Optional monochrome status-bar warning indicator in `MainShellForm` |
| `system.migration.applied` | **Stage 4** | `MigrationService` (`SchemaMigrationRunner`) | Pending SQLite `PRAGMA user_version` migration (`pendingCount > 0`) commits cleanly (suppressed on `pendingCount == 0` no-op) | Updates About/Health schema version label |
| `system.migration.failed` | **Stage 4** | `MigrationService` (`SchemaMigrationRunner`) | Migration fails, rolls back transaction, and keeps pre-migration backup intact | Alerts user in monochrome modal ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) and offers diagnostics export |
| `system.demo_data.seeded` | **Stage 4** | `DemoSeedService` | Sample clients, projects, invoices & payments seeded for defense demo | Forces full reload of `DashboardView` and all data views (`Clients`, `Projects`, `Invoices`) |
| `system.demo_data.cleared` | **Stage 4** | `DemoSeedService` | Operational rows in the isolated demo database (`Payments`, `InvoiceItems`, `Invoices`, `Deliverables`, `Projects`, `Clients`) cleared via `ClearDemoWorkspace()` while preserving `SchemaMigrations` & `StudioProfile (Id = 1)` | Forces full reload of `DashboardView` and all data views (`Clients`, `Projects`, `Invoices`) |
| `studio.profile.updated` | Stage 1 | `StudioService` | Freelancer saves Studio Settings | Updates sidebar studio title/logo and QuestPDF header defaults ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) |
| `studio.backup.created` | Stage 1 | `StudioService` | Local `.db`/`.sqlite` online backup finishes | Shows confirmation toast with destination path |
| `studio.database.restored` | Stage 2 | `StudioService` | Valid `.db`/`.sqlite` backup passes integrity, FK, `8`-table schema & cross-table checks and replaces active `studio.db` | Forces full reload of all 5 views & sidebar branding |
| `client.record.created` | Stage 1 | `ClientService` | New client saved | Refreshes Client grid & Project/Invoice client dropdowns |
| `client.record.updated` | Stage 1 | `ClientService` | Existing client edited | Refreshes Client detail view & grids |
| `client.record.archived` | Stage 1 | `ClientService` | Client soft-archived (`IsArchived = true`) | Removes from active client selectors; retains historical views |
| `client.record.unarchived` | Stage 1 | `ClientService` | Archived client restored (`IsArchived = false`) via `UnarchiveClient()` | Restores client into active Project/Invoice selectors & refreshes Client grid |
| `project.record.created` | Stage 1 | `ProjectService` | New project created | Updates Dashboard Active Projects KPI & Project grid |
| `project.record.updated` | Stage 1 | `ProjectService` | Project metadata updated via `PUT /projects/{projectId}` (without status transition) | Refreshes Project detail view, Project grid & Dashboard KPIs |
| `project.status.changed` | Stage 1 | `ProjectService` | Project status transitions (`Lead`, `InProgress`, `ForReview`, `Completed`, `Archived`) | Updates Dashboard KPIs & filters |
| `project.revision.logged` | Stage 1 | `ProjectService` | `revisionsUsed` incremented | Updates project card counter (`Used / Max`) |
| `project.revision.limit_exceeded` | Stage 1 | `ProjectService` | Post-increment `revisionsUsed > maxRevisions` (logging allowed even when pre-increment `revisionsUsed >= maxRevisions`) | Triggers monochrome inverted `2px` warning badge/dialog ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) on Project detail view |
| `project.deliverable.created` | Stage 1 | `ProjectService` | Deliverable checklist item added via `POST /projects/{projectId}/deliverables` | Appends checklist item & recalculates Dashboard Pending Deliverables KPI |
| `project.deliverable.toggled` | Stage 1 | `ProjectService` | Deliverable checkbox toggled | Recalculates project completion percentage & Dashboard Pending Deliverables KPI |
| `project.deliverable.deleted` | Stage 2 | `ProjectService` | Deliverable row removed from project checklist | Removes checklist item & recalculates Dashboard Pending Deliverables KPI |
| `invoice.record.created` | Stage 1 | `InvoiceService` | New invoice saved (`Draft` or `Unpaid`) | Refreshes Invoice grid & Dashboard Unpaid Balance KPI |
| `invoice.record.updated` | Stage 1 | `InvoiceService` | Existing `Draft` invoice updated via `PUT /invoices/{invoiceId}` (may also emit `invoice.status.issued` if submitted as `Unpaid`) | Refreshes Invoice grid, Invoice detail & Dashboard Unpaid Balance KPI |
| `invoice.status.issued` | Stage 1 | `InvoiceService` | `Draft` invoice transitioned to `Unpaid` (or `Overdue` if `today > dueDate`) | Refreshes Invoice status badge & Dashboard Unpaid Balance KPI |
| `invoice.status.voided` | Stage 2 | `InvoiceService` | `Draft`, `Unpaid`, or `Overdue` invoice (zero payments: `amountPaid == 0.00`) voided | Marks invoice `Void`, clears overdue flag, recalculates Dashboard Unpaid Total & Client Summary |
| `invoice.status.overdue_detected` | Stage 1 | `InvoiceService` | Startup or midnight/on-demand `RefreshOverdueStatuses()` detects `today > dueDate` on `Unpaid`/`Partial` invoice | Highlights overdue rows ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) & updates Overdue KPI card (deduplicated per `(invoiceId, localDate)` via `Invoices.LastOverdueAlertDate`) |
| `invoice.payment.recorded` | Stage 1 | `InvoiceService` | Partial or full payment logged (C# `decimal` `MidpointRounding.AwayFromZero`) | Recalculates invoice balance, status, and Dashboard Unpaid Total |
| `invoice.status.paid_in_full` | Stage 1 | `InvoiceService` | `remainingBalance == 0.00` | Marks invoice `Paid`, clears overdue badge, notifies Dashboard |
| `invoice.pdf.exported` | Stage 1 | `PdfExportService` | QuestPDF finishes writing monochrome A4 `.pdf` ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) | Shows "Open PDF" / "Open Folder" action prompt |
| `report.revenue_csv.exported` | Stage 3 | `ReportExportService` | Date-range revenue CSV finishes writing | Shows "Open CSV" / "Open Folder" action prompt |

## `IEventBus` (`InMemoryEventBus`) Semantics & Thread-Safety Rules

1. **Post-Commit Synchronous FIFO Ordering:** Services publish domain events strictly *after* the enclosing `SqliteTransaction` commits cleanly. `InMemoryEventBus` dispatches handlers synchronously in FIFO publish and subscription registration order; uncommitted or rolled-back writes must never emit domain mutation events.
2. **Exception Isolation via `AppLogger`:** If a subscriber handler throws, `InMemoryEventBus` catches the exception, logs it to `%LocalAppData%\StudioBench\app.log` via `AppLogger`, and continues dispatching remaining subscribers without rolling back committed SQLite state. Failures inside `system.error.logged` handlers must not re-emit `system.error.logged` recursively.
3. **Deduplication & Suppression Rules:**
   - `invoice.status.overdue_detected` is deduplicated per `(invoiceId, localDate)` within a calendar day by persisting `Invoices.LastOverdueAlertDate`, so repeated app launches or on-demand `RefreshOverdueStatuses()` scans emit at most once per invoice per local calendar date.
   - `system.first_launch.verified` is emitted only when `passed == true` (suppressed on failed self-checks).
   - `system.migration.applied` is emitted only when `pendingCount > 0` and migrations commit (suppressed on idempotent `pendingCount == 0` no-ops).
4. **WinForms Thread-Safety & Cleanup:** Every subscribed `Form` or `UserControl` must marshal UI updates via `InvokeRequired` / `BeginInvoke` and dispose its `IDisposable` subscriptions inside `OnHandleDestroyed` / `Dispose`.

## Explicit Event Payload Schemas (All 32 Events)

Every `payload` below sits inside the `DomainEventEnvelopeStage4` object defined in [[Contracts/Stage 4/events_schema_stage_4|events_schema_stage_4.md]].

### System & Maintenance Events (`8`)
- **`system.database.initialized`**:
  - `databasePath` (`string`, required): Active `studio.db` path.
  - `schemaVersion` (`integer >= 1`, required): SQLite `PRAGMA user_version`.
  - `tableCount` (`integer >= 0`, required): Verified table count in SQLite (`8` when initialized: `7` core + `SchemaMigrations`).
  - `isFirstLaunch` (`boolean`, required): `true` if `studio.db` was created on this launch.
  - `foreignKeysEnabled` (`boolean`, required): `true` when `PRAGMA foreign_keys = ON;` is verified.
- **`system.first_launch.verified`**:
  - `databasePath` (`string`, required): Active `studio.db` path.
  - `tableCount` (`integer == 8`, required): Verified SQLite table count (`8`: `7` core + `SchemaMigrations`).
  - `studioProfileSeeded` (`boolean`, required): `true` when `StudioProfile (Id = 1)` exists.
  - `foreignKeysEnabled` (`boolean`, optional): Whether `PRAGMA foreign_keys = ON;` passed.
  - `integrityCheckOk` (`boolean`, optional): Whether `PRAGMA integrity_check == ok` passed.
- **`system.diagnostics.exported`**:
  - `outputPath` (`string`, required): Written `.txt`, `.log`, or `.zip` bundle path.
  - `bytesWritten` (`integer >= 0`, required): Export file size in bytes.
  - `includesAppLog` (`boolean`, required): Whether redacted `app.log` lines (username segments stripped) were included.
  - `schemaVersion` (`integer >= 1`, required): Current SQLite `PRAGMA user_version`.
  - `format` (`"txt" | "log" | "zip"`, optional): Output diagnostics format.
- **`system.error.logged`**:
  - `logPath` (`string`, required): Local `app.log` file path.
  - `operation` (`string`, required): Failing C# service/handler operation name.
  - `message` (`string`, required): Sanitized runtime/I/O error summary.
  - `exceptionType` (`string`, required): CLR exception type name.
  - `errorCode` (`string | null`, optional): Standardized error code if applicable (e.g., `ERR_STORAGE_IO`).
- **`system.migration.applied`**:
  - `fromVersion` (`integer >= 0`, required): SQLite `PRAGMA user_version` before migration.
  - `toVersion` (`integer >= 1`, required): SQLite `PRAGMA user_version` after migration.
  - `preMigrationBackupPath` (`string`, required): Path to automatic online backup `%LocalAppData%\StudioBench\backups\pre-v{target}.db`.
- **`system.migration.failed`**:
  - `fromVersion` (`integer >= 0`, required): SQLite `PRAGMA user_version` preserved after rollback.
  - `targetVersion` (`integer >= 1`, required): Target migration version that failed.
  - `failedMigrationName` (`string`, required): Migration script identifier (e.g., `003_AddClientTaxColumn`).
  - `preMigrationBackupPath` (`string`, required): Intact pre-migration `.db` backup path.
  - `rolledBack` (`boolean`, required): `true` when transaction rollback completed cleanly.
  - `errorMessage` (`string`, required): Sanitized SQLite/migration failure message.
- **`system.demo_data.seeded`**:
  - `clientsSeeded` (`integer >= 0`, required): Count of sample clients inserted.
  - `projectsSeeded` (`integer >= 0`, required): Count of sample projects inserted.
  - `invoicesSeeded` (`integer >= 0`, required): Count of sample invoices inserted.
  - `paymentsSeeded` (`integer >= 0`, required): Count of sample payments inserted.
- **`system.demo_data.cleared`**:
  - `clientsDeleted` (`integer >= 0`, required): Count of deleted client records.
  - `projectsDeleted` (`integer >= 0`, required): Count of deleted project records.
  - `invoicesDeleted` (`integer >= 0`, required): Count of deleted invoice records.
  - `paymentsDeleted` (`integer >= 0`, required): Count of deleted payment records.
  - `studioProfilePreserved` (`boolean`, optional): `true` confirming `SchemaMigrations` and singleton `StudioProfile (Id = 1)` were preserved.

### Studio Events (`3`)
- **`studio.profile.updated`**:
  - `studioName` (`string`, required): Updated studio name.
  - `ownerName` (`string`, required): Updated freelancer/owner name (`2..100` chars).
  - `currencySymbol` (`string`, required): Active currency symbol (default `"₱"`).
  - `logoPath` (`string | null`, optional): Updated local `.png`/`.jpg`/`.jpeg` logo path or `null`.
- **`studio.backup.created`**:
  - `destinationPath` (`string`, required): Written `.db`/`.sqlite` backup path.
  - `bytesWritten` (`integer >= 0`, required): Backup file size in bytes.
  - `tableCount` (`integer >= 8`, optional): Table count verified in the exported backup (`8` total: `7` core + `SchemaMigrations`).
- **`studio.database.restored`**:
  - `sourceBackupPath` (`string`, required): Restored backup file path.
  - `restoredTableCount` (`integer >= 8`, required): Verified table count from restored database (`8` total: `7` core + `SchemaMigrations`).
  - `schemaVersion` (`integer >= 1`, optional): Restored SQLite `PRAGMA user_version` after compatibility check/migration.

### Client Events (`4`)
- **`client.record.created`**:
  - `clientId` (`integer`, required): Created client ID.
  - `fullName` (`string`, required): Trimmed client full name.
  - `companyName` (`string | null`, optional): Optional company name.
- **`client.record.updated`**:
  - `clientId` (`integer`, required): Updated client ID.
  - `fullName` (`string`, required): Updated client full name.
  - `companyName` (`string | null`, optional): Updated company name.
- **`client.record.archived`**:
  - `clientId` (`integer`, required): Archived client ID.
  - `fullName` (`string`, required): Client full name.
  - `isArchived` (`boolean`, required): Always `true`.
- **`client.record.unarchived`**:
  - `clientId` (`integer`, required): Unarchived client ID.
  - `fullName` (`string`, required): Client full name.
  - `isArchived` (`boolean`, required): Always `false`.

### Project & Deliverable Events (`8`)
- **`project.record.created`**:
  - `projectId` (`integer`, required): Created project ID.
  - `clientId` (`integer`, required): Owning client ID.
  - `title` (`string`, required): Project title.
  - `status` (`string`, required): Initial status (`Lead | InProgress | ForReview | Completed | Archived`).
  - `maxRevisions` (`integer 0..99`, required): Configured included revision cap.
  - `category` (`string | null`, optional): Optional project category.
  - `dueDate` (`string | null`, optional): Optional project due date (`YYYY-MM-DD`).
- **`project.record.updated`**:
  - `projectId` (`integer`, required): Updated project ID.
  - `clientId` (`integer`, required): Owning client ID.
  - `title` (`string`, required): Updated project title.
  - `status` (`string`, required): Preserved project status (`Lead | InProgress | ForReview | Completed | Archived`).
  - `maxRevisions` (`integer 0..99`, required): Configured included revision cap.
  - `agreedRate` (`number >= 0`, optional): Agreed project rate rounded to 2 decimal places (`MidpointRounding.AwayFromZero`).
  - `dueDate` (`string | null`, optional): Optional project due date (`YYYY-MM-DD`).
- **`project.status.changed`**:
  - `projectId` (`integer`, required): Updated project ID.
  - `previousStatus` (`string`, required): Status before transition.
  - `newStatus` (`string`, required): Status after transition.
  - `projectTitle` (`string`, optional): Project title.
- **`project.revision.logged`**:
  - `projectId` (`integer`, required): Project ID.
  - `revisionsUsed` (`integer >= 1`, required): Post-increment revision count.
  - `maxRevisions` (`integer 0..99`, required): Configured included revision cap.
  - `isOverLimit` (`boolean`, required): `true` when post-increment `revisionsUsed > maxRevisions`.
  - `projectTitle` (`string`, optional): Project title.
- **`project.revision.limit_exceeded`**:
  - `projectId` (`integer`, required): Project ID.
  - `projectTitle` (`string`, required): Project title.
  - `clientId` (`integer`, required): Owning client ID.
  - `revisionsUsed` (`integer > maxRevisions`, required): Post-increment revision count.
  - `maxRevisions` (`integer 0..99`, required): Configured included revision cap.
- **`project.deliverable.created`**:
  - `deliverableId` (`integer`, required): Created deliverable ID.
  - `projectId` (`integer`, required): Parent project ID.
  - `title` (`string`, required): Deliverable title (`2..150` chars).
  - `isCompleted` (`boolean`, required): Initial completion state (`false`).
- **`project.deliverable.toggled`**:
  - `deliverableId` (`integer`, required): Deliverable ID.
  - `projectId` (`integer`, required): Parent project ID.
  - `isCompleted` (`boolean`, required): New completion state.
  - `title` (`string`, optional): Deliverable title.
- **`project.deliverable.deleted`**:
  - `deliverableId` (`integer`, required): Deleted deliverable ID.
  - `projectId` (`integer`, required): Parent project ID.
  - `title` (`string`, required): Deleted deliverable title.

### Invoice, Payment & Report Events (`9`)
- **`invoice.record.created`**:
  - `invoiceId` (`integer`, required): Created invoice ID.
  - `invoiceNumber` (`string`, required): Generated `INV-YYYY-NNN` identifier.
  - `clientId` (`integer`, required): Billed client ID (`IsArchived = false`).
  - `status` (`Draft | Unpaid | Overdue`, required): Initial invoice status.
  - `totalAmount` (`number >= 0`, required): Sum of line totals rounded to 2 decimal places (`MidpointRounding.AwayFromZero`).
  - `dueDate` (`string`, required): Invoice due date (`YYYY-MM-DD`).
  - `projectId` (`integer | null`, optional): Optional linked project ID.
- **`invoice.record.updated`**:
  - `invoiceId` (`integer`, required): Updated `Draft` invoice ID.
  - `invoiceNumber` (`string`, required): Preserved `INV-YYYY-NNN` identifier.
  - `clientId` (`integer`, required): Billed active client ID (`IsArchived = false`).
  - `status` (`Draft | Unpaid | Overdue`, required): Resulting status (`invoice.status.issued` also emitted if transitioned to `Unpaid`/`Overdue`).
  - `totalAmount` (`number >= 0`, required): Recalculated sum of line totals (`MidpointRounding.AwayFromZero`).
  - `dueDate` (`string`, required): Invoice due date (`YYYY-MM-DD`).
  - `projectId` (`integer | null`, optional): Optional linked project ID.
- **`invoice.status.issued`**:
  - `invoiceId` (`integer`, required): Issued invoice ID.
  - `invoiceNumber` (`string`, required): Invoice number.
  - `previousStatus` (`"Draft"`, required): Always `"Draft"`.
  - `newStatus` (`"Unpaid" | "Overdue"`, required): Resulting status after issuance.
  - `totalAmount` (`number > 0`, required): Issued invoice total amount.
  - `dueDate` (`string`, optional): Invoice due date (`YYYY-MM-DD`).
- **`invoice.status.voided`**:
  - `invoiceId` (`integer`, required): Voided invoice ID.
  - `invoiceNumber` (`string`, required): Invoice number.
  - `previousStatus` (`"Draft" | "Unpaid" | "Overdue"`, required): Prior invoice status.
  - `newStatus` (`"Void"`, required): Always `"Void"`.
  - `reason` (`string | null`, optional): Optional void reason (max 200 chars, persisted on `Invoice.voidReason`).
- **`invoice.status.overdue_detected`**:
  - `invoiceId` (`integer`, required): Overdue invoice ID.
  - `invoiceNumber` (`string`, required): Invoice number.
  - `clientId` (`integer`, required): Client ID.
  - `dueDate` (`string`, required): ISO date (`YYYY-MM-DD`) past `today`.
  - `remainingBalance` (`number > 0`, required): Unpaid remaining balance.
  - `status` (`"Overdue" | "Partial"`, optional): Invoice status when overdue was detected.
  - `detectedOnDate` (`string`, optional): Local calendar date (`YYYY-MM-DD`) recorded in `Invoices.LastOverdueAlertDate`.
- **`invoice.payment.recorded`**:
  - `paymentId` (`integer`, required): Newly recorded payment ID.
  - `invoiceId` (`integer`, required): Target invoice ID.
  - `invoiceNumber` (`string`, required): Target invoice number.
  - `amountPaid` (`number > 0`, required): Payment amount recorded in this transaction.
  - `remainingBalance` (`number >= 0`, required): Post-payment remaining invoice balance.
  - `newStatus` (`"Partial" | "Paid"`, required): Resulting invoice status.
  - `isOverdue` (`boolean`, required): Post-payment overdue flag (`false` when `"Paid"`).
  - `paymentMethod` (`Cash | BankTransfer | EWallet | Check | Other`, required): Payment method used.
  - `referenceNo` (`string | null`, optional): Optional payment reference number.
  - `paymentDate` (`string`, optional): Payment date (`YYYY-MM-DD`).
  - `totalAmountPaid` (`number`, optional): Cumulative amount paid on the invoice.
- **`invoice.status.paid_in_full`**:
  - `invoiceId` (`integer`, required): Fully paid invoice ID.
  - `invoiceNumber` (`string`, required): Invoice number.
  - `totalAmount` (`number > 0`, required): Total invoice amount settled.
  - `paidAtDate` (`string`, required): Payment date (`YYYY-MM-DD`) that brought `remainingBalance` to `0.00`.
  - `clientId` (`integer`, optional): Billed client ID.
- **`invoice.pdf.exported`**:
  - `invoiceId` (`integer`, required): Exported invoice ID.
  - `invoiceNumber` (`string`, required): Invoice number.
  - `outputPath` (`string`, required): Written `.pdf` file path.
  - `bytesWritten` (`integer >= 0`, required): PDF file size in bytes.
- **`report.revenue_csv.exported`**:
  - `outputPath` (`string`, required): Written `.csv` file path.
  - `fromDate` (`string`, required): Inclusive start `IssueDate` (`YYYY-MM-DD`).
  - `toDate` (`string`, required): Inclusive end `IssueDate` (`YYYY-MM-DD`).
  - `rowCount` (`integer >= 1`, required): Count of exported invoice rows (`Draft` always excluded; `Void` excluded unless `includeVoided == true`).
  - `totalCollected` (`number >= 0`, required): Decimal-summed `AmountPaid` across exported rows.
  - `includeVoided` (`boolean`, optional): Whether `Void` invoices were included.


## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream Stage 3:** [[Contracts/Stage 3/events_stage_3|events_stage_3.md]]
- **Peer Stage 4:** [[Contracts/Stage 4/contracts_stage_4|contracts_stage_4.md]], [[Contracts/Stage 4/events_schema_stage_4|events_schema_stage_4.md]], [[Contracts/Stage 4/examples_stage_4|examples_stage_4.md]], [[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]], [[Contracts/Stage 4/validation_requirements_stage_4|validation_requirements_stage_4.md]], [[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]], [[Contracts/Stage 4/handoff_stage_4|handoff_stage_4.md]]
- **Docs:** [[Docs/prd|prd.md]], [[Docs/trd|trd.md]], [[Docs/database_schema|database_schema.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Original Archive:** [[Original/Contracts/Stage 4/events_stage_4|Original Pre-Reconciliation Snapshot]]
