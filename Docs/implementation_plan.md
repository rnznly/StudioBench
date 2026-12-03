# Master Implementation Plan — StudioBench

## 1. End-to-End Delivery Phases

| Phase | Focus | Primary Deliverables | Exit Gate |
| :--- | :--- | :--- | :--- |
| **Phase 1: Foundation, Design & Stage 1–4 Contracts** | Lock Track B scope, visual system, and frozen interfaces | Unified `StudioBench` repository (`https://github.com/rnznly/StudioBench`), PRD, TRD, [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]], [[Docs/database_schema\|database_schema.md]], `Contracts/Stage 1/` (Core MVP) through `Contracts/Stage 4/` (Hardened & Release) | All 3 team members (`Reenznly`, `Sam`, and `Efren`) sign off on [[Contracts/Stage 1/handoff\|handoff.md]], [[Contracts/Stage 2/handoff_stage_2\|handoff_stage_2.md]], [[Contracts/Stage 3/handoff_stage_3\|handoff_stage_3.md]], and [[Contracts/Stage 4/handoff_stage_4\|handoff_stage_4.md]] |
| **Phase 2: Core Shell & Data Layer (Stage 1 Core)** | Auto-init SQLite + Navigation + Clients/Settings | `DatabaseInitializer` (`Microsoft.Data.Sqlite` + `Data/schema.sql`), `InMemoryEventBus`, `MainShellForm` ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]), `ClientsView` (search + archive/unarchive), `SettingsView` (`₱` default, logo, theme toggle) | Clean launch creates `%LocalAppData%\StudioBench\studio.db`; StudioProfile & Client CRUD work |
| **Phase 3: Projects, Invoicing, Hardening & PDF (Stages 1–2)** | Core value workflow & domain hardening | `ProjectsView` (deliverables + post-increment `RevisionsUsed > MaxRevisions` inverted monochrome warning), `InvoicesView` (line items, partial/full payments, `MidpointRounding.AwayFromZero`, voiding `Draft`/`Unpaid`/`Overdue`), Light-theme QuestPDF export, online backup & integrity-checked restore | End-to-end Client → Project → Invoice → Payment/Void → PDF + Backup/Restore works |
| **Phase 4: Dashboard, Ops, QA & Release (Stages 3–4)** | Live KPIs, operational tooling, packaging, and defense prep | `DashboardView` (`InProgress`/`ForReview` active count, 7-day deadlines, `Void`-excluded totals, startup/on-demand/midnight `RefreshOverdueStatuses()`), revenue CSV export (OWASP neutralization), first-launch verification, diagnostics bundle, `SchemaMigrations`, `DemoSeedService`, `StudioBench.Tests` (24 boundary tests), Inno Setup `StudioBench-Setup-v1.0.0.exe`, GitHub Release `v1.0.0`, and planned `Docs/` companion deliverables in `StudioBench` (`testing-and-qa-stage-2.md`, `packaging-and-installer-stage-3.md`, `release-and-deployment-stage-3.md`, `user-manual-stage-3.md`) | Clean-PC install passes with zero manual DB setup |

## 2. Git Workflow & Branching Policy
- **Protected `main` branch:** Always builds cleanly; no direct commits to `main` during active feature work.
- **Feature branches:** `feat/db-init`, `feat/clients-module`, `feat/projects-revisions`, `feat/invoices-pdf`, `feat/dashboard-kpis`, `feat/stage2-4-ops`, `chore/inno-setup`.
- **Pull Request Rule:** At least one teammate who did not author the PR (`Reenznly`, `Sam`, or `Efren`) reviews every PR before merging into `main`.

## 3. Key Risks & Mitigations

| Risk | Impact | Mitigation |
| :--- | :--- | :--- |
| `Data/schema.sql` or `Assets/Fonts/*.ttf` missing from published `.exe` folder | App crashes or falls back unintentionally on first launch | Set `CopyToOutputDirectory = PreserveNewest` in `StudioBench.csproj` and verify on a clean PC |
| Writing `.db` inside `C:\Program Files` | Windows UAC blocks writes and crashes CRUD | Always store `studio.db` inside `%LocalAppData%\StudioBench\` |
| Missing .NET 8 Desktop Runtime on panelist PC | Installer succeeds but `.exe` fails to open | Publish as `--self-contained true -r win-x64` |
| Scope creep in invoice/PDF layout or UI styling | Delays packaging and QA testing | Lock delivery strictly to [[Docs/mvp_delivery_scope\|mvp_delivery_scope.md]] and [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] |

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Core Documentation:** [[offline_freelancer_workspace_proposal|Project Proposal]] · [[Docs/mvp_delivery_scope|MVP Delivery Scope]] · [[Docs/mvp_implementation_plan|MVP Implementation Plan]] · [[Docs/delivery_integration_contracts|Delivery & Integration Contracts]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Handoffs:** [[Contracts/Stage 1/handoff|Stage 1 Handoff]] · [[Contracts/Stage 2/handoff_stage_2|Stage 2 Handoff]] · [[Contracts/Stage 3/handoff_stage_3|Stage 3 Handoff]] · [[Contracts/Stage 4/handoff_stage_4|Stage 4 Handoff]]
- **Original Archive:** [[Original/Docs/implementation_plan|Original Pre-Reconciliation Snapshot]]
