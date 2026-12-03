# Master Implementation Plan — StudioBench

## 1. End-to-End Delivery Phases & Two-Gate Sign-Off Model

To eliminate circular phase/handoff deadlocks, StudioBench separates **Gate A (Contract & Design Freeze Sign-Off)** at the end of Phase 1 from **Gate B (Implementation & Release Exit Gates)** executed at the end of Phases 2, 3, and 4:

| Phase | Focus | Primary Deliverables & Companion Schedule | Exit Gate |
| :--- | :--- | :--- | :--- |
| **Phase 1: Foundation, Design & Contract Freeze (`1.0.3`)** | Lock Track B scope, visual system, and frozen `1.0.3` contracts before coding | Unified `StudioBench` repository (`https://github.com/rnznly/StudioBench`), [[Docs/prd\|prd.md]], [[Docs/trd\|trd.md]], [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]], [[Docs/database_schema\|database_schema.md]], `Contracts/Stage 1/`–`Stage 4/` (`1.0.3`), and [[Contracts/Phase 2/phase_2_overview\|Phase 2 Slices]] | **Gate A (Contract Freeze):** All 3 team members (`Reenznly` `@rnznly`, `Sam Hambunan` `@SamHambunan`, `Efren Pongase` `@tuboa2`) freeze the `1.0.3` OpenAPI/Event/Validation specs (runtime implementation checkboxes in `handoff*.md` stay deferred to Gate B) |
| **Phase 2: Core Shell & Data Layer (`P2A`–`P2D`)** | Solution scaffold, embedded SQLite, Core Studio/Clients backend, and UI shell | **P2A** *(Merged PR `#3` + `1.0.3`)*: `StudioBench.sln`, `.github/workflows/ci.yml`, frozen `Models/` & `Contracts/`.<br>**P2B** (`1.0.3-p2b`): `Data/schema.sql` (`8` tables, `7` indexes), `DatabaseInitializer`, `InMemoryEventBus`, `StudioService`, `ClientService` (`UnarchiveClient`, `ActiveProjectsCount`), `DashboardService` (shell KPIs + live Studio/Clients metrics & overdue query hook), `SolutionScaffoldSmokeTests.cs` (`@SamHambunan`).<br>**P2C**: `MainShellForm` (`2` groups `01 — WORKSPACE`/`02 — STUDIO`, `56–64px` rail `< 1024px`, `HighContrast`, `Ctrl+1..5`, dirty-form guard), `SettingsView` (`Clear Logo`, `assets/`), `ClientsView`, `DashboardView` shell.<br>**P2D** *(Strictly Phase 2 QA)*: Clean `%LocalAppData%\StudioBench\studio.db` first-launch check & `1.0.3-p2b` compliance | **Phase 2 Gate B:** Clean launch creates `%LocalAppData%\StudioBench\studio.db`; `dotnet test` passes; `P2B`/`P2C` verified by `@tuboa2` before Phase 3 |
| **Phase 3: Projects, Invoicing, Hardening, PDF & Mid-Build Docs (`Stages 1–2`)** | Core workflow, live overdue sync, QuestPDF, restore, and companion architecture docs | `ProjectsView` (deliverables + post-increment `RevisionsUsed > MaxRevisions` `2px` `Ink`-bordered `! LIMIT EXCEEDED` badge), `InvoicesView` (line items, `PUT /invoices/{id}` Draft edit, partial/full payments where past-due `Partial` preserves `Partial` + `isOverdue = true`, voiding `Draft`/`Unpaid`/`Overdue`), live `IInvoiceService.RefreshOverdueStatuses()` wired into `DashboardView`, Light-theme QuestPDF (`ExportResult`), staged DB backup/restore (`PRAGMA foreign_key_check;`, `.bak` rollback). **Companion Docs (`@tuboa2`):** `01-SRS/`, `02-Persona-and-Problem/`, `03-Diagrams/`, `04-Wireframes/`, and `testing-and-qa-stage-2.md` | **Stage 1–2 Gate B:** End-to-end Client → Project → Invoice → Payment/Void → PDF + Backup/Restore passes; [[Contracts/Stage 1/handoff\|handoff.md]] & [[Contracts/Stage 2/handoff_stage_2\|handoff_stage_2.md]] signed off |
| **Phase 4: Full Dashboard Sync, Ops, QA & Release (`Stages 3–4`)** | Complete live KPIs, Stage 3–4 ops, 29 boundary tests, installer, and final user docs | Complete live `DashboardView` KPIs, `IReportExportService` (`ReportExportService`) OWASP CSV export, redacted diagnostics bundle, `SchemaMigrations`, `DemoSeedService` (`SeedDemoWorkspace` & `ClearDemoWorkspace`), `StudioBench.Tests` (`29` boundary tests), Inno Setup `StudioBench-Setup-v1.0.0.exe` (`CloseApplications=yes`), clean-PC install + **reinstall-over-populated-`studio.db`** QA, GitHub Release `v1.0.0` + `ReleaseManifest`. **Final Docs (`@tuboa2`):** `05-User-Manual/`, `packaging-and-installer-stage-3.md`, `release-and-deployment-stage-3.md`, `user-manual-stage-3.md` | **Stage 3–4 Gate B:** All `29` boundary tests pass, clean-PC & reinstall-over-data tests pass, [[Contracts/Stage 3/handoff_stage_3\|handoff_stage_3.md]] & [[Contracts/Stage 4/handoff_stage_4\|handoff_stage_4.md]] signed off |

