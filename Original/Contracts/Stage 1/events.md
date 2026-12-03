# Domain Events Catalog — Stage 1 (Finalized)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE1-EVENTS` |
| **Contract Version** | `1.0.2-stage1` |
| **Status** | Finalized |

All internal application events published through the local in-process C# `IEventBus` conform to the JSON Schema envelope in `events-schema.md`.

## Naming Convention
`<domain>.<entity>.<action>` in lowercase `snake_case` (for example, `project.revision.limit_exceeded`).

## Canonical Event Catalog (17 Events)

| Event Type | Producer | Trigger Condition | Primary Subscribers / UI Effects |
| :--- | :--- | :--- | :--- |
| `system.database.initialized` | `DatabaseInitializer` | App startup completes SQLite check/seed | MainShell enables navigation & loads Dashboard |
| `studio.profile.updated` | `StudioService` | Freelancer saves Studio Settings | Updates sidebar studio title/logo and PDF header defaults |
| `studio.backup.created` | `StudioService` | Local `.db` backup finishes | Shows confirmation toast with destination path |
| `client.record.created` | `ClientService` | New client saved | Refreshes Client grid & Project/Invoice client dropdowns |
| `client.record.updated` | `ClientService` | Existing client edited | Refreshes Client detail view & grids |
| `client.record.archived` | `ClientService` | Client soft-archived | Removes from active client selectors; retains historical views |
| `project.record.created` | `ProjectService` | New project created | Updates Dashboard Active Projects KPI & Project grid |
| `project.status.changed` | `ProjectService` | Project status transitions | Updates Dashboard KPIs & filters |
| `project.revision.logged` | `ProjectService` | `revisionsUsed` incremented | Updates project card counter (`Used / Max`) |
| `project.revision.limit_exceeded` | `ProjectService` | `revisionsUsed > maxRevisions` | Triggers warning badge/dialog on Project detail view |
| `project.deliverable.toggled` | `ProjectService` | Deliverable checkbox toggled | Recalculates project completion percentage & Dashboard Pending Deliverables KPI |
| `invoice.record.created` | `InvoiceService` | New invoice saved (Draft or Unpaid) | Refreshes Invoice grid & Dashboard Unpaid Balance KPI |
| `invoice.status.issued` | `InvoiceService` | Draft invoice transitioned to Unpaid | Refreshes Invoice status badge & Dashboard Unpaid Balance KPI |
| `invoice.status.overdue_detected` | `InvoiceService` | Startup/refresh detects `today > dueDate` on unpaid/partial invoice | Highlights overdue rows & updates Overdue KPI card |
| `invoice.payment.recorded` | `InvoiceService` | Partial or full payment logged | Recalculates invoice balance, status, and Dashboard Unpaid Total |
| `invoice.status.paid_in_full` | `InvoiceService` | `remainingBalance == 0.00` | Marks invoice `Paid`, clears overdue badge, notifies Dashboard |
| `invoice.pdf.exported` | `PdfExportService` | QuestPDF finishes writing `.pdf` | Shows "Open PDF" / "Open Folder" action prompt |

## WinForms Thread-Safety Rule
Any WinForms control subscribed to `IEventBus` must marshal UI updates via `InvokeRequired` / `BeginInvoke` when an event is raised from an async background task (such as QuestPDF export or `.db` backup), and dispose its subscription on form close.


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 1/events|Updated Version]].