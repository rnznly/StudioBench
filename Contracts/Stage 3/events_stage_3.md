# Domain Events Catalog — Stage 3 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE3-EVENTS` |
| **Contract Version** | `1.0.2-stage3` |
| **Extends** | `STAGE2-EVENTS` (`1.0.2-stage2`) |
| **Working Project** | `StudioBench` |
| **UI & PDF Design Spec** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

All 24 internal events below conform to the envelope defined in [[Contracts/Stage 3/events_schema_stage_3|events_schema_stage_3.md]] (`schemaVersion: "3.0"`) and are published over the local in-process C# `IEventBus` (implemented by `InMemoryEventBus` in `StudioBench.*`).

> **Note on `schemaVersion`:** `DomainEventEnvelope.schemaVersion` is the string `"3.0"` (event contract envelope version), whereas `SystemHealth.schemaVersion` and `AppVersionInfo.schemaVersion` in [[Contracts/Stage 3/openapi_stage_3|openapi_stage_3.md]] (and `system.database.initialized`, `system.diagnostics.exported`, and `studio.database.restored` payloads below) represent the integer SQLite `PRAGMA user_version`.

## `IEventBus` (`InMemoryEventBus`) Bus Semantics
1. **Synchronous Post-Commit FIFO Ordering:** Services publish events only *after* the underlying `Microsoft.Data.Sqlite` transaction commits (or after disk export completes). `InMemoryEventBus` dispatches each published event synchronously to registered subscribers in FIFO subscription order.
2. **Exception Isolation via `AppLogger`:** If a subscriber throws an exception while handling an event, `InMemoryEventBus` catches the exception, logs it to `app.log` via `AppLogger` (avoiding recursive logging loops if handling `system.error.logged`), and continues dispatching to remaining subscribers without rolling back already-committed SQLite data.
3. **Per-Invoice/Day Deduplication (`invoice.status.overdue_detected`):** `InvoiceService` emits `invoice.status.overdue_detected` at most once per `invoiceId` per local calendar day (`yyyy-MM-dd`) across repeated startup/dashboard refreshes.
4. **WinForms Thread-Safety & Cleanup Rule:** Every subscribed `Form` or `UserControl` must marshal UI updates via `InvokeRequired` / `BeginInvoke` and dispose its `IDisposable` subscriptions inside `OnHandleDestroyed` / `Dispose`.

## Canonical Event Catalog (24 Events: 17 Stage 1 + 4 Stage 2 + 3 Stage 3)

