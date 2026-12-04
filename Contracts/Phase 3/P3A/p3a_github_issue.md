# GitHub Issue Spec — `[P3A] Implement Projects, Deliverables & Revisions Workflow (Backend + ProjectsView)`

| Field | Value |
| :--- | :--- |
| **Issue Title** | `[P3A] Implement Projects, Deliverables & Revisions Workflow (Backend + ProjectsView)` |
| **Labels** | `phase-3`, `p3a`, `projects`, `backend`, `winforms`, `ui` |
| **Assignees** | `@SamHambunan` (`Sam Hambunan` — Backend, Track A1), `@rnznly` (`Reenznly` — Frontend & Integration, Track A2) |
| **QA Reviewer** | `@tuboa2` (`Efren Pongase` — Backend, QA & Documentation) |
| **Branch** | `feat/projects-revisions` |
| **Dependency** | `Depends on: PR #12` (**Phase 2 Gate B** — `P2D` merged into `main` at `3708dd7`) |
| **Repository** | `https://github.com/rnznly/StudioBench` |
| **Contracts & Specs** | [[Contracts/Phase 3/phase_3_overview\|phase_3_overview.md]] · [[Contracts/Stage 1/openapi\|Stage 1 OpenAPI]] · [[Contracts/Stage 2/openapi_stage_2\|Stage 2 OpenAPI]] · [[Contracts/Stage 2/validation_requirements_stage_2\|Stage 2 Validation]] · [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] |

---

## Copy-Paste GitHub Issue Body

### 1. Agent Context Summary
**StudioBench** has completed **Phase 2 (`P2A`–`P2D`, `PR #12` / `3708dd7`)** with the `.NET 8` (`net8.0-windows`) WinForms shell, embedded SQLite `8`-table database, and live `Studio`, `Clients`, and `Dashboard` KPI shell. Currently `MainShellForm` routes `Ctrl+3` (`projects`) and Dashboard's `ActiveOnly` / `HasPendingDeliverables` KPI clicks to a `Phase3PlaceholderView`.

