# Domain Events Catalog — Stage 2 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE2-EVENTS` |
| **Contract Version** | `1.0.3-stage2` |
| **Extends** | `STAGE1-EVENTS` (`1.0.3-stage1`) |
| **Working Project** | `StudioBench` |
| **Design System Reference** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] (WinForms UI updates & QuestPDF branding) |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

All 25 internal events below conform to the envelope defined in [[Contracts/Stage 2/events_schema_stage_2|events_schema_stage_2.md]] (`schemaVersion: "2.0"`, string constant distinct from SQLite `PRAGMA user_version` integer) and are published over the local in-process C# `IEventBus` (implemented by `InMemoryEventBus`).

## Naming Convention
`<domain>.<entity>.<action>` in lowercase `snake_case`.

## Canonical Event Catalog (25 Events: 21 Stage 1 + 4 Stage 2)

| Event Type | Stage | Producer | Trigger Condition | Primary Subscribers / UI Effects |
| :--- | :--- | :--- | :--- | :--- |
| `system.database.initialized` | Stage 1 | `DatabaseInitializer` | App startup completes SQLite check/seed (`8` tables = `7` core + `SchemaMigrations`, `'001_InitialSchema'`) | `MainShellForm` enables navigation & loads `DashboardView` |
| `system.error.logged` | **Stage 2** | `AppLogger` | Unexpected I/O or runtime error written to `app.log` | Optional monochrome status-bar warning indicator in `MainShellForm` |
| `studio.profile.updated` | Stage 1 | `StudioService` | Freelancer saves Studio Settings | Updates sidebar studio title/logo and QuestPDF A4 header defaults (per [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) |
| `studio.backup.created` | Stage 1 | `StudioService` | Local `.db` backup finishes | Shows confirmation banner/toast with destination path |
| `studio.database.restored` | **Stage 2** | `StudioService` | Valid `.db`/`.sqlite` backup passes staging checks and restores over active database | Forces full reload of all 5 views (`DashboardView`, `ClientsView`, `ProjectsView`, `InvoicesView`, `SettingsView`) & sidebar branding |
| `client.record.created` | Stage 1 | `ClientService` | New client saved | Refreshes `ClientsView` grid & Project/Invoice client dropdowns |
| `client.record.updated` | Stage 1 | `ClientService` | Existing client edited | Refreshes Client detail drawer & grids |
| `client.record.archived` | Stage 1 | `ClientService` | Client soft-archived | Removes from active client selectors; retains historical views |
| `client.record.unarchived` | Stage 1 | `ClientService` | Archived client restored (`POST /clients/{clientId}/unarchive`) | Restores client into active Project/Invoice selectors & refreshes `ClientsView` |
| `project.record.created` | Stage 1 | `ProjectService` | New project created | Updates Dashboard Active Projects KPI, Client `activeProjectsCount`, & `ProjectsView` grid |
| `project.record.updated` | Stage 1 | `ProjectService` | Existing project edited (`PUT /projects/{projectId}`) | Refreshes Project detail view, Client `activeProjectsCount`, & Dashboard KPIs/Deadlines |
| `project.status.changed` | Stage 1 | `ProjectService` | Project status transitions | Updates Dashboard KPIs, Client `activeProjectsCount`, & status filters |
| `project.revision.logged` | Stage 1 | `ProjectService` | `revisionsUsed` incremented (allowed even when pre-increment `revisionsUsed >= maxRevisions`) | Updates project card counter (`Used / Max`) |
| `project.revision.limit_exceeded` | Stage 1 | `ProjectService` | Post-increment `revisionsUsed > maxRevisions` | Triggers monochrome 2px-bordered warning pill/dialog on `ProjectsView` detail ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) |
| `project.deliverable.created` | Stage 1 | `ProjectService` | New deliverable item added (`POST /projects/{projectId}/deliverables`) | Appends checklist item & increments Dashboard Pending Deliverables KPI |
| `project.deliverable.toggled` | Stage 1 | `ProjectService` | Deliverable checkbox toggled | Recalculates project completion percentage & Dashboard Pending Deliverables KPI |
| `project.deliverable.deleted` | **Stage 2** | `ProjectService` | Deliverable row removed from project checklist | Removes checklist item & recalculates Dashboard Pending Deliverables KPI |
| `invoice.record.created` | Stage 1 | `InvoiceService` | New invoice saved (`Draft` or `Unpaid`; evaluates `Overdue` if `Unpaid` and `today > dueDate`) | Refreshes `InvoicesView` grid & Dashboard Unpaid Balance KPI |
| `invoice.record.updated` | Stage 1 | `InvoiceService` | `Draft` invoice updated via `PUT /invoices/{invoiceId}` (followed by `invoice.status.issued` if status becomes `Unpaid`) | Refreshes `InvoicesView` row/totals & Dashboard KPIs if issued |
| `invoice.status.issued` | Stage 1 | `InvoiceService` | `Draft` invoice transitioned to `Unpaid` (or `Overdue` if `today > dueDate`) | Refreshes Invoice status pill & Dashboard Unpaid Balance KPI |
| `invoice.status.voided` | **Stage 2** | `InvoiceService` | `Draft`, `Unpaid`, or `Overdue` invoice with zero logged payments (`amountPaid == 0.00`) voided | Marks invoice `Void`, clears `isOverdue` flag, recalculates Dashboard Unpaid Total & Overdue KPI, and refreshes `ClientFinancialSummary` |
| `invoice.status.overdue_detected` | Stage 1 | `InvoiceService` | `RefreshOverdueStatuses()` detects `today > dueDate` on `Unpaid`/`Partial` invoice (`Unpaid -> Overdue`; `Partial` remains `Partial` with `isOverdue = true`; max once per `(invoiceId, localDate)` via `Invoices.LastOverdueAlertDate`) | Highlights overdue rows & updates Overdue KPI card |
| `invoice.payment.recorded` | Stage 1 | `InvoiceService` | Partial or full payment logged | Recalculates invoice balance, status, and Dashboard Unpaid Total |
| `invoice.status.paid_in_full` | Stage 1 | `InvoiceService` | `remainingBalance == 0.00` | Marks invoice `Paid`, clears `isOverdue` badge, notifies Dashboard |
| `invoice.pdf.exported` | Stage 1 | `PdfExportService` | QuestPDF finishes writing A4 `.pdf` (per [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) | Shows "Open PDF" / "Open Folder" action prompt |

## Event Payload Schemas (All 25 Events)

All monetary payload fields use C# `decimal` rounded to 2 decimal places (`MidpointRounding.AwayFromZero`), dates use `YYYY-MM-DD`, and string lengths match [[Contracts/Stage 2/openapi_stage_2|openapi_stage_2.md]].

### System & Studio Events

1. **`system.database.initialized`** (`DatabaseInitializer`)
   - `databasePath` (`string`, required): Active (or diagnostics-redacted) `%LocalAppData%\StudioBench\studio.db` path.
   - `schemaVersion` (`integer`, required, `>= 1`): SQLite `PRAGMA user_version`.
   - `tableCount` (`integer`, required, `== 8`): Verified total SQLite table count (`7` core domain tables + `SchemaMigrations`).
   - `isFirstLaunch` (`boolean`, required): `true` if `Data/schema.sql` initialized a new database on launch.
   - `foreignKeysEnabled` (`boolean`, required): Result of `PRAGMA foreign_keys;`.

2. **`system.error.logged`** (`AppLogger` — **Stage 2**)
   - `logPath` (`string`, required): Local path to `app.log`.
   - `operation` (`string`, required): Service or UI operation name where the error occurred.
   - `message` (`string`, required): Sanitized error message written to `app.log`.
   - `exceptionType` (`string`, required): CLR exception short name (e.g., `SqliteException`, `IOException`).
   - `errorCode` (`string | null`, optional): Canonical `ERR_*` code if mapped, otherwise `null`.

3. **`studio.profile.updated`** (`StudioService`)
   - `studioName` (`string`, required)
   - `ownerName` (`string`, required)
   - `currencySymbol` (`string`, required)
   - `logoPath` (`string | null`, optional)
   - `isConfigured` (`boolean`, optional, `true` after `PUT /studio/profile`)

4. **`studio.backup.created`** (`StudioService`)
   - `destinationPath` (`string`, required): Output `.db`/`.sqlite` backup path.
   - `bytesWritten` (`integer`, required, `>= 0`): Backup file size in bytes.
   - `tableCount` (`integer`, optional, `>= 8`): Table count in exported backup (`8`).

5. **`studio.database.restored`** (`StudioService` — **Stage 2**)
   - `sourceBackupPath` (`string`, required): Validated `.db`/`.sqlite` source backup path.
   - `restoredTableCount` (`integer`, required, `>= 8`): Confirmed table count restored (`8`).
   - `schemaVersion` (`integer`, optional, `>= 1`): Active SQLite `PRAGMA user_version` after restore.

### Client Events

6. **`client.record.created`** (`ClientService`)
   - `clientId` (`integer`, required)
   - `fullName` (`string`, required)
   - `companyName` (`string | null`, optional)

7. **`client.record.updated`** (`ClientService`)
   - `clientId` (`integer`, required)
   - `fullName` (`string`, required)
   - `companyName` (`string | null`, optional)

8. **`client.record.archived`** (`ClientService`)
   - `clientId` (`integer`, required)
   - `fullName` (`string`, required)
   - `isArchived` (`boolean`, required, `true`)

9. **`client.record.unarchived`** (`ClientService`)
   - `clientId` (`integer`, required)
   - `fullName` (`string`, required)
   - `isArchived` (`boolean`, required, `false`)

### Project & Deliverable Events

10. **`project.record.created`** (`ProjectService`)
    - `projectId` (`integer`, required)
    - `clientId` (`integer`, required)
    - `title` (`string`, required)
    - `status` (`string`, required): `Lead | InProgress | ForReview | Completed | Archived`
    - `maxRevisions` (`integer`, required, `0..99`)
    - `category` (`string | null`, optional)
    - `dueDate` (`string | null`, optional, `YYYY-MM-DD`)

11. **`project.record.updated`** (`ProjectService`)
    - `projectId` (`integer`, required)
    - `clientId` (`integer`, required)
    - `title` (`string`, required)
    - `status` (`string`, required): `Lead | InProgress | ForReview | Completed | Archived`
    - `maxRevisions` (`integer`, required, `0..99`)
    - `category` (`string | null`, optional)
    - `dueDate` (`string | null`, optional, `YYYY-MM-DD`)

12. **`project.status.changed`** (`ProjectService`)
    - `projectId` (`integer`, required)
    - `previousStatus` (`string`, required): `Lead | InProgress | ForReview | Completed | Archived`
    - `newStatus` (`string`, required): `Lead | InProgress | ForReview | Completed | Archived`
    - `projectTitle` (`string`, optional)

13. **`project.revision.logged`** (`ProjectService`)
    - `projectId` (`integer`, required)
    - `revisionsUsed` (`integer`, required, `>= 1`)
    - `maxRevisions` (`integer`, required, `0..99`)
    - `isOverLimit` (`boolean`, required): `true` when post-increment `revisionsUsed > maxRevisions`.
    - `projectTitle` (`string`, optional)

14. **`project.revision.limit_exceeded`** (`ProjectService`)
    - `projectId` (`integer`, required)
    - `projectTitle` (`string`, required)
    - `clientId` (`integer`, required)
    - `revisionsUsed` (`integer`, required, strictly `> maxRevisions`)
    - `maxRevisions` (`integer`, required, `0..99`)

15. **`project.deliverable.created`** (`ProjectService`)
    - `deliverableId` (`integer`, required)
    - `projectId` (`integer`, required)
    - `title` (`string`, required)
    - `isCompleted` (`boolean`, required, `false`)

16. **`project.deliverable.toggled`** (`ProjectService`)
    - `deliverableId` (`integer`, required)
    - `projectId` (`integer`, required)
    - `isCompleted` (`boolean`, required)
    - `title` (`string`, optional)

17. **`project.deliverable.deleted`** (`ProjectService` — **Stage 2**)
    - `deliverableId` (`integer`, required)
    - `projectId` (`integer`, required)
    - `title` (`string`, required)

### Invoice, Payment & PDF Events

18. **`invoice.record.created`** (`InvoiceService`)
    - `invoiceId` (`integer`, required)
    - `invoiceNumber` (`string`, required, `^INV-\d{4}-\d{3,}$`)
    - `clientId` (`integer`, required)
    - `status` (`string`, required): `Draft | Unpaid | Overdue`
    - `totalAmount` (`number`, required, `>= 0`)
    - `dueDate` (`string`, required, `YYYY-MM-DD`)
    - `projectId` (`integer | null`, optional)

19. **`invoice.record.updated`** (`InvoiceService`)
    - `invoiceId` (`integer`, required)
    - `invoiceNumber` (`string`, required, `^INV-\d{4}-\d{3,}$`)
    - `clientId` (`integer`, required)
    - `status` (`string`, required): `Draft | Unpaid | Overdue`
    - `totalAmount` (`number`, required, `>= 0`)
    - `dueDate` (`string`, required, `YYYY-MM-DD`)
    - `projectId` (`integer | null`, optional)

20. **`invoice.status.issued`** (`InvoiceService`)
    - `invoiceId` (`integer`, required)
    - `invoiceNumber` (`string`, required)
    - `previousStatus` (`string`, required, `"Draft"`)
    - `newStatus` (`string`, required): `Unpaid | Overdue`
    - `totalAmount` (`number`, required, `> 0`)
    - `dueDate` (`string`, optional, `YYYY-MM-DD`)

21. **`invoice.status.voided`** (`InvoiceService` — **Stage 2**)
    - `invoiceId` (`integer`, required)
    - `invoiceNumber` (`string`, required)
    - `previousStatus` (`string`, required): `Draft | Unpaid | Overdue`
    - `newStatus` (`string`, required, `"Void"`)
    - `reason` (`string | null`, optional, max 200 chars; persisted on `Invoice.voidReason`)

22. **`invoice.status.overdue_detected`** (`InvoiceService`)
    - `invoiceId` (`integer`, required)
    - `invoiceNumber` (`string`, required)
    - `clientId` (`integer`, required)
    - `dueDate` (`string`, required, `YYYY-MM-DD`)
    - `remainingBalance` (`number`, required, `> 0`)
    - `status` (`string`, optional): `Overdue | Partial`
    - `detectedOnDate` (`string`, optional, `YYYY-MM-DD`)

23. **`invoice.payment.recorded`** (`InvoiceService`)
    - `paymentId` (`integer`, required)
    - `invoiceId` (`integer`, required)
    - `invoiceNumber` (`string`, required)
    - `amountPaid` (`number`, required, `> 0`)
    - `remainingBalance` (`number`, required, `>= 0`)
    - `newStatus` (`string`, required): `Partial | Paid`
    - `isOverdue` (`boolean`, required)
    - `paymentMethod` (`string`, required): `Cash | BankTransfer | EWallet | Check | Other`
    - `referenceNo` (`string | null`, optional)
    - `paymentDate` (`string`, optional, `YYYY-MM-DD`)
    - `totalAmountPaid` (`number`, optional, `> 0`)

24. **`invoice.status.paid_in_full`** (`InvoiceService`)
    - `invoiceId` (`integer`, required)
    - `invoiceNumber` (`string`, required)
    - `totalAmount` (`number`, required, `> 0`)
    - `paidAtDate` (`string`, required, `YYYY-MM-DD`)
    - `clientId` (`integer`, optional)

25. **`invoice.pdf.exported`** (`PdfExportService`)
    - `invoiceId` (`integer`, required)
    - `invoiceNumber` (`string`, required)
    - `outputPath` (`string`, required): Destination `.pdf` file path.
    - `bytesWritten` (`integer`, required, `>= 0`): Exported PDF file size in bytes.

## `IEventBus` (`InMemoryEventBus`) Semantics & WinForms Thread Safety
- **Synchronous Post-Commit FIFO Ordering:** Services stage events during a write operation and publish them via `IEventBus` (`InMemoryEventBus`) **only after** the SQLite transaction commits successfully, preserving strict FIFO emission order (e.g., `invoice.record.updated` precedes `invoice.status.issued`; `invoice.payment.recorded` precedes `invoice.status.paid_in_full`; `project.revision.logged` precedes `project.revision.limit_exceeded`).
- **Exception Isolation:** `InMemoryEventBus` invokes each matching subscriber inside an isolated `try/catch`. Subscriber failures are recorded via `AppLogger` without rolling back the committed database transaction or preventing subsequent subscribers from running (and `AppLogger` suppresses recursive re-publication if a `system.error.logged` handler itself throws).
- **Per-Invoice/Day Overdue Deduplication (`RefreshOverdueStatuses()` & `Invoices.LastOverdueAlertDate`):** `IInvoiceService.RefreshOverdueStatuses()` (invoked on startup, at local midnight/refresh, and before dashboard summaries) transitions past-due `Unpaid` invoices to `Overdue` and flags past-due `Partial` invoices with `isOverdue = true` (retaining `Status = Partial`), emitting `invoice.status.overdue_detected` at most once per `(invoiceId, localDate)` persisted via `Invoices.LastOverdueAlertDate` (`YYYY-MM-DD`) across app restarts.
- **WinForms Thread-Safety & Cleanup Rule:** Every subscribed `Form` or `UserControl` must marshal UI updates via `InvokeRequired` / `BeginInvoke` and dispose its `IDisposable` subscriptions inside `OnHandleDestroyed` / `Dispose`.

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream (Stage 1):** [[Contracts/Stage 1/events|Stage 1 events.md]]
- **Peer (Stage 2):** [[Contracts/Stage 2/contracts_stage_2|contracts_stage_2.md]], [[Contracts/Stage 2/events_schema_stage_2|events_schema_stage_2.md]], [[Contracts/Stage 2/examples_stage_2|examples_stage_2.md]], [[Contracts/Stage 2/openapi_stage_2|openapi_stage_2.md]]
- **Downstream (Stage 3):** [[Contracts/Stage 3/events_stage_3|events_stage_3.md]]
- **Architecture & Design Docs:** [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]], [[Docs/app_flow|app_flow.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]]
- **Original Archive:** [[Original/Contracts/Stage 2/events_stage_2|Original Pre-Reconciliation Snapshot]]
