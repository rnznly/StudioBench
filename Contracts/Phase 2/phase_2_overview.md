# Phase 2 Execution Slice Overview — StudioBench

## Metadata

| Field | Value |
| :--- | :--- |
| **Document ID** | `PHASE2-OVERVIEW` |
| **Project** | `StudioBench` (Offline Freelancer & Creative Studio Workspace) |
| **Repository** | `https://github.com/rnznly/StudioBench` |
| **Team Roster** | Reenznly (`@rnznly` — Project Lead, Frontend & Backend) · Sam Hambunan (`@SamHambunan` — Backend) · Efren Pongase (`@tuboa2` — Backend, QA & Documentation) |
| **Status** | `Active (P2A & P2B Ready — P2C/P2D Planned Next)` |
| **Canonical Baseline** | [[Contracts/Stage 1/contracts_stage_1\|Stage 1 Contracts]] (`1.0.2-stage1`) · [[Docs/backend_architecture\|backend_architecture.md]] · [[Docs/database_schema\|database_schema.md]] |

---

## 1. Phase 2 Slicing Roadmap

Phase 2 of [[Docs/implementation_plan|implementation_plan.md]] and Slices 1–2 of [[Docs/mvp_implementation_plan|mvp_implementation_plan.md]] are decomposed into deterministic, non-overlapping vertical execution slices so parallel coding agents and human teammates can implement, review, and test incrementally without merge conflicts:

| Slice | Name & Status | Branch | Primary Owner(s) | Contract Artifacts | Scope Summary |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **P2A** | **Solution Scaffold & Frozen Contracts** *(Ready)* | `feat/p2a-solution-scaffold` | Reenznly (`@rnznly`) | [[Contracts/Phase 2/P2A/p2a_openapi\|p2a_openapi.md]], `p2a_openapi.yaml`, [[Contracts/Phase 2/P2A/p2a_github_issue\|p2a_github_issue.md]] | `.sln` / `.csproj` setup (`.NET 8` `net8.0-windows`, `Microsoft.Data.Sqlite`, `QuestPDF`, xUnit test project), frozen `StudioBench.Models` & `StudioBench.Contracts` (`3` bootstrap/catalog ops + all Stage 1 DTOs/interfaces), stub `MainShellForm.cs`, placeholder `Data/schema.sql`, and scaffold smoke tests |
| **P2B** | **Embedded SQLite & Stage 1 Core Backend** *(Ready)* | `feat/p2b-core-backend` | Sam Hambunan (`@SamHambunan`, Track B1) & Reenznly (`@rnznly`, Track B2), QA with Efren Pongase (`@tuboa2`) | [[Contracts/Phase 2/P2B/p2b_openapi\|p2b_openapi.md]], `p2b_openapi.yaml`, [[Contracts/Phase 2/P2B/p2b_github_issue\|p2b_github_issue.md]] | Full `Data/schema.sql` (`8` tables, `7` indexes, `StudioProfile` seed), `SqliteConnectionFactory`, `DatabaseInitializer`, `AppLogger`, `InMemoryEventBus`, validators, repositories & services for `System`, `Studio`, `Clients`, and `Dashboard` (`7` paths / `9` ops, `6` events), `Program.cs` wiring, and P2B unit/integration tests |
| **P2C** | **WinForms UI Shell & Views** *(Planned Later)* | `feat/p2c-ui-shell` *(planned)* | Reenznly (`@rnznly`) with Efren Pongase (`@tuboa2`) UI QA | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] *(contract pack planned)* | `MainShellForm` (`224px` sidebar, `System`/`Light`/`Dark` theme switcher, bundled `.ttf` fonts), `SettingsView`, `ClientsView` (`Show Archived` toggle, modals), `DashboardView` 4-cell hairline KPI row, monochrome `ErrorProvider`, and `IEventBus` UI subscriptions (`InvokeRequired`/`BeginInvoke` + `Dispose`) |
| **P2D** | **Phase 2 QA & Contract Verification** *(Planned Later)* | `feat/p2d-phase2-qa` *(planned)* | Efren Pongase (`@tuboa2`) with Reenznly (`@rnznly`) & Sam Hambunan (`@SamHambunan`) | [[Docs/implementation_plan\|implementation_plan.md]] *(contract pack planned)* | Clean-launch `%LocalAppData%\StudioBench\studio.db` verification, full Phase 2 regression/contract compliance checks, and sign-off before Phase 3 (`Projects`, `Invoices`, `Payments`, `QuestPDF`) |

---

## 2. Dependency DAG