| Event Type | Stage | Producer | Trigger Condition | Primary Subscribers / UI Effects |
| :--- | :--- | :--- | :--- | :--- |
| `system.database.initialized` | Stage 1 | `DatabaseInitializer` | App startup completes SQLite check/seed (`Data/schema.sql`, `PRAGMA foreign_keys = ON`) | `MainShellForm` enables navigation & loads Dashboard |
| `system.first_launch.verified` | **Stage 3** | `DatabaseInitializer` | `POST /system/first-launch/verify` passes all 5 checks (`passed == true`); suppressed when `passed == false` | Updates About/Health status pill to `Verified` (monochrome badge per [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) |
| `system.diagnostics.exported` | **Stage 3** | `AppLogger` | Local diagnostics bundle (`.txt`, `.log`, or `.zip`) written to disk | Displays confirmation toast with bundle path |
| `system.error.logged` | Stage 2 | `AppLogger` | Unexpected I/O or runtime error written to `app.log` | Optional monochrome status-bar warning indicator in `MainShellForm` |
| `studio.profile.updated` | Stage 1 | `StudioService` | Freelancer saves Studio Settings | Updates sidebar studio title/logo and QuestPDF header defaults ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) |
| `studio.backup.created` | Stage 1 | `StudioService` | Local `.db` backup finishes | Shows confirmation toast with destination path |
| `studio.database.restored` | Stage 2 | `StudioService` | Valid `.db` backup passes 7-table + `PRAGMA user_version` check and restores over active DB | Forces full reload of all 5 views & sidebar branding |
| `client.record.created` | Stage 1 | `ClientService` | New client saved | Refreshes Client grid & Project/Invoice client dropdowns |
| `client.record.updated` | Stage 1 | `ClientService` | Existing client edited | Refreshes Client detail view & grids |
| `client.record.archived` | Stage 1 | `ClientService` | Client soft-archived (`IsArchived = 1`) | Removes from active client selectors; retains historical views |
| `project.record.created` | Stage 1 | `ProjectService` | New project created | Updates Dashboard Active Projects KPI & Project grid |
| `project.status.changed` | Stage 1 | `ProjectService` | Project status transitions | Updates Dashboard KPIs & filters |
| `project.revision.logged` | Stage 1 | `ProjectService` | `revisionsUsed` incremented (allowed even when pre-increment `revisionsUsed >= maxRevisions`) | Updates project card counter (`Used / Max`) |
| `project.revision.limit_exceeded` | Stage 1 | `ProjectService` | Post-increment `revisionsUsed > maxRevisions` | Triggers monochrome inverted warning badge/dialog on Project detail view ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) |
| `project.deliverable.toggled` | Stage 1 | `ProjectService` | Deliverable checkbox toggled | Recalculates project completion percentage & Dashboard Pending Deliverables KPI |
| `project.deliverable.deleted` | Stage 2 | `ProjectService` | Deliverable row removed from project checklist | Removes checklist item & recalculates Dashboard Pending Deliverables KPI |
| `invoice.record.created` | Stage 1 | `InvoiceService` | New invoice saved (`Draft` or `Unpaid`) | Refreshes Invoice grid & Dashboard Unpaid Balance KPI |
| `invoice.status.issued` | Stage 1 | `InvoiceService` | `Draft` invoice transitioned to `Unpaid` | Refreshes Invoice status badge & Dashboard Unpaid Balance KPI |
| `invoice.status.voided` | Stage 2 | `InvoiceService` | `Draft`, `Unpaid`, or `Overdue` invoice with zero payments (`amountPaid == 0.00`) voided | Marks invoice `Void`, clears overdue flag, recalculates Dashboard & Client summary totals |
| `invoice.status.overdue_detected` | Stage 1 | `InvoiceService` | Startup/refresh detects `today > dueDate` on `Unpaid`/`Partial` invoice (max once per invoice/day) | Highlights overdue rows & updates Overdue KPI card |
| `invoice.payment.recorded` | Stage 1 | `InvoiceService` | Partial or full payment logged | Recalculates invoice balance, status, and Dashboard Unpaid Total |
| `invoice.status.paid_in_full` | Stage 1 | `InvoiceService` | `remainingBalance == 0.00` | Marks invoice `Paid`, clears overdue badge, notifies Dashboard |
| `invoice.pdf.exported` | Stage 1 | `PdfExportService` | QuestPDF finishes writing A4 branded `.pdf` ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) | Shows "Open PDF" / "Open Folder" action prompt |
| `report.revenue_csv.exported` | **Stage 3** | `ReportExportService` | Date-range revenue CSV finishes writing (`fromDate <= IssueDate <= toDate`, formula-neutralized) | Shows "Open CSV" / "Open Folder" action prompt |

## Explicit Payload Schemas (All 24 Events)

Every `payload` object below is placed in the `DomainEventEnvelope.payload` property defined in [[Contracts/Stage 3/events_schema_stage_3|events_schema_stage_3.md]]. Monetary values use `decimal` rounded with `MidpointRounding.AwayFromZero` to 2 decimal places; dates use `YYYY-MM-DD`.

### System Events (4)

| Event Type | Required Payload Fields | Optional / Nullable Payload Fields | Notes |
| :--- | :--- | :--- | :--- |
| `system.database.initialized` | `databasePath` (`string`), `schemaVersion` (`integer >= 1`, `PRAGMA user_version`), `tableCount` (`integer >= 0`), `isFirstLaunch` (`boolean`), `foreignKeysEnabled` (`boolean`) | — | Emitted once per app startup after `Data/schema.sql` check/seed succeeds |
| `system.first_launch.verified` | `databasePath` (`string`), `tableCount` (`integer == 7`), `studioProfileSeeded` (`boolean`) | `foreignKeysEnabled` (`boolean`), `integrityCheckOk` (`boolean`) | Matches [[Contracts/Stage 3/examples_stage_3\|examples_stage_3.md]] #5; emitted only when `passed == true` |
| `system.diagnostics.exported` | `outputPath` (`string`), `bytesWritten` (`integer >= 0`), `includesAppLog` (`boolean`), `schemaVersion` (`integer >= 0`) | `format` (`"txt" \| "log" \| "zip"`) | Emitted after `IAppDiagnosticsService.ExportDiagnosticsBundle` writes bundle (`schemaVersion` is integer `PRAGMA user_version`) |
| `system.error.logged` | `logPath` (`string`), `operation` (`string`), `message` (`string`), `exceptionType` (`string`) | `errorCode` (`string`, `nullable`) | Emitted when `AppLogger` appends an unexpected error to `app.log` |

