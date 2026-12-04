# Phase 2 Execution Slice Overview — StudioBench

## Metadata

| Field | Value |
| :--- | :--- |
| **Document ID** | `PHASE2-OVERVIEW` |
| **Project** | `StudioBench` (Offline Freelancer & Creative Studio Workspace) |
| **Repository** | `https://github.com/rnznly/StudioBench` |
| **Team Roster** | Reenznly (`@rnznly` — Project Lead, Frontend & Backend) · Sam Hambunan (`@SamHambunan` — Backend) · Efren Pongase (`@tuboa2` — Backend, QA & Documentation) |
| **Status** | `Active (P2A Merged & Reconciled — P2B Ready — P2C/P2D Planned Next)` |
| **Canonical Baseline** | [[Contracts/Stage 1/contracts_stage_1\|Stage 1 Contracts]] (`1.0.3-stage1`) · [[Docs/backend_architecture\|backend_architecture.md]] · [[Docs/database_schema\|database_schema.md]] |

---

## 1. Phase 2 Slicing Roadmap

Phase 2 of [[Docs/implementation_plan|implementation_plan.md]] and Slices 1–2 of [[Docs/mvp_implementation_plan|mvp_implementation_plan.md]] are decomposed into deterministic, non-overlapping vertical execution slices so parallel coding agents and human teammates can implement, review, and test incrementally without merge conflicts:

