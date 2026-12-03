# Domain Events Catalog — Stage 4 (Finalized)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE4-EVENTS` |
| **Contract Version** | `1.0.2-stage4` |
| **Extends** | `STAGE3-EVENTS` (`1.0.2-stage3`) |
| **Status** | Finalized |

All 27 internal events below conform to the envelope defined in `events-schema-stage-4.md` (`schemaVersion: "4.0"`) and are published over the local in-process C# `IEventBus`.

## Canonical Event Catalog (27 Events: 17 Stage 1 + 4 Stage 2 + 3 Stage 3 + 3 Stage 4)

| Event Type | Stage | Producer | Trigger Condition | Primary Subscribers / UI Effects |
| :--- | :--- | :--- | :--- | :--- |
| `system.database.initialized` | Stage 1 | `DatabaseInitializer` | App startup completes SQLite check/seed | MainShell enables navigation & loads Dashboard |
| `system.first_launch.verified` | Stage 3 | `DatabaseInitializer` | First-launch zero-setup self-check passes all 7 tables + seed | Updates About/Health status badge to `Verified` |
| `system.diagnostics.exported` | Stage 3 | `AppLogger` | Local diagnostics bundle written to disk | Displays confirmation toast with bundle path |
| `system.error.logged` | Stage 2 | `AppLogger` | Unexpected I/O or runtime error written to `app.log` | Optional status-bar warning indicator in `MainShellForm` |
| `system.migration.applied` | **Stage 4** | `MigrationService` | Pending SQLite `PRAGMA user_version` migration commits cleanly | Updates About/Health schema version label |
| `system.migration.failed` | **Stage 4** | `MigrationService` | Migration fails and rolls back to automatic pre-migration backup | Alerts user and offers diagnostics export |
| `system.demo_data.seeded` | **Stage 4** | `DemoSeedService` | Sample clients, projects, invoices & payments seeded for demo | Forces full reload of Dashboard and all 4 data views |
| `studio.profile.updated` | Stage 1 | `StudioService` | Freelancer saves Studio Settings | Updates sidebar studio title/logo and PDF header defaults |
| `studio.backup.created` | Stage 1 | `StudioService` | Local `.db` backup finishes | Shows confirmation toast with destination path |
| `studio.database.restored` | Stage 2 | `StudioService` | Valid `.db` backup restored over active database | Forces full reload of all 5 views & sidebar branding |
| `client.record.created` | Stage 1 | `ClientService` | New client saved | Refreshes Client grid & Project/Invoice client dropdowns |
| `client.record.updated` | Stage 1 | `ClientService` | Existing client edited | Refreshes Client detail view & grids |
| `client.record.archived` | Stage 1 | `ClientService` | Client soft-archived | Removes from active client selectors; retains historical views |
| `project.record.created` | Stage 1 | `ProjectService` | New project created | Updates Dashboard Active Projects KPI & Project grid |
| `project.status.changed` | Stage 1 | `ProjectService` | Project status transitions | Updates Dashboard KPIs & filters |
| `project.revision.logged` | Stage 1 | `ProjectService` | `revisionsUsed` incremented | Updates project card counter (`Used / Max`) |
| `project.revision.limit_exceeded` | Stage 1 | `ProjectService` | `revisionsUsed > maxRevisions` | Triggers warning badge/dialog on Project detail view |
| `project.deliverable.toggled` | Stage 1 | `ProjectService` | Deliverable checkbox toggled | Recalculates project completion percentage & Dashboard Pending Deliverables KPI |
| `project.deliverable.deleted` | Stage 2 | `ProjectService` | Deliverable row removed from project checklist | Removes checklist item & recalculates Dashboard Pending Deliverables KPI |
| `invoice.record.created` | Stage 1 | `InvoiceService` | New invoice saved (Draft or Unpaid) | Refreshes Invoice grid & Dashboard Unpaid Balance KPI |
| `invoice.status.issued` | Stage 1 | `InvoiceService` | Draft invoice transitioned to Unpaid | Refreshes Invoice status badge & Dashboard Unpaid Balance KPI |
| `invoice.status.voided` | Stage 2 | `InvoiceService` | Unpaid or Draft invoice (zero payments) voided | Marks invoice `Void`, clears overdue flag, recalculates Dashboard Unpaid Total |
| `invoice.status.overdue_detected` | Stage 1 | `InvoiceService` | Startup/refresh detects `today > dueDate` on unpaid/partial invoice | Highlights overdue rows & updates Overdue KPI card |
| `invoice.payment.recorded` | Stage 1 | `InvoiceService` | Partial or full payment logged | Recalculates invoice balance, status, and Dashboard Unpaid Total |
| `invoice.status.paid_in_full` | Stage 1 | `InvoiceService` | `remainingBalance == 0.00` | Marks invoice `Paid`, clears overdue badge, notifies Dashboard |
| `invoice.pdf.exported` | Stage 1 | `PdfExportService` | QuestPDF finishes writing `.pdf` | Shows "Open PDF" / "Open Folder" action prompt |
| `report.revenue_csv.exported` | Stage 3 | `ReportExportService` | Date-range revenue CSV finishes writing | Shows "Open CSV" / "Open Folder" action prompt |

## WinForms Thread-Safety & Cleanup Rule
Every subscribed `Form` or `UserControl` must marshal UI updates via `InvokeRequired` / `BeginInvoke` and dispose its `IDisposable` subscriptions inside `OnHandleDestroyed` / `Dispose`.


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 4/events_stage_4|Updated Version]].