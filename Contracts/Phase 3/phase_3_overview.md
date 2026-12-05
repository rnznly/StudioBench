# Phase 3 Execution Slice Overview — StudioBench

## Metadata

| Field | Value |
| :--- | :--- |
| **Document ID** | `PHASE3-OVERVIEW` |
| **Project** | `StudioBench` (Offline Freelancer & Creative Studio Workspace) |
| **Repository** | `https://github.com/rnznly/StudioBench` |
| **Team Roster** | Reenznly (`@rnznly` — Project Lead, Frontend & Backend) · Sam Hambunan (`@SamHambunan` — Backend) · Efren Pongase (`@tuboa2` — Backend, QA & Documentation) |
| **Status** | `Phase 3 Implementation & QA Verified (P3A PR #14 / ec98381 · P3B PR #15 / f91a974 · P3C Ready for PR)` |
| **Canonical Baseline** | [[Contracts/Stage 1/contracts_stage_1|Stage 1 Contracts]] (`1.0.3-stage1`) · [[Contracts/Stage 2/contracts_stage_2|Stage 2 Contracts]] (`1.0.3-stage2`) · [[Contracts/Phase 2/phase_2_overview|Phase 2 Overview]] (`PR #12`) · [[Docs/database_schema|database_schema.md]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]] |

---

## 1. Phase 3 Slicing Roadmap (`P3A`–`P3C`)

With **Phase 2 (`P2A`–`P2D`)** merged into `main` (`PR #12` / `3708dd7`, Issue `#10` closed) and **Phase 2 Gate B** cleared, Phase 3 of [[Docs/implementation_plan|implementation_plan.md]] and Slices 3–4 of [[Docs/mvp_implementation_plan|mvp_implementation_plan.md]] (covering remaining **Stage 1** core features plus **Stage 2** persistence/void/restore hardening and companion architecture documentation) are split into **three sequential, non-overlapping vertical slices**:

