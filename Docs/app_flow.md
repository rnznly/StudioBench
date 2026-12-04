# Application Flow — StudioBench

## 1. End-to-End System Flow

```mermaid
flowchart TD
    A["Launch StudioBench.exe"] --> B["DatabaseInitializer.Initialize()"]
    B --> C{"studio.db exists in %LocalAppData%/StudioBench?"}
    C -- No --> D["Create folder, run Data/schema.sql, set PRAGMA user_version=1 & seed 001_InitialSchema + StudioProfile (Id=1)"]
    C -- Yes --> E["Open SQLite connection (PRAGMA foreign_keys = ON), verify user_version & run pending SchemaMigrations"]
    D --> F["Run RefreshOverdueStatuses() (startup, on-demand & across local midnight)"]
    E --> F
    F --> G["Open MainShellForm (CodeAnastasya Minimal, WorkingArea-clamped) -> DashboardView"]
    G --> H["ClientsView (Ctrl+2)"]
    G --> I["ProjectsView (Ctrl+3)"]
    G --> J["InvoicesView (Ctrl+4)"]
    G --> K["SettingsView (Ctrl+5)"]
```

## 2. Core User Journeys

### Journey A: First-Time Launch & Studio Setup
1. User runs `StudioBench-Setup-v1.0.0.exe` (Inno Setup, `CloseApplications=yes`, preserving any existing `%LocalAppData%\StudioBench\studio.db` and `ui-prefs.json` on upgrade/reinstall) and clicks **Finish** to launch the app.
2. App silently initializes `%LocalAppData%\StudioBench\studio.db` with zero user prompts (`8` tables: `7` core + `SchemaMigrations`, `PRAGMA user_version = 1`, `StudioProfile Id = 1` with `CurrencySymbol = "₱"` and `IsConfigured = false` until `OwnerName` is saved) and supports Stage 3 `POST /system/first-launch/verify` health verification.
3. User opens **Studio Settings** (`SettingsView`, `Ctrl+5`), enters Studio Name, Owner Name, Contact Details, Currency Symbol (default `₱`), Payment Instructions, and Theme Mode (`System` / `Light` / `Dark`; automatically honors Windows High Contrast via `SystemColors`).
4. When choosing a PNG/JPG studio logo, StudioBench copies the validated image into `%LocalAppData%\StudioBench\assets\` so external file moves/deletions do not break branding; clicking **Clear Logo** resets `logoPath = null`. All WinForms and QuestPDF logo decoding is wrapped in exception-safe `try/catch` fallbacks so missing or corrupt images degrade cleanly to monogram/wordmark rendering without crashing.
5. Saving (`PUT /studio/profile` via `UpdateStudioProfileRequest`) triggers `studio.profile.updated`, immediately updating the monochrome sidebar identity header and future issued A4 invoice headers; `currencySymbol` edits return `409 ERR_INVALID_STATE_TRANSITION` once the first project or invoice locks workspace currency, and reprints render from the `IssuedPresentationJson` captured at issuance per [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]. Navigating away with unsaved edits triggers a **Save / Discard / Cancel** dirty-form confirmation prompt.

### Journey B: Client Onboarding → Project Tracking → Revision Control
1. User navigates to **Clients** (`ClientsView`, `Ctrl+2`), clicks **New Client**, enters details, and saves (`client.record.created`). `ClientsView` renders `Client.ActiveProjectsCount` alongside client contact metadata. Archived clients (`IsArchived = 1`) are hidden by default via the `Show Archived` toggle, excluded from new/edited project and invoice selectors, and can be restored to active status at any time via **Unarchive** (`POST /clients/{id}/unarchive` → `IClientService.UnarchiveClient`, emitting `client.record.unarchived`) while preserving all historical projects and invoices.
2. User navigates to **Projects** (`ProjectsView`, `Ctrl+3`), clicks **New Project**, links an active client, sets `Category`, `Status` (default `Lead`), `AgreedRate`, `MaxRevisions` (default `3`), and `DueDate`, and saves (`project.record.created`). Editing a project (including `DueDate` or metadata changes) emits `project.record.updated`, immediately refreshing Dashboard deadline lists.
3. Inside Project Detail, user adds checklist items (`Deliverables`, emitting `project.deliverable.created`) and checks them off as milestones finish (`project.deliverable.toggled`), keeping Dashboard pending-deliverable KPIs synchronized in real time.
4. Inside `03 — revisions` (counter-only in `v1.0`), user clicks **+1 Revision** (`project.revision.logged`). Incrementing remains allowed even when pre-increment `RevisionsUsed >= MaxRevisions`; whenever post-increment `RevisionsUsed > MaxRevisions`, `project.revision.limit_exceeded` fires and highlights the revision indicator as a **`2px` solid `Ink`-bordered monochrome badge (`! LIMIT EXCEEDED`, `Background` fill, bold `Ink` text, pulsing `Ink` dot)** per [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]].

### Journey C: Invoicing → Draft Editing → Partial/Full Payment → Voiding → Branded PDF Export
1. User navigates to **Invoices** (`InvoicesView`, `Ctrl+4`), clicks **New Invoice**, selects an active (`IsArchived == false`) Client (and optional matching Project), adds line items (`minItems: 1`), and saves as `Draft` or `Unpaid` (`invoice.record.created`, auto-numbered `INV-YYYY-NNN` gap-free inside `BEGIN IMMEDIATE`, snapshotting `Invoice.CurrencySymbol`). Attempting to create or update an invoice for an archived client is blocked (`409 ERR_INVALID_STATE_TRANSITION`).
2. **`Draft` Invoice Editing:** While an invoice remains in `Draft` status, user can click **Edit Draft** (`PUT /invoices/{id}` → `IInvoiceService.UpdateDraftInvoice`, emitting `invoice.record.updated`, plus `invoice.status.issued` if submitted directly as `Unpaid`) to modify client/project, dates, or line items cleanly—eliminating any need to hard-delete drafts.
3. Once issued (`Unpaid`, `Partial`, `Paid`, or `Overdue`; `Draft` and `Void` blocked), user clicks **Export PDF**, selects a save path, and QuestPDF renders a Light-theme A4 monochrome studio-branded invoice from its snapshotted `IssuedPresentationJson` per [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]] via unique sibling-temp atomic placement (`200 ExportResult`, emitting `invoice.pdf.exported`, with exception-safe logo decoding fallback).
4. When the client pays partially or in full, user clicks **Log Payment**, enters amount (`> 0`, overpayments blocked), date, method, and reference number (`invoice.payment.recorded`).
5. Remaining balance recalculates strictly in C# `decimal` (`MidpointRounding.AwayFromZero`, persisted as SQLite `INTEGER` minor-unit cents with zero SQLite-side float math and `99,999,999,999.99` max invoice total); when balance hits `0.00`, status transitions to `Paid` (`invoice.status.paid_in_full`) and Dashboard KPIs refresh immediately.
6. **Overdue Synchronization & Voiding:** `IInvoiceService.RefreshOverdueStatuses()` runs at startup, on demand when accessing `DashboardView` / `InvoicesView`, and across local midnight boundaries. Past-due `Unpaid` invoices transition to `Status = Overdue`, whereas **past-due `Partial` invoices preserve `Status = Partial` with computed `isOverdue = true`**. `Invoices.LastOverdueAlertDate` persists per-invoice/day deduplication of `invoice.status.overdue_detected` across restarts. Unpaid `Draft`, `Unpaid`, or `Overdue` invoices (`AmountPaid == 0.00`) can be voided (`Status = Void` with optional `VoidReason` <= 200 chars); `Total Unpaid Balance` sums `Unpaid | Partial | Overdue` remaining balances (excluding `Draft`, `Paid`, and `Void`).

### Journey D: Local Data Backup, Safe Restore & Diagnostics
1. User opens **Studio Settings** (`SettingsView`, `Ctrl+5`) and clicks **Backup Database** to export an online SQLite copy via `DatabaseInitializer.BackupTo(...)` (`SqliteConnection.BackupDatabase`, returning `200 ExportResult` and emitting `studio.backup.created`). Selecting the live `studio.db` path as destination is rejected (`422`, preventing self-overwrite). UI copy clearly notes that `.db` backups contain database records only and do **not** bundle `ui-prefs.json` or external filesystem files.
2. To restore, user clicks **Restore Database** and selects a `.db` / `.sqlite` file. Restore executes [[Docs/database_schema#6. Backup, Restore & Schema Evolution]] (live-volume staging, `PRAGMA integrity_check`, `PRAGMA foreign_key_check`, reference-DDL table/trigger/`index_list`/`index_xinfo`/`SchemaMigrations` checks, `PRAGMA user_version` compatibility with forward migration on staging, cross-table/currency/snapshot verification, cross-process lock, WAL flush/`ClearAllPools`, same-volume `File.Replace` with durable recovery marker, and startup pre-init recovery before refreshing all views).
3. Stage 3–4 operations also support OWASP-neutralized revenue CSV export (`IReportExportService` via sibling-temp atomic placement), redacted diagnostics bundle export, `SchemaMigrations` upgrades, and isolated `demo.db` `DemoSeedService` (`seed` + `POST /system/demo-data/clear` preserving `demo.db`'s `StudioProfile` & `SchemaMigrations` while leaving live `studio.db` untouched).

## 3. Navigation, Shortcuts & Modal Map
All views, grids, modals, and status pills follow [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]] (**2 sidebar groups**: `01 — WORKSPACE` & `02 — STUDIO`; `224px` sidebar collapsing to a `56–64px` icon rail below `1024px` logical width; **single solid inverted `Ink` primary CTA per view**; `2px` `Ink`-bordered row/inline alerts; **`Ctrl+1`..`Ctrl+5`** view shortcuts; `Escape` close bindings; and **dirty-form Save/Discard/Cancel confirmation**).

| Screen | Type | Entry Points / Shortcut | Key Actions |
| :--- | :--- | :--- | :--- |
| `MainShellForm` | Host Window | App startup (`MinimumSize(800, 440)`, `WorkingArea`-clamped) | 2-group sidebar navigation, `< 1024px` icon rail, `Ctrl+1..5` shortcuts, theme/High Contrast sync, dirty-form navigation guard |
| `DashboardView` | Primary View | Default launch / Sidebar / `Ctrl+1` | 4-cell hairline KPI row with multi-status drill-down presets (`ActiveOnly`, `HasPendingDeliverables`, `UnpaidOnly`, `OverdueOnly`), Upcoming Deadlines (next 7 local days), Overdue list (`Overdue` + past-due `Partial`), Quick-Add actions |
| `ClientsView` | Primary View | Sidebar / `Ctrl+2` | Live search, `Show Archived` toggle, `Client.ActiveProjectsCount` column, Add/Edit Client modal, Client Detail drawer (Stage 2 financials), Archive & **Unarchive** (`POST /clients/{id}/unarchive`) |
| `ProjectsView` | Primary View | Sidebar / Dashboard / `Ctrl+3` | Status filter pills + `ActiveOnly` / `HasPendingDeliverables` presets, Add/Edit Project modal (`project.record.updated`), Deliverables checklist (`project.deliverable.created` / `toggled`), `03 — revisions` counter (`+1 Revision` & `2px` `Ink`-bordered `! LIMIT EXCEEDED` badge) |
| `InvoicesView` | Primary View | Sidebar / Dashboard / `Ctrl+4` | Status filter pills + `UnpaidOnly` / `OverdueOnly` presets, Invoice Builder & **Edit Draft** modal (`PUT /invoices/{id}`), Log Payment modal, Void Invoice modal, Export PDF (`↗`, `ExportResult`), Revenue CSV Export |
| `SettingsView` | Primary View | Sidebar / `Ctrl+5` | Edit `StudioProfile` (dirty-form guard), Logo picker (`%LocalAppData%\StudioBench\assets\`) & **Clear Logo** (`logoPath = null`), Theme selector, Backup (`.db`-only, self-overwrite blocked) & Staged/Rollback Restore DB, Diagnostics / Migrations / Demo Seed & Clear |

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Core Documentation:** [[Docs/prd|PRD]] · [[Docs/backend_architecture|Backend Architecture]] · [[Docs/database_schema|Database Schema]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Contracts:** [[Contracts/Stage 1/events|Stage 1 Events]] · [[Contracts/Stage 2/events_stage_2|Stage 2 Events]]
- **Original Archive:** [[Original/Docs/app_flow|Original Pre-Reconciliation Snapshot]]