> **Companion Deliverables Policy:** `01-SRS/`–`05-User-Manual/` and the 4 companion runbooks (`testing-and-qa-stage-2.md`, `packaging-and-installer-stage-3.md`, `release-and-deployment-stage-3.md`, `user-manual-stage-3.md`) are synthesized directly from the frozen `Docs/` + `Contracts/` baselines under **Efren Pongase** (`@tuboa2`) during Phases 3–4 and never block Phase 1 or Phase 2 (`P2A`/`P2B`).

## 2. Git Workflow & Branching Policy
- **Protected `main` branch:** Always builds cleanly under `.github/workflows/ci.yml` (`windows-latest`, `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`); no direct commits to `main` during active feature work.
- **Feature & Slice branches:** `feat/p2a-solution-scaffold` *(merged `PR #3`)*, `fix/vault-and-contract-reconciliation`, `feat/p2b-core-backend`, `feat/p2c-ui-shell`, `feat/p2d-phase2-qa`, `feat/projects-revisions`, `feat/invoices-pdf`, `feat/stage3-4-ops`, `chore/inno-setup`.
- **Pull Request Rule:** At least one teammate who did not author the PR (`Reenznly` `@rnznly`, `Sam Hambunan` `@SamHambunan`, or `Efren Pongase` `@tuboa2`) reviews every PR before merging into `main`.

## 3. Key Risks & Mitigations

| Risk | Impact | Mitigation |
| :--- | :--- | :--- |
| `Data/schema.sql` or `Assets/Fonts/*.ttf` missing from published `.exe` folder | App crashes or falls back unintentionally on first launch | Set `CopyToOutputDirectory = PreserveNewest` in `StudioBench.csproj` (already copying `.gitkeep` in P2A) and verify on a clean PC |
| Writing `.db` inside `C:\Program Files` | Windows UAC blocks writes and crashes CRUD | Always store `studio.db` inside `%LocalAppData%\StudioBench\` |
| Missing .NET 8 Desktop Runtime on panelist PC | Installer succeeds but `.exe` fails to open | Publish as `--self-contained true -r win-x64` |
| Overwriting or corrupting user data during reinstall/upgrade | Panelists/users lose active DB on v1.0 upgrade | Enforce `CloseApplications=yes` in `setup.iss` and run reinstall-over-populated-`studio.db` QA in Phase 4 |
| Scope creep in invoice/PDF layout or UI styling | Delays packaging and QA testing | Lock delivery strictly to [[Docs/mvp_delivery_scope\|mvp_delivery_scope.md]] and [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] |

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Core Documentation:** [[offline_freelancer_workspace_proposal|Project Proposal]] · [[Docs/mvp_delivery_scope|MVP Delivery Scope]] · [[Docs/mvp_implementation_plan|MVP Implementation Plan]] · [[Docs/delivery_integration_contracts|Delivery & Integration Contracts]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Phase 2 & Handoffs:** [[Contracts/Phase 2/phase_2_overview|Phase 2 Overview]] · [[Contracts/Stage 1/handoff|Stage 1 Handoff]] · [[Contracts/Stage 2/handoff_stage_2|Stage 2 Handoff]] · [[Contracts/Stage 3/handoff_stage_3|Stage 3 Handoff]] · [[Contracts/Stage 4/handoff_stage_4|Stage 4 Handoff]]
- **Original Archive:** [[Original/Docs/implementation_plan|Original Pre-Reconciliation Snapshot]]
