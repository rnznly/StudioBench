# Project Proposal: StudioBench — Offline Freelancer & Creative Studio Workspace

## Project Overview

| Field                                  | Details                                                                                                              |
| :------------------------------------- | :------------------------------------------------------------------------------------------------------------------- |
| **Working Title**                      | **StudioBench**                                                                                                      |
| **Project Track**                      | Track B — Startup / Original Innovation                                                                              |
| **Platform**                           | Windows Desktop Application (Windows Forms, .NET 8 C#)                                                               |
| **Visual Design System**               | CodeAnastasya Minimal ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]])                                       |
| **Database**                           | Embedded SQLite (`Microsoft.Data.Sqlite` + `Data/schema.sql` + `PRAGMA user_version;`)                               |
| **Installer & Release**                | Inno Setup (`StudioBench-Setup-v1.0.0.exe`) published via GitHub Releases                                            |
| **Source Code and Documentation Repo** | `StudioBench` (`https://github.com/rnznly/StudioBench`)                                                             |
| **Team Size**                          | 3 Members (`Reenznly` `@rnznly`, `Sam Hambunan` `@SamHambunan`, and `Efren Pongase` `@tuboa2`, QA & Docs led by `Efren Pongase`) |

---

## Core Problem Statement

Independent creative freelancers—such as graphic designers, video editors, web developers, and student creatives—commonly manage client communications, project deadlines, revision requests, and payment records across disconnected chat threads, folders, and spreadsheets. This fragmented workflow causes missed deliverables, untracked revision creep, and delayed or forgotten client payments.

Existing cloud-based project management and invoicing platforms require recurring monthly subscriptions and stable internet access, which creates unnecessary friction for solo creatives working locally on Windows laptops. **StudioBench** solves this by providing a fast, 100% offline Windows Forms workspace that unifies client management, project and revision tracking, and monochrome studio-branded PDF invoicing in a single zero-configuration desktop app.

## Target User Persona (Track B Requirement)

- **Persona Role:** Independent Creative Freelancer / Solo Studio Owner
- **Typical Disciplines:** Graphic design, video editing, illustration, photography, UI/UX, or freelance web development
- **Workload Profile:** Manages 3–15 active or recurring clients simultaneously on a Windows laptop or desktop
- **Key Frustrations:**
  - Paying monthly SaaS fees for bloated team tools they only use 20% of
  - Losing track of how many free revisions a client has already used
  - Manually editing Word or Canva templates every time an invoice needs to be sent
  - Being locked out of project data when working offline or on unreliable Wi-Fi
- **Primary Goals:**
  - See active deadlines, unpaid balances, and overdue invoices immediately on launch
  - Enforce revision limits and deliverable checklists per project
  - Export clean, professional, monochrome studio-branded PDF invoices in one click ([[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]])

## Core Features & Functional Modules

### 1. Dashboard Overview
- **KPI Summary Cards:** Active Projects (`InProgress` and `ForReview`), Pending Deliverables, Total Unpaid Balance (computed across `Unpaid`, `Partial`, and `Overdue` — excluding `Draft`, `Paid`, and `Void`), and Overdue Invoices count (excluding `Void`).
- **Action Queues:** Upcoming Deadlines (next 7 local days) and Overdue Invoices list with quick-jump navigation.
- **Quick Actions:** One-click shortcuts to create a new Client, Project, or Invoice.

### 2. Client Directory (Mini-CRM)
- Add, edit, live-search, soft-archive, and unarchive (`IsArchived`) client records (name, business/organization, email, phone, notes).
- View a client's complete history of active/past projects (`ActiveProjectsCount`) and total billed vs. paid amounts (excluding `Draft` and `Void` invoices) on a single detail view.

