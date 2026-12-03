# MVP Implementation Plan — StudioBench Vertical Slice Build Order

## 1. Vertical Slice Execution Sequence

Build **StudioBench** in **5 vertical slices** (each slice delivers a working DB + Service + UI screen aligned with [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]] and `Contracts/Stage 1/`–`Stage 4/` so the app stays runnable at every milestone):

| Slice | Module & Stage Alignment | Backend Tasks | Frontend Tasks ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) | Done Criteria |
| :--- | :--- | :--- | :--- | :--- |
| **Slice 1** | Boot & Settings *(Stage 1 Core)* | `Data/schema.sql`, `DatabaseInitializer`, `InMemoryEventBus`, `AppLogger`, `StudioService` (`CurrencySymbol = "₱"`), offline font registration | `MainShellForm` (`224px` sidebar, `Theme` toggle `System`/`Light`/`Dark`) + `SettingsView` (`42rem` editorial measure) | App auto-creates `%LocalAppData%\StudioBench\studio.db`; Studio Name/Logo saves and updates sidebar |
| **Slice 2** | Clients *(Stage 1 Core + Stage 2 Summary)* | `ClientRepository`, `ClientService` (search, archive/unarchive, `ClientFinancialSummary` excluding `Void`) | `ClientsView` hairline `DataGridView`, live search, `Show Archived` toggle, Add/Edit modal with monochrome `ErrorProvider` | Full Client CRUD + archive/unarchive with inline validation |
| **Slice 3** | Projects & Revisions *(Stage 1 Core)* | `ProjectRepository`, `DeliverableRepository`, `ProjectService` (post-increment `RevisionsUsed > MaxRevisions` trigger) | `ProjectsView`, deliverables checklist, `+1 Revision` button & inverted monochrome `! LIMIT EXCEEDED` badge with `1.8s` pulsing dot | Revision limit exceeded event triggers live inverted monochrome warning |
| **Slice 4** | Invoices, Payments, Void & PDF *(Stage 1 Core + Stage 2 Void/Restore)* | `InvoiceRepository`, `PaymentRepository`, `InvoiceService` (`MidpointRounding.AwayFromZero`, voiding `Draft`/`Unpaid`/`Overdue`), `PdfExportService` (Light-theme A4 QuestPDF per [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]), validated DB restore | `InvoicesView`, line-item builder modal, Log Payment modal, Void Invoice modal, Export PDF (`↗`) button | Invoice totals, partial/full payments, voiding, and monochrome A4 PDF export work end-to-end |
| **Slice 5** | Dashboard, Ops & Packaging *(Stages 1, 3, 4)* | `DashboardService` (`InProgress`/`ForReview` active count, 7-day deadlines, `Void`-excluded totals), `RefreshOverdueStatuses()` (startup/on-demand/midnight), `CsvExportService` (OWASP neutralization), diagnostics bundle, `MigrationService`, `DemoSeedService`, `StudioBench.Tests`, `installer/setup.iss` | `DashboardView` 4-cell hairline KPI row + Upcoming/Overdue lists + top-right halftone header accent | Live KPI refresh on events; 24 boundary tests pass; `StudioBench-Setup-v1.0.0.exe` passes clean-PC install test |

## 2. Emergency Contingency Overrides (Schedule-Collapse Fallback Only)
> **Important:** The options below are **strictly emergency contingency overrides** for unexpected schedule collapse before final defense. They are **not** the standard MVP baseline and temporarily defer or simplify Stage 1–4 contract items without breaking core rubric compliance:

1. **Contingency Override A — Defer Stage 2 Restore & Stage 3–4 Operational UI:** Keep Stage 1 online SQLite Backup in `SettingsView` and temporarily defer UI triggers for DB Restore, Revenue CSV Export, and Diagnostics Bundle export.
2. **Contingency Override B — Temporary Single-Step Full Payment (`Mark as Paid`):** Simplify the `InvoicesView` payment modal from multi-row partial payments to a single **Mark as Paid** action (still preserving `Unpaid` / `Paid` / `Overdue` / `Void` status tracking) until partial-payment rows are completed.
3. **Contingency Override C — Minimalist QuestPDF Template:** Keep Light-theme monochrome A4 QuestPDF formatting per [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]], skipping optional halftone corner accents and advanced multi-page layout refinements if pressed for time.

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Core Documentation:** [[Docs/mvp_delivery_scope|MVP Delivery Scope]] · [[Docs/implementation_plan|Master Implementation Plan]] · [[Docs/app_flow|Application Flow]] · [[Docs/backend_architecture|Backend Architecture]] · [[Docs/database_schema|Database Schema]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Contracts:** [[Contracts/Stage 1/contracts_stage_1|Stage 1 Contracts]]
- **Original Archive:** [[Original/Docs/mvp_implementation_plan|Original Pre-Reconciliation Snapshot]]
