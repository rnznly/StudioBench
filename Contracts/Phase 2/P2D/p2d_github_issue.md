# GitHub Issue Spec — `[P2D] Phase 2 QA & Contract Verification (Clean First-Launch DB, P2B/P2C Integration & Accessibility Audit)`

| Field | Value |
| :--- | :--- |
| **Issue Title** | `[P2D] Phase 2 QA & Contract Verification (Clean First-Launch DB, P2B/P2C Integration & Accessibility Audit)` |
| **Labels** | `phase-2`, `p2d`, `qa`, `verification`, `contracts` |
| **Assignee** | `@tuboa2` (`Efren Pongase` — Backend, QA & Documentation) |
| **Reviewers / Support** | `@rnznly` (`Reenznly` — Project Lead, Frontend & Backend), `@SamHambunan` (`Sam Hambunan` — Backend) |
| **Branch** | `feat/p2d-phase2-qa` |
| **Dependency** | `Depends on: PR #7` (P2B) and **P2C (`feat/p2c-ui-shell`) merged to `main`** |
| **Repository** | `https://github.com/rnznly/StudioBench` |
| **Baselines** | [[Contracts/Phase 2/phase_2_overview\|phase_2_overview.md]] · [[Contracts/Phase 2/P2B/p2b_openapi\|p2b_openapi.md]] (`1.0.3-p2b`) · [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] · [[Docs/implementation_plan\|implementation_plan.md]] |

---

## Copy-Paste GitHub Issue Body

