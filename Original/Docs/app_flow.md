# Application Flow — Offline Freelancer & Creative Studio Workspace

## 1. End-to-End System Flow

```mermaid
flowchart TD
    A["Launch App (.exe)"] --> B["DatabaseInitializer.Initialize()"]
    B --> C{"studio.db exists in %LocalAppData%?"}
    C -- No --> D["Create folder, run schema.sql, seed StudioProfile"]
    C -- Yes --> E["Open SQLite connection (PRAGMA foreign_keys = ON)"]
    D --> F["Run RefreshOverdueStatuses()"]
    E --> F
    F --> G["Open MainShellForm -> DashboardView"]
    G --> H["ClientsView"]
    G --> I["ProjectsView"]
    G --> J["InvoicesView"]
    G --> K["SettingsView"]
```

## 2. Core User Journeys

### Journey A: First-Time Launch & Studio Setup
1. User runs `[ProjectName]-Setup-v1.0.0.exe` (Inno Setup) and clicks **Finish** to launch the app.
2. App silently initializes `%LocalAppData%\[ProjectName]\studio.db` with zero user prompts.
3. User opens **Studio Settings** (`SettingsView`), enters Studio Name, Owner Name, Contact Details, Currency Symbol, Payment Instructions, and selects a PNG/JPG logo.
4. Saving triggers `studio.profile.updated`, immediately updating the sidebar header and future PDF invoice headers.

### Journey B: Client Onboarding → Project Tracking → Revision Control
1. User navigates to **Clients** (`ClientsView`), clicks **Add Client**, enters details, and saves (`client.record.created`).
2. User navigates to **Projects** (`ProjectsView`), clicks **New Project**, links the client, sets `AgreedRate`, `MaxRevisions`, and `DueDate`, and saves (`project.record.created`).
3. Inside Project Detail, user adds checklist items (`Deliverables`) and checks them off as milestones finish (`project.deliverable.toggled`).
4. When a client requests edits, user clicks **+1 Revision** (`project.revision.logged`). If `RevisionsUsed > MaxRevisions`, `project.revision.limit_exceeded` fires and highlights the revision badge in warning red.

### Journey C: Invoicing → Partial/Full Payment → Branded PDF Export
1. User navigates to **Invoices** (`InvoicesView`), clicks **New Invoice**, selects a Client (and optional Project), adds line items, and saves as `Draft` or `Unpaid` (`invoice.record.created`).
2. User clicks **Export PDF**, selects a save path, and QuestPDF renders a branded A4 invoice (`invoice.pdf.exported`).
3. When the client pays partially or in full, user clicks **Log Payment**, enters amount, date, method, and reference number (`invoice.payment.recorded`).
4. Remaining balance recalculates automatically; when balance hits `0.00`, status transitions to `Paid` (`invoice.status.paid_in_full`) and Dashboard KPIs refresh immediately.

### Journey D: Local Data Backup
1. User opens **Studio Settings** (`SettingsView`) and clicks **Backup Database**.
2. User selects a local folder or USB drive via `SaveFileDialog`.
3. `DatabaseInitializer.BackupTo(...)` performs an online SQLite backup and emits `studio.backup.created`.

## 3. Navigation & Modal Map

| Screen | Type | Entry Points | Key Actions |
| :--- | :--- | :--- | :--- |
| `MainShellForm` | Host Window | App startup | Switches active view in content panel |
| `DashboardView` | Primary View | Default launch / Sidebar | KPI drill-down, Quick-Add Client/Project/Invoice |
| `ClientsView` | Primary View | Sidebar | Live search, Add/Edit Client modal, Archive |
| `ProjectsView` | Primary View | Sidebar / Dashboard | Status filter, Deliverables checklist, `+1 Revision` |
| `InvoicesView` | Primary View | Sidebar / Dashboard | Status filter, Invoice Builder modal, Log Payment modal, Export PDF |
| `SettingsView` | Primary View | Sidebar | Edit StudioProfile, Logo picker, Backup/Restore DB |


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Docs/app_flow|Updated Version]].