| Slice | Name & Status | Branch | Primary Owner(s) | Contract Artifacts | Scope Summary |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **P2A** | **Solution Scaffold & Frozen Contracts** *(Merged & Reconciled — PR `#3` / `3b5c87e` + `1.0.3`)* | `feat/p2a-solution-scaffold` *(merged)* | Reenznly (`@rnznly`) | [[Contracts/Phase 2/P2A/p2a_openapi\|p2a_openapi.md]], `p2a_openapi.yaml`, [[Contracts/Phase 2/P2A/p2a_github_issue\|p2a_github_issue.md]] | `.sln` / `.csproj` setup (`.NET 8` `net8.0-windows`, `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`, `Microsoft.Data.Sqlite`, `QuestPDF`, `Assets/Fonts/.gitkeep` copied, xUnit test project), `.github/workflows/ci.yml`, frozen `StudioBench.Models` & `StudioBench.Contracts` (`3` paths / `3` ops, `21` schemas incl. `UpdateStudioProfileRequest` & `ExportResult`, `21` frozen events, `12` service interfaces), `MainShellForm.cs` (`MinimumSize(800,440)`, `WorkingArea` clamp), `Program.cs` exception handlers, placeholder `Data/schema.sql`, and scaffold smoke tests |
| **P2B** | **Embedded SQLite & Stage 1 Core Backend** *(Ready — `1.0.3-p2b`)* | `feat/p2b-core-backend` | Sam Hambunan (`@SamHambunan`, Track B1) & Reenznly (`@rnznly`, Track B2), QA with Efren Pongase (`@tuboa2`) | [[Contracts/Phase 2/P2B/p2b_openapi\|p2b_openapi.md]], `p2b_openapi.yaml`, [[Contracts/Phase 2/P2B/p2b_github_issue\|p2b_github_issue.md]] | Full `Data/schema.sql` (`8` tables, `7` indexes, `StudioProfile` seed), `SqliteConnectionFactory`, `DatabaseInitializer` (`PRAGMA user_version = 1` + `001_InitialSchema`), `AppLogger`, `InMemoryEventBus`, validators, repositories & services for `System`, `Studio`, `Clients` (incl. `POST /clients/{clientId}/unarchive` + `ActiveProjectsCount`), and `Dashboard` shell KPIs (`8` paths / `10` ops, `13` schemas, `7` active events), `Program.cs` wiring, and `SolutionScaffoldSmokeTests.cs` + P2B tests |
| **P2C** | **WinForms UI Shell & Views** *(Planned Later)* | `feat/p2c-ui-shell` *(planned)* | Reenznly (`@rnznly`) with Efren Pongase (`@tuboa2`) UI QA | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] *(contract pack planned)* | `MainShellForm` (`224px` sidebar collapsing to `56–64px` icon rail `< 1024px`, `2` nav groups `01 — WORKSPACE` & `02 — STUDIO`, `System`/`Light`/`Dark` + `HighContrast`, `Ctrl+1..5` shortcuts, dirty-form guard), `SettingsView` (`Clear Logo`, `%LocalAppData%\StudioBench\assets\`), `ClientsView` (`ActiveProjectsCount` column, `Show Archived`, unarchive), `DashboardView` KPI shell + drill-down presets, monochrome `ErrorProvider`, `IEventBus` UI subscriptions (`InvokeRequired`/`BeginInvoke` + `Dispose`) |
| **P2D** | **Phase 2 QA & Contract Verification** *(Planned Later — Strictly Phase 2 QA)* | `feat/p2d-phase2-qa` *(planned)* | Efren Pongase (`@tuboa2`) with Reenznly (`@rnznly`) & Sam Hambunan (`@SamHambunan`) | [[Docs/implementation_plan\|implementation_plan.md]] *(contract pack planned)* | Clean-launch `%LocalAppData%\StudioBench\studio.db` verification, Phase 2 UI + backend regression checks (`1.0.3-p2b`), and Phase 2 exit sign-off before Phase 3 (`Projects`, `Invoices`, `Payments`, `QuestPDF`) |

---

## 2. Dependency DAG

```mermaid
flowchart TD
    DOCS["Stage 1 Frozen Contracts & Core Docs (1.0.3-stage1, CodeAnastasyaMinimal)"]
    P2A["P2A: Solution Scaffold & Frozen C# Contracts (Merged PR #3 + 1.0.3)"]
    B1["P2B Track B1 (Sam Hambunan / @SamHambunan): Data/schema.sql, SqliteConnectionFactory, DatabaseInitializer, Repositories & SolutionScaffoldSmokeTests.cs"]
    B2["P2B Track B2 (Reenznly / @rnznly): AppLogger, InMemoryEventBus, Validators, Core Services & Program.cs Wiring"]
    P2B["P2B Integration & Core Backend Tests (feat/p2b-core-backend)"]
    P2C["Planned Later - P2C: WinForms UI Shell, Views & Theme Engine (CodeAnastasya Minimal)"]
    P2D["Planned Later - P2D: Phase 2 QA & Contract Verification (Strictly Phase 2)"]
    P3["Phase 3: Projects, Deliverables, Revisions, Invoices, Draft Edit, Payments, RefreshOverdueStatuses & QuestPDF"]
    P4["Phase 4: Full Dashboard Sync, Stage 3-4 Ops, 33 Boundary Tests & Inno Setup Release"]

    DOCS --> P2A
    P2A --> B1
    B1 --> B2
    B1 --> P2B
    B2 --> P2B
    P2B --> P2C
    P2C --> P2D
    P2D --> P3
    P3 --> P4
```

---

## 3. Branch & Pull Request Policy

Aligned with [[Docs/implementation_plan|implementation_plan.md]]:
1. **Protected `main` Branch:** Direct commits to `main` are prohibited during active slice work; `main` must always restore, build (`dotnet build`), pass `dotnet test`, and pass `.github/workflows/ci.yml` (`windows-latest`).
2. **Slice Branch Status & Naming:**
   - **P2A (`Merged & Reconciled`):** `feat/p2a-solution-scaffold` merged into `main` via `PR #3` (`3b5c87e`) and reconciled to `1.0.3-p2a` via `PR #4` (`6a713c6`) and `PR #5` (`1177d0c`).
   - **P2B (`Ready`):** `feat/p2b-core-backend` (branched from reconciled `main`; Track B1 and Track B2 may branch sub-branches off `feat/p2b-core-backend` or commit in separate disjoint file sets).
   - **Planned P2C / P2D:** `feat/p2c-ui-shell`, `feat/p2d-phase2-qa`.
3. **Peer Review Gate:** Every PR requires approval from **at least one non-author reviewer** among `Reenznly` (`@rnznly`), `Sam Hambunan` (`@SamHambunan`), and `Efren Pongase` (`@tuboa2`) before merging into `main`, with `dotnet restore`, `dotnet build`, and `dotnet test` verified green.

---

## 4. Strict Slice Non-Overlap Boundaries

| Slice | Owns (Permitted Changes) | Strictly Excluded (Do NOT Implement or Modify Here) |
| :--- | :--- | :--- |
| **P2A** (`feat/p2a-solution-scaffold`, *Merged + `1.0.3`*) | `StudioBench.sln`, `.github/workflows/ci.yml`, `src/StudioBench/StudioBench.csproj` (`net8.0-windows`, `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`, `Microsoft.Data.Sqlite`, `QuestPDF`, `Data\schema.sql` & `Assets\Fonts\.gitkeep` + `*.ttf` copy rules, `InternalsVisibleTo="StudioBench.Tests"`), `tests/StudioBench.Tests/StudioBench.Tests.csproj` (xUnit), frozen `StudioBench.Models` (`21` schemas, `CreateInvoiceStatus`, `UpdateStudioProfileRequest`, `ExportResult`, `StudioProfile.IsConfigured`, `Client.ActiveProjectsCount`, `Invoice.CurrencySymbol`), frozen `StudioBench.Contracts` (`12` service interfaces incl. `UnarchiveClient`, `UpdateDraftInvoice`, `RefreshOverdueStatuses`; `21` events; `8` error codes; `9` rule codes), minimal `Data/schema.sql` placeholder comment, `MainShellForm.cs` stub (`MinimumSize(800,440)`, `WorkingArea` clamp), `Program.cs` exception handlers, `SolutionScaffoldSmokeTests.cs` | SQLite DDL tables/indexes, repository implementations, `DatabaseInitializer` logic, `InMemoryEventBus` or service business logic (owned by **P2B**); [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] styled UI views/fonts (owned by **P2C**); Phase 3 `Projects`/`Invoices`/`QuestPDF` implementations; full QA boundary suite (Phase 4); EF Core; runtime HTTP servers |
| **P2B** (`feat/p2b-core-backend`, *`1.0.3-p2b`*) | **Track B1 (`Sam Hambunan` / `@SamHambunan`):** Full `Data/schema.sql` (`8` tables, `7` indexes, `4` currency/snapshot triggers, `INTEGER` minor-unit money columns, `StudioProfile Id=1` seed with `CurrencySymbol = "₱"` & `CurrencyLocked = 0`), `SqliteConnectionFactory`, `DatabaseInitializer` (recovers interrupted restores, rejects non-empty unversioned or newer DBs intact, `PRAGMA foreign_keys = ON;`, `PRAGMA user_version = 1` & `SchemaMigrations` `001_InitialSchema` when `user_version == 0`), `StudioProfileRepository`, `ClientRepository` (`ActiveProjectsCount` + `Unarchive`), `DashboardRepository`, **plus ownership of `tests/StudioBench.Tests/SolutionScaffoldSmokeTests.cs`** (updating the P2A placeholder check to an `8`-table + `7`-index + `4`-trigger DDL check) and data-layer tests.<br>**Track B2 (`Reenznly` / `@rnznly`):** `AppLogger`, `InMemoryEventBus` (synchronous post-commit FIFO + `AppLogger` exception isolation), input trimming/validators, `StudioService` (`UpdateProfile(UpdateStudioProfileRequest)` enforcing `409` currency lock after first project/invoice, `ExportResult` on `ExportBackup`), `ClientService` (`UnarchiveClient`), `DashboardService`, `AppBootstrapService` (`isP2BBackendWired: true`), `Program.cs` composition root + logger wiring, and service/bus tests in `tests/StudioBench.Tests/` | Editing frozen `P2A` interface/DTO signatures unless via formal change control; EF Core; runtime HTTP endpoints; Phase 3 `ProjectRepository` / `DeliverableRepository` / `InvoiceRepository` / `PaymentRepository` / `ProjectService` / `InvoiceService` (`UpdateDraftInvoice`, `RefreshOverdueStatuses`) / `PdfExportService`; Stage 2–4 ops (invoice voiding, DB restore, CSV revenue export, diagnostics bundle, `MigrationService`, `DemoSeedService`); **P2C** WinForms views/theming; **P2D** UI QA; Phase 4 `33`-test boundary matrix & `setup.iss` |
| **P2C** *(Planned)* | WinForms `MainShellForm` (`224px` sidebar / `56–64px` icon rail `< 1024px`, `2` groups `01 — WORKSPACE` / `02 — STUDIO`, `ThemeMode` + `HighContrast`, `Ctrl+1..5` shortcuts, dirty-form guard), `SettingsView` (`Clear Logo`, `%LocalAppData%\StudioBench\assets\`), `ClientsView` (`ActiveProjectsCount`, unarchive), `DashboardView` shell + KPI drill-down presets, bundled `Assets/Fonts/*.ttf` (`PrivateFontCollection`), monochrome `ErrorProvider`, `IEventBus` UI subscriptions (`InvokeRequired`/`BeginInvoke` + `Dispose`) | Modifying SQLite schema/repositories (`P2B`) or implementing Phase 3 Projects/Invoices/QuestPDF |
| **P2D** *(Planned — Strictly Phase 2 QA)* | Phase 2 end-to-end UI + backend verification, clean `%LocalAppData%\StudioBench\studio.db` first-launch smoke checks, and `1.0.3-p2b` contract parity sign-off before Phase 3 | Phase 3/4 feature implementation, Stage 4 `33`-test boundary suite ([[Contracts/Stage 4/boundary_tests_stage_4\|boundary_tests_stage_4.md]]), and `installer/setup.iss` (all owned by Phase 4) |

---

## 5. Multi-Agent GitHub Issue Execution Protocol

Coding agents executing Phase 2 tasks work strictly from the self-contained slice contract packs under `Contracts/Phase 2/`:

1. **P2A Baseline (`feat/p2a-solution-scaffold` — Merged `PR #3` + Reconciled `1.0.3-p2a`):**
   - `Contracts/Phase 2/P2A/p2a_openapi.yaml` (and [[Contracts/Phase 2/P2A/p2a_openapi|p2a_openapi.md]]) + [[Contracts/Phase 2/P2A/p2a_github_issue|p2a_github_issue.md]] define the landed `1.0.3-p2a` C# scaffold, `.github/workflows/ci.yml`, `21` frozen schemas, `21` event constants, and `12` service interfaces.
   - Verified green via `dotnet restore StudioBench.sln`, `dotnet build StudioBench.sln -c Release --no-restore`, and `dotnet test StudioBench.sln -c Release --no-build`.
2. **Executing P2B (`feat/p2b-core-backend`, `1.0.3-p2b`):**
   - Read `Contracts/Phase 2/P2B/p2b_openapi.yaml` (and [[Contracts/Phase 2/P2B/p2b_openapi|p2b_openapi.md]]) alongside [[Contracts/Phase 2/P2B/p2b_github_issue|p2b_github_issue.md]].
   - Dispatch **1 agent** sequentially, or stage **Track B1** repository types ahead of **Track B2** service wiring (zero file overlap, though `StudioBench.Contracts` has no repository interfaces so Track B2 compiles against Track B1's `Data/Repositories/*.cs` signatures):
     - **Track B1 (`Sam Hambunan` / `@SamHambunan`):** `Data/schema.sql`, `SqliteConnectionFactory`, `DatabaseInitializer`, `StudioProfileRepository`, `ClientRepository`, `DashboardRepository`, `tests/StudioBench.Tests/SolutionScaffoldSmokeTests.cs` (`8`-table + `7`-index + `4`-trigger update), and data-layer tests.
     - **Track B2 (`Reenznly` / `@rnznly`):** `AppLogger`, `InMemoryEventBus`, validators, `StudioService`, `ClientService`, `DashboardService`, `AppBootstrapService` (`isP2BBackendWired: true`), `Program.cs` composition wiring, and service/bus tests.
   - Verify all mandatory P2B invariants before opening the PR (`dotnet test`):
     - **Raw SQLite & C#-Only Money:** `Microsoft.Data.Sqlite` + `Data/schema.sql` (`INTEGER` minor-unit cent columns, `CurrencyLocked` & `IssuedPresentationJson` persistence-internal columns + `4` triggers) + `PRAGMA foreign_keys = ON;` on every connection (zero EF Core). Never use SQLite `SUM`/`*`/`-`/`=` on `INTEGER` minor-unit money columns — read/write checked `Int64` cents (`GetInt64 / 100m`) and compute/round strictly in C# `decimal` (`MidpointRounding.AwayFromZero`).
     - **Seeded `StudioProfile`, Currency Lock & `UpdateStudioProfileRequest`:** `DatabaseInitializer` seeds `StudioProfile (Id = 1)` with `OwnerName = ""`, `CurrencyLocked = 0`, and `CurrencySymbol = "₱"` so `GET /studio/profile` returns `isConfigured: false` cleanly; `PUT /studio/profile` accepts `UpdateStudioProfileRequest` validating `StudioName` & `OwnerName` (`2..100` chars), returning `StudioProfile` (`isConfigured: true`), and rejecting `currencySymbol` changes after the first project or invoice (`409 ERR_INVALID_STATE_TRANSITION`).
     - **Client Unarchive, Backup `ExportResult` & Dashboard:** `IClientService.UnarchiveClient` restores archived clients (`client.record.unarchived`) and populates `ActiveProjectsCount`; `IStudioService.ExportBackup` forbids overwriting active `studio.db` and returns `ExportResult`; `DashboardSummary` uses injected `IDateProvider` for local 7-day deadlines (`InProgress | ForReview` active projects; `Unpaid`/`Partial`/`Overdue` unpaid totals excluding `Draft`, `Paid`, `Void`).
     - **Schema Version Disambiguation:** Keep `PRAGMA user_version` out of `Data/schema.sql`; `DatabaseInitializer` sets `PRAGMA user_version = 1` + `001_InitialSchema` only when `user_version == 0` (rejecting `> currentAppVersion`). SQLite's integer `PRAGMA user_version` is distinct from `DomainEventEnvelope.schemaVersion = "1.0"` (`string`).
3. **Hand-Off to Planned P2C & P2D:**
   - Once `feat/p2b-core-backend` passes peer review and merges into `main`, `Reenznly` (`@rnznly`) opens `feat/p2c-ui-shell` to bind `MainShellForm` and initial views (`SettingsView`, `ClientsView`, `DashboardView` KPI shell) against tested `P2B` services using [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]], followed by `Efren Pongase` (`@tuboa2`) running `feat/p2d-phase2-qa` (Phase 2 QA only) with review support from `Reenznly` (`@rnznly`) and `Sam Hambunan` (`@SamHambunan`) before Phase 3 begins.

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Phase 2 Slice Contracts:** [[Contracts/Phase 2/P2A/p2a_openapi|p2a_openapi.md]] · [[Contracts/Phase 2/P2A/p2a_github_issue|p2a_github_issue.md]] · [[Contracts/Phase 2/P2B/p2b_openapi|p2b_openapi.md]] · [[Contracts/Phase 2/P2B/p2b_github_issue|p2b_github_issue.md]]
- **Stage Baseline:** [[Contracts/Stage 1/contracts_stage_1|Stage 1 Contracts]]
- **Core Planning & Architecture:** [[Docs/mvp_implementation_plan|mvp_implementation_plan.md]] · [[Docs/implementation_plan|implementation_plan.md]] · [[Docs/backend_architecture|backend_architecture.md]] · [[Docs/database_schema|database_schema.md]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
