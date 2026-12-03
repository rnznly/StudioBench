# Technical Requirements Document (TRD) — StudioBench

> **Team:** Reenznly (`@rnznly` — Project Lead, Frontend & Backend) · Sam Hambunan (`@SamHambunan` — Backend) · Efren Pongase (`@tuboa2` — Backend, QA & Documentation)  
> **Repository:** Unified `StudioBench` (`https://github.com/rnznly/StudioBench`)

## 1. Runtime & Target Environment
- **Operating System:** Windows 10 (64-bit) / Windows 11 (64-bit)
- **Framework:** .NET 8.0 (`net8.0-windows`) Windows Forms (C# 12, `<Nullable>enable</Nullable>`, `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` in both `StudioBench.csproj` and `StudioBench.Tests.csproj`)
- **Build Target:** Self-contained `win-x64` (`--self-contained true`) so end-user PCs do not require pre-installed .NET Desktop Runtime
- **Display Resolution & High-DPI Policy:** Minimum physical display `1280 × 720` with `ApplicationHighDpiMode.SystemAware` (`96-DPI` logical coordinate space). At `125%` (`1024 × 576` logical) and `150%` (`853 × 480` logical) scaling, `MainShellForm` MUST clamp initial startup bounds to `Screen.FromControl(this).WorkingArea`, enforce `MinimumSize = new Size(800, 440)` (logical), set `AutoScroll = true`, collapse the `224px` sidebar into a `56–64px` icon rail with tooltips below `1024px` logical width, and clamp modal widths to `Math.Min(680, WorkingArea.Width - 64)`.
- **UI Design & Accessibility Specification:** CodeAnastasya Minimal ([[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]) — dual-theme monochrome palette (`System` default / `Light` / `Dark`), **Windows High Contrast** automatic `SystemColors` override (`SystemInformation.HighContrast` + `SystemEvents.UserPreferenceChanged`), WCAG 2.1 AA text contrast (`#6e6e6e` Light floor `>= 4.68:1`), SC 1.4.11 interactive borders (`#8c8c8c` Light / `#64646e` Dark `>= 3.0:1`), reduced-motion awareness (`SystemInformation.UIEffectsEnabled`), `Ctrl+1..5` shortcuts, and dirty-form discard/save confirmation.

## 2. Core Dependencies

| Component | Package / Tool | Version / License | Purpose |
| :--- | :--- | :--- | :--- |
| **Database Engine** | `Microsoft.Data.Sqlite` | `8.0.11` (MIT) | Embedded relational database using raw parameterized SQL and `Data/schema.sql` (zero ORM / zero EF Core) |
| **PDF Renderer** | `QuestPDF` | `2024.10.4` (Community License) | Code-first Light-theme A4 monochrome invoice export returning `ExportResult` ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) |
| **Test Framework** | `xUnit` / `Microsoft.NET.Test.Sdk` | `2.9.3` / `17.12.0` (Apache-2.0 / MIT) | Unit, contract, integration, boundary, and performance tests in `tests/StudioBench.Tests` |
| **Installer Compiler** | Inno Setup | 6.x (Freeware) | Compiles single-click `StudioBench-Setup-v1.0.0.exe` |
| **Dev DB Inspector** | DB Browser for SQLite | Dev-only (not bundled) | Inspecting `studio.db` during development/QA |

## 3. Data Persistence, Money Precision & File System Requirements
- **Database Path:** `%LocalAppData%\StudioBench\studio.db` (`8` total tables: `7` core + `SchemaMigrations`, `7` indexes)
- **Log Path:** `%LocalAppData%\StudioBench\app.log`
- **UI Preferences Path:** `%LocalAppData%\StudioBench\ui-prefs.json` (stores `System` / `Light` / `Dark` theme mode per [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]; excluded from `.db`-only SQLite backups)
- **Local Studio Assets Path:** `%LocalAppData%\StudioBench\assets\` (imported studio logo files copied here on selection; `Clear Logo` sets `logoPath = null`; `.db`-only backup scope excludes external files)
- **SQLite Connection & Initialization Settings:**
  - `Mode = SqliteOpenMode.ReadWriteCreate`
  - `ForeignKeys = true` (`PRAGMA foreign_keys = ON;` on every opened connection)
  - Schema versioning tracked with `PRAGMA user_version;` and `SchemaMigrations` (`Version` PK, `Name`, `AppliedAt`, `Checksum`, baseline `001_InitialSchema`). `PRAGMA user_version` is kept out of idempotent `Data/schema.sql`; `DatabaseInitializer` initializes `user_version = 1` + `001_InitialSchema` **only** when `user_version == 0` and rejects databases with `user_version > currentAppSchemaVersion`.
- **Backup & Staged Rollback Restore Safety:**
  - `POST /studio/backup` (`ExportBackup` → `ExportResult`) uses online `SqliteConnection.BackupDatabase(...)` and rejects `destinationPath == studio.db` (`422`, preventing self-overwrite).
  - Restore copies the candidate `.db`/`.sqlite` file to a temp staging file, validates `PRAGMA integrity_check;`, `PRAGMA foreign_key_check;`, required tables/columns, `PRAGMA user_version` compatibility, and `Invoices.ClientId == Projects.ClientId`, executes forward migrations on the staged copy if needed, quiesces writers, disposes connections + `SqliteConnection.ClearAllPools()`, and atomically swaps `studio.db` with rollback preservation on failure.
- **Strict C#-Only Decimal & Currency Precision:**
  - **All monetary calculations MUST execute in C# `decimal`**, rounded per line item (`lineTotal = Math.Round(qty * unitPrice, 2, MidpointRounding.AwayFromZero)`) and summed in C# `decimal` (`totalAmount = SUM(lineTotal)`), with default `CurrencySymbol = "₱"` snapshotted on each `Invoice`.
  - **SQLite `SUM`/`*`/`=` floating-point arithmetic on `NUMERIC` money columns is strictly forbidden** (prevents IEEE-754 binary drift).
- **Asset Bundling (`src/StudioBench/StudioBench.csproj`):**
  - `Data/schema.sql` configured with `CopyToOutputDirectory = PreserveNewest`.
  - `Assets/Fonts/.gitkeep` and bundled offline `.ttf` fonts (`Geist-Regular.ttf`, `Geist-Medium.ttf`, `Geist-SemiBold.ttf`, `GeistMono-Regular.ttf`, `GeistMono-Medium.ttf`, `GeistPixel-Square.ttf`, `SourceSerif4-Regular.ttf`) under `Assets/Fonts/` configured with `CopyToOutputDirectory = PreserveNewest` and registered in `PrivateFontCollection` + `QuestPDF.Drawing.FontManager` (with offline system fallbacks `Segoe UI`, `Cascadia Mono`, `Consolas`, `Georgia`).

## 4. Performance Benchmarks, Packaging & Distribution Requirements
- **Performance Targets & Benchmark Methodology (`tests/StudioBench.Tests`):**
  - **Warm Local Query Latency (`< 500 ms` p95):** Measured across a deterministic seeded **1,000-record dataset** (e.g., 100 clients, 200 projects, 400 deliverables, 150 invoices, 150 payments) on mid-range x64 Windows SSD hardware with warm SQLite connection (`DashboardSummary`, `ListClients`, `ListProjects`, `ListInvoices`).
  - **Cold Self-Contained Startup (`< 1,500 ms`):** Measured separately from warm query latency for cold `.NET 8` self-contained `StudioBench.exe` launch through `DatabaseInitializer.Initialize()`, `RefreshOverdueStatuses()`, and initial `DashboardView` render.
- **Publish Command:**
  ```powershell
  dotnet publish src/StudioBench/StudioBench.csproj -c Release -r win-x64 --self-contained true -o publish/win-x64
  ```
- **Inno Setup Rules (`installer/setup.iss`):**
  - `PrivilegesRequired=lowest` so standard Windows accounts can install cleanly.
  - **`CloseApplications=yes`** so upgrading/reinstalling while `StudioBench.exe` is running closes cleanly without file-lock failures.
  - Creates Start Menu entry and optional Desktop shortcut; offers post-install launch so `DatabaseInitializer` runs immediately on first open.
  - **Mandatory Upgrade / Reinstall Preservation QA Check:** Installing or reinstalling `StudioBench-Setup-v1.0.x.exe` over an existing installation MUST preserve `%LocalAppData%\StudioBench\studio.db`, `ui-prefs.json`, and `assets\` with zero row loss and clean forward `SchemaMigrations`.
- **Release Distribution & CI:** Continuous integration via `.github/workflows/ci.yml` (`windows-latest`, .NET 8 restore/build/test in Release). Upload `StudioBench-Setup-v1.0.0.exe` under **GitHub Releases** (`v1.0.0`) in the unified `StudioBench` repository (`https://github.com/rnznly/StudioBench`) with release notes, SHA-256 checksums, and `ReleaseManifest` alignment (`Stage 4`).

## 5. Security, Error Handling & Maintainability
- **SQL Injection & CSV Formula Prevention:** 100% parameterized queries across all repositories; OWASP CSV formula neutralization (prefix leading `=`, `+`, `-`, `@`, `\t`, `\r` with `'` before RFC 4180 quoting) on exported revenue CSVs (`IReportExportService`).
- **In-Process Event Bus & UI Thread Safety:** `IEventBus` (`InMemoryEventBus`) publishes domain events synchronously post-commit in FIFO order with subscriber exception isolation logged via `IAppLogger` (`AppLogger`). WinForms views marshal UI updates through `InvokeRequired` / `BeginInvoke` and unsubscribe on `Dispose`.
- **Global Unhandled Exception Wiring (`Program.cs`):** Configure `Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException)` and wire both `Application.ThreadException` and `AppDomain.CurrentDomain.UnhandledException` to log full diagnostics via `IAppLogger.LogError` (`%LocalAppData%\StudioBench\app.log`) while showing a sanitized monochrome user error dialog—never exposing raw stack traces or raw `ex.Message` paths.
- **Exception-Safe Asset & Logo Degradation:** Wrap studio logo file reads and image decoding (`System.Drawing.Image` in WinForms and `QuestPDF` image loading) in `try/catch` fallbacks so missing, locked, or corrupt logo files never throw or block PDF export; missing bundled fonts or canceled file dialogs similarly degrade gracefully. Diagnostics bundles redact sensitive user paths and details.

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Core Documentation:** [[offline_freelancer_workspace_proposal|Project Proposal]] · [[Docs/prd|PRD]] · [[Docs/backend_architecture|Backend Architecture]] · [[Docs/database_schema|Database Schema]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Contracts:** [[Contracts/Stage 1/openapi|Stage 1 OpenAPI]] · [[Contracts/Stage 3/contracts_stage_3|Stage 3 Contracts]] · [[Contracts/Stage 4/contracts_stage_4|Stage 4 Contracts]]
- **Original Archive:** [[Original/Docs/trd|Original Pre-Reconciliation Snapshot]]
