# Stage 2 Testing & QA Audit Report — StudioBench (Gate B Sign-Off)

> **Milestone:** Phase 3 Slice C (`P3C` / `feat/p3c-phase3-qa`) — Stage 1 & Stage 2 Gate B Exit Audit  
> **Contract Scope Verified:** `1.0.3-stage1` & `1.0.3-stage2` (`32` OpenAPI operations, `25` `DomainEventTypes`, `10` `ErrorCodes`, `8` SQLite tables)  
> **QA & Documentation Lead:** Efren Pongase (`@tuboa2`) · **Contributors:** Reenznly (`@rnznly`), Sam Hambunan (`@SamHambunan`)  
> **Automated QA Suite:** `tests/StudioBench.Tests/Phase3QaAuditTests.cs` (`4` end-to-end Gate B tests) + full `StudioBench.Tests` (`107` total xUnit tests)

---

## 1. Executive QA Summary

All **Stage 1** and **Stage 2** functional, persistence, UI/accessibility, and operational edge-case requirements pass Release verification with **0 compiler warnings**, **0 errors**, **107 / 107 passing xUnit tests**, passing OpenAPI/Events contract checks (`tests/validate-contracts.cjs`), passing SQLite reference schema verification (`tests/validate_reference_schema.py`), and a clean self-contained `win-x64` publish smoke build (`StudioBench.exe`, `Data/schema.sql`, and all 7 `Assets/Fonts/*.ttf` font files).

Two verified P3A/P3B defects discovered during strict code audit were resolved cleanly inside `src/StudioBench/` before Gate B sign-off:
1. **Immutable Invoice Snapshot Logo Preservation (`IssuedInvoicePresentation` / `InvoiceRepository` / `InvoicePdfDocument`):**
   - **Defect Found:** `IssuedInvoicePresentation` previously stored only `logoPath` without `schemaVersion` or embedded `logoBytesBase64`. Deleting or clearing the studio logo after invoice issuance prevented subsequent PDF exports from rendering the studio's issued logo.
   - **Fix Applied & Verified:** Added `schemaVersion = 1` and exception-safe `logoBytesBase64` capture in `InvoiceRepository.BuildPresentation`, plus base64-first image validation/decoding in `InvoicePdfDocument.TryReadLogoBytes` with backward-compatible fallback to `logoPath` and monogram/wordmark fallback.
2. **Keyboard Focus Repaint, DPI Sizing & Wrapping Toolbar (`ProjectsView.FilterPillButton`):**
   - **Defect Found:** `ProjectsView.FilterPillButton` lacked `OnGotFocus`/`OnLostFocus` `Invalidate()` calls (leaving keyboard `Tab` focus borders unpainted), relied on approximate `label.Length * 7` width heuristics instead of measured font dimensions, and kept `_toolbarPanel` height static on wrapped pill bars.
   - **Fix Applied & Verified:** Added `AccessibleName`/`AccessibleDescription`, `TextRenderer.MeasureText` pill sizing, `OnGotFocus`/`OnLostFocus` repaints, and dynamic `LayoutToolbar()` height sizing across `100%`/`125%`/`150%` DPI scale ratios and narrow `800 x 440` viewports.

---

## 2. Verification Test Matrix (Gate B Coverage)

