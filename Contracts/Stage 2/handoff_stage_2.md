# Stage 2 -> Stage 3 Handoff Protocol (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE2-HANDOFF` |
| **Contract Version** | `1.0.2-stage2` |
| **Extends** | `STAGE1-HANDOFF` (`1.0.2-stage1`) |
| **Design System Reference** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] (adapted from `https://github.com/bryllim/bryl-minimal-design`) |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

## Stage 2 Contract Markdown Pack (7 Files)
- [[Contracts/Stage 2/contracts_stage_2|contracts_stage_2.md]] — Master Stage 2 overview, delta summary, and C# service mapping
- [[Contracts/Stage 2/events_schema_stage_2|events_schema_stage_2.md]] — `DomainEventEnvelope` JSON Schema (Draft 2020-12) with 21-event enum
- [[Contracts/Stage 2/events_stage_2|events_stage_2.md]] — Catalog & payload schemas of all 21 Stage 2 domain & operational events + `IEventBus` & WinForms threading rules
- [[Contracts/Stage 2/examples_stage_2|examples_stage_2.md]] — 6 concrete Stage 2 JSON request, response, error, and event payload examples
- [[Contracts/Stage 2/openapi_stage_2|openapi_stage_2.md]] — Canonical Stage 2 OpenAPI 3.0.3 service contract (`30` operations)
- [[Contracts/Stage 2/validation_requirements_stage_2|validation_requirements_stage_2.md]] — Stage 1 + Stage 2 validation rules, invariants, `fieldErrors[].rule` catalog, and all 10 error codes
- [[Contracts/Stage 2/handoff_stage_2|handoff_stage_2.md]] — This handoff protocol, Stage 3 entry rules, and exit gate checklist

## Role-by-Role Stage 2 Deliverables (3-Member Team)

| Role & Member | Stage 2 Output (Must Complete Before Stage 3) | Hands Off To |
| :--- | :--- | :--- |
| **Project Lead, Frontend & Backend (`Reenznly`)** | Complete `MainShellForm` and all 5 WinForms views (`DashboardView`, `ClientsView`, `ProjectsView`, `InvoicesView`, `SettingsView`) styled per [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] and wired to live services with monochrome `ErrorProvider` validation, Client Summary drawer, Invoice Void action, `BeginInvoke` thread safety, plus `IEventBus` (`InMemoryEventBus`) integration in the unified `StudioBench` repository (`src/StudioBench/`) | `Efren` (QA walkthrough) & `StudioBench` `main` branch (`Reenznly`, `Sam`, `Efren`) |
| **Backend (`Sam`)** | Working raw `Microsoft.Data.Sqlite` `DatabaseInitializer` (`Data/schema.sql` + `PRAGMA user_version;`), all `IService` implementations (30 ops), `IEventBus` (`InMemoryEventBus`, 21 events), QuestPDF A4 branded exporter (per [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]), backup/restore validation, and draft `installer/setup.iss` in `StudioBench` (`src/StudioBench/`, `installer/`) | `Reenznly` (live services for UI binding) & `Efren` (Release build QA verification) |
| **Backend, QA & Documentation (`Efren`)** | Backend support (`src/StudioBench/`, `tests/StudioBench.Tests/`), execute planned `Docs/` deliverable `testing-and-qa-stage-2.md` (stored under `Docs/` in `StudioBench`, not part of this 7-file contract pack; all 19 core test cases + Stage 2 restore/void checks passing), update screenshots for planned `Docs/05-User-Manual/` folder in `StudioBench`, and maintain documentation/bug fixes | All 3 Members (`Reenznly`, `Sam`, `Efren` — Stage 3 Release Readiness) |

## Stage 3 Packaging & Release Entry Rules
- **Zero Critical/High Bugs:** No unhandled crashes, SQLite lock errors (`ERR_DATABASE_LOCKED`), or broken foreign keys.
- **Self-Contained Publish Verified:** `dotnet publish -c Release -r win-x64 --self-contained true` succeeds cleanly (`StudioBench.csproj`) with `Data/schema.sql` and bundled CodeAnastasya Minimal fonts present in the output folder.
- **Docs in Sync:** Unified `StudioBench` repository `Docs/` and `Contracts/` folders (including planned deliverables `testing-and-qa-stage-2.md` and `Docs/05-User-Manual/`) match the actual UI screens, [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]] design tokens, database schema, and features in `src/StudioBench/`.

## Stage 2 Exit Gate Checklist
- [ ] `Data/schema.sql` auto-creates `%LocalAppData%\StudioBench\studio.db` via raw `Microsoft.Data.Sqlite` on a clean launch (`GET /system/health` returns `Healthy` with `tableCount: 7` and `schemaVersion >= 1`)
- [ ] All 30 operations in [[Contracts/Stage 2/openapi_stage_2|openapi_stage_2.md]] (`1.0.2-stage2`) implemented and bound to WinForms views styled per [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- [ ] All 21 events in [[Contracts/Stage 2/events_stage_2|events_stage_2.md]] conform to [[Contracts/Stage 2/events_schema_stage_2|events_schema_stage_2.md]], dispatch via `IEventBus` (`InMemoryEventBus`), and marshal safely on the UI thread
- [ ] All 10 error codes in [[Contracts/Stage 2/validation_requirements_stage_2|validation_requirements_stage_2.md]] handled cleanly without raw stack traces
- [ ] Self-contained Windows x64 build published and compiled into a test `StudioBench-Setup-v1.0.0.exe` via Inno Setup (`installer/setup.iss`)
- [ ] Sign-off completed:
  - Project Lead, Frontend & Backend: `Reenznly`
  - Backend: `Sam`
  - Backend, QA & Documentation: `Efren`

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream (Stage 1):** [[Contracts/Stage 1/handoff|Stage 1 handoff.md]]
- **Peer (Stage 2):** [[Contracts/Stage 2/contracts_stage_2|contracts_stage_2.md]], [[Contracts/Stage 2/openapi_stage_2|openapi_stage_2.md]], [[Contracts/Stage 2/events_stage_2|events_stage_2.md]], [[Contracts/Stage 2/events_schema_stage_2|events_schema_stage_2.md]], [[Contracts/Stage 2/validation_requirements_stage_2|validation_requirements_stage_2.md]], [[Contracts/Stage 2/examples_stage_2|examples_stage_2.md]]
- **Downstream (Stage 3):** [[Contracts/Stage 3/handoff_stage_3|handoff_stage_3.md]]
- **Architecture & Planning Docs:** [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]], [[Docs/implementation_plan|implementation_plan.md]], [[Docs/database_schema|database_schema.md]]
- **Original Archive:** [[Original/Contracts/Stage 2/handoff_stage_2|Original Pre-Reconciliation Snapshot]]