Slice **P3A** (`feat/projects-revisions`, **Slice 3** of [`Docs/mvp_implementation_plan.md`](https://github.com/rnznly/StudioBench/blob/main/Docs/mvp_implementation_plan.md)) delivers the complete **Projects, Deliverables & Revisions** vertical slice across two non-overlapping tracks (`Track A1` before `Track A2`):

- **Track A1 (`@SamHambunan` — SQLite Repositories, Stage 1+2 Project Contract Ops, Validators & `ProjectService`):**
  - Extend `IProjectService` cleanly with Stage 2's `GetProjectById(int projectId)` and `DeleteDeliverable(int deliverableId)`, and add `ProjectDeliverableDeleted = "project.deliverable.deleted"` constant on `DomainEventTypes` (while keeping `DomainEventTypes.All`, `ErrorCodes.All`, and `ContractCatalogService` at the frozen Stage 1 baseline until `P3B`'s unified `1.0.3-stage2` cutover so no existing `SolutionScaffoldSmokeTests` fail).
  - Build `ProjectRepository`, `DeliverableRepository`, `P3Validators` (or project validators), and `ProjectService` backed strictly by raw `Microsoft.Data.Sqlite`, `MoneyConverter` (`Int64` minor-unit cents <-> C# `decimal`), `IDateProvider`, `IAppLogger`, and post-commit FIFO `IEventBus` events.
- **Track A2 (`@rnznly` — `ProjectsView`, `ProjectEditorModal`, Deliverables Checklist, `! LIMIT EXCEEDED` Badge & Shell Wiring):**
  - Replace the Projects `Phase3PlaceholderView` (`Ctrl+3`) with `ProjectsView` styled per [`Docs/CodeAnastasyaMinimal.md`](https://github.com/rnznly/StudioBench/blob/main/Docs/CodeAnastasyaMinimal.md) (`01 — active work`, `02 — deliverables`, `03 — revisions`).
  - Wire `+1 revision` and the **`2px` solid `Ink`-bordered `! LIMIT EXCEEDED` badge** (with `1.8s` pulsing dot gated by `SystemInformation.UIEffectsEnabled` / reduced motion).
  - Wire `MainShellForm`, `DashboardView` (`QuickAddProjectRequested` for `+ project →`), and `Program.cs` to live `IProjectService` while preserving optional defaults on `MainShellForm` constructors so all P2C/P2D tests continue compiling and running.

---

### 2. Exact File Ownership & Boundaries

| Track / Role | Owned Files (Create / Modify) | Strict Do-Not-Touch Boundary |
| :--- | :--- | :--- |
| **Track A1 (`@SamHambunan`)** | `src/StudioBench/Contracts/IProjectService.cs` (add `GetProjectById`, `DeleteDeliverable`), `src/StudioBench/Contracts/DomainEventTypes.cs` (add `ProjectDeliverableDeleted` constant only, without changing `All` count yet), `src/StudioBench/Data/Repositories/ProjectRepository.cs`, `src/StudioBench/Data/Repositories/DeliverableRepository.cs`, `src/StudioBench/Services/Validation/ProjectValidators.cs` (or P3 validation helper), `src/StudioBench/Services/ProjectService.cs`, `tests/StudioBench.Tests/ProjectRepositoryTests.cs`, `tests/StudioBench.Tests/ProjectServiceTests.cs` | Do **not** touch `ErrorCodes.cs`, `Invoice*`, `Payment*`, `PdfExportService`, `ClientService`, `StudioService`, `SettingsView`, `InvoicesView`, `SolutionScaffoldSmokeTests` counts, or `Contracts/Stage 1..4/*` |
| **Track A2 (`@rnznly`)** | `src/StudioBench/Forms/Views/ProjectsView.cs`, `src/StudioBench/Forms/Modals/ProjectEditorModal.cs`, `src/StudioBench/Forms/MainShellForm.cs` (replace `_projectsView` placeholder, keep `_invoicesView` placeholder & constructor defaults intact), `src/StudioBench/Forms/Views/DashboardView.cs` (add `QuickAddProjectRequested`, keep `+ invoice →` routing), `src/StudioBench/Program.cs` (register & inject `ProjectService`), `tests/StudioBench.Tests/MainShellAndViewsTests.cs` (update `ProjectsPlaceholderInstance` check -> `ProjectsViewInstance`), and `tests/StudioBench.Tests/ProjectsViewTests.cs` | Do **not** implement `InvoicesView`, `InvoiceEditorModal`, QuestPDF, `SettingsView` Restore execution, `ClientsView` Stage 2 summary drawer, or Phase 4 CSV/Diagnostics/Demo/Installer work |
| **QA Reviewer (`@tuboa2`)** | Review PR diff, run `dotnet test`, and validate against Stage 1–2 project rules & `CodeAnastasyaMinimal.md` §6.2 & §8.2 before merge to `main` | Formal Gate B QA & companion docs belong to **P3C** after `P3A` + `P3B` merge |

---

### 3. Technical Contract & Critical Pitfalls (Read Before Coding)

1. **Client Integrity Rules on Create vs. Update (`createProject` vs. `updateProject`):**
   - `CreateProject(CreateProjectRequest)` validates `clientId` exists **and `IsArchived == false`** (`404 ERR_NOT_FOUND` if missing; `409 ERR_INVALID_STATE_TRANSITION` if archived).
   - `UpdateProject(int projectId, CreateProjectRequest)` allows retaining the project's **existing** archived `ClientId` when editing other fields, but rejects reassigning to a *different* archived client (`409 ERR_INVALID_STATE_TRANSITION`) or missing client (`404 ERR_NOT_FOUND`).
   - Do **not** mutate `RevisionsUsed` via `UpdateProject`; revisions increment solely through `LogRevision`.
2. **Project Field Bounds, Trimming & Status Transition Matrix:**
   - Trim strings first (`InputSanitizer`): `Title` (`3..150` chars required), `Category` (optional, max `60` chars, whitespace -> `null`), `AgreedRate` (`0.00m .. 9999999.99m`, reject `> 2` decimal places via `MoneyConverter.HasValidCentPrecision`), `MaxRevisions` (`0 .. 99`, default `3`), `DueDate` (optional `DateOnly?` persisted as `yyyy-MM-dd`).
   - Enforce the canonical **Allowed `ProjectStatus` Transition Matrix** on both `UpdateProjectStatus` (`PATCH /projects/{projectId}/status`) and `UpdateProject` (when `Status` changes):
     - `Lead` -> `{ InProgress, Archived }`
     - `InProgress` -> `{ ForReview, Completed, Archived }`
     - `ForReview` -> `{ InProgress, Completed, Archived }`
     - `Completed` -> `{ InProgress, Archived }`
     - `Archived` -> `{ Lead, InProgress }`
     - Self-transitions or unlisted transitions return **`409 ERR_INVALID_STATE_TRANSITION`**.
   - Note SQLite trigger `TR_Projects_LockCurrency` automatically sets `StudioProfile.CurrencyLocked = 1` on `Projects` insert — never bypass triggers, and verify `SettingsView` / `StudioService` reflects the lock cleanly.
3. **Post-Increment Revision Limit Alert (`LogRevision`):**
   - `LogRevision(int projectId)` **must succeed** even when pre-increment `RevisionsUsed >= MaxRevisions` (incrementing `RevisionsUsed` atomically in SQLite).
   - After commit, **always publish `project.revision.logged`** (`{ projectId, revisionsUsed, maxRevisions, isOverLimit, projectTitle }`), and whenever **post-increment `revisionsUsed > maxRevisions`** (`isOverLimit == true`), **publish `project.revision.limit_exceeded` immediately after in FIFO order** (`{ projectId, projectTitle, clientId, revisionsUsed, maxRevisions }`).
   - Note that `MaxRevisions == 0` -> first `+1` sets `revisionsUsed = 1 > 0` and triggers `limit_exceeded`.
4. **Deliverables CRUD (`AddDeliverable`, `ToggleDeliverable`, `DeleteDeliverable`, `ListDeliverables`):**
   - Validate `Title` (`2..150` chars trimmed) on `AddDeliverable(projectId, title)`.
   - Return `404 ERR_NOT_FOUND` for unknown `projectId` / `deliverableId`.
   - Emit `project.deliverable.created`, `project.deliverable.toggled`, and `project.deliverable.deleted` strictly after commit (`DomainEventTypes.ProjectDeliverableDeleted`).
   - Dashboard KPI `HasPendingDeliverables` drill-down **must evaluate complete `ListDeliverables(projectId)`** across active/open projects (`IsCompleted == false`), including projects with `DueDate == null` or `DueDate > today + 7` (invalidate cached project/deliverable state cleanly after deliverable mutations).
5. **Post-Commit Synchronous Events & Live Cross-View Refresh:**
   - Emit `project.record.created`, `project.record.updated`, `project.status.changed`, `project.revision.logged`, `project.revision.limit_exceeded`, `project.deliverable.created`, `project.deliverable.toggled`, and `project.deliverable.deleted` via `IEventBus` (`DomainEventSources.ProjectService`).
   - Confirm `ClientsView` (`ActiveProjectsCount` badge/column) and `DashboardView` (`Active Projects`, `Pending Deliverables`, `Upcoming Deadlines`) listen to project/deliverable events (check existing subscriptions in `DashboardView.cs` / `ClientsView.cs` and add missing ones safely with `InvokeRequired`/`BeginInvoke` + `Dispose`).
6. **`ProjectsView` UI Styling & Accessibility ([`CodeAnastasyaMinimal.md`](https://github.com/rnznly/StudioBench/blob/main/Docs/CodeAnastasyaMinimal.md)):**
   - Page title lowercase `projects` (`Geist Pixel`); numbered sections in `TextMuted` (`01 — active work`, `02 — deliverables`, `03 — revisions`).
   - Status filter pills (`ALL`, `ACTIVE`, `LEAD`, `IN PROGRESS`, `FOR REVIEW`, `COMPLETED`, `ARCHIVED`) plus `HAS PENDING DELIVERABLES` toggle preset (handling `ActiveOnly` & `HasPendingDeliverables` from `DashboardView` KPI clicks), and **single inverted `Ink` primary CTA button (`new project`)**.
   - Hairline master-detail split separated by `1px` `Gray 200` rule; completed deliverable rows render strike-through + `TextMuted`; `03 — revisions` displays `RevisionsUsed / MaxRevisions` beside `+1 revision` and shows **`Background` + `2px` solid `Ink` border + bold `Ink` `! LIMIT EXCEEDED` badge** when `RevisionsUsed > MaxRevisions` (pulsing dot only when `UIEffectsEnabled` / `!reducedMotion`).
   - Maintain WCAG 2.1 AA (`#6e6e6e` Light / `#8a8a92` Dark `TextMuted` floor — never `#a3a3a3` text), `ControlBorder` (`>= 3.0:1`) resting interactive borders, `HighContrast` `SystemColors`, `WorkingArea`-clamped `ProjectEditorModal` with `Escape` + dirty-form guard + monochrome `ErrorProvider`, and constructor optionality on `MainShellForm` so existing P2C/P2D tests pass cleanly.

---

### 4. Acceptance Criteria Checklist
- [ ] `ProjectRepository`, `DeliverableRepository`, `ProjectService`, and validators implement `IProjectService` (`ListProjects`, `CreateProject`, `GetProjectById`, `UpdateProject`, `UpdateProjectStatus`, `LogRevision`, `ListDeliverables`, `AddDeliverable`, `ToggleDeliverable`, `DeleteDeliverable`) using raw `Microsoft.Data.Sqlite` (`MoneyConverter` integer cents <-> C# `decimal`, `PRAGMA foreign_keys = ON`) with zero EF Core.
- [ ] All project field constraints, archived-client guards (create vs. edit), `ProjectStatus` transition matrix (`409 ERR_INVALID_STATE_TRANSITION`), post-increment `revisionsUsed > maxRevisions` FIFO event emission, and currency lock trigger (`TR_Projects_LockCurrency`) pass unit tests.
- [ ] `ProjectsView` (`Ctrl+3`) replaces the Projects placeholder in `MainShellForm` with `CodeAnastasya Minimal` styling, filter pills (`ALL`, `ACTIVE`, `HAS PENDING DELIVERABLES`, status pills), master-detail project editor & deliverables checklist (add/toggle/delete), `+1 revision`, and `2px` `Ink`-bordered `! LIMIT EXCEEDED` alert badge (with reduced-motion support).
- [ ] `DashboardView` (`+ project →`, `ActiveOnly`, `HasPendingDeliverables`) and `ClientsView` (`ActiveProjectsCount`) stay synchronized in real time when projects or deliverables change.
- [ ] `node tests/validate-contracts.cjs`, `python tests/validate_reference_schema.py -v`, `dotnet build StudioBench.sln -c Release --no-restore` (`0` warnings, `0` errors), and `dotnet test StudioBench.sln -c Release --no-build --verbosity normal` pass `100%`.
- [ ] Strictly zero `P3B` (Invoices/PDF/Restore UI) or Phase 4 (`CSV`/`Diagnostics`/`DemoSeed`/`setup.iss`) code leaks into `P3A`.

---

### 5. Verification Commands
```powershell
python tests/validate_reference_schema.py -v
node tests/validate-contracts.cjs
dotnet restore StudioBench.sln
dotnet build StudioBench.sln -c Release --no-restore
dotnet test StudioBench.sln -c Release --no-build --verbosity normal
```

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Phase 3 Overview & Downstream Slices:** [[Contracts/Phase 3/phase_3_overview|phase_3_overview.md]] · [[Contracts/Phase 3/P3B/p3b_github_issue|p3b_github_issue.md]] · [[Contracts/Phase 3/P3C/p3c_github_issue|p3c_github_issue.md]]
- **Contracts & Design:** [[Contracts/Stage 1/openapi|Stage 1 OpenAPI]] · [[Contracts/Stage 2/openapi_stage_2|Stage 2 OpenAPI]] · [[Contracts/Stage 2/events_stage_2|Stage 2 Events]] · [[Contracts/Stage 2/validation_requirements_stage_2|Stage 2 Validation]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
