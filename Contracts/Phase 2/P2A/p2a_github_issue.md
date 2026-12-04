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
| **OpenAPI Spec** | `Contracts/Phase 2/P2A/p2a_openapi.yaml` ([[Contracts/Phase 2/P2A/p2a_openapi\|p2a_openapi.md]], `1.0.3-p2a`) |
| **Status** | Merged & Reconciled (PR #3 / 3b5c87e + 1.0.3) |

---

## Copy-Paste GitHub Issue Body

**Owner:** `@rnznly` (Reenznly) · **Peer Reviewers:** `@SamHambunan` (Sam Hambunan) / `@tuboa2` (Efren Pongase) · **Branch:** `feat/p2a-solution-scaffold` · **Status:** `Merged & Reconciled (PR #3 / 3b5c87e + 1.0.3)`  
**Contract References (`main`):**
- Slice Overview: [Contracts/Phase 2/phase_2_overview.md](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/phase_2_overview.md)
- P2A OpenAPI Spec: [Contracts/Phase 2/P2A/p2a_openapi.yaml](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2A/p2a_openapi.yaml) · [Contracts/Phase 2/P2A/p2a_openapi.md](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2A/p2a_openapi.md) (`1.0.3-p2a`)
- Parent Stage 1 Contracts: [Contracts/Stage 1/openapi.yaml](https://github.com/rnznly/StudioBench/blob/main/Contracts/Stage%201/openapi.yaml) (`1.0.3-stage1`) · [Contracts/Stage 1/events_schema.md](https://github.com/rnznly/StudioBench/blob/main/Contracts/Stage%201/events_schema.md)
- Architecture & Tech Stack: [Docs/trd.md](https://github.com/rnznly/StudioBench/blob/main/Docs/trd.md) · [Docs/backend_architecture.md](https://github.com/rnznly/StudioBench/blob/main/Docs/backend_architecture.md)

### Agent Context Summary

You are implementing **Phase 2 Slice A (P2A)** for **StudioBench**, a 100% offline **.NET 8 (`net8.0-windows`) Windows Forms** freelance studio workspace backed by local **SQLite** (`%LocalAppData%\StudioBench\studio.db`) via raw `Microsoft.Data.Sqlite` + `Data/schema.sql` + `PRAGMA user_version;`.

- **Zero HTTP server & Zero ORM:** Do **not** add `ASP.NET Core`, `Kestrel`, `EF Core`, or `EF Core migrations`. Every OpenAPI path in [Contracts/Phase 2/P2A/p2a_openapi.yaml](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2A/p2a_openapi.yaml) and [Contracts/Stage 1/openapi.yaml](https://github.com/rnznly/StudioBench/blob/main/Contracts/Stage%201/openapi.yaml) maps 1-to-1 to local C# `IService` methods under `StudioBench.Contracts`.
- **How `p2a_openapi.yaml` maps to C# code:**
  - `StudioBench.Models` contains all 21 frozen schemas (`BootstrapRuntimeInfo`, `ScaffoldCheckResult`, `ContractCatalog`, `DomainEventEnvelope`, `FieldError`, `ErrorResponse`, `UpdateStudioProfileRequest`, `StudioProfile`, `ExportResult`, `CreateClientRequest`, `Client`, `CreateProjectRequest`, `Project`, `Deliverable`, `InvoiceItemInput`, `InvoiceItem`, `CreateInvoiceRequest`, `Invoice`, `RecordPaymentRequest`, `Payment`, `DashboardSummary`), enums (`ProjectStatus`, `CreateInvoiceStatus`, `InvoiceStatus` [noting `Void` arrives in Stage 2/Phase 3], `PaymentMethod`), and `ServiceResult<T>`.
  - `StudioBench.Contracts` contains all 12 frozen service/infrastructure interfaces (`IAppBootstrapService`, `IContractCatalogService`, `IDatabaseInitializer`, `IEventBus` [`Publish(DomainEventEnvelope)`], `IAppLogger`, `IDateProvider` [`Today` `DateOnly`, `UtcNow` `DateTimeOffset`], `IStudioService`, `IClientService`, `IProjectService`, `IInvoiceService`, `IPdfExportService`, `IDashboardService`) plus frozen constant classes (`DomainEventTypes` [21 events], `DomainEventSources` [6 sources], `ErrorCodes` [8 codes, `EntityInUse` reserved for SQLite `ON DELETE RESTRICT`], `ValidationRuleCodes` [9 codes]).
  - Monetary values use C# `decimal` (never `float` or `double`), rounded via `MidpointRounding.AwayFromZero`, with `CurrencySymbol = "₱"` as default on `StudioProfile`, `UpdateStudioProfileRequest`, and `Invoice`.
  - `DomainEventEnvelope.SchemaVersion` is fixed to `"1.0"` (string), distinct from SQLite's integer `PRAGMA user_version` database schema version, and `CorrelationId` is decorated with `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`.

---

### Strict Slice Boundaries (What P2A Owns vs. Exclusions)

#### P2A Owns (Implement Only These)
- Solution, CI workflow, & `.csproj` files (`StudioBench.sln`, `.github/workflows/ci.yml`, `src/StudioBench/StudioBench.csproj`, `tests/StudioBench.Tests/StudioBench.Tests.csproj`)
- All frozen `StudioBench.Contracts` interfaces & constants (including `IStudioService.UpdateProfile(UpdateStudioProfileRequest)` / `ExportBackup` -> `ServiceResult<ExportResult>`, `IClientService.UnarchiveClient`, `IInvoiceService.UpdateDraftInvoice` / `RefreshOverdueStatuses`, `IPdfExportService.ExportInvoicePdf` -> `ServiceResult<ExportResult>`)
- All frozen `StudioBench.Models` DTOs (`StudioProfile` with `Id { get; init; }` and `IsConfigured`, `UpdateStudioProfileRequest`, `ExportResult`, `Client.ActiveProjectsCount`, `Invoice.CurrencySymbol`), enums (`CreateInvoiceStatus`, `InvoiceStatus`), `DomainEventEnvelope`, `ErrorResponse`, `FieldError`, and `ServiceResult<T>`
- Minimal P2A bootstrap & contract catalog implementations (`AppBootstrapService` accepting optional `IEventBus?` and verifying `app.log` append writability with sanitized errors; `ContractCatalogService` returning `1.0.3-stage1`) matching [p2a_openapi.yaml](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2A/p2a_openapi.yaml) (`isP2BBackendWired: false`)
- Minimal `src/StudioBench/Data/schema.sql` placeholder comment file (so `CopyToOutputDirectory=PreserveNewest` verifies output copy without prematurely writing P2B DDL)
- Empty/placeholder `src/StudioBench/Assets/Fonts/.gitkeep` directory marker copied with `CopyToOutputDirectory=PreserveNewest` (so `FontsDirectoryReady == true` in build output without P2C `.ttf` assets)
- Minimal compilable `MainShellForm.cs` WinForms stub (`MinimumSize = new Size(800, 440)`, `AutoScroll = true`, startup working-area bounds clamping) and `Program.cs` entry point (`Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException)`, `Application.ThreadException`, and `AppDomain.CurrentDomain.UnhandledException` showing a non-leaking dialog with P2B `IAppLogger` hook comment)
- `tests/StudioBench.Tests/SolutionScaffoldSmokeTests.cs` smoke tests

#### P2A Must NOT Implement (Explicitly Deferred)
- **NO P2B persistence or backend logic:** Do NOT write `CREATE TABLE` DDL in `Data/schema.sql`, `SqliteConnectionFactory`, `DatabaseInitializer`, SQLite repositories, `InMemoryEventBus` runtime implementation, `AppLogger` file writer, input validators, or `StudioService` / `ClientService` / `DashboardService` implementations (`P2B` owns those; Track B1 replaces `SchemaSqlPlaceholder` in P2B).
- **NO P2C UI Views or Styling:** Do NOT implement `CodeAnastasyaMinimal` themes/palettes, bundled `.ttf` font registration, sidebar navigation, `DashboardView`, `ClientsView`, `ProjectsView`, `InvoicesView`, or `SettingsView` (`P2C` owns those).
- **NO Phase 3 or P2D work:** Do NOT implement `ProjectService`, `InvoiceService`, `PdfExportService` (QuestPDF templates), or full QA/boundary test matrices (`Phase 3` & `P2D` own those).
- **NO Doc Edits outside P2A reconciliation:** Do NOT modify other stages (`Stage 1..4`) or `Docs/` in a P2A implementation PR.

---

### Target File Tree

```text
StudioBench.sln
.github/
  workflows/
    ci.yml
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
      UpdateStudioProfileRequest.cs
      ExportResult.cs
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
        .gitkeep                  # Placeholder marker copied to output (P2C adds Geist / Source Serif 4 .ttf)
tests/
  StudioBench.Tests/
    StudioBench.Tests.csproj
    SolutionScaffoldSmokeTests.cs
```

---

### `.csproj`, CI & Package Rules (per [Docs/trd.md](https://github.com/rnznly/StudioBench/blob/main/Docs/trd.md))

1. **`src/StudioBench/StudioBench.csproj`**
   - `<OutputType>WinExe</OutputType>`
   - `<TargetFramework>net8.0-windows</TargetFramework>`
   - `<UseWindowsForms>true</UseWindowsForms>`
   - `<LangVersion>12.0</LangVersion>`
   - `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`, and `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`
   - `<ApplicationHighDpiMode>SystemAware</ApplicationHighDpiMode>`
   - NuGet `<PackageReference>`:
     - `Microsoft.Data.Sqlite` (raw parameterized SQLite; **zero EF Core**)
     - `QuestPDF` (Community License; contract/build dependency only in P2A)
   - `<ItemGroup>` content rules:
     - `Data\schema.sql` with `<CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>`
     - `Assets\Fonts\.gitkeep` with `<CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>`
     - `Assets\Fonts\*.ttf` with `<CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>`
   - `<ItemGroup>` assembly visibility:
     - `<InternalsVisibleTo Include="StudioBench.Tests" />`
2. **`tests/StudioBench.Tests/StudioBench.Tests.csproj`**
   - `<TargetFramework>net8.0-windows</TargetFramework>`
   - `<UseWindowsForms>true</UseWindowsForms>`
   - `<LangVersion>12.0</LangVersion>`, `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`, `<IsPackable>false</IsPackable>`, and `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`
   - NuGet `<PackageReference>`: `Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio`
   - `<ProjectReference Include="..\..\src\StudioBench\StudioBench.csproj" />`
3. **`.github/workflows/ci.yml`**
   - Runs on `windows-latest` for `push` and `pull_request` targeting `main`
   - Parses the six published OpenAPI packs, compares their YAML mirrors, verifies the event schemas and executes the reference DDL checks.
   - Installs `.NET 8.0.x` via `actions/setup-dotnet@v4` and runs `dotnet restore`, `dotnet build -c Release --no-restore`, and `dotnet test -c Release --no-build --verbosity normal` against `StudioBench.sln`

---

### Acceptance Criteria

- [x] `StudioBench.sln`, `src/StudioBench/StudioBench.csproj`, and `tests/StudioBench.Tests/StudioBench.Tests.csproj` build cleanly in `Release` with `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` (`0` warnings, `0` errors), `.github/workflows/ci.yml` configured, and zero EF Core / ASP.NET packages.
- [x] All 12 interfaces (`IAppBootstrapService`, `IContractCatalogService`, `IDatabaseInitializer`, `IEventBus` [`Publish(DomainEventEnvelope)`], `IAppLogger`, `IDateProvider` [`DateTimeOffset UtcNow`], `IStudioService`, `IClientService`, `IProjectService`, `IInvoiceService`, `IPdfExportService`, `IDashboardService`) and `ServiceResult<T>` exist in `StudioBench.Contracts` / `StudioBench.Models` matching [p2a_openapi.md](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2A/p2a_openapi.md) ([p2a_openapi.yaml](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2A/p2a_openapi.yaml)).
- [x] All 15 Stage 1 domain DTO schemas (including `UpdateStudioProfileRequest`, `ExportResult`, `StudioProfile.Id` `{ get; init; }` & `IsConfigured`, `Client.ActiveProjectsCount`, `Invoice.CurrencySymbol`), enums (`ProjectStatus`: `Lead`, `InProgress`, `ForReview`, `Completed`, `Archived`; `CreateInvoiceStatus`: `Draft`, `Unpaid`; `InvoiceStatus`: `Draft`, `Unpaid`, `Partial`, `Paid`, `Overdue`; `PaymentMethod`: `Cash`, `BankTransfer`, `EWallet`, `Check`, `Other`), `StudioProfile.CurrencySymbol = "₱"`, `CreateProjectRequest` defaults (`Status = Lead`, `MaxRevisions = 3`), and `decimal` monetary fields match [Contracts/Stage 1/openapi.yaml](https://github.com/rnznly/StudioBench/blob/main/Contracts/Stage%201/openapi.yaml) (`1.0.3-stage1`).
- [x] `ErrorCodes` exports the exact 8 Stage 1 error codes (`ERR_VALIDATION_FAILED`, `ERR_NOT_FOUND`, `ERR_DUPLICATE_INVOICE_NO`, `ERR_ENTITY_INUSE` `[Reserved — SQLite ON DELETE RESTRICT safety guard]`, `ERR_INVOICE_EMPTY`, `ERR_OVERPAYMENT_NOT_ALLOWED`, `ERR_INVALID_STATE_TRANSITION`, `ERR_STORAGE_IO`), and `ValidationRuleCodes` exports all 9 rule codes (`REQUIRED`, `MIN_LENGTH`, `MAX_LENGTH`, `RANGE`, `PATTERN`, `DATE_ORDER`, `MIN_ITEMS`, `REQUIRED_TABLES`, `EMPTY_DATASET`).
- [x] `DomainEventEnvelope` (`SchemaVersion = "1.0"`, `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]` on `CorrelationId`), `DomainEventTypes` (21 events), and `DomainEventSources` (6 producers) match [Contracts/Stage 1/events_schema.md](https://github.com/rnznly/StudioBench/blob/main/Contracts/Stage%201/events_schema.md) verbatim.
- [x] `AppBootstrapService.GetRuntimeInfo()` returns `ContractVersion = "1.0.3-stage1"`, `FontsDirectoryReady = true`, `IsP2BBackendWired = false`, and resolves `%LocalAppData%\StudioBench\{studio.db,app.log,ui-prefs.json}`; `VerifyScaffold()` accepts optional `IEventBus?`, tests `app.log` in append mode without temp probe debris, and returns sanitized I/O errors; `Data/schema.sql` (placeholder comment only) copies to output.
- [x] `MainShellForm.cs` compiles cleanly as a minimal WinForms shell stub (`MinimumSize = (800, 440)`, `AutoScroll = true`, working-area bounds clamping) with zero P2C views/fonts, and `Program.cs` wires `Application.SetUnhandledExceptionMode`, `Application.ThreadException`, and `AppDomain.CurrentDomain.UnhandledException`.
- [x] `SolutionScaffoldSmokeTests.cs` verifies all frozen constants, 21 event literals, DTO defaults & JSON serialization, service signatures, `Data/schema.sql` output copy, `AppBootstrapService`, `ContractCatalogService`, and `MainShellForm` and passes under `dotnet test`.
- [x] Zero P2B SQLite DDL/repositories, P2C UI views, Phase 3 services, or P2D boundary suites were added (`@rnznly` assignee; `@SamHambunan` / `@tuboa2` peer review before merge).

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
