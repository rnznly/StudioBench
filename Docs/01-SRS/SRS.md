# Software Requirements Specification (SRS) — StudioBench (Stage 1–2 Baseline)

> **Product:** StudioBench — Offline Freelancer & Creative Studio Workspace  
> **Document Role:** Phase 3 Companion SRS (`Docs/01-SRS/SRS.md`) aligned with `CONTRACTS-STAGE-1` (`1.0.3-stage1`) & `CONTRACTS-STAGE-2` (`1.0.3-stage2`)  
> **Authors:** Efren Pongase (`@tuboa2` — QA & Documentation), Reenznly (`@rnznly` — Project Lead), Sam Hambunan (`@SamHambunan` — Backend)  
> **Runtime:** `.NET 8.0` (`net8.0-windows`) Windows Forms + Embedded `Microsoft.Data.Sqlite` + `QuestPDF`

---

## 1. Introduction & System Scope

**StudioBench** is a 100% offline Windows desktop studio management, deliverable tracking, and monochrome PDF invoicing workbench built for independent freelancers and solo creative studios. Rather than relying on SaaS logins or external database engines, every workspace persists directly inside `%LocalAppData%\StudioBench\studio.db` using `Data/schema.sql` (`PRAGMA foreign_keys = ON;`, `PRAGMA user_version = 1;`, and `'001_InitialSchema'` in `SchemaMigrations`), eliminating Windows UAC elevation prompts and manual setup.

This SRS captures the **implemented Stage 1–2 Gate B feature baseline**:
- **Included Scope:** Automated SQLite initialization & interrupted-restore startup recovery (`DatabaseInitializer` + `RestoreRecoveryGuard`), `CodeAnastasya Minimal` multi-theme WinForms UI (`MainShellForm` + 5 workspace views), Studio branding & currency locking, Client directory & archive lifecycle, Project deliverables & revision limit alerting, Draft/Issued/Overdue/Partial/Paid/Void invoices with QuestPDF A4 export, online SQLite backup & integrity-checked staged restore, database health diagnostics (`IDatabaseHealthService`), and all `25` in-process domain events / `10` canonical error codes.
- **Explicitly Deferred Scope (Phase 4 / Stages 3–4):** Inno Setup installer packaging (`installer/setup.iss`), `IReportExportService` revenue CSV exports, `IAppDiagnosticsService`, `IMigrationService` (`v2+`), isolated `demo.db` `IDemoSeedService`, and Release Manifest validation remain excluded from Stage 2 Gate B.

---

## 2. Architectural & Persistence Constraints

| Constraint Area | Implemented Specification |
| :--- | :--- |
| **Database Engine & Path** | Embedded SQLite via raw `Microsoft.Data.Sqlite` (zero EF Core) at `%LocalAppData%\StudioBench\studio.db` |
| **Schema & Indexing** | `8` SQLite tables (`StudioProfile`, `Clients`, `Projects`, `Deliverables`, `Invoices`, `InvoiceItems`, `Payments`, `SchemaMigrations`), `7` indexes (`UX_Invoices_InvoiceNumber` + `6` non-unique lookup/filter indexes), and `4` integrity triggers |
| **Concurrency & Locking** | File-lock & `PRAGMA busy_timeout = 5000;` (`CommandTimeout = 5s`); writes run under `BEGIN IMMEDIATE`; lock contention maps cleanly to `503 ERR_DATABASE_LOCKED` |
| **Money Representation** | Strictly `decimal` rounded per line and total via `MidpointRounding.AwayFromZero` (`MoneyConverter.RoundCurrency`); persisted as `INTEGER` minor-unit cents with zero SQLite-side floating-point math |
| **Event Synchronization** | In-process FIFO `IEventBus` (`InMemoryEventBus`) publishing `25` canonical `DomainEventTypes` in `DomainEventEnvelope` format |
| **UI & Print Styling** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] (`System`/`Light`/`Dark` + `HighContrast`, `ui-prefs.json` persistence, offline bundled `Geist` / `Geist Mono` / `Geist Pixel` / `Source Serif 4` `.ttf` fonts) |

---

## 3. Functional Requirements (Stage 1–2 Operations)

### 3.1 System Initialization & Diagnostics (`IDatabaseInitializer`, `IAppBootstrapService`, `IDatabaseHealthService`)
- **FR-SYS-01 (Zero-Setup Launch):** On startup, recover any unfinished `.restore-in-progress.json` restore markers via `RestoreRecoveryGuard`, create `%LocalAppData%\StudioBench\studio.db` if missing, execute `Data/schema.sql`, seed singleton `StudioProfile (Id = 1, CurrencySymbol = "₱")`, apply `PRAGMA user_version = 1;`, record `'001_InitialSchema'` in `SchemaMigrations`, and emit `system.database.initialized`.
- **FR-SYS-02 (Health Inspection):** Expose `IDatabaseHealthService.GetSystemHealth()` returning `SystemHealth` (`Healthy` when `PRAGMA foreign_keys == 1`, `8` valid tables, `SchemaMigrations` & triggers match reference DDL; otherwise `Degraded`).
- **FR-SYS-03 (Runtime & Sanitized Logging):** `AppBootstrapService` exposes local runtime paths and output directory verification (`Data/schema.sql`, `Assets/Fonts/*.ttf`). `AppLogger` writes sanitized diagnostics to `app.log` and publishes `system.error.logged` when attached to `IEventBus` (suppressing raw CLR stack traces in user-facing UI banners).

