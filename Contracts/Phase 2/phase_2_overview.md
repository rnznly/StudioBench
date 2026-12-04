# Phase 2 Execution Slice Overview — StudioBench

## Metadata

| Field | Value |
| :--- | :--- |
| **Document ID** | `PHASE2-OVERVIEW` |
| **Project** | `StudioBench` (Offline Freelancer & Creative Studio Workspace) |
| **Repository** | `https://github.com/rnznly/StudioBench` |
| **Team Roster** | Reenznly (`@rnznly` — Project Lead, Frontend & Backend) · Sam Hambunan (`@SamHambunan` — Backend) · Efren Pongase (`@tuboa2` — Backend, QA & Documentation) |
| **Status** | `Complete (P2A–P2D Merged — Phase 2 Gate B Cleared / PR #12 / 3708dd7)` |
| **Canonical Baseline** | [[Contracts/Stage 1/contracts_stage_1\|Stage 1 Contracts]] (`1.0.3-stage1`) · [[Docs/backend_architecture\|backend_architecture.md]] · [[Docs/database_schema\|database_schema.md]] |

---

## 1. Phase 2 Slicing Roadmap

Phase 2 of [[Docs/implementation_plan|implementation_plan.md]] and Slices 1–2 of [[Docs/mvp_implementation_plan|mvp_implementation_plan.md]] are decomposed into deterministic, non-overlapping vertical execution slices so parallel coding agents and human teammates can implement, review, and test incrementally without merge conflicts:

| Slice | Name & Status | Branch | Primary Owner(s) | Contract Artifacts | Scope Summary |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **P2A** | **Solution Scaffold & Frozen Contracts** *(Merged & Reconciled — PR `#3` / `3b5c87e` + `1.0.3`)* | `feat/p2a-solution-scaffold` *(merged)* | Reenznly (`@rnznly`) | [[Contracts/Phase 2/P2A/p2a_openapi\|p2a_openapi.md]], `p2a_openapi.yaml`, [[Contracts/Phase 2/P2A/p2a_github_issue\|p2a_github_issue.md]] | `.sln` / `.csproj` setup (`.NET 8` `net8.0-windows`, `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`, `Microsoft.Data.Sqlite`, `QuestPDF`, `Assets/Fonts/.gitkeep` copied, xUnit test project), `.github/workflows/ci.yml`, frozen `StudioBench.Models` & `StudioBench.Contracts` (`3` paths / `3` ops, `21` schemas incl. `UpdateStudioProfileRequest` & `ExportResult`, `21` frozen events, `12` service interfaces), `MainShellForm.cs` (`MinimumSize(800,440)`, `WorkingArea` clamp), `Program.cs` exception handlers, placeholder `Data/schema.sql`, and scaffold smoke tests |
| **P2B** | **Embedded SQLite & Stage 1 Core Backend** *(Merged — `PR #6` / `PR #7` / `f8df0c5`, `1.0.3-p2b`)* | `feat/p2b-core-backend` *(merged)* | Sam Hambunan (`@SamHambunan`, Track B1) & Reenznly (`@rnznly`, Track B2), QA with Efren Pongase (`@tuboa2`) | [[Contracts/Phase 2/P2B/p2b_openapi\|p2b_openapi.md]], `p2b_openapi.yaml`, [[Contracts/Phase 2/P2B/p2b_github_issue\|p2b_github_issue.md]] | Full `Data/schema.sql` (`8` tables, `7` indexes, `4` triggers, `StudioProfile` seed), `SqliteConnectionFactory`, `DatabaseInitializer` (`PRAGMA user_version = 1` + `001_InitialSchema`), `AppLogger`, `InMemoryEventBus`, validators, repositories & services for `System`, `Studio`, `Clients` (incl. `POST /clients/{clientId}/unarchive` + `ActiveProjectsCount`), and `Dashboard` shell KPIs (`8` paths / `10` ops, `13` schemas, `7` active events), `Program.cs` wiring, and `52` passing xUnit tests (`AppBootstrapService` `isP2BBackendWired: true` `Program.cs` wiring deferred to `P2C`) |
| **P2C** | **WinForms UI Shell & Views** *(Merged — `PR #11` / `80aff92`, Issue `#9`)* | `feat/p2c-ui-shell` *(merged)* | Reenznly (`@rnznly`) with Efren Pongase (`@tuboa2`) UI QA & Sam Hambunan (`@SamHambunan`) | [[Contracts/Phase 2/P2C/p2c_github_issue\|p2c_github_issue.md]], [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] | Bundled `Assets/Fonts/*.ttf` (`7` OFL fonts), `ThemeManager` & `UiPrefsStore` (`System`/`Light`/`Dark` + `HighContrast`), `MainShellForm` (`224px` sidebar collapsing to `60px` icon rail `< 1024px`, `AutoScroll` nav host, `TabStop` + `Enter`/`Space`, `2` nav groups `01 — WORKSPACE` & `02 — STUDIO`, `Ctrl+1..5` shortcuts, dirty-form guard), `SettingsView` (`Clear Logo`, `%LocalAppData%\StudioBench\assets\`), `ClientsView` (`ActiveProjectsCount`, `Show Archived`, unarchive), `DashboardView` KPI shell + drill-down presets, `MonochromeErrorProvider`, `IEventBus` UI subscriptions (`InvokeRequired`/`BeginInvoke` + `Dispose`), and `Program.cs` (`AppBootstrapService` `isP2BBackendWired: true`) |
| **P2D** | **Phase 2 QA & Contract Verification** *(Merged — `PR #12` / `3708dd7`, Issue `#10`)* | `feat/p2d-phase2-qa` *(merged)* | Efren Pongase (`@tuboa2`) with Reenznly (`@rnznly`) & Sam Hambunan (`@SamHambunan`) | [[Contracts/Phase 2/P2D/p2d_github_issue\|p2d_github_issue.md]], [[Docs/implementation_plan\|implementation_plan.md]] | Clean-launch `%LocalAppData%\StudioBench\studio.db` verification, Phase 2 UI + backend regression checks (`1.0.3-p2b` + [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] §8.2 accessibility/DPI audit), `Phase2QaAuditTests` (`67/67` passing), and Phase 2 Gate B exit sign-off unblocking [[Contracts/Phase 3/phase_3_overview\|Phase 3]] (`Projects`, `Invoices`, `Payments`, `QuestPDF`) |

---

## 2. Dependency DAG

```mermaid
flowchart TD
    DOCS["Stage 1 Frozen Contracts & Core Docs (1.0.3-stage1, CodeAnastasyaMinimal)"]
    P2A["P2A: Solution Scaffold & Frozen C# Contracts (Merged PR #3 + 1.0.3)"]
    B1["P2B Track B1 (Sam Hambunan / @SamHambunan): Data/schema.sql, SqliteConnectionFactory, DatabaseInitializer, Repositories & SolutionScaffoldSmokeTests.cs"]
    B2["P2B Track B2 (Reenznly / @rnznly): AppLogger, InMemoryEventBus, Validators, Core Services & Program.cs Wiring"]
    P2B["P2B Integration & Core Backend Tests (Merged PR #6 & PR #7)"]
    P2C["P2C WinForms UI Shell, Views & Theme Engine (Merged PR #11 / #9)"]
    P2D["P2D Phase 2 QA & Contract Verification (Merged PR #12 / #10)"]
    P3["Phase 3 (P3A–P3C): Projects, Deliverables, Revisions, Invoices, Draft Edit, Payments, Void, RefreshOverdueStatuses, QuestPDF & Restore"]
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
   - **P2B (`Merged`):** `feat/p2b-core-backend` (`PR #7` / `f8df0c5`) and vault reconciliation (`PR #6` / `64f0dde`) merged cleanly into `main` with `52` passing xUnit tests.
   - **P2C (`Merged`):** `feat/p2c-ui-shell` (`PR #11` / `80aff92`, closing Issue `#9`) merged into `main` with `64` passing xUnit tests.
   - **P2D (`Merged`):** `feat/p2d-phase2-qa` (`PR #12` / `3708dd7`, closing Issue `#10`, per [[Contracts/Phase 2/P2D/p2d_github_issue|p2d_github_issue.md]]) completed Phase 2 Gate B (`67` passing xUnit tests) and unblocked [[Contracts/Phase 3/phase_3_overview|Phase 3]].
3. **Peer Review Gate:** Every PR requires approval from **at least one non-author reviewer** among `Reenznly` (`@rnznly`), `Sam Hambunan` (`@SamHambunan`), and `Efren Pongase` (`@tuboa2`) before merging into `main`, with `dotnet restore`, `dotnet build`, and `dotnet test` verified green.

---

## 4. Strict Slice Non-Overlap Boundaries

| Slice | Owns (Permitted Changes) | Strictly Excluded (Do NOT Implement or Modify Here) |
| :--- | :--- | :--- |
| **P2A** (`feat/p2a-solution-scaffold`, *Merged + `1.0.3`*) | `StudioBench.sln`, `.github/workflows/ci.yml`, `src/StudioBench/StudioBench.csproj` (`net8.0-windows`, `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`, `Microsoft.Data.Sqlite`, `QuestPDF`, `Data\schema.sql` & `Assets\Fonts\.gitkeep` + `*.ttf` copy rules, `InternalsVisibleTo="StudioBench.Tests"`), `tests/StudioBench.Tests/StudioBench.Tests.csproj` (xUnit), frozen `StudioBench.Models` (`21` schemas, `CreateInvoiceStatus`, `UpdateStudioProfileRequest`, `ExportResult`, `StudioProfile.IsConfigured`, `Client.ActiveProjectsCount`, `Invoice.CurrencySymbol`), frozen `StudioBench.Contracts` (`12` service interfaces incl. `UnarchiveClient`, `UpdateDraftInvoice`, `RefreshOverdueStatuses`; `21` events; `8` error codes; `9` rule codes), minimal `Data/schema.sql` placeholder comment, `MainShellForm.cs` stub (`MinimumSize(800,440)`, `WorkingArea` clamp), `Program.cs` exception handlers, `SolutionScaffoldSmokeTests.cs` | SQLite DDL tables/indexes, repository implementations, `DatabaseInitializer` logic, `InMemoryEventBus` or service business logic (owned by **P2B**); [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] styled UI views/fonts (owned by **P2C**); Phase 3 `Projects`/`Invoices`/`QuestPDF` implementations; full QA boundary suite (Phase 4); EF Core; runtime HTTP servers |
| **P2B** (`feat/p2b-core-backend`, *Merged `PR #6` / `PR #7`*) | **Track B1 (`Sam Hambunan` / `@SamHambunan`):** Full `Data/schema.sql` (`8` tables, `7` indexes, `4` currency/snapshot triggers, `INTEGER` minor-unit money columns, `StudioProfile Id=1` seed with `CurrencySymbol = "₱"` & `CurrencyLocked = 0`), `SqliteConnectionFactory`, `DatabaseInitializer` (recovers interrupted restores, rejects non-empty unversioned or newer DBs intact, `PRAGMA foreign_keys = ON;`, `PRAGMA user_version = 1` & `SchemaMigrations` `001_InitialSchema` when `user_version == 0`), `StudioProfileRepository`, `ClientRepository` (`ActiveProjectsCount` + `Unarchive`), `DashboardRepository`, **plus ownership of `tests/StudioBench.Tests/SolutionScaffoldSmokeTests.cs`** (updating the P2A placeholder check to an `8`-table + `7`-index + `4`-trigger DDL check) and data-layer tests.<br>**Track B2 (`Reenznly` / `@rnznly`):** `AppLogger`, `InMemoryEventBus` (synchronous post-commit FIFO + `AppLogger` exception isolation), input trimming/validators, `StudioService` (`UpdateProfile(UpdateStudioProfileRequest)` enforcing `409` currency lock after first project/invoice, `ExportResult` on `ExportBackup`), `ClientService` (`UnarchiveClient`), `DashboardService`, `Program.cs` composition root + logger wiring, and service/bus tests in `tests/StudioBench.Tests/` (`AppBootstrapService` `isP2BBackendWired` constructor parameter landed in `PR #6`; `Program.cs` wiring completed in `P2C`) | Editing frozen `P2A` interface/DTO signatures unless via formal change control; EF Core; runtime HTTP endpoints; Phase 3 `ProjectRepository` / `DeliverableRepository` / `InvoiceRepository` / `PaymentRepository` / `ProjectService` / `InvoiceService` (`UpdateDraftInvoice`, `RefreshOverdueStatuses`) / `PdfExportService`; Stage 2–4 ops (invoice voiding, DB restore, CSV revenue export, diagnostics bundle, `MigrationService`, `DemoSeedService`); **P2C** WinForms views/theming; **P2D** UI QA; Phase 4 `33`-test boundary matrix & `setup.iss` |
| **P2C** (`feat/p2c-ui-shell`, *Merged `PR #11` / `80aff92`*) | WinForms `MainShellForm` (`224px` sidebar / `60px` icon rail `< 1024px`, `2` groups `01 — WORKSPACE` / `02 — STUDIO`, `ThemeMode` + `HighContrast`, `Ctrl+1..5` shortcuts, dirty-form guard), `SettingsView` (`Clear Logo`, `%LocalAppData%\StudioBench\assets\`), `ClientsView` (`ActiveProjectsCount`, `Show Archived`, unarchive), `DashboardView` shell + KPI drill-down presets, bundled `Assets/Fonts/*.ttf` (`PrivateFontCollection`), `UiPrefsStore` (`ui-prefs.json`), monochrome `ErrorProvider`, `IEventBus` UI subscriptions (`InvokeRequired`/`BeginInvoke` + `Dispose`), and `Program.cs` UI + `AppBootstrapService(..., isP2BBackendWired: true)` wiring (see [[Contracts/Phase 2/P2C/p2c_github_issue\|p2c_github_issue.md]]) | Modifying SQLite schema/repositories (`P2B`), frozen `StudioBench.Contracts`/`Models`, or implementing Phase 3 Projects/Invoices/QuestPDF |
| **P2D** (`feat/p2d-phase2-qa`, *Merged `PR #12` / `3708dd7`*) | Phase 2 end-to-end UI + backend verification, clean `%LocalAppData%\StudioBench\studio.db` first-launch smoke checks, `1.0.3-p2b` contract parity, `Phase2QaAuditTests`, and [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] §8.2 accessibility/DPI sign-off before Phase 3 (see [[Contracts/Phase 2/P2D/p2d_github_issue\|p2d_github_issue.md]]) | Phase 3/4 feature implementation, Stage 4 `33`-test boundary suite ([[Contracts/Stage 4/boundary_tests_stage_4\|boundary_tests_stage_4.md]]), and `installer/setup.iss` (all owned by Phase 4) |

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
3. **Completed P2C & Gate B Sign-Off in P2D:**
   - `P2B` (`PR #6` / `64f0dde` & `PR #7` / `f8df0c5`), `P2C` (`PR #11` / `80aff92`), and `P2D` (`PR #12` / `3708dd7`) are all merged into `main`, clearing Phase 2 Gate B. Phase 3 continues in [[Contracts/Phase 3/phase_3_overview|phase_3_overview.md]].

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Downstream Roadmap:** [[Contracts/Phase 3/phase_3_overview|phase_3_overview.md]]
- **Phase 2 Slice Contracts:** [[Contracts/Phase 2/P2A/p2a_openapi|p2a_openapi.md]] · [[Contracts/Phase 2/P2A/p2a_github_issue|p2a_github_issue.md]] · [[Contracts/Phase 2/P2B/p2b_openapi|p2b_openapi.md]] · [[Contracts/Phase 2/P2B/p2b_github_issue|p2b_github_issue.md]] · [[Contracts/Phase 2/P2C/p2c_github_issue|p2c_github_issue.md]] · [[Contracts/Phase 2/P2D/p2d_github_issue|p2d_github_issue.md]]
- **Stage Baseline:** [[Contracts/Stage 1/contracts_stage_1|Stage 1 Contracts]]
- **Core Planning & Architecture:** [[Docs/mvp_implementation_plan|mvp_implementation_plan.md]] · [[Docs/implementation_plan|implementation_plan.md]] · [[Docs/backend_architecture|backend_architecture.md]] · [[Docs/database_schema|database_schema.md]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