### Studio Events (3)

| Event Type | Required Payload Fields | Optional / Nullable Payload Fields | Notes |
| :--- | :--- | :--- | :--- |
| `studio.profile.updated` | `studioName` (`string`), `ownerName` (`string`), `currencySymbol` (`string`) | `logoPath` (`string`, `nullable`) | Reflects updated singleton `StudioProfile` (`Id = 1`) |
| `studio.backup.created` | `destinationPath` (`string`), `bytesWritten` (`integer >= 0`) | `tableCount` (`integer >= 0`) | Emitted after `SQLite` online backup completes |
| `studio.database.restored` | `sourceBackupPath` (`string`), `restoredTableCount` (`integer >= 7`) | `schemaVersion` (`integer >= 1`) | Emitted after backup validation, connection disposal, atomic swap, and reopen |

### Client Events (3)

| Event Type | Required Payload Fields | Optional / Nullable Payload Fields | Notes |
| :--- | :--- | :--- | :--- |
| `client.record.created` | `clientId` (`integer`), `fullName` (`string`) | `companyName` (`string`, `nullable`) | Emitted on `POST /clients` commit |
| `client.record.updated` | `clientId` (`integer`), `fullName` (`string`) | `companyName` (`string`, `nullable`) | Emitted on `PUT /clients/{clientId}` commit |
| `client.record.archived` | `clientId` (`integer`), `fullName` (`string`), `isArchived` (`boolean`, `true`) | — | Soft-archives client; historical records remain intact |

### Project Events (6)

| Event Type | Required Payload Fields | Optional / Nullable Payload Fields | Notes |
| :--- | :--- | :--- | :--- |
| `project.record.created` | `projectId` (`integer`), `clientId` (`integer`), `title` (`string`), `status` (`"Lead" \| "InProgress" \| "ForReview" \| "Completed" \| "Archived"`), `maxRevisions` (`integer 0..99`) | `category` (`string`, `nullable`), `dueDate` (`string (date)`, `nullable`) | Emitted on `POST /projects` commit |
| `project.status.changed` | `projectId` (`integer`), `previousStatus` (`string`), `newStatus` (`"Lead" \| "InProgress" \| "ForReview" \| "Completed" \| "Archived"`) | `projectTitle` (`string`) | Emitted on `PATCH /projects/{projectId}/status` commit |
| `project.revision.logged` | `projectId` (`integer`), `revisionsUsed` (`integer >= 1`), `maxRevisions` (`integer 0..99`), `isOverLimit` (`boolean`) | `projectTitle` (`string`) | Emitted on every `POST /projects/{projectId}/revisions` commit |
| `project.revision.limit_exceeded` | `projectId` (`integer`), `projectTitle` (`string`), `clientId` (`integer`), `revisionsUsed` (`integer > maxRevisions`), `maxRevisions` (`integer 0..99`) | — | Emitted immediately after `project.revision.logged` whenever post-increment `revisionsUsed > maxRevisions` |
| `project.deliverable.toggled` | `deliverableId` (`integer`), `projectId` (`integer`), `isCompleted` (`boolean`) | `title` (`string`) | Emitted on `PATCH /deliverables/{deliverableId}` commit |
| `project.deliverable.deleted` | `deliverableId` (`integer`), `projectId` (`integer`), `title` (`string`) | — | Emitted on `DELETE /deliverables/{deliverableId}` commit |

### Invoice Events (7)

