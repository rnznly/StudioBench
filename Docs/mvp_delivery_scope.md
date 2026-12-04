# MVP Delivery Scope — StudioBench

## 1. MoSCoW Feature Prioritization

### Must Have — Core MVP Baseline (`1.0.3-stage1` Contract Scope for `v1.0.0` Defense)
- Zero-manual-setup embedded SQLite database (`Microsoft.Data.Sqlite` + `Data/schema.sql`, no ORM) auto-created at `%LocalAppData%\StudioBench\studio.db` (`8` total tables: `7` core + `SchemaMigrations`), seeding `StudioProfile (Id = 1, CurrencySymbol = "₱", IsConfigured = false)`
- `MainShellForm` sidebar navigation across all 5 modules styled strictly with [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]] (`2` nav groups `01 — WORKSPACE` & `02 — STUDIO`, `224px` sidebar collapsing to `56–64px` icon rail `< 1024px`, `System`/`Light`/`Dark` + `HighContrast`, WCAG AA `#6e6e6e` text floor, bundled `Geist` / `Geist Mono` / `Geist Pixel` / `Source Serif 4` fonts, `Ctrl+1..5` shortcuts, dirty-form prompts, monochrome `ErrorProvider`)
- **Studio Settings:** Save freelancer/studio branding (`UpdateStudioProfileRequest` strict `2..100` `PUT`), logo path (`Clear Logo`, `%LocalAppData%\StudioBench\assets\` copy, exception-safe missing/corrupt fallback), currency symbol (`₱`), payment instructions, theme preference (`ui-prefs.json`), and one-click online SQLite backup (`SqliteConnection.BackupDatabase` returning `ExportResult`, forbidding backup onto active `studio.db`)
- **Client Directory:** Add, edit, live-search, soft-archive, and unarchive clients (`POST /clients/{clientId}/unarchive`, `IsArchived`; archived clients hidden by default via `Show Archived` toggle and excluded from new project/invoice creation) with per-client `ActiveProjectsCount`
- **Projects Module:** Create/edit projects linked to clients (`Category`, `Lead`/`InProgress`/`ForReview`/`Completed`/`Archived`), deliverable checklist (`project.deliverable.created`, `project.deliverable.toggled`), and revision counter where `+1 Revision` remains permitted at/above `MaxRevisions` (default `3`) and renders a **`2px` solid `Ink`-bordered `! LIMIT EXCEEDED` badge** with pulsing dot whenever post-increment `RevisionsUsed > MaxRevisions` (reserving solid inverted `Ink` strictly for the single primary CTA per view)
- **Invoices & Payments:** Gap-free `INV-YYYY-NNN` numbering (`BEGIN IMMEDIATE`; invoices never hard-deleted), Draft editing (`PUT /invoices/{invoiceId}`), dynamic line items (`decimal` per-line `MidpointRounding.AwayFromZero`), `CurrencySymbol` snapshot, status transitions (`Draft`, `Unpaid`, `Partial`, `Paid`, `Overdue`), partial/full payment logging (`Partial` preserves `Status = Partial` with `isOverdue = true` when past due), overpayment prevention, and `IInvoiceService.RefreshOverdueStatuses()` (at startup, on demand, and across local midnight with `LastOverdueAlertDate` deduplication)
- **Branded PDF Export:** One-click Light-theme A4 monochrome invoice export (`ExportResult`) using QuestPDF ([[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]); rejects `Draft` (and `Void`) invoices
- **Dashboard:** 4 hairline-divided KPI cards (Active Projects = `InProgress | ForReview`, Pending Deliverables, Total Unpaid Balance computed across `Unpaid | Partial | Overdue` — excluding `Draft`, `Paid`, `Void` — and Overdue Invoices) plus Upcoming Deadlines (next 7 local days), Overdue Invoices list, and multi-status KPI drill-down presets
- **Performance & Installability NFRs:** `< 500 ms` warm local queries and `< 1,500 ms` cold startup on `1,000` seeded records; single-click self-contained `win-x64` Inno Setup `StudioBench-Setup-v1.0.0.exe` (`CloseApplications=yes`) passing both clean-PC install and reinstall-over-populated-`studio.db` verification on `StudioBench` GitHub Releases (`v1.0.0`)

### Hardened & Release Scope (Stages 2–4 Contract Scope Included in Full `v1.0.0` Spec)
- **Stage 2 Hardening (`1.0.3-stage2`):** Invoice voiding (`Draft`, `Unpaid`, or `Overdue` invoices with `AmountPaid == 0.00` + optional `VoidReason` <= 200 chars), `Draft` & `Void` exclusion from all Dashboard and `ClientFinancialSummary` metrics, Client detail drawer/financials, and staged integrity-checked SQLite restore per [[Docs/database_schema#6. Backup, Restore & Schema Evolution]] (`PRAGMA integrity_check`, `PRAGMA foreign_key_check`, reference-DDL table/trigger/`index_xinfo`/`SchemaMigrations` checks, `Invoices.ClientId == Projects.ClientId`, currency/snapshot checks, same-volume `File.Replace`, durable marker, and startup recovery)
- **Stage 3 Operational Readiness (`1.0.3-stage3`):** First-launch verification (`POST /system/first-launch/verify`), `IReportExportService` OWASP-neutralized revenue CSV export (`issueDate` cohort, `ExportResult`, sibling-temp atomic placement), and redacted diagnostics bundle export (`%USERPROFILE%` / `%LocalAppData%` redacted)
- **Stage 4 Migrations & Release QA (`1.0.3-stage4`):** `MigrationService` / `SchemaMigrationRunner` (`SchemaMigrations` + `PRAGMA user_version;`, baseline `'001_InitialSchema'`), isolated `demo.db` `DemoSeedService` (`SeedDemoWorkspace` + `POST /system/demo-data/clear` `ClearDemoWorkspace()` preserving `demo.db`'s `SchemaMigrations` & `StudioProfile Id = 1` without mutating live `studio.db`), `ExportResult` unified across backup/PDF/CSV/diagnostics, install-time `ReleaseManifest` check, and `33`-case (`29` core + `4` variant cases) [[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]] suite

### Should Have (Optional Polish if Schedule Permits)
- Interactive onboarding toggle & banner polish in `SettingsView` to switch between live `studio.db` and the mandatory isolated `demo.db` workspace (`DemoSeedService`)
- Extended project/client timeline summary filters inside Client detail drawer

### Out of Scope for v1.0.0 (Explicitly Deferred)
- Cloud sync, multi-user login/authentication, or remote database servers
- Automated email sending (SMTP) or online payment gateway integration
- Built-in time tracker/stopwatch or Gantt chart calendar views
- Multi-currency exchange rate conversion or tax-filing exports

## 2. Final Project Rubric Traceability Matrix

| Course Requirement | How `StudioBench` Satisfies It |
| :--- | :--- |
| Windows Forms (.NET C#) | Built on `.NET 8.0` Windows Forms styled per [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] with DPI-clamped responsive layout (`1280 × 720` baseline, `800 × 440` min) |
| Track B (Startup / Innovation) | Defined Target User Persona and Core Problem Statement in [[Docs/prd\|prd.md]] |
| Team Structure | 3-Member Team: `Reenznly` (`@rnznly` — Project Lead, Frontend & Backend), `Sam Hambunan` (`@SamHambunan` — Backend), and `Efren Pongase` (`@tuboa2` — Backend, QA & Documentation) |
| GitHub Repository & Releases | Unified `StudioBench` repository (`https://github.com/rnznly/StudioBench`) hosting `Docs/`, `Contracts/` (`Stage 1..4` + `Phase 2`), `StudioBench.sln`, `src/StudioBench/`, `tests/StudioBench.Tests/`, `.github/workflows/ci.yml`, `installer/`, and GitHub Releases (`v1.0.0`), with Phase 3/4 companion folders (`01-SRS/`–`05-User-Manual/`) under `Docs/` *(see Rubric Adaptation Note below)* |
| Integrated Database + Zero Manual Setup | Embedded `Microsoft.Data.Sqlite` + `Data/schema.sql` (`8` tables) auto-initialized on first launch via `DatabaseInitializer` |
| Single-Click Installer on GitHub Releases | Inno Setup `StudioBench-Setup-v1.0.0.exe` (`CloseApplications=yes`) bundling self-contained binaries uploaded to `StudioBench` GitHub Releases |

> **Evaluator confirmation pending.** The archived template requires separate documentation and application repositories. Record the evaluator’s dated approval of a unified submission here. If the evaluator confirms the original requirement still applies, provide the two submission repositories before handoff. The current repository contains the team’s proposed mapping.

> **Rubric Adaptation Note (Unified Repository vs. Two-Repo Template):** While the original proposal template assumed two separate repositories (`[ProjectName]-Docs` and `[ProjectName]-App`), the team consolidated all artifacts into the single unified `https://github.com/rnznly/StudioBench` repository (separating `Docs/`, `Contracts/`, `Original/`, `src/StudioBench/`, `tests/StudioBench.Tests/`, and `installer/` into clean top-level directories). This preserves full separation between documentation/contracts and application source while keeping Obsidian wikilinks, contract-to-code PR reviews, CI checks (`.github/workflows/ci.yml`), and GitHub Releases atomically traceable in one repository.

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Core Documentation:** [[offline_freelancer_workspace_proposal|Project Proposal]] · [[Docs/prd|PRD]] · [[Docs/implementation_plan|Master Implementation Plan]] · [[Docs/mvp_implementation_plan|MVP Implementation Plan]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Contracts:** [[Contracts/Stage 1/contracts_stage_1|Stage 1 Contracts]] · [[Contracts/Stage 2/contracts_stage_2|Stage 2 Contracts]] · [[Contracts/Phase 2/phase_2_overview|Phase 2 Overview]]
- **Original Archive:** [[Original/Docs/mvp_delivery_scope|Original Pre-Reconciliation Snapshot]]
