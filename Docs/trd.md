# Technical Requirements Document (TRD) — StudioBench

## 1. Runtime & Target Environment
- **Operating System:** Windows 10 (64-bit) / Windows 11 (64-bit)
- **Framework:** .NET 8.0 (`net8.0-windows`) Windows Forms (C# 12)
- **Build Target:** Self-contained `win-x64` (`--self-contained true`) so end-user PCs do not require pre-installed .NET Desktop Runtime
- **Minimum Display Resolution:** `1280 × 720` (DPI-aware scaling enabled via `ApplicationHighDpiMode.SystemAware`)
- **UI Design Specification:** CodeAnastasya Minimal ([[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]) — dual-theme monochrome palette (`System` default / `Light` / `Dark`), `1px` hairlines, reduced-motion awareness (`SystemInformation.UIEffectsEnabled`), and zero default accent hues

## 2. Core Dependencies

| Component | Package / Tool | Version / License | Purpose |
| :--- | :--- | :--- | :--- |
| **Database Engine** | `Microsoft.Data.Sqlite` | .NET 8 compatible (MIT) | Embedded relational database using raw parameterized SQL and `Data/schema.sql` (no ORM) |
| **PDF Renderer** | `QuestPDF` | Community License | Code-first Light-theme A4 monochrome invoice export ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) |
| **Installer Compiler** | Inno Setup | 6.x (Freeware) | Compiles single-click `StudioBench-Setup-v1.0.0.exe` |
| **Dev DB Inspector** | DB Browser for SQLite | Dev-only (not bundled) | Inspecting `studio.db` during development/QA |

## 3. Data Persistence & File System Requirements
- **Database Path:** `%LocalAppData%\StudioBench\studio.db`
- **Log Path:** `%LocalAppData%\StudioBench\app.log`
- **UI Preferences Path:** `%LocalAppData%\StudioBench\ui-prefs.json` (stores `System` / `Light` / `Dark` theme mode per [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]])
- **SQLite Connection Settings:**
  - `Mode = SqliteOpenMode.ReadWriteCreate`
  - `ForeignKeys = true` (`PRAGMA foreign_keys = ON;`)
  - Schema versioning tracked with `PRAGMA user_version;` and `SchemaMigrations` (`Version` PK, `Name`, `AppliedAt`, `Checksum`).
- **Decimal & Currency Precision:** All monetary calculations execute in C# `decimal`, rounded to 2 decimal places (`MidpointRounding.AwayFromZero`), with default `CurrencySymbol = "₱"`.
- **Asset Bundling:**
  - `Data/schema.sql` configured with `CopyToOutputDirectory = PreserveNewest` in `src/StudioBench/StudioBench.csproj`.
  - Bundled offline `.ttf` fonts (`Geist-Regular.ttf`, `Geist-Medium.ttf`, `Geist-SemiBold.ttf`, `GeistMono-Regular.ttf`, `GeistMono-Medium.ttf`, `GeistPixel-Square.ttf`, `SourceSerif4-Regular.ttf`) under `Assets/Fonts/` configured with `CopyToOutputDirectory = PreserveNewest` and registered in `PrivateFontCollection` + `QuestPDF.Drawing.FontManager` (with offline system fallbacks `Segoe UI`, `Cascadia Mono`, `Consolas`, `Georgia`).

## 4. Packaging & Distribution Requirements
- **Publish Command:**
  ```powershell
  dotnet publish src/StudioBench/StudioBench.csproj -c Release -r win-x64 --self-contained true -o publish/win-x64
  ```
- **Inno Setup Rules (`installer/setup.iss`):**
  - `PrivilegesRequired=lowest` so standard Windows accounts can install cleanly.
  - Creates Start Menu entry and optional Desktop shortcut.
  - Offers post-install launch so `DatabaseInitializer` runs immediately on first open.
- **Release Distribution:** Upload `StudioBench-Setup-v1.0.0.exe` under **GitHub Releases** (`v1.0.0`) in the unified `StudioBench` repository (`https://github.com/rnznly/StudioBench`) with release notes, SHA-256 checksums, and `ReleaseManifest` alignment (`Stage 4`).

## 5. Security, Error Handling & Maintainability
- **SQL Injection & CSV Formula Prevention:** 100% parameterized queries across all repositories; OWASP CSV formula neutralization (prefix leading `=`, `+`, `-`, `@`, `\t`, `\r` with `'` before RFC 4180 quoting) on exported revenue CSVs.
- **In-Process Event Bus & UI Thread Safety:** `IEventBus` (`InMemoryEventBus`) publishes domain events synchronously post-commit in FIFO order with subscriber exception isolation logged via `AppLogger`. WinForms views marshal UI updates through `InvokeRequired` / `BeginInvoke` and unsubscribe on `Dispose`.
- **Graceful Degradation:** Missing studio logo files, missing bundled fonts, or canceled file dialogs never crash the app; unhandled exceptions are caught in `Program.cs` (`Application.ThreadException`) and written to `%LocalAppData%\StudioBench\app.log` via `AppLogger`, while diagnostics bundles redact sensitive paths/details.

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Core Documentation:** [[offline_freelancer_workspace_proposal|Project Proposal]] · [[Docs/prd|PRD]] · [[Docs/backend_architecture|Backend Architecture]] · [[Docs/database_schema|Database Schema]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Contracts:** [[Contracts/Stage 1/openapi|Stage 1 OpenAPI]] · [[Contracts/Stage 3/contracts_stage_3|Stage 3 Contracts]] · [[Contracts/Stage 4/contracts_stage_4|Stage 4 Contracts]]
- **Original Archive:** [[Original/Docs/trd|Original Pre-Reconciliation Snapshot]]