```mermaid
flowchart TD
    DOCS["Stage 1 Frozen Contracts & Core Docs (prd, trd, backend_architecture, database_schema, CodeAnastasyaMinimal)"]
    P2A["P2A: Solution Scaffold & Frozen C# Contracts (feat/p2a-solution-scaffold)"]
    B1["P2B Track B1 (Sam Hambunan / @SamHambunan): Data/schema.sql, SqliteConnectionFactory, DatabaseInitializer & Repositories"]
    B2["P2B Track B2 (Reenznly / @rnznly): AppLogger, InMemoryEventBus, Validators, Core Services & Program.cs Wiring"]
    P2B["P2B Integration & Core Backend Tests (feat/p2b-core-backend)"]
    P2C["Planned Later - P2C: WinForms UI Shell, Views & Theme Engine (CodeAnastasya Minimal)"]
    P2D["Planned Later - P2D: Phase 2 End-to-End QA & Contract Verification"]
    P3["Phase 3: Projects, Deliverables, Revisions, Invoices, Payments & QuestPDF"]

    DOCS --> P2A
    P2A --> B1
    P2A --> B2
    B1 --> P2B
    B2 --> P2B
    P2B --> P2C
    P2C --> P2D
    P2D --> P3
```

---

## 3. Branch & Pull Request Policy

Aligned with [[Docs/implementation_plan|implementation_plan.md]]:
1. **Protected `main` Branch:** Direct commits to `main` are prohibited during active slice work; `main` must always restore, build (`dotnet build`), and pass `dotnet test`.
2. **Slice Branch Naming:**
   - **P2A:** `feat/p2a-solution-scaffold` (branched from `main`)
   - **P2B:** `feat/p2b-core-backend` (branched from `main` after `P2A` merges, or rebased cleanly onto the merged `P2A` commit; Track B1 and Track B2 may branch sub-branches off `feat/p2b-core-backend` or commit in separate disjoint file sets)
   - **Planned P2C / P2D:** `feat/p2c-ui-shell`, `feat/p2d-phase2-qa`
3. **Peer Review Gate:** Every PR requires approval from **at least one non-author reviewer** among `Reenznly` (`@rnznly`), `Sam Hambunan` (`@SamHambunan`), and `Efren Pongase` (`@tuboa2`) before merging into `main`, with `dotnet restore`, `dotnet build`, and `dotnet test` verified green.

---

## 4. Strict Slice Non-Overlap Boundaries

| Slice | Owns (Permitted Changes) | Strictly Excluded (Do NOT Implement or Modify Here) |
| :--- | :--- | :--- |
| **P2A** (`feat/p2a-solution-scaffold`) | `StudioBench.sln`, `src/StudioBench/StudioBench.csproj` (`net8.0-windows`, `UseWindowsForms=true`, `LangVersion=12.0`, `ApplicationHighDpiMode=SystemAware`, `Microsoft.Data.Sqlite`, `QuestPDF`, `CopyToOutputDirectory=PreserveNewest`, `InternalsVisibleTo="StudioBench.Tests"`), `tests/StudioBench.Tests/StudioBench.Tests.csproj` (xUnit), frozen `StudioBench.Models` DTOs/enums/`ServiceResult<T>`/`ErrorResponse`, frozen `StudioBench.Contracts` (`IAppBootstrapService`, `IContractCatalogService`, `IDatabaseInitializer`, `IEventBus`, `IAppLogger`, `IDateProvider`, `IStudioService`, `IClientService`, `IProjectService`, `IInvoiceService`, `IPdfExportService`, `IDashboardService`), minimal `Data/schema.sql` placeholder comment, minimal compilable `MainShellForm.cs` stub, `SolutionScaffoldSmokeTests.cs` | SQLite DDL tables/indexes, repository implementations, `DatabaseInitializer` logic, `InMemoryEventBus` or service business logic (owned by **P2B**); [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] styled UI views/fonts (owned by **P2C**); Phase 3 `Projects`/`Invoices`/`QuestPDF` implementations; full QA boundary suite (**P2D** / Phase 4); EF Core; runtime HTTP servers |
| **P2B** (`feat/p2b-core-backend`) | **Track B1 (`Sam Hambunan` / `@SamHambunan`):** Full `Data/schema.sql` (`8` tables, `7` indexes, `StudioProfile Id=1` seed with `CurrencySymbol = "₱"`), `SqliteConnectionFactory`, `DatabaseInitializer` (`PRAGMA foreign_keys = ON;`, `PRAGMA user_version = 1`, `SchemaMigrations` baseline row), `StudioProfileRepository`, `ClientRepository`, `DashboardRepository`.<br>**Track B2 (`Reenznly` / `@rnznly`):** `AppLogger`, `InMemoryEventBus` (synchronous post-commit FIFO + `AppLogger` exception isolation), input trimming/validators, `StudioService`, `ClientService`, `DashboardService`, `Program.cs` composition root wiring, `P2B` backend unit & integration tests in `tests/StudioBench.Tests/` | Editing frozen `P2A` interface/DTO signatures unless via formal change control; EF Core; runtime HTTP endpoints; `unarchive` client endpoint (absent in Stage 1); Phase 3 `ProjectRepository` / `DeliverableRepository` / `InvoiceRepository` / `PaymentRepository` / `ProjectService` / `InvoiceService` / `PdfExportService`; Stage 2–4 ops (invoice voiding, DB restore, CSV revenue export, diagnostics bundle, `MigrationService`, `DemoSeedService`); **P2C** WinForms views/theming; **P2D** full UI/release QA |
| **P2C** *(Planned)* | WinForms `MainShellForm` (`224px` sidebar, `ThemeMode` switcher), `SettingsView`, `ClientsView`, `DashboardView`, bundled `Assets/Fonts/*.ttf` loading (`PrivateFontCollection`), monochrome `ErrorProvider`, `IEventBus` subscriptions (`InvokeRequired`/`BeginInvoke` + `Dispose`) | Modifying SQLite schema/repositories (`P2B`) or implementing Phase 3 Projects/Invoices/QuestPDF |
| **P2D** *(Planned)* | Phase 2 end-to-end UI + backend verification, clean `%LocalAppData%\StudioBench\studio.db` first-launch smoke checks, contract parity sign-off | Phase 3/4 feature implementation |

