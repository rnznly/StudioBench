# GitHub Issue Spec — `[P2C] Implement CodeAnastasya Minimal WinForms UI Shell, Theme Engine & Stage 1 Views`

| Field | Value |
| :--- | :--- |
| **Issue Title** | `[P2C] Implement CodeAnastasya Minimal WinForms UI Shell, Theme Engine & Stage 1 Views` |
| **Labels** | `phase-2`, `p2c`, `frontend`, `winforms`, `ui`, `accessibility` |
| **Assignee** | `@rnznly` (`Reenznly` — Project Lead, Frontend & Backend) |
| **Reviewers / QA** | `@tuboa2` (`Efren Pongase` — Backend, QA & Documentation), `@SamHambunan` (`Sam Hambunan` — Backend) |
| **Branch** | `feat/p2c-ui-shell` |
| **Dependency** | `Depends on: PR #6` & `PR #7` ([[Contracts/Phase 2/P2B/p2b_github_issue\|p2b_github_issue.md]], Issue `#1` merged on `main`) |
| **Repository** | `https://github.com/rnznly/StudioBench` |
| **Design & Contracts** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] · [[Contracts/Phase 2/P2B/p2b_openapi\|p2b_openapi.md]] (`1.0.3-p2b`) · [[Contracts/Stage 1/validation_requirements\|validation_requirements.md]] |

---

## Copy-Paste GitHub Issue Body

