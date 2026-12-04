# GitHub Issue Spec — `[P3C] Phase 3 Stage 1–2 Gate B QA, Companion Docs (01-SRS..04-Wireframes) & Handoff Sign-Off`

| Field | Value |
| :--- | :--- |
| **Issue Title** | `[P3C] Phase 3 Stage 1–2 Gate B QA, Companion Docs (01-SRS..04-Wireframes) & Handoff Sign-Off` |
| **Labels** | `phase-3`, `p3c`, `qa`, `documentation`, `stage-2`, `verification` |
| **Assignee** | `@tuboa2` (`Efren Pongase` — Backend, QA & Documentation) |
| **Reviewers / Support** | `@rnznly` (`Reenznly` — Project Lead, Frontend & Backend), `@SamHambunan` (`Sam Hambunan` — Backend) |
| **Branch** | `feat/p3c-phase3-qa` |
| **Dependency** | `Depends on: P3A` (`feat/projects-revisions`) and **`P3B` (`feat/invoices-pdf`) merged to `main`** |
| **Repository** | `https://github.com/rnznly/StudioBench` |
| **Baselines** | [[Contracts/Phase 3/phase_3_overview\|phase_3_overview.md]] · [[Contracts/Stage 1/handoff\|Stage 1 Handoff]] · [[Contracts/Stage 2/handoff_stage_2\|Stage 2 Handoff]] · [[Docs/implementation_plan\|implementation_plan.md]] · [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] |

---

## Copy-Paste GitHub Issue Body

### 1. Agent Context Summary
With **P3A** (`Projects`, `Deliverables`, `Revisions`, `ProjectsView`) and **P3B** (`Invoices`, `Payments`, `Void`, `RefreshOverdueStatuses`, `QuestPDF`, `Restore`, `Clients` Financial Drawer, `1.0.3-stage2` cutover) merged into `main`, **StudioBench** holds the complete Stages 1–2 core product runtime.

