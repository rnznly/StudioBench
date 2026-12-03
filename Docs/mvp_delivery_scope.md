# MVP Delivery Scope — StudioBench

## 1. MoSCoW Feature Prioritization

### Must Have — Core MVP Baseline (Stage 1 Contract Scope for `v1.0.0` Defense)
- Zero-manual-setup embedded SQLite database (`Microsoft.Data.Sqlite` + `Data/schema.sql`, no ORM) auto-created at `%LocalAppData%\StudioBench\studio.db`, seeding `StudioProfile (Id = 1, CurrencySymbol = "₱")`
- `MainShellForm` sidebar navigation across all 5 modules styled strictly with [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]] (`System`/`Light`/`Dark` themes, bundled `Geist` / `Geist Mono` / `Geist Pixel` / `Source Serif 4` fonts, monochrome `ErrorProvider`)
- **Studio Settings:** Save freelancer/studio branding, logo path (missing-logo fallback), currency symbol (`₱`), payment instructions, theme preference, and one-click online SQLite backup (`SqliteConnection.BackupDatabase`)
- **Client Directory:** Add, edit, live-search, soft-archive, and unarchive clients (`IsArchived`; archived clients hidden by default via `Show Archived` toggle and excluded from new selectors)
- **Projects Module:** Create/edit projects linked to clients (`Category`, `Lead`/`InProgress`/`ForReview`/`Completed`/`Archived`), deliverable checklist, and revision counter where `+1 Revision` remains permitted at/above `MaxRevisions` (default `3`) and renders an inverted monochrome `! LIMIT EXCEEDED` badge with pulsing dot whenever post-increment `RevisionsUsed > MaxRevisions`
- **Invoices & Payments:** Auto-numbered invoices (`INV-YYYY-NNN`), dynamic line items, C# `decimal` `MidpointRounding.AwayFromZero` totals, status transitions (`Draft`, `Unpaid`, `Partial`, `Paid`, `Overdue`), partial/full payment logging, overpayment prevention, and `RefreshOverdueStatuses()` (at startup, on demand, and across local midnight)
- **Branded PDF Export:** One-click Light-theme A4 monochrome invoice export using QuestPDF ([[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]); rejects `Draft` (and `Void`) invoices
- **Dashboard:** 4 hairline-divided KPI cards (Active Projects = `InProgress | ForReview`, Pending Deliverables, Total Unpaid Balance, Overdue Invoices) plus Upcoming Deadlines (next 7 local days) and Overdue Invoices lists
- **Single-Click Installer:** Self-contained `win-x64` Inno Setup `StudioBench-Setup-v1.0.0.exe` published on `StudioBench` GitHub Releases (`v1.0.0`)

### Hardened & Release Scope (Stages 2–4 Contract Scope Included in Full `v1.0.0` Spec)
- **Stage 2 Hardening:** Invoice voiding (`Draft`, `Unpaid`, or `Overdue` invoices with `AmountPaid == 0.00` + optional `VoidReason` <= 200 chars), `Void` exclusion from all Dashboard and `ClientFinancialSummary` metrics, Client detail drawer/financials, and integrity-checked SQLite restore (`PRAGMA integrity_check`, 7 core tables, `PRAGMA user_version` check, active connection disposal)
- **Stage 3 Operational Readiness:** First-launch verification (`POST /system/first-launch/verify`), OWASP-neutralized revenue CSV export, and redacted diagnostics bundle export
- **Stage 4 Migrations & Release QA:** `MigrationService` / `SchemaMigrationRunner` (`SchemaMigrations` + `PRAGMA user_version;`), `DemoSeedService`, `ExportResult` return metadata on backup/PDF export, `ReleaseManifest` check, and 24-case [[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]] suite

### Should Have (Optional Polish if Schedule Permits)
- Interactive onboarding toggle in `SettingsView` to load/clear sample data via `DemoSeedService`
- Extended project/client timeline summary filters inside Client detail drawer

### Out of Scope for v1.0.0 (Explicitly Deferred)
- Cloud sync, multi-user login/authentication, or remote database servers
- Automated email sending (SMTP) or online payment gateway integration
- Built-in time tracker/stopwatch or Gantt chart calendar views
- Multi-currency exchange rate conversion or tax-filing exports

## 2. Final Project Rubric Traceability Matrix

| Course Requirement | How `StudioBench` Satisfies It |
| :--- | :--- |
| Windows Forms (.NET C#) | Built on `.NET 8.0` Windows Forms styled per [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] with responsive layout (`1280 × 720+`) |
| Track B (Startup / Innovation) | Defined Target User Persona and Core Problem Statement in [[Docs/prd\|prd.md]] |
| Team Structure | 3-Member Team: `Reenznly` (Project Lead, Frontend & Backend), `Sam` (Backend), and `Efren` (Backend, QA & Documentation) |
| GitHub Repository & Releases | Unified `StudioBench` repository (`https://github.com/rnznly/StudioBench`) hosting `Docs/`, `Contracts/`, `src/StudioBench/`, `tests/StudioBench.Tests/`, `installer/`, and GitHub Releases (`v1.0.0`), with planned companion folders (`01-SRS/`, `02-Persona-and-Problem/`, `03-Diagrams/`, `04-Wireframes/`, `05-User-Manual/`) under `Docs/` |
| Integrated Database + Zero Manual Setup | Embedded `Microsoft.Data.Sqlite` + `Data/schema.sql` auto-initialized on first launch via `DatabaseInitializer` |
| Single-Click Installer on GitHub Releases | Inno Setup `StudioBench-Setup-v1.0.0.exe` bundling self-contained binaries uploaded to `StudioBench` GitHub Releases |

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Core Documentation:** [[offline_freelancer_workspace_proposal|Project Proposal]] · [[Docs/prd|PRD]] · [[Docs/implementation_plan|Master Implementation Plan]] · [[Docs/mvp_implementation_plan|MVP Implementation Plan]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Contracts:** [[Contracts/Stage 1/contracts_stage_1|Stage 1 Contracts]] · [[Contracts/Stage 2/contracts_stage_2|Stage 2 Contracts]]
- **Original Archive:** [[Original/Docs/mvp_delivery_scope|Original Pre-Reconciliation Snapshot]]
