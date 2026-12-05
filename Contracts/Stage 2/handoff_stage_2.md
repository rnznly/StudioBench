# Stage 2 -> Stage 3 Handoff Protocol (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE2-HANDOFF` |
| **Contract Version** | `1.0.3-stage2` |
| **Extends** | `STAGE1-HANDOFF` (`1.0.3-stage1`) |
| **Working Project** | `StudioBench` |
| **Repository** | `StudioBench` (`https://github.com/rnznly/StudioBench`) |
| **Design System Reference** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] (adapted from `https://github.com/bryllim/bryl-minimal-design`) |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

## Stage 2 Contract Markdown Pack (7 Files)
- [[Contracts/Stage 2/contracts_stage_2|contracts_stage_2.md]] — Master Stage 2 overview, delta summary, and C# service mapping
- [[Contracts/Stage 2/events_schema_stage_2|events_schema_stage_2.md]] — `DomainEventEnvelope` JSON Schema (Draft 2020-12) with 25-event enum
- [[Contracts/Stage 2/events_stage_2|events_stage_2.md]] — Catalog & payload schemas of all 25 Stage 2 domain & operational events + `IEventBus` & WinForms threading rules
- [[Contracts/Stage 2/examples_stage_2|examples_stage_2.md]] — 8 concrete Stage 2 JSON request, response, error, and event payload examples
- [[Contracts/Stage 2/openapi_stage_2|openapi_stage_2.md]] — Canonical Stage 2 OpenAPI 3.0.3 service contract (`22` paths, `32` operations, `19` schemas)
- [[Contracts/Stage 2/validation_requirements_stage_2|validation_requirements_stage_2.md]] — Stage 1 + Stage 2 validation rules, invariants, `fieldErrors[].rule` catalog, and all 10 error codes
- [[Contracts/Stage 2/handoff_stage_2|handoff_stage_2.md]] — This handoff protocol, Gate A / Gate B split, Stage 3 entry rules, and exit gate checklist

## Role-by-Role Stage 2 Deliverables (3-Member Team)

> **Phased Delivery Mapping & PR Policy:** Stage 2 contracts specify all **5 WinForms views** (`DashboardView`, `ClientsView`, `ProjectsView`, `InvoicesView`, `SettingsView`) at architectural completion (`Phase 3`), whereas **Phase 2 vertical slices** deliver `MainShellForm`, `DashboardView` (Studio/Client KPIs + overdue query hook), `ClientsView`, and `SettingsView` in `P2B`/`P2C` (tested in `P2D`), followed by `ProjectsView`, `InvoicesView`, and QuestPDF in `Phase 3`. All implementation changes must land via **feature branches (`fix/*`, `feat/*`) and non-author peer-reviewed PRs** against protected `main` ([[Docs/implementation_plan|implementation_plan.md]]).

| Role & Member | Stage 2 Output (Must Complete Before Gate B Exit) | Hands Off To |
| :--- | :--- | :--- |
| **Project Lead, Frontend & Backend (`Reenznly` `@rnznly` · `https://github.com/rnznly`)** | Deliver `MainShellForm` and WinForms views (`DashboardView`, `ClientsView`, `SettingsView` in `P2B`–`P2C`, then `ProjectsView` & `InvoicesView` in `Phase 3`) styled per [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] and wired to live services with monochrome `ErrorProvider` validation, Client Summary drawer, Invoice Draft Edit & Void actions, `BeginInvoke` thread safety, plus `IEventBus` (`InMemoryEventBus`) integration via PRs to `StudioBench` | `Efren Pongase` (`@tuboa2`) for QA verification & non-author PR review (`Sam Hambunan` `@SamHambunan`, `Efren Pongase` `@tuboa2`) |
| **Backend (`Sam Hambunan` `@SamHambunan` · `https://github.com/SamHambunan`)** | Working raw `Microsoft.Data.Sqlite` `DatabaseInitializer` (`Data/schema.sql` with `8` tables = `7` core + `SchemaMigrations` `'001_InitialSchema'` + `PRAGMA user_version;`), all `IService` implementations (32 ops, C#-only `decimal` `AwayFromZero` arithmetic, `RefreshOverdueStatuses()` & `LastOverdueAlertDate`), `IEventBus` (`InMemoryEventBus`, 25 events), QuestPDF A4 branded exporter, safe staging/rollback backup & restore validation, and draft `installer/setup.iss` build smoke check (`src/StudioBench/`, `installer/`) | `Reenznly` (`@rnznly`) for UI binding & `Efren Pongase` (`@tuboa2`) for Release build QA verification |
| **Backend, QA & Documentation (`Efren Pongase` `@tuboa2` · `https://github.com/tuboa2`)** | Backend support (`src/StudioBench/`, `tests/StudioBench.Tests/`), execute Stage 2 verification categories in planned `Docs/` deliverable `testing-and-qa-stage-2.md` (authored in `P2D`/Phase 3: unit/validation bounds, `8`-table SQLite schema & FK integrity, restore staging/rollback & lock recovery, draft invoice edit/voiding, and WinForms UI/DPI binding checks), synthesize/update companion user documentation (`Docs/05-User-Manual/` in Phase 3–4), and track defect fixes | All 3 Members (`Reenznly` `@rnznly`, `Sam Hambunan` `@SamHambunan`, `Efren Pongase` `@tuboa2`) — Stage 3 Packaging Readiness |

## Stage 3 Packaging & Release Entry Rules
- **Zero Critical/High Bugs:** No unhandled crashes, SQLite lock errors (`ERR_DATABASE_LOCKED` unhandled), or broken foreign keys.
- **Self-Contained Publish & Draft Smoke Check Verified:** `dotnet publish -c Release -r win-x64 --self-contained true` succeeds cleanly (`StudioBench.csproj`) with `Data/schema.sql` and bundled CodeAnastasya Minimal fonts present in the output folder, and draft `installer/setup.iss` compiles a pre-release `v1.0.0-alpha` / smoke installer package (final `v1.0.0` GA GitHub Release is reserved for Stage 4 Gate B).
- **Docs in Sync:** Unified `StudioBench` repository `Docs/` and `Contracts/` folders (and Phase 3–4 companion deliverables `testing-and-qa-stage-2.md` and `Docs/05-User-Manual/` under `Efren Pongase` `@tuboa2`) match actual UI screens, [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]] design tokens, database schema (`8` tables), and features in `src/StudioBench/`.