### 1. Agent Context Summary
**StudioBench** uses a two-gate sign-off model defined in [`Docs/implementation_plan.md`](https://github.com/rnznly/StudioBench/blob/main/Docs/implementation_plan.md): **Phase 2 Gate B** verifies that slices **P2A** (solution scaffold & frozen contracts), **P2B** (embedded SQLite data layer & Stage 1 core services), and **P2C** (CodeAnastasya Minimal WinForms shell & Stage 1 views) work together cleanly on Windows before **Phase 3** (`Projects`, `Deliverables`, `Revisions`, `Invoices`, `Payments`, `RefreshOverdueStatuses`, `QuestPDF`) starts.

Slice **P2D** is **strictly scoped to Phase 2 QA, automated contract/integration verification, clean-workspace first-launch validation, and accessibility/High-DPI regression testing**. It does **not** implement Phase 3 business logic, Phase 4's `33`-test Stage 4 boundary suite, or the Inno Setup installer.

---

### 2. Exact File Ownership & Boundaries

| Track / Role | Owned Files (Create / Modify) | Strict Do-Not-Touch Boundary |
| :--- | :--- | :--- |
| **QA Lead (@tuboa2 — Efren Pongase)** | New Phase 2 integration & QA tests in `tests/StudioBench.Tests/` (e.g., `Phase2EndToEndQaTests.cs`, `Phase2AccessibilityAndDpiTests.cs`), plus tightly scoped defect fixes in `src/StudioBench/` only when fixing confirmed P2B/P2C QA regressions | **Strictly Phase 2 QA ONLY.** Do **not** implement Phase 3 (`ProjectRepository`, `DeliverableRepository`, `InvoiceRepository`, `PaymentRepository`, `ProjectService`, `InvoiceService`, `PdfExportService`, `ProjectsView`/`InvoicesView` full CRUD), do **not** implement Stage 2–4 ops (`Void`, `Restore`, CSV export, diagnostics, `DemoSeedService`), do **not** add Phase 4's `33`-test Stage 4 boundary matrix ([`Contracts/Stage 4/boundary_tests_stage_4.md`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Stage%204/boundary_tests_stage_4.md)), do **not** create `installer/setup.iss`, and do **not** alter frozen `Contracts/Stage 1..4/*` specs |
| **Sign-Off Reviewers (@rnznly & @SamHambunan)** | Review QA test coverage, defect fixes (if any), and Phase 2 Gate B checklist results before merge to `main` | Verify `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` (`0` warnings) and CI green (`validate-contracts.cjs`, `validate_reference_schema.py`, `dotnet test`) |

---

### 3. Technical QA Matrix & Critical Checks

1. **Automated CI & Contract Parity (`1.0.3-p2b`):**
   - Run `node tests/validate-contracts.cjs` (all Stage 1–4 OpenAPI/Event packs + P2A/P2B OpenAPI specs pass).
   - Run `python tests/validate_reference_schema.py -v` (all `7` reference SQLite schema/trigger/index checks pass).
   - Verify `AppBootstrapService.GetRuntimeInfo()` reports `ContractVersion == "1.0.3-stage1"`, `SchemaSqlPresent == true`, `FontsDirectoryReady == true`, and `IsP2BBackendWired == true`.
2. **Clean First-Launch `%LocalAppData%\StudioBench` Verification:**
   - Launch against an empty isolated workspace directory (and verify clean `%LocalAppData%\StudioBench\` creation on Windows desktop):
     - Confirm `studio.db` is created silently with `8` tables, `7` indexes, `4` currency/presentation triggers, `PRAGMA user_version = 1`, `PRAGMA foreign_keys = ON`, `SchemaMigrations` (`Version = 1`, `001_InitialSchema`), and `StudioProfile (Id = 1)` (`OwnerName = ""`, `CurrencySymbol = "₱"`, `IsConfigured = false`).
     - Confirm `app.log` and `ui-prefs.json` initialize cleanly with zero raw stack traces or sensitive filesystem errors surfaced in UI dialogs.
     - Confirm cold startup and warm view switches (`Ctrl+1..5`) remain responsive (`< 1.5s` cold init, `< 500ms` warm view switch).
3. **End-to-End P2B + P2C User Journeys (WinForms ↔ SQLite ↔ `IEventBus`):**
   - **Studio Settings & Logo (`SettingsView`, `Ctrl+5`):**
     - Save valid Studio Profile (`UpdateStudioProfileRequest`) → persists across app/service reload, `IsConfigured` flips to `true`, `studio.profile.updated` updates the `MainShellForm` sidebar identity header.
     - Import valid `.png`/`.jpg` logo → copied into `%LocalAppData%\StudioBench\assets\` (external source deletion does not break display); **Clear Logo** resets `LogoPath = null`; missing or corrupt image file on disk logs warning and falls back to monogram/wordmark cleanly.
     - Currency change works on fresh workspace; once a project or invoice row exists in SQLite (`CurrencyLocked = 1`), changing `CurrencySymbol` returns `409 ERR_INVALID_STATE_TRANSITION` cleanly in `SettingsView` without breaking non-currency edits.
     - **Backup Database** exports a restorable SQLite copy (`ExportResult`) while blocking overwrite of live `studio.db`, `-wal`/`-shm`/`-journal`, or NTFS hard-link aliases; UI explicitly displays `.db`-only scope note.
   - **Clients Lifecycle (`ClientsView`, `Ctrl+2`):**
     - Create & update client (`client.record.created` / `client.record.updated`), verify validation errors render inline + monochrome `ErrorProvider` without crashes, verify live search, `ActiveProjectsCount` accuracy, `Show Archived` toggle, `Archive` (`client.record.archived`), and `Unarchive` (`client.record.unarchived`).
   - **Dashboard KPI Shell (`DashboardView`, `Ctrl+1`):**
     - Verify fresh DB displays zeroed KPIs and empty action lists without errors; verify active clients/dashboard summaries and drill-down preset routing (`ActiveOnly`, `HasPendingDeliverables`, `UnpaidOnly`, `OverdueOnly`) render cleanly without crashing on Phase 3 placeholder targets.
4. **CodeAnastasya Minimal §8.2 Visual, Accessibility & High-DPI Audit:**
   - **WCAG 2.1 AA / SC 1.4.11 Contrast:** Audit palette tokens in Light and Dark themes (`>= 4.5:1` for all readable text/labels/headers/pills using `#6e6e6e` floor instead of `#a3a3a3`; `>= 3.0:1` for interactive `ControlBorder` `#8c8c8c` / `#64646e`; single inverted `Ink` primary CTA per view).
   - **Theme & High Contrast Live Switching:** Switch `System` / `Light` / `Dark` + Windows **High Contrast** (`SystemInformation.HighContrast`) live via OS settings without restarting; confirm zero leaked `UserPreferenceChanged` or `IEventBus` handlers on form close.
   - **High-DPI (`100%`, `125%`, `150%`) & `1280 × 720` Clamping:** Confirm `MinimumSize(800, 440)`, `WorkingArea` clamping, `< 1024px` logical width icon-rail collapse (`56–64px` with tooltips), `WorkingArea`-clamped modals, and `AutoScroll = true` prevent clipping or overlapping controls.
   - **Keyboard & Dirty-Form Safety + Offline Fallbacks:** Verify `Ctrl+1..5`, `Escape` modal dismissal, Save/Discard/Cancel dirty-form guard, reduced-motion compliance (`SystemInformation.UIEffectsEnabled == false`), and offline `.ttf` font fallback (`Geist Pixel` → uppercase `Geist Mono`).

---

### 4. Acceptance Criteria Checklist (Phase 2 Gate B Sign-Off)
- [ ] `node tests/validate-contracts.cjs` and `python tests/validate_reference_schema.py -v` pass with zero errors.
- [ ] `dotnet restore StudioBench.sln`, `dotnet build StudioBench.sln -c Release --no-restore` (`0` warnings, `0` errors), and `dotnet test StudioBench.sln -c Release --no-build --verbosity normal` pass `100%` (`0` failed, `0` skipped), including new Phase 2 end-to-end & accessibility regression tests in `tests/StudioBench.Tests/`.
- [ ] Clean first-launch verification confirms silent `%LocalAppData%\StudioBench\studio.db` creation (`8` tables, `7` indexes, `4` triggers, `user_version = 1`, `foreign_keys = ON`, seeded `StudioProfile`), `ui-prefs.json` persistence, `app.log` creation, and `AppBootstrapService.GetRuntimeInfo().IsP2BBackendWired == true`.
- [ ] End-to-end QA confirms `SettingsView` (profile, logo copy/`Clear Logo`/corrupt fallback, locked-currency `409`, `.db`-only backup + live/hard-link block), `ClientsView` (CRUD, search, `ActiveProjectsCount`, `Show Archived`, `Archive`/`Unarchive`), and `DashboardView` (zero-state, KPI shell, drill-downs) work reliably with `P2B` persistence and `IEventBus` live UI updates.
- [ ] [`Docs/CodeAnastasyaMinimal.md`](https://github.com/rnznly/StudioBench/blob/main/Docs/CodeAnastasyaMinimal.md) §8.2 checklist verified: Light/Dark/HighContrast AA contrast, `100%`/`125%`/`150%` DPI responsiveness (`< 1024px` icon rail), `Ctrl+1..5` + `Escape` + dirty-form guard, reduced motion, and missing/corrupt font & logo resilience.
- [ ] Zero Phase 3 or Phase 4 scope leaked into P2D; team reviewers (`@rnznly`, `@SamHambunan`) approve Phase 2 Gate B exit to unblock Phase 3 (`Projects`, `Invoices`, `Payments`, `QuestPDF`).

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
- **Phase 2 Slice Docs:** [[Contracts/Phase 2/phase_2_overview|phase_2_overview.md]] · [[Contracts/Phase 2/P2A/p2a_github_issue|p2a_github_issue.md]] · [[Contracts/Phase 2/P2B/p2b_github_issue|p2b_github_issue.md]] · [[Contracts/Phase 2/P2C/p2c_github_issue|p2c_github_issue.md]]
- **Governance & Design Specs:** [[Docs/implementation_plan|implementation_plan.md]] · [[Docs/mvp_implementation_plan|mvp_implementation_plan.md]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]] · [[Docs/app_flow|app_flow.md]]