| Event Type | Required Payload Fields | Optional / Nullable Payload Fields | Notes |
| :--- | :--- | :--- | :--- |
| `invoice.record.created` | `invoiceId` (`integer`), `invoiceNumber` (`string`), `clientId` (`integer`), `status` (`"Draft" \| "Unpaid" \| "Overdue"`), `totalAmount` (`number >= 0`), `dueDate` (`string (date)`) | `projectId` (`integer`, `nullable`) | Emitted on `POST /invoices` commit |
| `invoice.status.issued` | `invoiceId` (`integer`), `invoiceNumber` (`string`), `previousStatus` (`"Draft"`), `newStatus` (`"Unpaid" \| "Overdue"`), `totalAmount` (`number > 0`) | `dueDate` (`string (date)`) | Emitted on `POST /invoices/{invoiceId}/issue` commit |
| `invoice.status.voided` | `invoiceId` (`integer`), `invoiceNumber` (`string`), `previousStatus` (`"Draft" \| "Unpaid" \| "Overdue"`), `newStatus` (`"Void"`) | `reason` (`string`, `nullable`, `maxLength: 200`, persisted on `Invoice.voidReason`) | Emitted on `POST /invoices/{invoiceId}/void` commit when `amountPaid == 0.00` |
| `invoice.status.overdue_detected` | `invoiceId` (`integer`), `invoiceNumber` (`string`), `clientId` (`integer`), `dueDate` (`string (date)`), `remainingBalance` (`number > 0`) | `status` (`"Overdue" \| "Partial"`), `detectedOnDate` (`string (date)`) | Deduplicated per `invoiceId` per local calendar day |
| `invoice.payment.recorded` | `paymentId` (`integer`), `invoiceId` (`integer`), `invoiceNumber` (`string`), `amountPaid` (`number > 0`), `remainingBalance` (`number >= 0`), `newStatus` (`"Partial" \| "Paid"`), `isOverdue` (`boolean`), `paymentMethod` (`"Cash" \| "BankTransfer" \| "EWallet" \| "Check" \| "Other"`) | `referenceNo` (`string`, `nullable`), `paymentDate` (`string (date)`), `totalAmountPaid` (`number`) | Emitted on `POST /invoices/{invoiceId}/payments` commit |
| `invoice.status.paid_in_full` | `invoiceId` (`integer`), `invoiceNumber` (`string`), `totalAmount` (`number > 0`), `paidAtDate` (`string (date)`) | `clientId` (`integer`) | Emitted immediately after `invoice.payment.recorded` when `remainingBalance == 0.00` |
| `invoice.pdf.exported` | `invoiceId` (`integer`), `invoiceNumber` (`string`), `outputPath` (`string`), `bytesWritten` (`integer >= 0`) | — | Emitted after QuestPDF writes `.pdf` |

### Report Events (1)

| Event Type | Required Payload Fields | Optional / Nullable Payload Fields | Notes |
| :--- | :--- | :--- | :--- |
| `report.revenue_csv.exported` | `outputPath` (`string`), `fromDate` (`string (date)`), `toDate` (`string (date)`), `rowCount` (`integer >= 1`), `totalCollected` (`number >= 0`) | `includeVoided` (`boolean`) | Matches [[Contracts/Stage 3/examples_stage_3\|examples_stage_3.md]] #6; `totalCollected = SUM(AmountPaid)` across exported rows |

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream Stage 2:** [[Contracts/Stage 2/events_stage_2|Stage 2 Domain Events]]
- **Peer Stage 3:** [[Contracts/Stage 3/events_schema_stage_3|events_schema_stage_3.md]], [[Contracts/Stage 3/examples_stage_3|examples_stage_3.md]], [[Contracts/Stage 3/openapi_stage_3|openapi_stage_3.md]], [[Contracts/Stage 3/validation_requirements_stage_3|validation_requirements_stage_3.md]], [[Contracts/Stage 3/contracts_stage_3|contracts_stage_3.md]]
- **Downstream Stage 4:** [[Contracts/Stage 4/events_stage_4|Stage 4 Domain Events]]
- **Architecture & Design:** [[Docs/trd|trd.md]], [[Docs/backend_architecture|backend_architecture.md]], [[Docs/app_flow|app_flow.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]]
- **Original Archive:** [[Original/Contracts/Stage 3/events_stage_3|Original Pre-Reconciliation Snapshot]]