Slice **P3C** (`feat/p3c-phase3-qa`) executes **Stage 1–2 Gate B QA** and delivers the Phase 3 companion architecture/QA documentation defined in [`Docs/implementation_plan.md`](https://github.com/rnznly/StudioBench/blob/main/Docs/implementation_plan.md) (`@tuboa2`), cleanly preparing the codebase before Phase 4 (`feat/stage3-4-ops` & `chore/inno-setup`).

---

### 2. Exact File Ownership & Boundaries

| Track / Role | Owned Files (Create / Modify) | Strict Do-Not-Touch Boundary |
| :--- | :--- | :--- |
| **QA & Docs Lead (@tuboa2 — Efren Pongase)** | `tests/StudioBench.Tests/Phase3QaAuditTests.cs` (end-to-end Client -> Project -> Revisions -> Invoice -> Payment/Void -> QuestPDF -> Backup/Restore -> Health/Error/DPI audit), tightly scoped defect fixes in `src/StudioBench/` only for verified P3A/P3B bugs, Phase 3 companion docs under `Docs/`: `Docs/01-SRS/`, `Docs/02-Persona-and-Problem/`, `Docs/03-Diagrams/`, `Docs/04-Wireframes/`, and `Docs/testing-and-qa-stage-2.md`, plus Gate B updates in `Contracts/Stage 1/handoff.md`, `Contracts/Stage 2/handoff_stage_2.md`, `Contracts/Phase 3/phase_3_overview.md`, and `StudioBench Index.md` | **Strictly Phase 3 QA & Docs.** Do **not** implement Phase 4 features (`IReportExportService` / Revenue CSV export, Diagnostics Bundle export, `MigrationService` v2+, isolated `demo.db` `DemoSeedService`, `33`-test Stage 4 boundary suite in [`Contracts/Stage 4/boundary_tests_stage_4.md`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Stage%204/boundary_tests_stage_4.md)), do **not** author `Docs/05-User-Manual/` or Stage 3 packaging/release/manual runbooks (`Phase 4`), do **not** create `installer/setup.iss`, and do **not** break frozen `Contracts/Stage 1..4/*` specs validated by `validate-contracts.cjs` |
| **Sign-Off Reviewers (@rnznly & @SamHambunan)** | Review `Phase3QaAuditTests.cs`, defect fixes (if any), companion docs parity against live UI/schema, and sign off Stage 1 & Stage 2 Gate B | Verify `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` (`0` warnings), broken-wikilink check green, and CI passing |

---

### 3. Technical QA & Companion Docs Checklist

1. **End-to-End Stage 1–2 Workflow Verification (`Phase3QaAuditTests.cs` + Windows Desktop Check):**
   - **Full Business Lifecycle:** Seed clean workspace -> save Studio Profile -> create Client -> create Project -> add/toggle/delete Deliverables -> click `+1 revision` past `MaxRevisions` (verify `project.revision.limit_exceeded` + `2px` `Ink`-bordered `! LIMIT EXCEEDED` badge) -> create Draft invoice (`> 0` items, `decimal` rounding) -> edit Draft via `PUT` -> issue invoice (`IssuedPresentationJson` locked, `CurrencyLocked = 1`) -> test overdue detection on startup & across local midnight (`Partial` preserves `Status = Partial` + `isOverdue = true`; `LastOverdueAlertDate` deduplicates alerts per day) -> log partial + final payments (`invoice.status.paid_in_full`) -> test Draft/Unpaid/Overdue Void flow vs `409` on `Partial`/`Paid`/`Void`.
   - **QuestPDF A4 Export & Historical Presentation Isolation:** Edit Studio Profile *after* issuing invoice; export PDF and confirm header/payment instructions retain issued snapshot while reflecting updated payment status/balance; verify graceful text-header fallback when `LogoPath` is missing/corrupt; verify sibling-temp atomic placement preserves existing files on simulated failure.
   - **Backup, Staged Restore & Lock Resilience:** Verify live backup (`ExportResult`) + pre-swap rejection (`422 ERR_INVALID_BACKUP_FILE`) on corrupt/non-StudioBench DB + same-volume `File.Replace` atomic restore + `studio.database.restored` reloading all 5 views (`DashboardView`, `ClientsView`, `ProjectsView`, `InvoicesView`, `SettingsView`) + `GetSystemHealth()`.
   - **All `10` Error Codes, `25` Events & `CodeAnastasyaMinimal.md` §8.2 Audit:** Verify AA contrast, `System`/`Light`/`Dark` + Windows `HighContrast`, `100%`/`125%`/`150%` DPI at `1280 × 720` and `800 × 440`, keyboard shortcuts (`Ctrl+1..5`, `Escape`), dirty-form guards, and reduced-motion (`! LIMIT EXCEEDED` & `! OVERDUE` stay static and unmistakable when `UIEffectsEnabled == false`).
2. **Phase 3 Companion Documentation Synthesis (`@tuboa2`):**
   Synthesize directly from frozen [`Docs/prd.md`](https://github.com/rnznly/StudioBench/blob/main/Docs/prd.md), [`Docs/trd.md`](https://github.com/rnznly/StudioBench/blob/main/Docs/trd.md), [`Docs/app_flow.md`](https://github.com/rnznly/StudioBench/blob/main/Docs/app_flow.md), [`Docs/backend_architecture.md`](https://github.com/rnznly/StudioBench/blob/main/Docs/backend_architecture.md), [`Docs/database_schema.md`](https://github.com/rnznly/StudioBench/blob/main/Docs/database_schema.md), [`Docs/CodeAnastasyaMinimal.md`](https://github.com/rnznly/StudioBench/blob/main/Docs/CodeAnastasyaMinimal.md), and Stage 1–2 contracts so every screenshot/ERD/wireframe reflects actual implemented WinForms screens and SQLite `8`-table schema:
   - `Docs/01-SRS/` — Software Requirements Specification aligned with implemented Stage 1–2 specs & NFRs.
   - `Docs/02-Persona-and-Problem/` — Target freelance creative studio persona, pain points, and offline value proposition.
   - `Docs/03-Diagrams/` — System architecture, `8`-table SQLite ERD, and invoice/project state & backup-restore flow diagrams (Mermaid).
   - `Docs/04-Wireframes/` — `CodeAnastasya Minimal` structural wireframes for `MainShellForm`, `DashboardView`, `ClientsView` (+ Detail Drawer), `ProjectsView`, `InvoicesView`, `SettingsView`, and QuestPDF A4 blueprint.
   - `Docs/testing-and-qa-stage-2.md` — Stage 2 QA report & test matrix documenting executed tests, edge cases, and Pass/Fail results.
3. **Self-Contained Smoke Publish Check & Gate B Sign-Off:**
   - Run `dotnet publish src/StudioBench/StudioBench.csproj -c Release -r win-x64 --self-contained true -o out/stage2-smoke` (or `dotnet publish` verification without committing `out/`) confirming `Data/schema.sql` and all 7 `Assets/Fonts/*.ttf` files bundle cleanly (noting `installer/setup.iss` remains Phase 4).
   - Update Stage 1–2 Gate B checklists in `Contracts/Stage 1/handoff.md` and `Contracts/Stage 2/handoff_stage_2.md` (keeping Phase 4 `installer/setup.iss` explicitly noted if `setup.iss` smoke build shifts to Phase 4's `chore/inno-setup`).

---

### 4. Acceptance Criteria Checklist (Stage 1–2 Gate B Sign-Off)
- [ ] `node tests/validate-contracts.cjs`, `python tests/validate_reference_schema.py -v`, wikilink validation across `Docs/` & `Contracts/`, `dotnet build StudioBench.sln -c Release --no-restore` (`0` warnings, `0` errors), and `dotnet test StudioBench.sln -c Release --no-build --verbosity normal` pass `100%` (`0` failed, `0` skipped).
- [ ] `Phase3QaAuditTests.cs` verifies end-to-end Stage 1–2 workflows (Projects, Deliverables, Revisions, Draft Edit, Invoice Issuance/Payment/Void, Overdue sync, QuestPDF A4 + fallback, Safe Backup/Restore, Health, and DPI/HighContrast accessibility).
- [ ] Phase 3 companion documentation (`Docs/01-SRS/`, `Docs/02-Persona-and-Problem/`, `Docs/03-Diagrams/`, `Docs/04-Wireframes/`, `Docs/testing-and-qa-stage-2.md`) is authored, matches the actual `StudioBench` codebase & `8`-table schema, and resolves cleanly in Obsidian (`StudioBench Index.md` updated).
- [ ] Stage 1–2 Gate B checklists signed off by `@rnznly`, `@SamHambunan`, and `@tuboa2`, unblocking **Phase 4** (`feat/stage3-4-ops` & `chore/inno-setup`).

---

### 5. Verification Commands
```powershell
python tests/validate_reference_schema.py -v
node tests/validate-contracts.cjs
dotnet restore StudioBench.sln
dotnet build StudioBench.sln -c Release --no-restore
dotnet test StudioBench.sln -c Release --no-build --verbosity normal
```

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Phase 3 Slice Specs:** [[Contracts/Phase 3/phase_3_overview|phase_3_overview.md]] · [[Contracts/Phase 3/P3A/p3a_github_issue|p3a_github_issue.md]] · [[Contracts/Phase 3/P3B/p3b_github_issue|p3b_github_issue.md]]
- **Handoff Gates:** [[Contracts/Stage 1/handoff|Stage 1 handoff.md]] · [[Contracts/Stage 2/handoff_stage_2|Stage 2 handoff_stage_2.md]]
- **Planning & Design:** [[Docs/implementation_plan|implementation_plan.md]] · [[Docs/mvp_implementation_plan|mvp_implementation_plan.md]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
