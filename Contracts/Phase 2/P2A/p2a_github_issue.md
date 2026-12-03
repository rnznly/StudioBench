# [P2A] Scaffold .NET 8 WinForms Solution, Frozen Contracts & Smoke Tests

| Field | Value |
| :--- | :--- |
| **Issue Title** | `[P2A] Scaffold .NET 8 WinForms Solution, Frozen Contracts & Smoke Tests` |
| **Suggested Labels** | `phase-2`, `p2a`, `scaffold`, `contracts` |
| **Assignee** | `@rnznly` (Reenznly — Project Lead, Frontend & Backend) |
| **Reviewer** | `@SamHambunan` (Sam Hambunan) or `@tuboa2` (Efren Pongase) (minimum 1 non-author review required) |
| **Target Branch** | `feat/p2a-solution-scaffold` |
| **Repository** | `StudioBench` (`https://github.com/rnznly/StudioBench`) |
| **Depends On** | None (First Phase 2 slice; unblocks `P2B`) |
| **OpenAPI Spec** | `Contracts/Phase 2/P2A/p2a_openapi.yaml` ([[Contracts/Phase 2/P2A/p2a_openapi\|p2a_openapi.md]], `1.0.2-p2a`) |

---

## Copy-Paste GitHub Issue Body

**Owner:** `@rnznly` (Reenznly) · **Peer Reviewers:** `@SamHambunan` (Sam Hambunan) / `@tuboa2` (Efren Pongase) · **Branch:** `feat/p2a-solution-scaffold`  
**Contract References (`main`):**
- Slice Overview: [Contracts/Phase 2/phase_2_overview.md](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/phase_2_overview.md)
- P2A OpenAPI Spec: [Contracts/Phase 2/P2A/p2a_openapi.yaml](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2A/p2a_openapi.yaml) · [Contracts/Phase 2/P2A/p2a_openapi.md](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2A/p2a_openapi.md) (`1.0.2-p2a`)
- Parent Stage 1 Contracts: [Contracts/Stage 1/openapi.yaml](https://github.com/rnznly/StudioBench/blob/main/Contracts/Stage%201/openapi.yaml) (`1.0.2-stage1`) · [Contracts/Stage 1/events_schema.md](https://github.com/rnznly/StudioBench/blob/main/Contracts/Stage%201/events_schema.md)
- Architecture & Tech Stack: [Docs/trd.md](https://github.com/rnznly/StudioBench/blob/main/Docs/trd.md) · [Docs/backend_architecture.md](https://github.com/rnznly/StudioBench/blob/main/Docs/backend_architecture.md)

### Agent Context Summary

You are implementing **Phase 2 Slice A (P2A)** for **StudioBench**, a 100% offline **.NET 8 (`net8.0-windows`) Windows Forms** freelance studio workspace backed by local **SQLite** (`%LocalAppData%\StudioBench\studio.db`) via raw `Microsoft.Data.Sqlite` + `Data/schema.sql` + `PRAGMA user_version;`.

- **Zero HTTP server & Zero ORM:** Do **not** add `ASP.NET Core`, `Kestrel`, `EF Core`, or `EF Core migrations`. Every OpenAPI path in [Contracts/Phase 2/P2A/p2a_openapi.yaml](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2A/p2a_openapi.yaml) and [Contracts/Stage 1/openapi.yaml](https://github.com/rnznly/StudioBench/blob/main/Contracts/Stage%201/openapi.yaml) maps 1-to-1 to local C# `IService` methods under `StudioBench.Contracts`.
- **How `p2a_openapi.yaml` maps to C# code:**
  - `StudioBench.Models` contains all 19 frozen schemas (`BootstrapRuntimeInfo`, `ScaffoldCheckResult`, `ContractCatalog`, `DomainEventEnvelope`, `FieldError`, `ErrorResponse`, `StudioProfile`, `CreateClientRequest`, `Client`, `CreateProjectRequest`, `Project`, `Deliverable`, `InvoiceItemInput`, `InvoiceItem`, `CreateInvoiceRequest`, `Invoice`, `RecordPaymentRequest`, `Payment`, `DashboardSummary`), enums (`ProjectStatus`, `InvoiceStatus`, `PaymentMethod`), and `ServiceResult<T>`.
  - `StudioBench.Contracts` contains all 12 frozen service/infrastructure interfaces (`IAppBootstrapService`, `IContractCatalogService`, `IDatabaseInitializer`, `IEventBus`, `IAppLogger`, `IDateProvider`, `IStudioService`, `IClientService`, `IProjectService`, `IInvoiceService`, `IPdfExportService`, `IDashboardService`) plus frozen constant classes (`DomainEventTypes` [17 events], `DomainEventSources` [6 sources], `ErrorCodes` [8 codes], `ValidationRuleCodes` [9 codes]).
  - Monetary values use C# `decimal` (never `float` or `double`), rounded via `MidpointRounding.AwayFromZero`, with `CurrencySymbol = "₱"` as default on `StudioProfile`.
  - `DomainEventEnvelope.SchemaVersion` is fixed to `"1.0"` (string), distinct from SQLite's integer `PRAGMA user_version` database schema version.

---

### Strict Slice Boundaries (What P2A Owns vs. Exclusions)

#### P2A Owns (Implement Only These)
- Solution & `.csproj` files (`StudioBench.sln`, `src/StudioBench/StudioBench.csproj`, `tests/StudioBench.Tests/StudioBench.Tests.csproj`)
- All frozen `StudioBench.Contracts` interfaces & constants
- All frozen `StudioBench.Models` DTOs, enums, `DomainEventEnvelope`, `ErrorResponse`, `FieldError`, and `ServiceResult<T>`
- Minimal P2A bootstrap & contract catalog implementations (`AppBootstrapService`, `ContractCatalogService`) matching [p2a_openapi.yaml](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2A/p2a_openapi.yaml) (`isP2BBackendWired: false`)
- Minimal `src/StudioBench/Data/schema.sql` placeholder comment file (so `CopyToOutputDirectory=PreserveNewest` verifies output copy without prematurely writing P2B DDL)
- Empty/placeholder `src/StudioBench/Assets/Fonts/.gitkeep` directory marker (so `Assets/Fonts/` packaging rule exists without P2C `.ttf` assets)
- Minimal compilable `MainShellForm.cs` WinForms stub and `Program.cs` entry point
- `tests/StudioBench.Tests/SolutionScaffoldSmokeTests.cs` smoke tests

#### P2A Must NOT Implement (Explicitly Deferred)
- **NO P2B persistence or backend logic:** Do NOT write `CREATE TABLE` DDL in `Data/schema.sql`, `SqliteConnectionFactory`, `DatabaseInitializer`, SQLite repositories, `InMemoryEventBus` runtime implementation, `AppLogger` file writer, input validators, or `StudioService` / `ClientService` / `DashboardService` implementations (`P2B` owns those).
- **NO P2C UI Views or Styling:** Do NOT implement `CodeAnastasyaMinimal` themes/palettes, bundled `.ttf` font registration, sidebar navigation, `DashboardView`, `ClientsView`, `ProjectsView`, `InvoicesView`, or `SettingsView` (`P2C` owns those).
- **NO Phase 3 or P2D work:** Do NOT implement `ProjectService`, `InvoiceService`, `PdfExportService` (QuestPDF templates), or full QA/boundary test matrices (`Phase 3` & `P2D` own those).
- **NO Doc Edits:** Do NOT modify `Docs/`, `Contracts/`, `Original/`, `StudioBench Index.md`, or `README.md`.

---

### Target File Tree

```text
StudioBench.sln
src/
  StudioBench/
    StudioBench.csproj
    Program.cs
    Contracts/
      IAppBootstrapService.cs
      IContractCatalogService.cs
      IDatabaseInitializer.cs
      IEventBus.cs
      IAppLogger.cs
      IDateProvider.cs
      IStudioService.cs
      IClientService.cs
      IProjectService.cs
      IInvoiceService.cs
      IPdfExportService.cs
      IDashboardService.cs
      DomainEventTypes.cs
      DomainEventSources.cs
      ErrorCodes.cs
      ValidationRuleCodes.cs
    Models/
      ServiceResult.cs
      ErrorResponse.cs
      FieldError.cs
      DomainEventEnvelope.cs
      BootstrapRuntimeInfo.cs
      ScaffoldCheckResult.cs
      ContractCatalog.cs
      StudioProfile.cs
      ClientDtos.cs
      ProjectDtos.cs
      DeliverableDtos.cs
      InvoiceDtos.cs
      PaymentDtos.cs
      DashboardSummary.cs
      Enums.cs
    Services/
      AppBootstrapService.cs
      ContractCatalogService.cs
    Forms/
      MainShellForm.cs
    Data/
      schema.sql                  # P2A placeholder comment only (P2B populates DDL)
    Assets/
      Fonts/
        .gitkeep                  # Placeholder marker (P2C adds Geist / Source Serif 4 .ttf)
tests/
  StudioBench.Tests/
    StudioBench.Tests.csproj
    SolutionScaffoldSmokeTests.cs
```

---

### `.csproj` & Package Rules (per [Docs/trd.md](https://github.com/rnznly/StudioBench/blob/main/Docs/trd.md))

1. **`src/StudioBench/StudioBench.csproj`**
   - `<OutputType>WinExe</OutputType>`
   - `<TargetFramework>net8.0-windows</TargetFramework>`
   - `<UseWindowsForms>true</UseWindowsForms>`
   - `<LangVersion>12.0</LangVersion>`
   - `<Nullable>enable</Nullable>` and `<ImplicitUsings>enable</ImplicitUsings>`
   - `<ApplicationHighDpiMode>SystemAware</ApplicationHighDpiMode>`
   - NuGet `<PackageReference>`:
     - `Microsoft.Data.Sqlite` (raw parameterized SQLite; **zero EF Core**)
     - `QuestPDF` (Community License; contract/build dependency only in P2A)
   - `<ItemGroup>` content rules:
     - `Data\schema.sql` with `<CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>`
     - `Assets\Fonts\*.ttf` with `<CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>`
   - `<ItemGroup>` assembly visibility:
     - `<InternalsVisibleTo Include="StudioBench.Tests" />`
2. **`tests/StudioBench.Tests/StudioBench.Tests.csproj`**
   - `<TargetFramework>net8.0-windows</TargetFramework>`
   - `<UseWindowsForms>true</UseWindowsForms>`
   - `<LangVersion>12.0</LangVersion>`, `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`, `<IsPackable>false</IsPackable>`
   - NuGet `<PackageReference>`: `Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio`
   - `<ProjectReference Include="..\..\src\StudioBench\StudioBench.csproj" />`

---

### Acceptance Criteria

- [ ] `StudioBench.sln`, `src/StudioBench/StudioBench.csproj`, and `tests/StudioBench.Tests/StudioBench.Tests.csproj` build cleanly in `Release` with zero warnings treated as errors and zero EF Core / ASP.NET packages.
- [ ] All 12 interfaces (`IAppBootstrapService`, `IContractCatalogService`, `IDatabaseInitializer`, `IEventBus`, `IAppLogger`, `IDateProvider`, `IStudioService`, `IClientService`, `IProjectService`, `IInvoiceService`, `IPdfExportService`, `IDashboardService`) and `ServiceResult<T>` exist in `StudioBench.Contracts` / `StudioBench.Models` matching [p2a_openapi.md](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2A/p2a_openapi.md) ([p2a_openapi.yaml](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2A/p2a_openapi.yaml)).
- [ ] All 13 Stage 1 domain DTO schemas, enums (`ProjectStatus`: `Lead`, `InProgress`, `ForReview`, `Completed`, `Archived`; `InvoiceStatus`: `Draft`, `Unpaid`, `Partial`, `Paid`, `Overdue`; `PaymentMethod`: `Cash`, `BankTransfer`, `EWallet`, `Check`, `Other`), `StudioProfile.CurrencySymbol = "₱"`, `CreateProjectRequest` defaults (`Status = Lead`, `MaxRevisions = 3`), and `decimal` monetary fields match [Contracts/Stage 1/openapi.yaml](https://github.com/rnznly/StudioBench/blob/main/Contracts/Stage%201/openapi.yaml) (`1.0.2-stage1`).
- [ ] `ErrorCodes` exports the exact 8 Stage 1 error codes (`ERR_VALIDATION_FAILED`, `ERR_NOT_FOUND`, `ERR_DUPLICATE_INVOICE_NO`, `ERR_ENTITY_IN_USE`, `ERR_INVOICE_EMPTY`, `ERR_OVERPAYMENT_NOT_ALLOWED`, `ERR_INVALID_STATE_TRANSITION`, `ERR_STORAGE_IO`), and `ValidationRuleCodes` exports all 9 rule codes (`REQUIRED`, `MIN_LENGTH`, `MAX_LENGTH`, `RANGE`, `PATTERN`, `DATE_ORDER`, `MIN_ITEMS`, `REQUIRED_TABLES`, `EMPTY_DATASET`).
- [ ] `DomainEventEnvelope` (`SchemaVersion = "1.0"`), `DomainEventTypes` (17 events), and `DomainEventSources` (6 producers) match [Contracts/Stage 1/events_schema.md](https://github.com/rnznly/StudioBench/blob/main/Contracts/Stage%201/events_schema.md) verbatim.
- [ ] `AppBootstrapService.GetRuntimeInfo()` returns `isP2BBackendWired = false` and resolves `%LocalAppData%\StudioBench\{studio.db,app.log,ui-prefs.json}`, and `Data/schema.sql` (placeholder comment only) copies to the build output directory.
- [ ] `MainShellForm.cs` compiles cleanly as a minimal WinForms shell stub with zero P2C views or fonts, and `Program.cs` launches cleanly.
- [ ] `SolutionScaffoldSmokeTests.cs` verifies all frozen constants, DTO defaults, `Data/schema.sql` output copy, `AppBootstrapService`, and `ContractCatalogService` and passes under `dotnet test`.
- [ ] Zero P2B SQLite DDL/repositories, P2C UI views, Phase 3 services, or P2D boundary suites were added (`@rnznly` assignee; `@SamHambunan` / `@tuboa2` peer review before merge).

---

### Verification Commands

```powershell
dotnet restore StudioBench.sln
dotnet build StudioBench.sln -c Release --no-restore
dotnet test StudioBench.sln -c Release --no-build --verbosity normal
```

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Phase 2 Contracts:** [[Contracts/Phase 2/phase_2_overview|phase_2_overview.md]], [[Contracts/Phase 2/P2A/p2a_openapi|p2a_openapi.md]], [[Contracts/Phase 2/P2B/p2b_openapi|p2b_openapi.md]], [[Contracts/Phase 2/P2B/p2b_github_issue|p2b_github_issue.md]]
- **Parent Stage 1 Contracts:** [[Contracts/Stage 1/contracts_stage_1|contracts_stage_1.md]], [[Contracts/Stage 1/openapi|openapi.md]], [[Contracts/Stage 1/events_schema|events_schema.md]], [[Contracts/Stage 1/validation_requirements|validation_requirements.md]]
- **Architecture & Delivery Docs:** [[Docs/trd|trd.md]], [[Docs/backend_architecture|backend_architecture.md]], [[Docs/implementation_plan|implementation_plan.md]], [[Docs/mvp_implementation_plan|mvp_implementation_plan.md]]