### 3.2 Studio Profile, Branding & Backup/Restore (`IStudioService`)
- **FR-STU-01 (Profile & Logo Asset Management):** Retrieve (`GetProfile`) and update (`UpdateProfile`) singleton branding (`studioName`, `ownerName`, optional `email`, `phone`, `logoPath` `.png`/`.jpg`/`.jpeg` copied safely under `%LocalAppData%\StudioBench\assets\`, `paymentInstructions`, `currencySymbol`). Degrade gracefully to a typography monogram when a logo file is missing or unreadable.
- **FR-STU-02 (Irreversible Workspace Currency Lock):** Allow editing `currencySymbol` while no `Projects` or `Invoices` exist; lock `CurrencyLocked = 1` atomically on first Project or Invoice insert and reject subsequent currency changes with `409 ERR_INVALID_STATE_TRANSITION`.
- **FR-STU-03 (Online Backup):** Export live SQLite backups via `SqliteConnection.BackupDatabase` to an external `.db`/`.sqlite` path (`ExportResult`), blocking self-overwrite aliases of active `studio.db` (`422 ERR_VALIDATION_FAILED`) and emitting `studio.backup.created`.
- **FR-STU-04 (Integrity-Checked Staged Restore):** Stage candidate `.db`/`.sqlite` backups on the live volume; verify `PRAGMA integrity_check`, `PRAGMA foreign_key_check`, reference DDL table/index/trigger/`SchemaMigrations` layout, `Invoices.ClientId == Projects.ClientId`, currency/snapshot invariants, and `PRAGMA user_version <= CurrentVersion`. Reject invalid candidates (`422 ERR_INVALID_BACKUP_FILE`) pre-swap; perform atomic `File.Replace` with durable rollback marker; emit `studio.database.restored` forcing all 5 views and the sidebar to reload.

### 3.3 Client Directory (`IClientService`)
- **FR-CLI-01 (Client Lifecycle & Search):** Support creating, updating, listing (`search` across name/company/email + `includeArchived` toggle; archived hidden by default), archiving (`ArchiveClient`), and unarchiving (`UnarchiveClient`) clients with per-client `ActiveProjectsCount`.
- **FR-CLI-02 (Client Financial Summary):** Return `ClientFinancialSummary` (`GetClientSummary`) computing `TotalProjectsCount`, `ActiveProjectsCount`, `TotalBilledAmount`, `TotalPaidAmount`, and `TotalUnpaidBalance` in C# `decimal`, **strictly excluding `Draft` and `Void` invoices**.
- **FR-CLI-03 (Archived Client Guard):** Reject creating projects or creating/updating invoices for archived clients with `409 ERR_INVALID_STATE_TRANSITION` (while retaining historical visibility).

### 3.4 Projects, Deliverables & Revision Tracking (`IProjectService`)
- **FR-PRJ-01 (Project CRUD & Matrix):** Create, retrieve (`GetProjectById`), list (optional status/client filters), update, and transition project status along the Stage 2 state matrix (`Lead`, `InProgress`, `ForReview`, `Completed`, `Archived`), rejecting invalid transitions with `409 ERR_INVALID_STATE_TRANSITION`.
- **FR-PRJ-02 (Deliverable Checklist):** Add (`AddDeliverable`), list (`ListDeliverables`), toggle (`ToggleDeliverable`), and delete (`DeleteDeliverable`) checklist items, publishing `project.deliverable.*` events to keep Dashboard pending counts synchronized.
- **FR-PRJ-03 (Revision Counter & Limit Alert):** Log revisions via `LogRevision` even when pre-increment `RevisionsUsed >= MaxRevisions` (default `3`, configurable `0..99`). Emit `project.revision.limit_exceeded` whenever post-increment `RevisionsUsed > MaxRevisions` and surface the high-contrast `2px` `Ink`-framed `! LIMIT EXCEEDED` badge.

### 3.5 Invoicing, Payments, Overdue Sync & PDF Export (`IInvoiceService`, `IPdfExportService`)
- **FR-INV-01 (Invoice Numbers & Draft Mutability):** Generate gap-free `INV-YYYY-NNN` numbers inside `BEGIN IMMEDIATE` transactions. Support `CreateInvoice` (`Draft` or `Unpaid`), `UpdateDraftInvoice` (`Draft`-only edits), and `IssueInvoice` (`Draft -> Unpaid` or `Overdue` if `today > dueDate`).
- **FR-INV-02 (Immutable Presentation Snapshot):** On issuance (`Unpaid` or `Overdue`), serialize `IssuedPresentationJson` capturing `schemaVersion = 1`, studio name, owner name, contact details, `logoPath`, **embedded `logoBytesBase64`**, payment instructions, client details, and project title. Enforce immutability via SQLite trigger `TR_Invoices_RetainPresentation` and preserve issued PDF branding even if `studio.db` profiles or logo files on disk change later.
- **FR-INV-03 (Payments & Voiding):** Record partial/full payments (`RecordPayment`, rejecting overpayments with `422 ERR_OVERPAYMENT_NOT_ALLOWED` and invalid states with `409 ERR_INVALID_STATE_TRANSITION`), computing `Paid` (`RemainingBalance == 0.00`, emitting `invoice.status.paid_in_full`) vs. `Partial`. Permit `VoidInvoice` only on `Draft`, `Unpaid`, or `Overdue` invoices with `AmountPaid == 0.00` and optional `voidReason` (`<= 200` chars).
- **FR-INV-04 (Overdue Detection & Daily Deduplication):** Run `RefreshOverdueStatuses()` at startup, on demand, and across local date transitions: transition past-due `Unpaid -> Overdue`, retain `Status = Partial` with `IsOverdue = true` for past-due `Partial` invoices, and deduplicate `invoice.status.overdue_detected` alerts once per `(invoiceId, localDate)` using `Invoices.LastOverdueAlertDate`.
- **FR-INV-05 (Light-Theme A4 QuestPDF Export):** Export issued invoices (`Unpaid`, `Partial`, `Overdue`, `Paid`; reject `Draft`/`Void` with `409`) via QuestPDF using sibling temporary file creation before `File.Move(..., overwrite: true)` (preserving prior PDF bytes cleanly on I/O failure).

### 3.6 Dashboard Overview (`IDashboardService`)
- **FR-DASH-01 (KPI Aggregation & Queues):** Compute 4 KPI values (`ActiveProjectsCount` for `InProgress | ForReview`, `PendingDeliverablesCount`, `TotalUnpaidAmount` summed over `Unpaid | Partial | Overdue` excluding `Draft`/`Paid`/`Void`, and `OverdueInvoicesCount`), plus 7-day Upcoming Deadlines and Overdue Invoices drill-down queues linking directly to pre-filtered `ProjectsView` / `InvoicesView` presets.

---

## 4. Non-Functional Requirements (NFRs) & Error Contract

- **Performance:** Cold startup `< 1,500 ms`; warm local service queries & view switches `< 500 ms` across 1,000+ records.
- **High-DPI & Window Safety:** `ApplicationHighDpiMode.SystemAware`; `MainShellForm.MinimumSize = (800, 440)`; automatic startup working-area clamping across `100%`, `125%`, and `150%` scaling; sidebar collapses cleanly (`224px -> 60px`) below `1024px` logical width; modal width/height clamped with `AutoScroll = true`.
- **Accessibility:** Full keyboard navigation (`Ctrl+1..5` shortcuts, `TabStop`, `Escape` dialog close, dirty-form confirmation prompt), WCAG 2.1 AA text contrast (`>= 4.5:1`, `#6e6e6e` muted Light floor) and SC 1.4.11 border contrast (`>= 3.0:1`), automatic Windows High Contrast override (`SystemColors`), and static legible `! OVERDUE` / `! LIMIT EXCEEDED` badges when `UIEffectsEnabled == false` (reduced motion).
- **Standardized Error Catalog (`10` Codes):** `ERR_VALIDATION_FAILED` (`422`), `ERR_NOT_FOUND` (`404`), `ERR_DUPLICATE_INVOICE_NO` (`409`), `ERR_ENTITY_IN_USE` (`409`, `[Reserved]` FK `ON DELETE RESTRICT`), `ERR_INVOICE_EMPTY` (`422`), `ERR_OVERPAYMENT_NOT_ALLOWED` (`422`), `ERR_INVALID_STATE_TRANSITION` (`409`), `ERR_INVALID_BACKUP_FILE` (`422`), `ERR_DATABASE_LOCKED` (`503`), and `ERR_STORAGE_IO` (`500`).

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Core Specs:** [[Docs/prd|PRD]] · [[Docs/trd|TRD]] · [[Docs/database_schema|Database Schema]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Contracts:** [[Contracts/Stage 1/contracts_stage_1|Stage 1 Contracts]] · [[Contracts/Stage 2/contracts_stage_2|Stage 2 Contracts]] · [[Contracts/Stage 2/openapi_stage_2|Stage 2 OpenAPI]] · [[Contracts/Stage 2/validation_requirements_stage_2|Stage 2 Validation]]
- **Phase 3 QA & Companions:** [[Docs/02-Persona-and-Problem/Persona_and_Problem_Statement|Persona & Problem Statement]] · [[Docs/03-Diagrams/Architecture_and_State_Diagrams|Architecture & State Diagrams]] · [[Docs/04-Wireframes/UI_and_Print_Wireframes|UI & Print Wireframes]] · [[Docs/testing-and-qa-stage-2|Stage 2 Testing & QA Report]]