---

## 5. Multi-Agent GitHub Issue Execution Protocol

Coding agents executing Phase 2 tasks work strictly from the self-contained slice contract packs under `Contracts/Phase 2/`:

1. **Executing P2A (`feat/p2a-solution-scaffold`):**
   - Read `Contracts/Phase 2/P2A/p2a_openapi.yaml` (and [[Contracts/Phase 2/P2A/p2a_openapi|p2a_openapi.md]]) for exact `1.0.2-p2a` C# project settings, namespaces, frozen `IService` interfaces, `DomainEventEnvelope`, `ErrorResponse` (`8` error codes / `9` rule codes), and all `13` Stage 1 domain DTO schemas.
   - Follow [[Contracts/Phase 2/P2A/p2a_github_issue|p2a_github_issue.md]] for exact file ownership, `.csproj` settings, and acceptance checklist (`dotnet restore`, `dotnet build`, `dotnet test`).
   - Do **not** implement SQLite DDL or service business logic; leave `P2B` interfaces cleanly stubbed/unimplemented only where P2A contracts require compilation.
2. **Executing P2B (`feat/p2b-core-backend` after P2A merges):**
   - Read `Contracts/Phase 2/P2B/p2b_openapi.yaml` (and [[Contracts/Phase 2/P2B/p2b_openapi|p2b_openapi.md]]) alongside [[Contracts/Phase 2/P2B/p2b_github_issue|p2b_github_issue.md]].
   - Dispatch **1 agent** sequentially or **2 parallel agents** with zero file overlap:
     - **Track B1 (`Sam Hambunan` / `@SamHambunan`):** `Data/schema.sql`, `SqliteConnectionFactory`, `DatabaseInitializer`, `StudioProfileRepository`, `ClientRepository`, `DashboardRepository`, and data-layer tests.
     - **Track B2 (`Reenznly` / `@rnznly`):** `AppLogger`, `InMemoryEventBus`, validators, `StudioService`, `ClientService`, `DashboardService`, `Program.cs` composition wiring, and service/bus tests.
   - Verify all mandatory P2B invariants before opening the PR (`dotnet test`):
     - **Raw SQLite Only:** `Microsoft.Data.Sqlite` + `Data/schema.sql` + `PRAGMA foreign_keys = ON;` on every connection (zero EF Core).
     - **Seeded Profile vs. `PUT` Validation:** `DatabaseInitializer` seeds `StudioProfile (Id = 1)` with `OwnerName = ""` and `CurrencySymbol = "₱"` so `GET /studio/profile` succeeds immediately; `PUT /studio/profile` validates `OwnerName` (`2..100` chars) and optional fields cleanly.
     - **Decimal & Local Dates:** Monetary sums/balances use C# `decimal` rounded with `MidpointRounding.AwayFromZero`; `DashboardSummary` uses injected `IDateProvider` for local 7-day deadlines (`InProgress | ForReview` active projects, `Void`-excluded unpaid totals).
     - **Schema Version Disambiguation:** SQLite `PRAGMA user_version = 1` (`integer` in `DatabaseInitResult` / `SchemaMigrations`) is distinct from `DomainEventEnvelope.schemaVersion = "1.0"` (`string`).
3. **Hand-Off to Planned P2C & P2D:**
   - Once `feat/p2b-core-backend` passes peer review and merges into `main`, `Reenznly` (`@rnznly`) opens `feat/p2c-ui-shell` to bind `MainShellForm` and views against the tested `P2B` services using [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]], followed by `Efren Pongase` (`@tuboa2`) running `feat/p2d-phase2-qa` with QA/review support from `Reenznly` (`@rnznly`) and `Sam Hambunan` (`@SamHambunan`).

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Phase 2 Slice Contracts:** [[Contracts/Phase 2/P2A/p2a_openapi|p2a_openapi.md]] · [[Contracts/Phase 2/P2A/p2a_github_issue|p2a_github_issue.md]] · [[Contracts/Phase 2/P2B/p2b_openapi|p2b_openapi.md]] · [[Contracts/Phase 2/P2B/p2b_github_issue|p2b_github_issue.md]]
- **Stage Baseline:** [[Contracts/Stage 1/contracts_stage_1|Stage 1 Contracts]]
- **Core Planning & Architecture:** [[Docs/mvp_implementation_plan|mvp_implementation_plan.md]] · [[Docs/implementation_plan|implementation_plan.md]] · [[Docs/backend_architecture|backend_architecture.md]] · [[Docs/database_schema|database_schema.md]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