### 3. Projects, Deliverables & Revision Tracker
- Track project metadata: title, linked client, category, status (`Lead`, `InProgress`, `ForReview`, `Completed`, `Archived`), deadline (`DueDate`), and agreed project fee (`AgreedRate`).
- **Deliverable Checklist:** Add line-item tasks/deliverables per project and check them off as work progresses.
- **Revision Counter:** Track `RevisionsUsed` against `MaxRevisions` (default `3`). Clicking `+1 Revision` remains permitted when pre-increment `RevisionsUsed >= MaxRevisions`, and triggers `project.revision.limit_exceeded` plus a **`2px` solid `Ink`-bordered `! LIMIT EXCEEDED` badge** with pulsing status dot ([[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]) whenever post-increment `RevisionsUsed > MaxRevisions` (keeping solid inverted `Ink` reserved exclusively for the single primary CTA per view).

### 4. Invoicing, Payments & Branded PDF Export
- Auto-generated gap-free sequential invoice numbers inside `BEGIN IMMEDIATE` transactions (e.g., `INV-2026-001` following `INV-YYYY-NNN`), issue date, due date, `CurrencySymbol` snapshot, `IssuedPresentationJson` immutable snapshot captured upon issuance (preserving issued PDF branding/footer across later profile changes), `LastOverdueAlertDate`, and status (`Draft`, `Unpaid`, `Partial`, `Paid`, `Overdue`, `Void` with optional `VoidReason` up to 200 chars; past-due `Partial` retains `Status = Partial` with `isOverdue = true`). Draft invoices can be edited (`PUT /invoices/{invoiceId}`) before issuance; invoices are never hard-deleted.
- Dynamic line items (description, quantity, unit price, automatic C# `decimal` `MidpointRounding.AwayFromZero` per-line rounding and total calculation — stored in SQLite as `INTEGER` minor-unit cents with zero SQLite-side float arithmetic and a `99,999,999,999.99` computed invoice ceiling).
- **Payment Logging:** Record full or partial payments (date, amount, method such as Cash, Bank Transfer, or E-Wallet, and reference number) to automatically recalculate remaining balances while blocking overpayments.
- **Voiding & Revenue Export:** Void unpaid `Draft`, `Unpaid`, or `Overdue` invoices (`AmountPaid == 0.00`), and export date-filtered revenue CSVs (`IReportExportService`) with OWASP formula neutralization and atomic sibling-temp placement.
- **One-Click PDF Export:** Generate clean, print-ready Light-theme A4 monochrome studio-branded PDF invoices (`ExportResult`) using QuestPDF ([[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]) featuring the freelancer's captured `IssuedPresentationJson` studio logo, contact details, currency (`₱` default; workspace currency locks after first project/invoice), and payment instructions.

### 5. Studio Profile, Local Backup & Diagnostics
- Configure freelancer/studio name, owner name, logo image path, contact info, default currency symbol (`₱`, locked after the first project or invoice), invoice payment footer, and UI theme (`System` / `Light` / `Dark`).
- **Local Backup & Restore:** One-click online SQLite backup (`SqliteConnection.BackupDatabase` returning `ExportResult`, forbidding backup onto active `studio.db`) and live-volume staged restore following [[Docs/database_schema#6. Backup, Restore & Schema Evolution]] (`PRAGMA integrity_check`, `PRAGMA foreign_key_check`, reference-DDL table/trigger/`index_list`/`index_xinfo`/`SchemaMigrations` checks, cross-table/currency/snapshot verification, `PRAGMA user_version` compatibility, same-volume `File.Replace` with durable recovery marker, and startup pre-init recovery).
- **Operational Readiness (Stages 3–4):** First-launch verification, redacted diagnostics bundle export, schema migration runner (`SchemaMigrations`), isolated `demo.db` demo workspace seed/clear (`DemoSeedService`), and release manifest validation.

## Database Architecture & Zero-Setup Rule

To strictly satisfy the **Critical Rule** (automatic database installation and configuration alongside the application without manual database setup), **StudioBench** uses an embedded **SQLite** database initialized automatically via raw `Microsoft.Data.Sqlite` and `Data/schema.sql` (no ORM).

### Automatic Initialization Flow
1. On every startup, `DatabaseInitializer.Initialize()` checks for `%LocalAppData%\StudioBench\studio.db`.
2. Storing the database in `%LocalAppData%` avoids Windows UAC write-permission errors inside `C:\Program Files`.
3. If the directory or `.db` file does not exist, the application creates both automatically, executes `Data/schema.sql` (`8` tables, `7` indexes, constraints, and default `StudioProfile (Id = 1)` row with `CurrencySymbol = "₱"`), sets `PRAGMA user_version = 1;` and inserts `SchemaMigrations` (`001_InitialSchema`) only when `user_version == 0`.
4. No external database server (SQL Server, MySQL, XAMPP, or LocalDB) needs to be installed or started by the user.

### Entity Relationship Diagram (ERD)

```mermaid
erDiagram
    STUDIOPROFILE {
        int Id PK
        string StudioName
        string OwnerName
        string Email
        string Phone
        string LogoPath
        string PaymentInstructions
        string CurrencySymbol
        bool CurrencyLocked
    }

    CLIENTS {
        int Id PK
        string FullName
        string CompanyName
        string Email
        string Phone
        string Notes
        bool IsArchived
        datetime CreatedAt
    }

    PROJECTS {
        int Id PK
        int ClientId FK
        string Title
        string Category
        string Status
        int AgreedRate
        int RevisionsUsed
        int MaxRevisions
        date DueDate
        datetime CreatedAt
    }

    DELIVERABLES {
        int Id PK
        int ProjectId FK
        string Title
        bool IsCompleted
    }

    INVOICES {
        int Id PK
        int ClientId FK
        int ProjectId FK
        string InvoiceNumber
        date IssueDate
        date DueDate
        string Status
        int TotalAmount
        string CurrencySymbol
        string IssuedPresentationJson
        date LastOverdueAlertDate
        string VoidReason
    }

    INVOICEITEMS {
        int Id PK
        int InvoiceId FK
        string Description
        int Quantity
        int UnitPrice
    }

    PAYMENTS {
        int Id PK
        int InvoiceId FK
        int AmountPaid
        date PaymentDate
        string PaymentMethod
        string ReferenceNo
    }

    SCHEMAMIGRATIONS {
        int Version PK
        string Name
        datetime AppliedAt
        string Checksum
    }

    CLIENTS ||--o{ PROJECTS : commissions
    PROJECTS ||--o{ DELIVERABLES : contains
    CLIENTS ||--o{ INVOICES : billed_to
    PROJECTS |o--o{ INVOICES : linked_to
    INVOICES ||--o{ INVOICEITEMS : details
    INVOICES ||--o{ PAYMENTS : settled_by
```

## Recommended Tech Stack & Packaging

| Layer | Technology | Rationale |
| :--- | :--- | :--- |
| **UI Framework** | .NET 8 Windows Forms (C# 12) | Required stack; styled strictly with CodeAnastasya Minimal ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) |
| **Database Engine** | SQLite (`Microsoft.Data.Sqlite` + `Data/schema.sql` + `PRAGMA user_version;`) | Single-file, zero-server, parameterized SQL, guaranteed offline reliability |
| **PDF Generation** | QuestPDF (Community License) | Clean code-first Light-theme A4 layout for monochrome branded invoices |
| **Installer** | Inno Setup 6.x | Lightweight single-click `StudioBench-Setup-v1.0.0.exe` packaging |
| **Distribution** | GitHub Releases (`StudioBench` — `https://github.com/rnznly/StudioBench/releases`) | Meets final release submission requirement |

### Single-Click Deployment Checklist
- Publish the Visual Studio project as a **self-contained Windows x64 build** (`dotnet publish src/StudioBench/StudioBench.csproj -c Release -r win-x64 --self-contained true -o publish/win-x64`) so target PCs do not need a separate .NET runtime download.
- Compile the published output folder into `StudioBench-Setup-v1.0.0.exe` using an Inno Setup `.iss` script (`CloseApplications=yes`) that creates Start Menu and Desktop shortcuts.
- Verify both clean-machine installation and upgrade/reinstall over existing populated data (`studio.db` preserved): run `StudioBench-Setup-v1.0.0.exe`, launch the app, confirm `%LocalAppData%\StudioBench\studio.db` auto-creates, run first-launch verification, add a client/project/invoice, and export a PDF.
- Upload the verified installer under **GitHub Releases** (`v1.0.0`) in `StudioBench`.

## Team Structure & Unified Repository Plan

### Team Roles (3 Members)

| Role                                 | Assigned Member                                                         | Core Responsibilities                                                                                                                                                                                                                                               |
| :----------------------------------- | :---------------------------------------------------------------------- | :------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| **Project Lead, Frontend & Backend** | `Reenznly` ([@rnznly](https://github.com/rnznly))                       | Solution architecture (`StudioBench.*`), WinForms navigation shell (`MainShellForm`, 5 module views, modals), [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] dual-theme & typography implementation, `ErrorProvider` validation, `IEventBus` UI subscriptions |
| **Backend**                          | `Sam Hambunan` ([@SamHambunan](https://github.com/SamHambunan))         | SQLite `DatabaseInitializer`, `Data/schema.sql`, `SchemaMigrations` (`PRAGMA user_version;`), parameterized repositories & `IService` implementations, `ReportExportService`, QuestPDF invoice exporter, Inno Setup script (`installer/setup.iss`), GitHub Releases (`StudioBench-Setup-v1.0.0.exe`) |
| **Backend, QA & Documentation**      | `Efren Pongase` ([@tuboa2](https://github.com/tuboa2))                  | Backend support, QA test execution, `tests/StudioBench.Tests/` boundary-value testing, PRD/TRD/SRS/ERD/wireframes/User Manual & companion `Docs/` deliverables maintenance                                                                                          |

### Repository Structure

**Unified Repository (`StudioBench` — `https://github.com/rnznly/StudioBench`)**
- `README.md` — Project overview, build/test instructions, team roster (`Reenznly` `@rnznly`, `Sam Hambunan` `@SamHambunan`, `Efren Pongase` `@tuboa2`), and download link to Releases
- `LICENSE` — MIT repository license
- `THIRD_PARTY_NOTICES.md` — Library, typeface, and tooling attributions
- `.github/workflows/ci.yml` — Automated Windows CI (`tests/validate-contracts.cjs`, `tests/validate_reference_schema.py`, and `dotnet restore`, `build -c Release`, `test -c Release`)
- [[offline_freelancer_workspace_proposal|offline_freelancer_workspace_proposal.md]] — Master project proposal
- `Docs/` — [[Docs/prd|prd.md]], [[Docs/trd|trd.md]], [[Docs/app_flow|app_flow.md]], [[Docs/backend_architecture|backend_architecture.md]], [[Docs/database_schema|database_schema.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]], [[Docs/implementation_plan|implementation_plan.md]], [[Docs/mvp_delivery_scope|mvp_delivery_scope.md]], [[Docs/mvp_implementation_plan|mvp_implementation_plan.md]], and [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]] *(plus Phase 3/4 companion deliverables led by `@tuboa2`: `01-SRS/`, `02-Persona-and-Problem/`, `03-Diagrams/`, `04-Wireframes/`, `05-User-Manual/`, `testing-and-qa-stage-2.md`, `packaging-and-installer-stage-3.md`, `release-and-deployment-stage-3.md`, `user-manual-stage-3.md`)*
- `Contracts/` — Cumulative Stage 1–4 API, event, validation, example, boundary-test, and handoff contracts ([[Contracts/Stage 1/contracts_stage_1|Stage 1]], [[Contracts/Stage 2/contracts_stage_2|Stage 2]], [[Contracts/Stage 3/contracts_stage_3|Stage 3]], [[Contracts/Stage 4/contracts_stage_4|Stage 4]]) and Phase 2 execution slice contracts (`Contracts/Phase 2/`: [[Contracts/Phase 2/phase_2_overview|phase_2_overview.md]], [[Contracts/Phase 2/P2A/p2a_openapi|P2A]], [[Contracts/Phase 2/P2B/p2b_openapi|P2B]])
- `StudioBench.sln`, `src/StudioBench/` — WinForms `.NET 8` C# solution (`StudioBench.csproj`, `Forms/`, `Data/` including `schema.sql`, `Models/`, `Contracts/`, `Services/` including `Pdf/`, `Assets/Fonts/`)
- `tests/StudioBench.Tests/` — Unit, integration, contract, and boundary test suites (`StudioBench.Tests.csproj`)
- `installer/` — Inno Setup script (`setup.iss`) and app icon assets *(Phase 4)*
- **GitHub Releases** — Published `StudioBench-Setup-v1.0.0.exe`

## Suggested Development Milestones

| Phase | Target Deliverable |
| :--- | :--- |
| **Phase 1: Planning, Design & Contracts** | Lock `StudioBench` naming, initialize unified `StudioBench` repository, freeze [[Docs/prd\|PRD]], [[Docs/trd\|TRD]], [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]], [[Docs/database_schema\|ERD / Schema]], and Stage 1–4 Contracts ([[Contracts/Stage 1/contracts_stage_1\|Stage 1]], [[Contracts/Stage 2/contracts_stage_2\|Stage 2]], [[Contracts/Stage 3/contracts_stage_3\|Stage 3]], [[Contracts/Stage 4/contracts_stage_4\|Stage 4]]) + Phase 2 slices ([[Contracts/Phase 2/phase_2_overview\|Phase 2 Overview]]) |
| **Phase 2: Core Backend & UI Shell (`P2A`–`P2D`)** | **P2A** *(Merged PR `#3`)* solution scaffold & frozen contracts; **P2B** `DatabaseInitializer` (`Microsoft.Data.Sqlite` + `Data/schema.sql`), `InMemoryEventBus`, `StudioProfile`, `Client` CRUD/Archive/Unarchive & Dashboard KPI service; **P2C** `MainShellForm`, `SettingsView`, `ClientsView`, `DashboardView` shell; **P2D** Phase 2 QA verification |
| **Phase 3: Projects, Invoicing & Hardening** | Build Projects/Deliverables/Revisions module, Invoice builder & Draft editing, Payment logging, Invoice voiding, Backup/Restore, live `RefreshOverdueStatuses()`, Light-theme QuestPDF export, and Phase 3 companion docs (`testing-and-qa-stage-2.md`, `01-SRS/`–`04-Wireframes/`) |
| **Phase 4: Dashboard Sync, Stage 3–4 Ops & Installer** | Complete full live Dashboard KPIs, CSV revenue export (`IReportExportService`), diagnostics bundle, `SchemaMigrations`, isolated `demo.db` `DemoSeedService` (seed/clear), `StudioBench.Tests` (`33` boundary tests: `29` core + `4` variant cases), Inno Setup `StudioBench-Setup-v1.0.0.exe`, clean-PC & reinstall-over-data verification, User Manual (`05-User-Manual/`, `user-manual-stage-3.md`), and GitHub Release `v1.0.0` |

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Core Documentation:** [[Docs/prd|PRD]] · [[Docs/trd|TRD]] · [[Docs/app_flow|Application Flow]] · [[Docs/backend_architecture|Backend Architecture]] · [[Docs/database_schema|Database Schema]] · [[Docs/delivery_integration_contracts|Delivery & Integration Contracts]] · [[Docs/implementation_plan|Master Implementation Plan]] · [[Docs/mvp_delivery_scope|MVP Delivery Scope]] · [[Docs/mvp_implementation_plan|MVP Implementation Plan]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasya Minimal Design System]]
- **Contracts:** [[Contracts/Stage 1/contracts_stage_1|Stage 1 Contracts]] · [[Contracts/Stage 2/contracts_stage_2|Stage 2 Contracts]] · [[Contracts/Stage 3/contracts_stage_3|Stage 3 Contracts]] · [[Contracts/Stage 4/contracts_stage_4|Stage 4 Contracts]] · [[Contracts/Stage 4/boundary_tests_stage_4|Stage 4 Boundary Tests]] · [[Contracts/Phase 2/phase_2_overview|Phase 2 Overview]]
- **Original Archive:** [[Original/offline_freelancer_workspace_proposal|Original Pre-Reconciliation Snapshot]]
