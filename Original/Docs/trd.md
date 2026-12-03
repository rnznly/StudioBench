# Technical Requirements Document (TRD) — Offline Freelancer & Creative Studio Workspace

## 1. Runtime & Target Environment
- **Operating System:** Windows 10 (64-bit) / Windows 11 (64-bit)
- **Framework:** .NET 8.0 (`net8.0-windows`) Windows Forms (C# 12)
- **Build Target:** Self-contained `win-x64` (`--self-contained true`) so end-user PCs do not require pre-installed .NET Desktop Runtime
- **Minimum Display Resolution:** `1280 × 720` (DPI-aware scaling enabled via `ApplicationHighDpiMode.SystemAware`)

## 2. Core Dependencies

| Component | Package / Tool | Version / License | Purpose |
| :--- | :--- | :--- | :--- |
| **Database Engine** | `Microsoft.Data.Sqlite` | .NET 8 compatible (MIT) | Embedded relational database |
| **PDF Renderer** | `QuestPDF` | Community License | Code-first A4 branded invoice export |
| **Installer Compiler** | Inno Setup | 6.x (Freeware) | Compiles single-click `Setup.exe` |
| **Dev DB Inspector** | DB Browser for SQLite | Dev-only (not bundled) | Inspecting `studio.db` during development/QA |

## 3. Data Persistence & File System Requirements
- **Database Path:** `%LocalAppData%\[ProjectName]\studio.db`
- **Log Path:** `%LocalAppData%\[ProjectName]\app.log`
- **SQLite Connection Settings:**
  - `Mode = SqliteOpenMode.ReadWriteCreate`
  - `ForeignKeys = true` (`PRAGMA foreign_keys = ON;`)
- **Decimal Precision:** All monetary calculations executed in C# `decimal`, rounded to 2 decimal places (`MidpointRounding.AwayFromZero`).
- **Asset Bundling:** `Data/schema.sql` configured with `CopyToOutputDirectory = PreserveNewest` in `.csproj`.

## 4. Packaging & Distribution Requirements
- **Publish Command:**
  ```powershell
  dotnet publish src/StudioWorkspace/StudioWorkspace.csproj -c Release -r win-x64 --self-contained true -o publish/win-x64
  ```
- **Inno Setup Rules:**
  - `PrivilegesRequired=lowest` so standard Windows accounts can install cleanly.
  - Creates Start Menu entry and optional Desktop shortcut.
  - Offers post-install launch so `DatabaseInitializer` runs immediately on first open.
- **Release Distribution:** Upload `[ProjectName]-Setup-v1.0.0.exe` under **GitHub Releases** (`v1.0.0`) in `[ProjectName]-App` with release notes and checksums.

## 5. Security, Error Handling & Maintainability
- **SQL Injection Prevention:** 100% parameterized queries across all repositories.
- **UI Thread Safety:** Event handlers updating WinForms controls marshal through `InvokeRequired` / `BeginInvoke`.
- **Graceful Degradation:** Missing studio logo files or canceled file dialogs never crash the app; all unhandled exceptions are caught in `Program.cs` (`Application.ThreadException`) and written to `app.log`.


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Docs/trd|Updated Version]].