| Slice | Name & Status | Branch | Primary Owner(s) | Contract Artifacts | Scope Summary |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **P3A** | **Projects, Deliverables & Revisions Workflow** *(Merged — PR `#14` / `ec98381`)* | `feat/projects-revisions` | Sam Hambunan (`@SamHambunan`, Track A1 Backend) & Reenznly (`@rnznly`, Track A2 UI), QA Efren Pongase (`@tuboa2`) | [[Contracts/Phase 3/P3A/p3a_github_issue\|p3a_github_issue.md]], [[Contracts/Stage 1/openapi\|Stage 1 OpenAPI]], [[Contracts/Stage 2/openapi_stage_2\|Stage 2 OpenAPI]], [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] | `ProjectRepository`, `DeliverableRepository`, `ProjectService` (all Stage 1 `IProjectService` ops + Stage 2 `GetProjectById` & `DeleteDeliverable`, allowed `ProjectStatus` transition matrix, post-increment `RevisionsUsed > MaxRevisions` alert + currency lock trigger, active client checks), `ProjectsView` (`Ctrl+3` replacing Projects `Phase3PlaceholderView`), `ProjectEditorModal`, deliverables checklist (add/toggle/delete), `+1 revision` & `2px` `Ink`-bordered `! LIMIT EXCEEDED` badge, `MainShellForm` + `DashboardView` `+ project →` & `ActiveOnly` / `HasPendingDeliverables` live routing |
| **P3B** | **Invoices, Payments, Voiding, Overdue Sync, QuestPDF A4 & Stage 2 Restore** *(Merged — PR `#15` / `f91a974`)* | `feat/invoices-pdf` | Sam Hambunan (`@SamHambunan`, Track B1 Backend & Contracts) & Reenznly (`@rnznly`, Track B2 UI & QuestPDF), QA Efren Pongase (`@tuboa2`) | [[Contracts/Phase 3/P3B/p3b_github_issue\|p3b_github_issue.md]], [[Contracts/Stage 2/contracts_stage_2\|Stage 2 Contracts]], [[Contracts/Stage 2/openapi_stage_2\|openapi_stage_2.md]], [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] §7 | Clean `1.0.3-stage2` contract extension (`InvoiceStatus.Void`, `VoidReason`, `ClientFinancialSummary`, `SystemHealth`, `RestoreDatabaseRequest`, `IDatabaseHealthService`, `ERR_INVALID_BACKUP_FILE`, `ERR_DATABASE_LOCKED`, `25`-event catalog), `InvoiceRepository`, `PaymentRepository`, `InvoiceService` (`PUT` Draft edit, gap-free `INV-YYYY-NNN` inside `BEGIN IMMEDIATE`, C# `decimal` cent rounding `AwayFromZero`, `IssuedPresentationJson`, partial/full payments with past-due `Partial` keeping `Partial` + `isOverdue = true`, `VoidInvoice`, live `RefreshOverdueStatuses()`), `PdfExportService` (Light-theme A4 QuestPDF + offline font registration + sibling-temp atomic placement), `ClientService.GetClientById`/`GetClientSummary`, `StudioService.RestoreDatabaseBackup` (wiring `ReferenceSchemaValidator` & `RestoreRecoveryGuard` via same-volume `File.Replace`), `DatabaseHealthService`, SQLite `CommandTimeout = 5` / `busy_timeout = 5000`, `InvoicesView` (`Ctrl+4`), `InvoiceEditorModal`, `RecordPaymentModal`, `VoidInvoiceModal`, `ClientsView` `02 — client detail` drawer, `SettingsView` `restore database →`, and `Program.cs` startup `RefreshOverdueStatuses()` |
| **P3C** | **Stage 1–2 Gate B QA, Companion Docs & Handoff Sign-Off** *(Verified on `feat/p3c-phase3-qa` — Pending PR Merge)* | `feat/p3c-phase3-qa` | Efren Pongase (`@tuboa2`) with Reenznly (`@rnznly`) & Sam Hambunan (`@SamHambunan`) | [[Contracts/Phase 3/P3C/p3c_github_issue\|p3c_github_issue.md]], [[Contracts/Stage 1/handoff\|Stage 1 Handoff]], [[Contracts/Stage 2/handoff_stage_2\|Stage 2 Handoff]] | End-to-end Stage 1–2 runtime integration & accessibility audit (`Phase3QaAuditTests.cs`: Client → Project → Revisions → Invoice Draft/Issue/Payment/Void → QuestPDF Light A4 + missing-logo fallback → Backup/Restore & rollback recovery, all `10` error codes, `25` events, `100%`/`125%`/`150%` DPI & High Contrast), **Phase 3 Companion Docs** (`Docs/01-SRS/`, `Docs/02-Persona-and-Problem/`, `Docs/03-Diagrams/`, `Docs/04-Wireframes/`, `Docs/testing-and-qa-stage-2.md`), and **Stage 1–2 Gate B** sign-off before Phase 4 (`feat/stage3-4-ops`, `chore/inno-setup`) |

---

## 2. Dependency DAG

```mermaid
flowchart TD
    P2["Phase 2 Gate B Complete (P2A–P2D Merged — PR #12 / 3708dd7)"]
    A1["P3A Track A1 (@SamHambunan): Project/Deliverable Repos, ProjectService, Stage 2 Project Ops & Backend Tests"]
    A2["P3A Track A2 (@rnznly): ProjectsView, ProjectEditorModal, ! LIMIT EXCEEDED Badge & Shell/Dashboard Wiring"]
    P3A["P3A Merged to main (feat/projects-revisions)"]
    B1["P3B Track B1 (@SamHambunan): Stage 2 Contracts Cutover (1.0.3-stage2), Invoice/Payment Repos & Services, PdfExportService, Restore & Health"]
    B2["P3B Track B2 (@rnznly): InvoicesView, Modals, Clients Detail Drawer, Settings Restore UI, QuestPDF Fonts & Live Overdue Sync"]
    P3B["P3B Merged to main (feat/invoices-pdf)"]
    P3C["P3C Stage 1–2 Gate B QA & Companion Docs (@tuboa2: Phase3QaAuditTests + Docs/01-SRS..04-Wireframes + testing-and-qa-stage-2.md)"]
    P4["Phase 4: Stage 3–4 Ops (feat/stage3-4-ops) & Inno Setup Installer (chore/inno-setup)"]

    P2 --> A1
    A1 --> A2
    A1 --> P3A
    A2 --> P3A
    P3A --> B1
    B1 --> B2
    B1 --> P3B
    B2 --> P3B
    P3B --> P3C
    P3C --> P4
```

---

## 3. Branch & Pull Request Policy

Aligned with [[Docs/implementation_plan|implementation_plan.md]] and [[Contracts/Phase 2/phase_2_overview|phase_2_overview.md]]:
1. **Protected `main` Branch:** Direct commits to `main` are prohibited during active slice work; every PR must pass `.github/workflows/ci.yml` (`windows-latest`, `validate-contracts.cjs`, `validate_reference_schema.py`, `dotnet build` with `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`, and `dotnet test`).
2. **Sequential Merge Order (`P3A` → `P3B` → `P3C`):**
   - `P3B` branches off `main` **after `P3A` merges**, eliminating merge conflicts on `MainShellForm.cs`, `DashboardView.cs`, `Program.cs`, `Contracts/`, `Models/`, and `SolutionScaffoldSmokeTests.cs`.
   - `P3C` branches off `main` **after `P3B` merges**, verifying the full integrated Stage 1–2 runtime alongside Phase 3 documentation deliverables.
3. **Peer Review Gate:** At least **one non-author reviewer** among `Reenznly` (`@rnznly`), `Sam Hambunan` (`@SamHambunan`), and `Efren Pongase` (`@tuboa2`) must approve every PR before merging into `main`.

---

## 4. Strict Slice Non-Overlap Boundaries & Contract Upgrade Rule

| Slice | Owns (Permitted Changes) | Strictly Excluded (Do NOT Implement or Modify Here) |
| :--- | :--- | :--- |
| **P3A** (`feat/projects-revisions`) | **Track A1 (`@SamHambunan`):** `Contracts/IProjectService.cs` (add `GetProjectById`, `DeleteDeliverable`), `Contracts/DomainEventTypes.cs` (add `ProjectDeliverableDeleted` constant while keeping `All` at the 21 Stage 1 baseline until `P3B` Stage 2 cutover so zero P2A/P2B smoke tests churn), `Data/Repositories/ProjectRepository.cs`, `Data/Repositories/DeliverableRepository.cs`, `Services/Validation/P3Validators.cs`, `Services/ProjectService.cs`, backend unit/integration tests.<br>**Track A2 (`@rnznly`):** `Forms/Views/ProjectsView.cs`, `Forms/Modals/ProjectEditorModal.cs`, `Forms/MainShellForm.cs` (replace `_projectsView` placeholder while keeping `_invoicesView` placeholder intact + overload compatibility), `Forms/Views/DashboardView.cs` (`QuickAddProjectRequested`), `Program.cs` (`IProjectService` wiring), and `ProjectsView` / `MainShellAndViewsTests.cs` updates (`ProjectsViewInstance`) | Any `Invoice*` / `Payment*` / `PdfExportService` / `InvoicesView` code (`P3B`); `SettingsView` Restore execution or `ClientsView` financial summary drawer (`P3B`); upgrading `ErrorCodes.All` / `DomainEventTypes.All` / `ContractCatalogService` / `SolutionScaffoldSmokeTests` counts (`P3B`); Phase 4 Stage 3–4 features or `installer/setup.iss` |
| **P3B** (`feat/invoices-pdf`) | **Track B1 (`@SamHambunan`):** Full `1.0.3-stage2` extension across `Contracts/` & `Models/` (`InvoiceStatus.Void`, `VoidReason`, `VoidInvoiceRequest`, `ClientFinancialSummary`, `SystemHealth`, `RestoreDatabaseRequest`, `IDatabaseHealthService`, `IStudioService.RestoreDatabaseBackup`, `IClientService.GetClientById`/`GetClientSummary`, `IInvoiceService.GetInvoiceById`/`VoidInvoice`, `ErrorCodes.InvalidBackupFile` & `DatabaseLocked`, `DomainEventSources.AppLogger`, full `25`-event catalog + `"2.0"` schema alignment, `SolutionScaffoldSmokeTests` update to `1.0.3-stage2`), `SqliteConnectionFactory` `CommandTimeout = 5` / `busy_timeout = 5000` + `SQLITE_BUSY` -> `ERR_DATABASE_LOCKED`, `InvoiceRepository`, `PaymentRepository`, `ClientRepository` summary queries, `InvoiceService`, `PdfExportService`, `DatabaseHealthService`, `StudioService.RestoreDatabaseBackup` (`File.Replace` + `ReferenceSchemaValidator` + `RestoreRecoveryGuard`), `ClientService` summary/get, and service/repo/PDF tests.<br>**Track B2 (`@rnznly`):** `Forms/Views/InvoicesView.cs`, `Forms/Modals/{InvoiceEditorModal,RecordPaymentModal,VoidInvoiceModal}.cs`, `Forms/Views/ClientsView.cs` (`02 — client detail` financial summary drawer), `Forms/Views/SettingsView.cs` (`restore database →` + `studio.database.restored` reload prompt), `Forms/Views/DashboardView.cs` (`QuickAddInvoiceRequested` + live overdue/restore updates), `Forms/MainShellForm.cs` (replace `_invoicesView` placeholder, handle `studio.database.restored` reload), `Program.cs` (QuestPDF font registration + startup `IInvoiceService.RefreshOverdueStatuses()`), and UI tests (`MainShellAndViewsTests.cs` `InvoicesViewInstance`) | Re-opening `ProjectsView` core workflows (except calling `RefreshProjects()` on `studio.database.restored`); **Phase 4 features** (`IReportExportService` / Revenue CSV export, Diagnostics Bundle ZIP export, `MigrationService` v2+, `DemoSeedService` / `demo.db`, `33`-test Stage 4 boundary suite, `tests/fixtures/benchmark.sql` harness, `installer/setup.iss`); Phase 3 companion docs (`P3C`) |
| **P3C** (`feat/p3c-phase3-qa`) | `tests/StudioBench.Tests/Phase3QaAuditTests.cs` (Stage 1–2 Gate B verification), surgical defect fixes in `src/StudioBench/` only for verified P3A/P3B bugs, **Phase 3 Companion Docs** (`Docs/01-SRS/`, `Docs/02-Persona-and-Problem/`, `Docs/03-Diagrams/`, `Docs/04-Wireframes/`, `Docs/testing-and-qa-stage-2.md`), and Gate B checkbox/roadmap updates (`Contracts/Stage 1/handoff.md`, `Contracts/Stage 2/handoff_stage_2.md`, `StudioBench Index.md`) | **Stage 3–4 ops** (CSV export, diagnostics bundle, `DemoSeedService`, `ReleaseManifest`), `Docs/05-User-Manual/`, Stage 3 packaging/release runbooks, Phase 4 `33`-test Stage 4 boundary matrix (`Contracts/Stage 4/boundary_tests_stage_4.md`), and `installer/setup.iss` (all owned by Phase 4) |

---

## 5. Multi-Agent Execution Protocol

When assigning agents or teammates to Phase 3 GitHub issues:
1. **Point cleanly to the Slice Spec:** Have **P3A** read [[Contracts/Phase 3/P3A/p3a_github_issue|p3a_github_issue.md]], **P3B** read [[Contracts/Phase 3/P3B/p3b_github_issue|p3b_github_issue.md]], and **P3C** read [[Contracts/Phase 3/P3C/p3c_github_issue|p3c_github_issue.md]].
2. **Stage Track 1 Ahead of Track 2 Within `P3A` and `P3B`:** Track A1 / Track B1 deliver concrete `Data/Repositories/*.cs`, validators, and service methods consumed by Track A2 / Track B2 UI views (zero file overlap when run Track 1 -> Track 2 sequentially on the same branch).
3. **Preserve Build & CI Invariants on Every Commit:** `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`, raw `Microsoft.Data.Sqlite` (no EF Core), `PRAGMA foreign_keys = ON`, C#-only `decimal` (`MidpointRounding.AwayFromZero`) over `INTEGER` minor-unit cents, and `validate-contracts.cjs` + `validate_reference_schema.py` + `dotnet test` all green.

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Phase 3 Slice Issue Specs:** [[Contracts/Phase 3/P3A/p3a_github_issue|p3a_github_issue.md]] · [[Contracts/Phase 3/P3B/p3b_github_issue|p3b_github_issue.md]] · [[Contracts/Phase 3/P3C/p3c_github_issue|p3c_github_issue.md]]
- **Phase 2 Completed Baseline:** [[Contracts/Phase 2/phase_2_overview|phase_2_overview.md]]
- **Stage Baselines:** [[Contracts/Stage 1/contracts_stage_1|Stage 1 Contracts]] · [[Contracts/Stage 1/handoff|Stage 1 Handoff]] · [[Contracts/Stage 2/contracts_stage_2|Stage 2 Contracts]] · [[Contracts/Stage 2/handoff_stage_2|Stage 2 Handoff]]
- **Planning & Architecture:** [[Docs/implementation_plan|implementation_plan.md]] · [[Docs/mvp_implementation_plan|mvp_implementation_plan.md]] · [[Docs/mvp_delivery_scope|mvp_delivery_scope.md]] · [[Docs/database_schema|database_schema.md]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
