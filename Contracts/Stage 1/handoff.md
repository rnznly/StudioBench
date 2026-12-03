# Stage 1 → Stage 2 Handoff Protocol (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE1-HANDOFF` |
| **Contract Version** | `1.0.2-stage1` |
| **Working Project** | `StudioBench` |
| **Repository** | `StudioBench` (`https://github.com/rnznly/StudioBench` — unified repository containing `Docs/`, `Contracts/`, `src/StudioBench/`, `tests/StudioBench.Tests/`, and `installer/`) |
| **Team Roster** | `Reenznly` (Project Lead, Frontend & Backend), `Sam` (Backend), `Efren` (Backend, QA & Documentation) |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

## Stage 1 Contract Pack (8 Files)
- [[Contracts/Stage 1/contracts_stage_1|contracts_stage_1.md]] — Master overview, architecture note, and C# mapping
- [[Contracts/Stage 1/events_schema|events_schema.md]] — `DomainEventEnvelope` JSON Schema (Draft 2020-12)
- [[Contracts/Stage 1/events|events.md]] — Catalog & payload schemas of all 17 canonical domain events, `InMemoryEventBus` semantics, and WinForms threading rules
- [[Contracts/Stage 1/examples|examples.md]] — 6 concrete request, response, validation error, and event payload examples
- [[Contracts/Stage 1/openapi|openapi.md]] — OpenAPI 3.0.3 service contract (16 paths, 22 operations, 14 schemas, 4 error responses) + C# `IService` mapping
- `openapi.yaml` — Machine-readable OpenAPI 3.0.3 specification synced 1-to-1 with [[Contracts/Stage 1/openapi|openapi.md]]
- [[Contracts/Stage 1/validation_requirements|validation_requirements.md]] — 7 entity field contracts, 5 business logic invariants, project status transition matrix, `fieldErrors[].rule` catalog, and 8 error codes
- [[Contracts/Stage 1/handoff|handoff.md]] — This handoff protocol, change-control rules, and exit gate checklist

## Role-by-Role Handoff Deliverables (3-Member Team)

| Role | Stage 1 Output (Must Complete Before Stage 2) | Receives at Handoff |
| :--- | :--- | :--- |
| **Reenznly — Project Lead, Frontend & Backend** | Approved wireframes & `CodeAnastasyaMinimal` UI token mapping ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) for all 5 modules (Dashboard, Clients, Projects, Invoices, Settings) with field names matching [[Contracts/Stage 1/validation_requirements\|validation_requirements.md]]; `MainShellForm` / `IEventBus` UI subscriptions; QuestPDF A4 layout & architecture oversight | Frozen C# `IService` signatures ([[Contracts/Stage 1/openapi\|openapi.md]]), 17 event types & payload schemas ([[Contracts/Stage 1/events\|events.md]]), and frozen error codes / `fieldErrors[].rule` catalog ([[Contracts/Stage 1/validation_requirements\|validation_requirements.md]]) |
| **Sam — Backend** | Frozen SQLite `Data/schema.sql` (`CREATE TABLE` DDL for `Microsoft.Data.Sqlite` + `PRAGMA user_version;`), C# `Models/` DTOs, `IService` interfaces, `IEventBus` (`InMemoryEventBus`) skeleton, `DatabaseInitializer`, and QuestPDF exporter / Inno Setup scaffolding | UI data-binding expectations, [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] monochrome badge/QuestPDF expectations, and QA validation test matrix |
| **Efren — Backend, QA & Documentation** | Merged Stage 1 contract pack under `Contracts/Stage 1/` and companion documentation under `Docs/` (PRD, TRD, SRS, ERD, Target User Persona, and validation test cases covering all 8 error codes, 5 invariants, and `fieldErrors[].rule` rules) in the unified `StudioBench` repository | Frozen error codes ([[Contracts/Stage 1/validation_requirements\|validation_requirements.md]]) and clean-PC installer test checklist (`StudioBench-Setup-v1.0.0.exe`) |

## Contract Change-Control Rules
- **No Silent Breaking Changes:** Renaming a DTO property, enum value, SQLite column, or event type after Stage 1 sign-off requires updating the contract files under `Contracts/Stage 1/` (and affected `Docs/` files) first and opening a tagged PR in the unified `StudioBench` repository (`https://github.com/rnznly/StudioBench`).
- **Minor Bumps (`1.1.0`):** Additive changes only (new optional fields or new event types) that do not break existing WinForms bindings.
- **Major Bumps (`2.0.0`):** Breaking changes require sign-off from all 3 team members (`Reenznly`, `Sam`, and `Efren`) and a matching SQLite `Data/schema.sql` / `PRAGMA user_version;` migration step in `DatabaseInitializer`.

## Stage 1 Exit Gate Checklist
- [ ] Project name locked (`StudioBench`) and unified repository (`StudioBench` at `https://github.com/rnznly/StudioBench`, containing `Docs/`, `Contracts/`, `src/StudioBench/`, `tests/StudioBench.Tests/`, and `installer/`) initialized
- [ ] All 7 entity schemas, `isOverdue` logic, project status transition matrix, `fieldErrors[].rule` catalog, and 8 error codes in [[Contracts/Stage 1/validation_requirements|validation_requirements.md]] approved
- [ ] Event envelope ([[Contracts/Stage 1/events_schema|events_schema.md]]), all 17 domain event payload schemas, and `InMemoryEventBus` semantics ([[Contracts/Stage 1/events|events.md]]) approved for `IEventBus`
- [ ] All 16 paths, 22 operations, 14 schemas, and 4 error responses in [[Contracts/Stage 1/openapi|openapi.md]] and `openapi.yaml` (`1.0.2-stage1`) validated with zero broken `$ref` links and 1-to-1 parity
- [ ] First-launch `%LocalAppData%\StudioBench\studio.db` auto-initialization (`Microsoft.Data.Sqlite` + `Data/schema.sql` + `PRAGMA user_version;`) and [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]] UI/QuestPDF alignment verified
- [ ] Sign-off completed:
  - Project Lead, Frontend & Backend: `Reenznly` (Pending)
  - Backend: `Sam` (Pending)
  - Backend, QA & Documentation: `Efren` (Pending)

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Peer Stage 1:** [[Contracts/Stage 1/contracts_stage_1|contracts_stage_1.md]], [[Contracts/Stage 1/openapi|openapi.md]], [[Contracts/Stage 1/events|events.md]], [[Contracts/Stage 1/events_schema|events_schema.md]], [[Contracts/Stage 1/validation_requirements|validation_requirements.md]], [[Contracts/Stage 1/examples|examples.md]]
- **Upstream Docs:** [[Docs/implementation_plan|implementation_plan.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Downstream Stage 2:** [[Contracts/Stage 2/handoff_stage_2|handoff_stage_2.md]]
- **Original Archive:** [[Original/Contracts/Stage 1/handoff|Original Pre-Reconciliation Snapshot]]