## Gate A — Phase 1 Contract Freeze Sign-Off (Specification Parity)
*(Complete before `P2B`/Phase 3 implementation; does NOT wait on runtime builds or Phase 3–4 companion runbooks.)*
- [ ] Stage 2 OpenAPI (`22` paths / `32` ops / `19` schemas), Events (`25` events), and Validation rules (`10` error codes) frozen at `1.0.3-stage2` with zero cross-document conflicts
- [ ] Gate A Sign-Off `(Pending)`: `Reenznly` (`@rnznly`) · `Sam Hambunan` (`@SamHambunan`) · `Efren Pongase` (`@tuboa2`)

## Gate B — Stage 2 Implementation Exit Gate (Runtime & Build Readiness)
- [x] `Data/schema.sql` auto-creates `%LocalAppData%\StudioBench\studio.db` via raw `Microsoft.Data.Sqlite` on a clean launch (`GET /system/health` returns `Healthy` with `tableCount: 8` — `7` core + `SchemaMigrations` `'001_InitialSchema'` — and `schemaVersion >= 1`)
- [x] All 32 operations in [[Contracts/Stage 2/openapi_stage_2|openapi_stage_2.md]] (`1.0.3-stage2`) implemented via feature branches/PRs (`P3A` `PR #14` & `P3B` `PR #15`) and bound to WinForms views styled per [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- [x] All 25 events in [[Contracts/Stage 2/events_stage_2|events_stage_2.md]] conform to [[Contracts/Stage 2/events_schema_stage_2|events_schema_stage_2.md]], dispatch via `IEventBus` (`InMemoryEventBus`), and marshal safely on the UI thread
- [x] All 10 error codes in [[Contracts/Stage 2/validation_requirements_stage_2|validation_requirements_stage_2.md]] handled cleanly without raw stack traces, and all Stage 2 QA categories in [[Docs/testing-and-qa-stage-2|testing-and-qa-stage-2.md]] pass (`107 / 107` Release tests)
- [ ] Self-contained Windows x64 publish succeeds *(Verified cleanly in `P3C` via `dotnet publish -c Release -r win-x64 --self-contained true`)*; draft `installer/setup.iss` Inno Setup packaging remains explicitly deferred to Phase 4 (`chore/inno-setup`) per [[Contracts/Phase 3/P3C/p3c_github_issue|p3c_github_issue.md]]
- [ ] Gate B Sign-Off *(QA verified by `@tuboa2` in `P3C`; installer deferred to Phase 4 `chore/inno-setup` & PR review pending)*:
  - Project Lead, Frontend & Backend `(Pending PR Review)`: `Reenznly` (`@rnznly`)
  - Backend `(Pending PR Review)`: `Sam Hambunan` (`@SamHambunan`)
  - Backend, QA & Documentation `(Verified via P3C)`: `Efren Pongase` (`@tuboa2`)

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream (Stage 1):** [[Contracts/Stage 1/handoff|Stage 1 handoff.md]]
- **Peer (Stage 2):** [[Contracts/Stage 2/contracts_stage_2|contracts_stage_2.md]], [[Contracts/Stage 2/openapi_stage_2|openapi_stage_2.md]], [[Contracts/Stage 2/events_stage_2|events_stage_2.md]], [[Contracts/Stage 2/events_schema_stage_2|events_schema_stage_2.md]], [[Contracts/Stage 2/validation_requirements_stage_2|validation_requirements_stage_2.md]], [[Contracts/Stage 2/examples_stage_2|examples_stage_2.md]]
- **Downstream (Stage 3):** [[Contracts/Stage 3/handoff_stage_3|handoff_stage_3.md]]
- **Architecture & Planning Docs:** [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]], [[Docs/implementation_plan|implementation_plan.md]], [[Docs/database_schema|database_schema.md]]
- **Original Archive:** [[Original/Contracts/Stage 2/handoff_stage_2|Original Pre-Reconciliation Snapshot]]
