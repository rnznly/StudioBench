# Application Flow — StudioBench

## 1. End-to-End System Flow

```mermaid
flowchart TD
    A["Launch StudioBench.exe"] --> B["DatabaseInitializer.Initialize()"]
    B --> C{"studio.db exists in %LocalAppData%/StudioBench?"}
    C -- No --> D["Create folder, run Data/schema.sql, init SchemaMigrations (PRAGMA user_version), seed StudioProfile (Id=1)"]
    C -- Yes --> E["Open SQLite connection (PRAGMA foreign_keys = ON), run pending SchemaMigrations"]
    D --> F["Run RefreshOverdueStatuses() (also runs on-demand / across local midnight)"]
    E --> F
    F --> G["Open MainShellForm (CodeAnastasya Minimal) -> DashboardView"]
    G --> H["ClientsView"]
    G --> I["ProjectsView"]
    G --> J["InvoicesView"]
    G --> K["SettingsView"]
```

## 2. Core User Journeys

### Journey A: First-Time Launch & Studio Setup
1. User runs `StudioBench-Setup-v1.0.0.exe` (Inno Setup) and clicks **Finish** to launch the app.
2. App silently initializes `%LocalAppData%\StudioBench\studio.db` with zero user prompts (and supports Stage 3 `POST /system/first-launch/verify` health verification).
3. User opens **Studio Settings** (`SettingsView`), enters Studio Name, Owner Name, Contact Details, Currency Symbol (default `₱`), Payment Instructions, Theme Mode (`System` / `Light` / `Dark`), and selects a PNG/JPG logo.
4. Saving triggers `studio.profile.updated`, immediately updating the monochrome sidebar identity header and future Light-theme A4 PDF headers per [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]].

### Journey B: Client Onboarding → Project Tracking → Revision Control
1. User navigates to **Clients** (`ClientsView`), clicks **New Client**, enters details, and saves (`client.record.created`). Archived clients (`IsArchived = 1`) are hidden by default via `Show Archived` toggle (allowing users to inspect historical client summaries or unarchive) and excluded from new project/invoice selectors while keeping historical projects/invoices intact.
2. User navigates to **Projects** (`ProjectsView`), clicks **New Project**, links the client, sets `Category`, `Status` (default `Lead`), `AgreedRate`, `MaxRevisions` (default `3`), and `DueDate`, and saves (`project.record.created`).
3. Inside Project Detail, user adds checklist items (`Deliverables`) and checks them off as milestones finish (`project.deliverable.toggled`).
4. When a client requests edits, user clicks **+1 Revision** (`project.revision.logged`). Incrementing remains allowed even when pre-increment `RevisionsUsed >= MaxRevisions`; whenever post-increment `RevisionsUsed > MaxRevisions`, `project.revision.limit_exceeded` fires and highlights the revision indicator as an **inverted monochrome `Ink` badge (`! LIMIT EXCEEDED`) with a pulsing status dot** per [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]].

### Journey C: Invoicing → Partial/Full Payment → Voiding → Branded PDF Export
1. User navigates to **Invoices** (`InvoicesView`), clicks **New Invoice**, selects a Client (and optional Project), adds line items, and saves as `Draft` or `Unpaid` (`invoice.record.created`, auto-numbered `INV-YYYY-NNN`).
2. Once issued (`Unpaid`, `Partial`, `Paid`, or `Overdue`; `Draft` and `Void` blocked), user clicks **Export PDF**, selects a save path, and QuestPDF renders a Light-theme A4 monochrome studio-branded invoice per [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]] (`invoice.pdf.exported`, gracefully skipping missing logos).
3. When the client pays partially or in full, user clicks **Log Payment**, enters amount (`> 0`, overpayments blocked), date, method, and reference number (`invoice.payment.recorded`).
4. Remaining balance recalculates in `decimal` (`MidpointRounding.AwayFromZero`); when balance hits `0.00`, status transitions to `Paid` (`invoice.status.paid_in_full`) and Dashboard KPIs refresh immediately.
5. `RefreshOverdueStatuses()` runs at startup, on demand when navigating to `DashboardView` / `InvoicesView`, and across local midnight boundaries to transition past-due `Unpaid`/`Partial` invoices to `Overdue` (emitting deduplicated `invoice.status.overdue_detected`). Unpaid `Draft`, `Unpaid`, or `Overdue` invoices (`AmountPaid == 0.00`) can be voided (`Void` with optional `VoidReason` <= 200 chars), excluding them from Dashboard KPIs and Client financial summaries.

### Journey D: Local Data Backup, Restore & Diagnostics
1. User opens **Studio Settings** (`SettingsView`) and clicks **Backup Database** to export an online SQLite copy via `DatabaseInitializer.BackupTo(...)` (`SqliteConnection.BackupDatabase`), emitting `studio.backup.created`.
2. To restore, user clicks **Restore Database**, chooses a `.db` / `.sqlite` file, and the service runs `PRAGMA integrity_check`, validates all 7 required core tables and `PRAGMA user_version` schema compatibility, disposes active SQLite connections (`ClearAllPools`), swaps `studio.db` atomically, and refreshes views.
3. Stage 3–4 operations also support OWASP-neutralized revenue CSV export, redacted diagnostics bundle export, and `SchemaMigrations` upgrades.

## 3. Navigation & Modal Map
All views, grids, modals, and status pills follow [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]] (`14rem` fixed sidebar, monochrome hairlines, single inverted focal CTA per view, and `Escape` close bindings).

| Screen | Type | Entry Points | Key Actions |
| :--- | :--- | :--- | :--- |
| `MainShellForm` | Host Window | App startup | Fixed sidebar navigation, theme toggle (`System`/`Light`/`Dark`), switches active view |
| `DashboardView` | Primary View | Default launch / Sidebar | 4-cell hairline KPI row (Active Projects `InProgress`/`ForReview`, Pending Deliverables, Unpaid Balance, Overdue Invoices), Upcoming Deadlines (next 7 days), Overdue list, Quick-Add actions |
| `ClientsView` | Primary View | Sidebar | Live search, `Show Archived` toggle, Add/Edit Client modal, Client Detail drawer (projects & financials), Archive/Unarchive |
| `ProjectsView` | Primary View | Sidebar / Dashboard | Status filter pills, Add/Edit Project modal, Deliverables checklist, `+1 Revision` & monochrome `! LIMIT EXCEEDED` badge |
| `InvoicesView` | Primary View | Sidebar / Dashboard | Status filter pills (`Draft`, `Unpaid`, `Partial`, `Paid`, `Overdue`, `Void`), Invoice Builder modal, Log Payment modal, Void Invoice modal, Export PDF (`↗`), Revenue CSV Export |
| `SettingsView` | Primary View | Sidebar | Edit `StudioProfile`, Logo picker, Theme selector, Backup/Restore DB, Diagnostics Bundle / Migration status |

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Core Documentation:** [[Docs/prd|PRD]] · [[Docs/backend_architecture|Backend Architecture]] · [[Docs/database_schema|Database Schema]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Contracts:** [[Contracts/Stage 1/events|Stage 1 Events]] · [[Contracts/Stage 2/events_stage_2|Stage 2 Events]]
- **Original Archive:** [[Original/Docs/app_flow|Original Pre-Reconciliation Snapshot]]
