# Domain Events Catalog — Stage 2 (Finalized)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE2-EVENTS` |
| **Contract Version** | `1.0.2-stage2` |
| **Extends** | `STAGE1-EVENTS` (`1.0.2-stage1`) |
| **Status** | Finalized |

All 21 internal events below conform to the envelope defined in `events-schema-stage-2.md` (`schemaVersion: "2.0"`) and are published over the local in-process C# `IEventBus`.

## Naming Convention
`<domain>.<entity>.<action>` in lowercase `snake_case`.

## Canonical Event Catalog (21 Events: 17 Stage 1 + 4 Stage 2)

| Event Type | Stage | Producer | Trigger Condition | Primary Subscribers / UI Effects |
| :--- | :--- | :--- | :--- | :--- |
| `system.database.initialized` | Stage 1 | `DatabaseInitializer` | App startup completes SQLite check/seed | MainShell enables navigation & loads Dashboard |
| `system.error.logged` | **Stage 2** | `AppLogger` | Unexpected I/O or runtime error written to `app.log` | Optional status-bar warning indicator in `MainShellForm` |
| `studio.profile.updated` | Stage 1 | `StudioService` | Freelancer saves Studio Settings | Updates sidebar studio title/logo and PDF header defaults |
| `studio.backup.created` | Stage 1 | `StudioService` | Local `.db` backup finishes | Shows confirmation toast with destination path |
| `studio.database.restored` | **Stage 2** | `StudioService` | Valid `.db` backup restored over active database | Forces full reload of all 5 views & sidebar branding |
| `client.record.created` | Stage 1 | `ClientService` | New client saved | Refreshes Client grid & Project/Invoice client dropdowns |
| `client.record.updated` | Stage 1 | `ClientService` | Existing client edited | Refreshes Client detail view & grids |
| `client.record.archived` | Stage 1 | `ClientService` | Client soft-archived | Removes from active client selectors; retains historical views |
| `project.record.created` | Stage 1 | `ProjectService` | New project created | Updates Dashboard Active Projects KPI & Project grid |
| `project.status.changed` | Stage 1 | `ProjectService` | Project status transitions | Updates Dashboard KPIs & filters |
| `project.revision.logged` | Stage 1 | `ProjectService` | `revisionsUsed` incremented | Updates project card counter (`Used / Max`) |
| `project.revision.limit_exceeded` | Stage 1 | `ProjectService` | `revisionsUsed > maxRevisions` | Triggers warning badge/dialog on Project detail view |
| `project.deliverable.toggled` | Stage 1 | `ProjectService` | Deliverable checkbox toggled | Recalculates project completion percentage & Dashboard Pending Deliverables KPI |
| `project.deliverable.deleted` | **Stage 2** | `ProjectService` | Deliverable row removed from project checklist | Removes checklist item & recalculates Dashboard Pending Deliverables KPI |
| `invoice.record.created` | Stage 1 | `InvoiceService` | New invoice saved (Draft or Unpaid) | Refreshes Invoice grid & Dashboard Unpaid Balance KPI |
| `invoice.status.issued` | Stage 1 | `InvoiceService` | Draft invoice transitioned to Unpaid | Refreshes Invoice status badge & Dashboard Unpaid Balance KPI |
| `invoice.status.voided` | **Stage 2** | `InvoiceService` | Unpaid or Draft invoice (zero payments) voided | Marks invoice `Void`, clears overdue flag, recalculates Dashboard Unpaid Total |
| `invoice.status.overdue_detected` | Stage 1 | `InvoiceService` | Startup/refresh detects `today > dueDate` on unpaid/partial invoice | Highlights overdue rows & updates Overdue KPI card |
| `invoice.payment.recorded` | Stage 1 | `InvoiceService` | Partial or full payment logged | Recalculates invoice balance, status, and Dashboard Unpaid Total |
| `invoice.status.paid_in_full` | Stage 1 | `InvoiceService` | `remainingBalance == 0.00` | Marks invoice `Paid`, clears overdue badge, notifies Dashboard |
| `invoice.pdf.exported` | Stage 1 | `PdfExportService` | QuestPDF finishes writing `.pdf` | Shows "Open PDF" / "Open Folder" action prompt |

## WinForms Thread-Safety & Cleanup Rule
Every subscribed `Form` or `UserControl` must marshal UI updates via `InvokeRequired` / `BeginInvoke` and dispose its `IDisposable` subscriptions inside `OnHandleDestroyed` / `Dispose`.


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 2/events_stage_2|Updated Version]].