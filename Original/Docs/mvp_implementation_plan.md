# MVP Implementation Plan — Vertical Slice Build Order

## 1. Vertical Slice Execution Sequence

Build the MVP in **5 vertical slices** (each slice delivers a working DB + Service + UI screen so the app stays runnable at every milestone):

| Slice | Module | Backend Tasks | Frontend Tasks | Done Criteria |
| :--- | :--- | :--- | :--- | :--- |
| **Slice 1** | Boot & Settings | `schema.sql`, `DatabaseInitializer`, `InMemoryEventBus`, `StudioService` | `MainShellForm` sidebar + `SettingsView` | App auto-creates SQLite DB on launch; Studio Name/Logo saves and updates sidebar |
| **Slice 2** | Clients | `ClientRepository`, `ClientService` (search + archive) | `ClientsView` grid, live search, Add/Edit modal | Full Client CRUD with `ErrorProvider` validation |
| **Slice 3** | Projects & Revisions | `ProjectRepository`, `DeliverableRepository`, `ProjectService` | `ProjectsView`, deliverable checklist, `+1 Revision` button & red warning badge | Revision limit exceeded event triggers live UI warning |
| **Slice 4** | Invoices, Payments & PDF | `InvoiceRepository`, `PaymentRepository`, `InvoiceService`, `PdfExportService` (QuestPDF) | `InvoicesView`, line-item builder modal, Log Payment modal, Export PDF button | Invoice totals, partial/full payments, and A4 PDF export work end-to-end |
| **Slice 5** | Dashboard & Packaging | `DashboardService`, `RefreshOverdueStatuses()`, `installer/setup.iss` | `DashboardView` 4 KPI cards + Upcoming/Overdue lists | Live KPI refresh on events; `Setup.exe` passes clean-PC install test |

## 2. Emergency Time-Crunched Fallback Rules
If the submission deadline tightens, apply these safe cuts in order without failing any rubric item:
1. Defer **Database Restore** (keep one-click Backup or remove both from Settings).
2. Simplify **Payments** from multi-row partial payments to a single **Mark as Paid** toggle (still keeps `Unpaid` / `Paid` / `Overdue` status tracking).
3. Keep the **QuestPDF** invoice layout clean and minimalist (skip custom color pickers; use a single clean monochrome/accent template).


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Docs/mvp_implementation_plan|Updated Version]].