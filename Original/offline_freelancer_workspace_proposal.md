# Project Proposal: Offline Freelancer & Creative Studio Workspace

## Project Overview

| Field | Details |
| :--- | :--- |
| **Working Title** | `[ProjectName]` (Suggested: *CraftLedger*, *StudioBench*, or *DeskKit*) |
| **Project Track** | Track B — Startup / Original Innovation |
| **Platform** | Windows Desktop Application (Windows Forms, .NET 8 C#) |
| **Database** | Embedded SQLite (`Microsoft.Data.Sqlite` / EF Core SQLite) |
| **Installer & Release** | Inno Setup (`Setup.exe`) published via GitHub Releases |
| **Documentation Repo** | `[ProjectName]-Docs` |
| **Source Code Repo** | `[ProjectName]-App` |
| **Team Size** | 3 Members |

---

## Core Problem Statement

Independent creative freelancers—such as graphic designers, video editors, web developers, and student creatives—commonly manage client communications, project deadlines, revision requests, and payment records across disconnected chat threads, folders, and spreadsheets. This fragmented workflow causes missed deliverables, untracked revision creep, and delayed or forgotten client payments.

Existing cloud-based project management and invoicing platforms require recurring monthly subscriptions and stable internet access, which creates unnecessary friction for solo creatives working locally on Windows laptops. `[ProjectName]` solves this by providing a fast, 100% offline Windows Forms workspace that unifies client management, project and revision tracking, and branded PDF invoicing in a single zero-configuration desktop app.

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
  - Export clean, professional, studio-branded PDF invoices in one click

## Core Features & Functional Modules

### 1. Dashboard Overview
- **KPI Summary Cards:** Active Projects, Pending Deliverables, Total Unpaid Balance, and Overdue Invoices count.
- **Action Queues:** Upcoming Deadlines (next 7 days) and Overdue Payments list with quick-jump navigation.
- **Quick Actions:** One-click shortcuts to create a new Client, Project, or Invoice.

### 2. Client Directory (Mini-CRM)
- Add, edit, search, and archive client records (name, business/organization, email, phone, notes).
- View a client's complete history of active/past projects and total billed vs. paid amounts on a single detail screen.

### 3. Projects, Deliverables & Revision Tracker
- Track project metadata: title, linked client, category, status (`Lead`, `In Progress`, `For Review`, `Completed`, `Archived`), deadline, and agreed project fee.
- **Deliverable Checklist:** Add line-item tasks/deliverables per project and check them off as work progresses.
- **Revision Counter:** Track `RevisionsUsed` against `MaxRevisionsAllowed` with a visual warning when a client exceeds included revisions.

### 4. Invoicing, Payments & Branded PDF Export
- Auto-generated sequential invoice numbers (e.g., `INV-2026-001`), issue date, due date, and status (`Draft`, `Unpaid`, `Partial`, `Paid`, `Overdue`).
- Dynamic line items (description, quantity, unit price, automatic subtotal/total calculation).
- **Payment Logging:** Record full or partial payments (date, amount, method such as Cash, Bank Transfer, or E-Wallet, and reference number) to automatically recalculate remaining balances.
- **One-Click PDF Export:** Generate clean, print-ready branded PDF invoices (using QuestPDF) featuring the freelancer's studio logo, contact details, and payment instructions.

### 5. Studio Profile & Local Data Backup
- Configure freelancer/studio name, logo image path, contact info, default currency symbol, and invoice payment footer.
- **Local Backup & Restore:** One-click export of the SQLite `.db` file to a user-selected folder (or USB drive) and safe restore functionality.

## Database Architecture & Zero-Setup Rule

To strictly satisfy the **Critical Rule** (automatic database installation and configuration alongside the application without manual database setup), the system uses an embedded **SQLite** database initialized automatically by the application.

### Automatic Initialization Flow
1. On every startup, `DatabaseInitializer.Initialize()` checks for `%LocalAppData%\[ProjectName]\studio.db`.
2. Storing the database in `%LocalAppData%` avoids Windows UAC write-permission errors inside `C:\Program Files`.
3. If the directory or `.db` file does not exist, the application creates both automatically, executes `CREATE TABLE IF NOT EXISTS` statements (or EF Core migrations), and seeds a default `StudioProfile` row.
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
    }

    CLIENTS {
        int Id PK
        string FullName
        string CompanyName
        string Email
        string Phone
        string Notes
        datetime CreatedAt
    }

    PROJECTS {
        int Id PK
        int ClientId FK
        string Title
        string Status
        decimal AgreedRate
        int RevisionsUsed
        int MaxRevisions
        datetime DueDate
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
        datetime IssueDate
        datetime DueDate
        string Status
        decimal TotalAmount
    }

    INVOICEITEMS {
        int Id PK
        int InvoiceId FK
        string Description
        int Quantity
        decimal UnitPrice
    }

    PAYMENTS {
        int Id PK
        int InvoiceId FK
        decimal AmountPaid
        datetime PaymentDate
        string PaymentMethod
        string ReferenceNo
    }

    CLIENTS ||--o{ PROJECTS : commissions
    PROJECTS ||--o{ DELIVERABLES : contains
    CLIENTS ||--o{ INVOICES : billed_to
    PROJECTS ||--o{ INVOICES : linked_to
    INVOICES ||--o{ INVOICEITEMS : details
    INVOICES ||--o{ PAYMENTS : settled_by
```

## Recommended Tech Stack & Packaging

| Layer | Technology | Rationale |
| :--- | :--- | :--- |
| **UI Framework** | .NET 8 Windows Forms (C#) | Required stack; fast native desktop rendering |
| **Database Engine** | SQLite (`Microsoft.Data.Sqlite` or EF Core SQLite) | Single-file, zero-server, guaranteed offline reliability |
| **PDF Generation** | QuestPDF (Community License) | Clean code-first layout for branded invoices |
| **Installer** | Inno Setup | Lightweight single-click `Setup.exe` packaging |
| **Distribution** | GitHub Releases (`[ProjectName]-App`) | Meets final release submission requirement |

### Single-Click Deployment Checklist
- Publish the Visual Studio project as a **self-contained Windows x64 build** (`dotnet publish -c Release -r win-x64 --self-contained true`) so target PCs do not need a separate .NET runtime download.
- Compile the published output folder into `[ProjectName]-Setup-v1.0.exe` using an Inno Setup `.iss` script that creates Start Menu and Desktop shortcuts.
- Verify installation on a clean Windows machine (or VM) without Visual Studio installed: run `Setup.exe`, launch the app, confirm the SQLite database auto-creates in `%LocalAppData%`, add a client/project/invoice, and export a PDF.
- Upload the verified installer under **GitHub Releases** (`v1.0.0`) in `[ProjectName]-App`.

## Team Structure & Dual-Repository Plan

### Team Roles (3 Members)

| Role | Assigned Member | Core Responsibilities |
| :--- | :--- | :--- |
| **Project Lead & Backend Developer** | `[Member 1 Name]` | Visual Studio solution architecture, SQLite `DatabaseInitializer` & CRUD repositories, QuestPDF invoice generator, Inno Setup script, GitHub Releases |
| **Frontend / UI Developer** | `[Member 2 Name]` | WinForms sidebar shell, Dashboard KPI cards, DataGridView styling & live search filters, Client/Project/Invoice forms, input validation |
| **QA & Documentation Specialist** | `[Member 3 Name]` | SRS document, ERD & wireframes, Target User Persona sheet, User Manual, test cases, clean-machine installer QA |

### Repository Structure

**1. Documentation Repository (`[ProjectName]-Docs`)**
- `README.md` — Project overview, team roster, and direct link to `[ProjectName]-App` and latest Release
- `01-SRS/` — Software Requirements Specification
- `02-Persona-and-Problem/` — Target User Persona & Core Problem Statement
- `03-Diagrams/` — ERD, Use Case Diagram, and System Flowchart
- `04-Wireframes/` — UI mockups for Dashboard, Clients, Projects, Invoices, and Settings
- `05-User-Manual/` — Installation guide and feature walkthrough with screenshots

**2. Source Code Repository (`[ProjectName]-App`)**
- `README.md` — Build instructions, tech stack, and download link to Releases
- `src/` — Visual Studio `.sln` and WinForms C# project (`Forms/`, `Data/`, `Models/`, `Services/`)
- `installer/` — Inno Setup script (`setup.iss`) and app icon assets
- **GitHub Releases** — Published `[ProjectName]-Setup-v1.0.exe`

## Suggested Development Milestones

| Phase | Target Deliverable |
| :--- | :--- |
| **Phase 1: Planning & Docs** | Finalize project name, initialize both GitHub repos, draft SRS, Persona, ERD, and UI wireframes |
| **Phase 2: Core Backend & UI Shell** | Set up WinForms navigation shell, `DatabaseInitializer` (SQLite), and Client + StudioProfile CRUD |
| **Phase 3: Projects & Invoicing** | Build Projects/Deliverables/Revisions module, Invoice builder, Payment logging, and QuestPDF export |
| **Phase 4: Polish & Installer** | Complete Dashboard KPIs, run full QA, package Inno Setup `Setup.exe`, test on a clean PC, publish GitHub Release, and finalize User Manual |


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [Updated Version](../offline_freelancer_workspace_proposal.md).