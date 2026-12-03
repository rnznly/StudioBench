# Delivery & Integration Contracts — Offline Freelancer & Creative Studio Workspace

## 1. System Integration Boundaries

| Boundary | Producer | Consumer | Contract Artifact | Failure Behavior |
| :--- | :--- | :--- | :--- | :--- |
| **UI ↔ Services** | WinForms Views (`Forms/`) | `IService` implementations (`Services/`) | `openapi.yaml` + `Contracts.cs` + `validation-requirements.md` | Returns `ServiceResult<T>.Fail(...)`; UI renders `ErrorProvider` or `MessageBox` |
| **Services ↔ UI Sync** | `Services/` | Subscribed WinForms Views | `events-schema.json` + `events.md` | Marshaled via `BeginInvoke`; subscriptions disposed on form close |
| **Services ↔ SQLite** | `Services/` | `Data/Repositories/` + `DatabaseInitializer` | `database-schema.md` + `schema.sql` | Transactions roll back on error; returns `ERR_STORAGE_IO` |
| **InvoiceService ↔ QuestPDF** | `InvoiceService` | `PdfExportService` | `Invoice` + `StudioProfile` DTOs | Missing logo skipped gracefully; unwritable path returns `ERR_STORAGE_IO` |
| **Build ↔ Installer** | `dotnet publish` (`win-x64`) | Inno Setup (`setup.iss`) | Self-contained publish folder + `Data/schema.sql` | Installer build fails fast if publish directory or `schema.sql` is missing |
| **Installer ↔ GitHub Releases** | Project Lead | End User / Defense Panel | `[ProjectName]-Setup-v1.0.0.exe` | Must pass clean-PC install & first-launch DB creation test before publishing |

## 2. Team Role Integration Contracts (3 Members)

| Role | Assigned Member | Delivers | Depends On |
| :--- | :--- | :--- | :--- |
| **Project Lead / Backend** | `[Member 1 Name]` | Frozen `Models/`, `Contracts/`, SQLite repositories, services, QuestPDF exporter, `setup.iss`, GitHub Release | UI field binding list & QA defect reports |
| **Frontend / UI Developer** | `[Member 2 Name]` | `MainShellForm`, 5 module views, modal forms, `ErrorProvider` validation, `IEventBus` subscriptions | Frozen `IService` interfaces & event types |
| **QA / Documentation Specialist** | `[Member 3 Name]` | `[ProjectName]-Docs` (SRS, PRD, TRD, ERD, wireframes, User Manual), test matrix execution, clean-PC installer sign-off | Release candidate builds & error code table |

## 3. Repository Delivery Contract
- **Documentation Repo (`[ProjectName]-Docs`):** Hosts PRD, TRD, SRS, Stage 1–2 contracts, ERD, wireframes, Target User Persona, and User Manual with screenshots.
- **Source Code Repo (`[ProjectName]-App`):** Hosts the Visual Studio `.sln`, C# WinForms source, `Data/schema.sql`, `installer/setup.iss`, and the final compiled `Setup.exe` published under **GitHub Releases**.


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Docs/delivery_integration_contracts|Updated Version]].