### 1. Agent Context Summary
**StudioBench** is a 100% offline **.NET 8 (`net8.0-windows`, C# 12) Windows Forms** desktop workspace backed by raw `Microsoft.Data.Sqlite` (**NO EF Core**, **NO HTTP runtime server**, **NO Electron/WebView2**).

With **P2A** (`PR #3` / `#4` / `#5`) and **P2B** (`PR #6` / `#7`, SQLite schema + `StudioService` + `ClientService` + `DashboardService` + `InMemoryEventBus` + `AppLogger` + `Program.cs` composition root) merged into `main`, slice **P2C** delivers the desktop UI shell and Stage 1 views styled strictly with [`Docs/CodeAnastasyaMinimal.md`](https://github.com/rnznly/StudioBench/blob/main/Docs/CodeAnastasyaMinimal.md):

- **Offline Fonts & Typography (`Assets/Fonts/*.ttf` + `TypographyRegistry`):** Bundle the 7 open-licensed `.ttf` font files (`Geist-Regular.ttf`, `Geist-Medium.ttf`, `Geist-SemiBold.ttf`, `GeistMono-Regular.ttf`, `GeistMono-Medium.ttf`, `GeistPixel-Square.ttf`, `SourceSerif4-Regular.ttf`) under `src/StudioBench/Assets/Fonts/` (keeping `.gitkeep`), load them once via `PrivateFontCollection`, and implement safe fallbacks (`Segoe UI`, `Cascadia Mono` / `Consolas`, `Georgia`; `Geist Pixel` falls back strictly to uppercase `Geist Mono`).
- **Dual-Theme, High Contrast & Reduced-Motion Engine (`UI/`):** Implement `CodeAnastasyaPalette`, `ThemeManager`, and `UiPrefsStore` (`%LocalAppData%\StudioBench\ui-prefs.json` storing `System` / `Light` / `Dark`), automatically overriding with `SystemColors` when `SystemInformation.HighContrast == true`, subscribing/unsubscribing cleanly to `Microsoft.Win32.SystemEvents.UserPreferenceChanged`, and gating animations behind `SystemInformation.UIEffectsEnabled`.
- **`MainShellForm` (`src/StudioBench/Forms/MainShellForm.cs`):** Build the responsive shell (`MinimumSize(800, 440)`, `WorkingArea` clamping, `224px` sidebar collapsing to a `56–64px` icon rail `< 1024px` logical width, 2 nav groups `01 — WORKSPACE` & `02 — STUDIO`, `Ctrl+1..5` shortcuts, dirty-form Save/Discard/Cancel confirmation guard, footer theme cycle & offline indicator, and live studio identity header refreshed on `studio.profile.updated`).
- **Stage 1 Primary Views (`DashboardView`, `ClientsView`, `SettingsView`) + Phase 3 Nav Placeholders (`ProjectsView`, `InvoicesView`):**
  - `DashboardView` (`Ctrl+1`): `01 — overview` 4-cell hairline KPI stat row (`2 × 2` below `960px` logical width) with multi-status drill-down presets (`ActiveOnly`, `HasPendingDeliverables`, `UnpaidOnly`, `OverdueOnly`), `02 — upcoming deadlines`, `03 — overdue invoices`, quick-add actions, and single top-right halftone accent.
  - `ClientsView` (`Ctrl+2`): Live search, `Show Archived` toggle, hairline `DataGridView` (`ActiveProjectsCount` column + `ACTIVE`/`ARCHIVED` pills), inline `archive` / `unarchive` (`IClientService.UnarchiveClient`), and Add/Edit Client modal with monochrome `ErrorProvider`.
  - `SettingsView` (`Ctrl+5`): `42rem` (`672px`) reading measure, Studio Logo picker copying PNG/JPG into `%LocalAppData%\StudioBench\assets\` + exception-safe decode + `Clear Logo` (`logoPath = null`), Studio Profile fields handling `409 ERR_INVALID_STATE_TRANSITION` currency lock cleanly, `System`/`Light`/`Dark` theme selector, and `Backup Database` (`ExportBackup` returning `ExportResult`, noting `.db`-only scope excludes `ui-prefs.json` and external asset files).
  - Minimal `ProjectsView` (`Ctrl+3`) and `InvoicesView` (`Ctrl+4`) navigation placeholders so `Ctrl+1..5` and Dashboard drill-downs route cleanly without implementing Phase 3 features.
- **`Program.cs` Integration Catch-Up (from `PR #6`):** Wire `MainShellForm` with the P2B services (`IStudioService`, `IClientService`, `IDashboardService`, `IEventBus`, `IAppLogger`, `IAppBootstrapService`) and construct `AppBootstrapService(..., eventBus: eventBus, isP2BBackendWired: true)` so `GetRuntimeInfo().IsP2BBackendWired == true`.

---

### 2. Exact File Ownership & Boundaries

| Track / Role | Owned Files (Create / Modify) | Strict Do-Not-Touch Boundary |
| :--- | :--- | :--- |
| **UI Lead (@rnznly — Reenznly)** | `src/StudioBench/Assets/Fonts/*.ttf` (preserve `.gitkeep`), `src/StudioBench/UI/` (`CodeAnastasyaPalette.cs`, `ThemeMode.cs`, `ThemeManager.cs`, `UiPrefsStore.cs`, `TypographyRegistry.cs`, `IThemeableView.cs`, `MonochromeControls.cs`, `MonochromeErrorProvider.cs`, `HalftonePainter.cs`), `src/StudioBench/Forms/MainShellForm.cs`, `src/StudioBench/Forms/Views/{DashboardView,ClientsView,SettingsView,ProjectsPlaceholderView,InvoicesPlaceholderView}.cs`, `src/StudioBench/Forms/Modals/{ClientEditorModal,DirtyChangesPrompt}.cs`, `src/StudioBench/Program.cs`, and new P2C UI tests in `tests/StudioBench.Tests/` | Do **not** edit `StudioBench.Contracts/*`, `StudioBench.Models/*`, `Data/schema.sql`, `Data/Repositories/*`, `DatabaseInitializer.cs`, `Services/StudioService.cs`, `Services/ClientService.cs`, `Services/DashboardService.cs`, or `Contracts/` / `Docs/` |
| **Reviewers / QA (@tuboa2 & @SamHambunan)** | Peer review against [`Docs/CodeAnastasyaMinimal.md`](https://github.com/rnznly/StudioBench/blob/main/Docs/CodeAnastasyaMinimal.md) §8.2, [`Docs/app_flow.md`](https://github.com/rnznly/StudioBench/blob/main/Docs/app_flow.md), and `dotnet test` | **P2D owns formal Phase 2 QA & boundary verification** — do **not** fold Phase 3 (`Projects`, `Invoices`, `QuestPDF`) or Phase 4 (`33`-test boundary suite, `setup.iss`) into P2C |

---

### 3. Technical Contract & Critical Pitfalls (Read Before Coding)

1. **Zero Accent Color & WCAG 2.1 AA / SC 1.4.11 Contrast Floors:**
   - Never use Light `Gray 400` (`#a3a3a3`) for any readable text, `DataGridView` column header, placeholder, or status pill (`2.52:1` fails AA). Use **`TextMuted`** (`#6e6e6e` Light / `#8a8a92` Dark, `>= 4.68:1`).
   - Interactive control resting borders (textboxes, buttons, toggles, checkboxes) use **`ControlBorder`** (`#8c8c8c` Light / `#64646e` Dark, `>= 3.0:1`), strengthening to `1px Ink` on focus/error; non-interactive grid/hairline dividers remain `1px Gray 200` (`#e9e9e9` Light / `#2a2a30` Dark).
   - Reserve solid inverted `Ink` fill (`Ink` background + `Background` text) strictly for the **single primary CTA button per view**. Critical alerts (`! OVERDUE`, `! LIMIT EXCEEDED`) use `Background` + `2px solid Ink` border + bold `Ink` text.
2. **Dual Theme, `ui-prefs.json` & Windows High Contrast:**
   - Store `{ "themeMode": "System" }` cleanly in `%LocalAppData%\StudioBench\ui-prefs.json` (tolerating missing/corrupt JSON by resetting safely to `ThemeMode.System` and logging via `IAppLogger`).
   - Check `SystemInformation.HighContrast` immediately and on `SystemEvents.UserPreferenceChanged` (unsubscribe on `FormClosing`/`Dispose`) to force `SystemColors` tokens (`Window`, `WindowText`, `GrayText`, `Highlight`, `HighlightText`).
3. **High-DPI (`SystemAware`) & `1280 × 720` @ `100%` / `125%` / `150%` Responsiveness:**
   - Keep `MainShellForm.MinimumSize = new Size(800, 440)`, `AutoScroll = true`, and `WorkingArea` clamping intact (`SolutionScaffoldSmokeTests` verifies this).
   - Collapse the `224px` sidebar into a `56–64px` icon rail with tooltips whenever logical width `< 1024px`.
   - Clamp modal dimensions to `Math.Min(targetWidth, workingArea.Width - 64)` and `workingArea.Height - 64` with `AutoScroll = true`.
   - Target `< 500ms` warm view switching (`DoubleBuffered = true`; avoid UI-blocking fade loops).
4. **Offline `.ttf` Font Bundling & Fallback Safety:**
   - Place the 7 `.ttf` files in `src/StudioBench/Assets/Fonts/` (matching `StudioBench.csproj` wildcard `<None Update="Assets\Fonts\*.ttf">` with `CopyToOutputDirectory=PreserveNewest`).
   - Instantiate `Font` objects in points (`GraphicsUnit.Point`) via `TypographyRegistry`; if any `.ttf` is missing or unreadable in tests/environments, fall back gracefully without throwing (`Geist Pixel` → uppercase `Geist Mono`).
5. **Logo Asset Import, `Clear Logo` & Exception-Safe Decoding:**
   - Selecting a `.png`/`.jpg`/`.jpeg` logo copies it into `%LocalAppData%\StudioBench\assets\` before assigning `UpdateStudioProfileRequest.LogoPath`.
   - Clicking **Clear Logo** clears the input/preview and sets `LogoPath = null`.
   - Wrap every `Image.FromFile` / stream decode in `try/catch` (never locking files on disk; load into memory or dispose streams safely) and degrade to the monochrome monogram/wordmark fallback if the file is missing or corrupt.
6. **Thread-Safe `IEventBus` UI Subscriptions & Disposal:**
   - Views subscribed to `IEventBus` (`studio.profile.updated`, `client.record.*`) must marshal refreshes safely via `InvokeRequired` / `BeginInvoke` (checking `!IsDisposed`) and dispose their `IDisposable` subscriptions when disposed.
7. **Dirty-Form Navigation Guard & Inline Error Rendering:**
   - Track unsaved changes in `SettingsView` and modal editors (`Save / Discard / Cancel` prompt before switching views or closing on `Escape`).
   - Display backend `ServiceResult.Error.FieldErrors` inline (`! <UPPERCASE MESSAGE>` in `10px` `Geist Mono`) plus custom monochrome `16 × 16` `!` `ErrorProvider` icon (`ErrorBlinkStyle.NeverBlink`) and sanitized banner messages (`ServiceResult.Error.Message` — never raw exceptions).
8. **Strict Negative Scope (Do NOT Implement):**
   - **NO Phase 3 feature implementations:** No `IProjectService`, `IInvoiceService`, `IPdfExportService`, QuestPDF A4 document generation, project deliverables checklist, `+1 Revision`, invoice line-item builder, log payment, void invoice, or `RefreshOverdueStatuses()`. (`ProjectsView` and `InvoicesView` may only show a clean placeholder panel explaining Phase 3 wiring.)
   - **NO Stage 2–4 UI triggers:** No `Restore Database` file execution (`POST /studio/restore`), Revenue CSV export, Diagnostics Bundle export, or Demo Data buttons beyond clean disabled/deferred notes or Phase 3/4 deferral.
   - **NO database/service mutations:** Do not edit `Data/` SQLite logic or `Contracts/` interfaces.

---

### 4. Acceptance Criteria Checklist
- [ ] `src/StudioBench/Assets/Fonts/` bundles all 7 `.ttf` font files (keeping `.gitkeep`), `StudioBench.csproj` builds with `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` (`0` warnings, `0` errors), and `TypographyRegistry` renders bundled fonts with safe fallbacks.
- [ ] `ThemeManager` & `UiPrefsStore` support `System`, `Light`, `Dark`, and automatic Windows `HighContrast` (`SystemColors` + `SystemEvents.UserPreferenceChanged` cleanup), persisting cleanly to `%LocalAppData%\StudioBench\ui-prefs.json` and respecting `SystemInformation.UIEffectsEnabled`.
- [ ] `MainShellForm` enforces `MinimumSize(800, 440)` and `WorkingArea` clamping, renders the `2` canonical nav groups (`01 — WORKSPACE`, `02 — STUDIO`), auto-collapses the `224px` sidebar to a `56–64px` icon rail `< 1024px`, handles `Ctrl+1..5` shortcuts with dirty-form Save/Discard/Cancel confirmation, updates studio header on `studio.profile.updated`, and disposes `IEventBus` / `SystemEvents` handlers cleanly.
- [ ] `SettingsView` enforces `42rem` (`672px`) width + `AutoScroll`, supports profile save (`UpdateStudioProfileRequest`), `%LocalAppData%\StudioBench\assets\` logo copy + `Clear Logo` (`logoPath = null`) + corrupt-file fallback, inline `ErrorProvider` + `409 ERR_INVALID_STATE_TRANSITION` locked-currency feedback, and `.db`-only `ExportBackup` flow (showing `ExportResult` path/size and non-bundled files notice).
- [ ] `ClientsView` supports live search, `Show Archived` toggle, hairline `DataGridView` (`ActiveProjectsCount` column + monochrome AA pills), `archive` / `unarchive` (`IClientService.UnarchiveClient`), and `WorkingArea`-clamped Add/Edit Client modal with `Escape` + dirty-form guard + monochrome `ErrorProvider`.
- [ ] `DashboardView` renders the 4-cell hairline KPI row (`2 × 2` `< 960px`) with single top-right halftone accent, Upcoming Deadlines & Overdue Invoices lists, quick-add actions, and KPI drill-down presets (`ActiveOnly`, `HasPendingDeliverables`, `UnpaidOnly`, `OverdueOnly`) without modifying backend services.
- [ ] `Program.cs` passes `AppBootstrapService(..., eventBus, isP2BBackendWired: true)` and P2B services into `MainShellForm`, and unit/UI tests in `tests/StudioBench.Tests/` verify theme contrast/HighContrast tokens, `ui-prefs.json` round-trip, `TypographyRegistry` fallback, `MainShellForm` sidebar collapse / shortcut / dirty-form behavior, and view/service wiring under `dotnet test`.

---

### 5. Verification Commands
```powershell
dotnet restore StudioBench.sln
dotnet build StudioBench.sln -c Release --no-restore
dotnet test StudioBench.sln -c Release --no-build --verbosity normal
```

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Phase 2 Slice Docs:** [[Contracts/Phase 2/phase_2_overview|phase_2_overview.md]] · [[Contracts/Phase 2/P2A/p2a_github_issue|p2a_github_issue.md]] · [[Contracts/Phase 2/P2B/p2b_github_issue|p2b_github_issue.md]] · [[Contracts/Phase 2/P2D/p2d_github_issue|p2d_github_issue.md]]
- **Design System & Flows:** [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]] · [[Docs/app_flow|app_flow.md]] · [[Docs/trd|trd.md]]
- **Stage 1 Baseline:** [[Contracts/Phase 2/P2B/p2b_openapi|p2b_openapi.md]] · [[Contracts/Stage 1/validation_requirements|validation_requirements.md]] · [[Contracts/Stage 1/events|events.md]]
