# Stage 2 → Stage 3 Handoff Protocol (Finalized)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE2-HANDOFF` |
| **Contract Version** | `1.0.2-stage2` |
| **Extends** | `STAGE1-HANDOFF` (`1.0.2-stage1`) |
| **Status** | Finalized |

## Finalized Stage 2 Contract Markdown Pack (7 Files)
- `contracts-stage-2.md` — Master Stage 2 overview, delta summary, and C# service mapping
- `events-schema-stage-2.md` — `DomainEventEnvelope` JSON Schema (Draft 2020-12) with 21-event enum
- `events-stage-2.md` — Catalog of all 21 Stage 2 domain & operational events + WinForms threading rules
- `examples-stage-2.md` — 6 concrete Stage 2 JSON request, response, error, and event payload examples
- `openapi-stage-2.md` — Canonical Stage 2 OpenAPI 3.0.3 service contract (`30` operations)
- `validation-requirements-stage-2.md` — Stage 1 + Stage 2 validation rules, invariants, and all 10 error codes
- `handoff-stage-2.md` — This handoff protocol, Stage 3 entry rules, and exit gate checklist

## Role-by-Role Stage 2 Deliverables

| Role | Stage 2 Output (Must Complete Before Stage 3) | Hands Off To |
| :--- | :--- | :--- |
| **Project Lead / Backend** | Working SQLite `DatabaseInitializer`, all `IService` implementations (30 ops), `InMemoryEventBus` (21 events), QuestPDF exporter, backup/restore validation, and draft `installer/setup.iss` | Frontend (live services) & QA (Release build for testing) |
| **Frontend / UI Developer** | Complete `MainShellForm` and all 5 views (`Dashboard`, `Clients`, `Projects`, `Invoices`, `Settings`) wired to real services with `ErrorProvider` validation, Client Summary drawer, Invoice Void action, and `BeginInvoke` thread safety | QA (full UI walkthrough) & Project Lead (merged `main` branch) |
| **QA / Documentation Specialist** | Executed `testing-and-qa-stage-2.md` test matrix (all 19 cases + Stage 2 restore/void checks passing), updated screenshots for `05-User-Manual/`, and logged bug fixes | All 3 Members (Stage 3 Release Readiness) |

## Stage 3 Packaging & Release Entry Rules
- **Zero Critical/High Bugs:** No unhandled crashes, SQLite lock errors (`ERR_DATABASE_LOCKED`), or broken foreign keys.
- **Self-Contained Publish Verified:** `dotnet publish -c Release -r win-x64 --self-contained true` succeeds cleanly with `Data/schema.sql` present in the output folder.
- **Docs in Sync:** `[ProjectName]-Docs` matches the actual UI screens, database schema, and features in `[ProjectName]-App`.

## Stage 2 Exit Gate Checklist
- [ ] `Data/schema.sql` auto-creates `%LocalAppData%\[ProjectName]\studio.db` on a clean launch (`GET /system/health` returns `Healthy`)
- [ ] All 30 operations in `openapi-stage-2.md` (`1.0.2-stage2`) implemented and bound to WinForms views
- [ ] All 21 events in `events-stage-2.md` conform to `events-schema-stage-2.md` and marshal safely on the UI thread
- [ ] All 10 error codes in `validation-requirements-stage-2.md` handled cleanly without raw stack traces
- [ ] Self-contained Windows x64 build published and compiled into a test `Setup.exe` via Inno Setup
- [ ] Sign-off completed:
  - Project Lead / Backend: `[Member 1 Name]`
  - Frontend / UI Developer: `[Member 2 Name]`
  - QA / Documentation Specialist: `[Member 3 Name]`


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 2/handoff_stage_2|Updated Version]].