| Test Category | Target Component / Contract | Automated Coverage (`tests/StudioBench.Tests/`) | Outcome |
| :--- | :--- | :--- | :---: |
| **Schema & Zero-Setup Init** | `DatabaseInitializer`, `Data/schema.sql` | Clean init creates `8` tables, `7` indexes, `4` triggers, `PRAGMA foreign_keys = 1`, `PRAGMA user_version = 1`, `'001_InitialSchema'` in `SchemaMigrations`, and `AppBootstrapService.VerifyScaffold()`. | PASS |
| **Studio Branding & Currency Lock** | `StudioService`, `SettingsView`, `MainShellForm` | Valid PNG/JPG import copies under `assets/`, missing/corrupt files degrade cleanly, currency remains mutable until first Project/Invoice, then rejects changes with `409 ERR_INVALID_STATE_TRANSITION`. | PASS |
| **Client Lifecycle & Financials** | `ClientService`, `ClientsView` | Create, Edit, live Search, Archive/Unarchive (`IsArchived`), archived client blocked on new Project/Invoice (`409`), `ClientFinancialSummary` strictly excludes `Draft` & `Void`. | PASS |
| **Projects, Deliverables & Revisions** | `ProjectService`, `ProjectsView` | Matrix transitions (`Lead`..`Archived`), deliverable Add/Toggle/Delete, `+1 revision` permitted at/above `MaxRevisions` emitting `project.revision.limit_exceeded` + `2px` `! LIMIT EXCEEDED` badge. | PASS |
| **Invoices, Rounding & Voiding** | `InvoiceService`, `MoneyConverter`, `InvoicesView` | `MidpointRounding.AwayFromZero` `decimal` checks (`> 2` decimal places rejected), `Draft` edits (`PUT`), `IssueInvoice`, overpayment guard (`422`), `Partial`/`Paid`, `VoidInvoice` (`Draft`/`Unpaid`/`Overdue` at `0` paid vs `409` on `Partial`/`Paid`/`Void`). | PASS |
| **Midnight Overdue & Daily Dedup** | `InvoiceService.RefreshOverdueStatuses()` | Past-due `Unpaid -> Overdue`; past-due `Partial` retains `Status = Partial` + `IsOverdue = true`; daily deduplication via `Invoices.LastOverdueAlertDate` emits `0` duplicate alerts on repeat calls the same local day. | PASS |
| **QuestPDF A4 & Snapshot Immutability** | `PdfExportService`, `InvoicePdfDocument` | Captures `schemaVersion = 1` + `logoBytesBase64` on issuance; post-issuance `StudioProfile` rename, `Client` edit, and logo file deletion still render original captured branding + live `RemainingBalance` with zero missing-logo warnings; sibling-temp I/O failure leaves prior `.pdf` intact. | PASS |
| **Backup, Staged Restore & Recovery** | `StudioService`, `RestoreRecoveryGuard`, `DatabaseHealthService` | Rejects backup onto active `studio.db` (`422`); rejects empty/text/foreign SQLite candidates (`422 ERR_INVALID_BACKUP_FILE`) pre-swap; valid restore updates live DB, emits `studio.database.restored`, and reloads `MainShellForm` + all 5 views; startup recovery guard heals interrupted restore marker + cleans WAL/SHM. | PASS |
| **SQLite Lock Contention (`503`)** | `SqliteConnectionFactory`, Services | `BEGIN IMMEDIATE` contention exceeding `BusyTimeoutMs` cleanly maps to `503 ERR_DATABASE_LOCKED` without raw stack traces. | PASS |
| **Exhaustive Event & Error Audit** | `DomainEventTypes.All` (`25`), `ErrorCodes.All` (`10`) | All `25 / 25` `DomainEventTypes` emitted cleanly end-to-end (including `system.error.logged` via `AppLogger`); all active `ErrorCodes` paths verified (`ValidationFailed`, `NotFound`, `InvoiceEmpty`, `OverpaymentNotAllowed`, `InvalidStateTransition`, `InvalidBackupFile`, `DatabaseLocked`, `StorageIo`) plus SQLite unique-index (`ERR_DUPLICATE_INVOICE_NO`) & FK `ON DELETE RESTRICT` (`ERR_ENTITY_INUSE` reserved) backing constraints with sanitized messages. | PASS |
| **Accessibility, Themes, DPI & Cleanup** | `ThemeManager`, `CodeAnastasyaPalette`, `MainShellForm`, `ProjectsView` | `System`/`Light`/`Dark` + Windows `HighContrast` swap, WCAG AA/SC 1.4.11 contrast ratios, Reduced Motion static `! LIMIT EXCEEDED` & `! OVERDUE` visibility, `100%`/`125%`/`150%` DPI bounds clamping & `800 x 440` min collapse `< 1024px`, `Ctrl+1..5` shortcuts + dirty-form prompt, and clean subscriber disposal. | PASS |

---

## 3. CI, Schema & Publish Smoke Verification

- **Contracts Validation:** `node tests/validate-contracts.cjs` — verifies Stage 1–4 OpenAPI YAML/Markdown parity, Event JSON Schemas, and examples (`PASS`).
- **Reference Schema Validation:** `python tests/validate_reference_schema.py -v` — verifies `Docs/database_schema.md` DDL, tables, indexes, triggers, and `SchemaMigrations` (`PASS`).
- **Release Solution Build & Tests:** `dotnet build StudioBench.sln -c Release --no-restore` (`0` warnings, `0` errors) and `dotnet test StudioBench.sln -c Release --no-build --verbosity normal` (**`107 / 107` passing**, `0` failed, `0` skipped).
- **Self-Contained Windows x64 Publish Smoke Check:** `dotnet publish src/StudioBench/StudioBench.csproj -c Release -r win-x64 --self-contained true -o out/stage2-smoke` succeeded (`exit code 0`), producing `StudioBench.exe`, `Data/schema.sql`, and all 7 bundled `.ttf` files under `Assets/Fonts/`; temporary `out/` folder was removed cleanly immediately after inspection.

---

## 4. Explicit Phase 4 Boundaries (Not Part of Stage 2 Gate B)

The following items remain intentionally deferred to Phase 4 branches per [[Contracts/Phase 3/phase_3_overview|Phase 3 Overview]]:
- Inno Setup script authoring (`installer/setup.iss`) and signed Windows installer build (`StudioBench-Setup-v1.0.0.exe` on `chore/inno-setup`).
- Stage 3/4 backend services (`IReportExportService` revenue CSV, `IAppDiagnosticsService`, `IMigrationService` v2+, isolated `demo.db` `IDemoSeedService`, `IReleaseManifestService`).
- Stage 3 runbooks and `Docs/05-User-Manual/` end-user handbook.

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Handoffs & Phase Plan:** [[Contracts/Stage 1/handoff|Stage 1 Handoff]] · [[Contracts/Stage 2/handoff_stage_2|Stage 2 Handoff]] · [[Contracts/Phase 3/phase_3_overview|Phase 3 Overview]] · [[Contracts/Phase 3/P3C/p3c_github_issue|P3C GitHub Issue Spec]]
- **Companion Docs:** [[Docs/01-SRS/SRS|SRS]] · [[Docs/02-Persona-and-Problem/Persona_and_Problem_Statement|Persona & Problem Statement]] · [[Docs/03-Diagrams/Architecture_and_State_Diagrams|Architecture & State Diagrams]] · [[Docs/04-Wireframes/UI_and_Print_Wireframes|UI & Print Wireframes]]
