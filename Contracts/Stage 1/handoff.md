# Stage 1 → Stage 2 Handoff Protocol (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE1-HANDOFF` |
| **Contract Version** | `1.0.3-stage1` |
| **Working Project** | `StudioBench` |
| **Repository** | `StudioBench` (`https://github.com/rnznly/StudioBench` — unified repository containing `Docs/`, `Contracts/`, `src/StudioBench/`, `tests/StudioBench.Tests/`, and `installer/`) |
| **Team Roster** | `Reenznly` ([`@rnznly`](https://github.com/rnznly) — Project Lead, Frontend & Backend), `Sam Hambunan` ([`@SamHambunan`](https://github.com/SamHambunan) — Backend), `Efren Pongase` ([`@tuboa2`](https://github.com/tuboa2) — Backend, QA & Documentation) |
| **Status** | Ready for Sign-Off (Pending Gate A & Gate B) |

## Stage 1 Contract Pack (8 Files)
- [[Contracts/Stage 1/contracts_stage_1|contracts_stage_1.md]] — Master overview, architecture note, and C# mapping
- [[Contracts/Stage 1/events_schema|events_schema.md]] — `DomainEventEnvelope` JSON Schema (Draft 2020-12, 21 events, nullable `correlationId`)
- [[Contracts/Stage 1/events|events.md]] — Catalog & payload schemas of all 21 canonical domain events, `InMemoryEventBus` semantics, and WinForms threading rules
- [[Contracts/Stage 1/examples|examples.md]] — Concrete request, response, validation error, and event payload examples
- [[Contracts/Stage 1/openapi|openapi.md]] — OpenAPI 3.0.3 service contract (18 paths, 24 operations, 16 schemas, 4 error responses) + C# `IService` mapping
- `openapi.yaml` — Machine-readable OpenAPI 3.0.3 specification synced 1-to-1 with [[Contracts/Stage 1/openapi|openapi.md]] (`1.0.3-stage1`)
- [[Contracts/Stage 1/validation_requirements|validation_requirements.md]] — 7 core entity field contracts (8 SQLite tables + 7 indexes), 5 business logic invariants, project status transition matrix, `fieldErrors[].rule` catalog, and 8 error codes
- [[Contracts/Stage 1/handoff|handoff.md]] — This handoff protocol, change-control rules, Gate A (Contract Freeze), and Gate B (Stage 1 Implementation Exit)

## Role-by-Role Handoff Deliverables (3-Member Team)

| Role | Gate A: Phase 1 Contract Freeze Ownership | Gate B: Stage 1 Implementation Output (P2A / P2B / P2C / Phase 3) | Receives at Handoff |
| :--- | :--- | :--- | :--- |
| **Reenznly (`@rnznly`) — Project Lead, Frontend & Backend** | Approved wireframes & `CodeAnastasyaMinimal` UI token mapping ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) for all 5 modules (Dashboard, Clients, Projects, Invoices, Settings) aligned with [[Contracts/Stage 1/validation_requirements\|validation_requirements.md]] & [[Contracts/Stage 1/contracts_stage_1\|contracts_stage_1.md]] | WinForms `MainShellForm` / `IEventBus` UI subscriptions, P2B services (`StudioService`, `ClientService`, `DashboardService`), P2C views, and QuestPDF A4 invoice layout | Frozen C# `IService` signatures ([[Contracts/Stage 1/openapi\|openapi.md]]), 21 event types & payload schemas ([[Contracts/Stage 1/events\|events.md]]), and frozen error codes / `fieldErrors[].rule` catalog ([[Contracts/Stage 1/validation_requirements\|validation_requirements.md]]) |
| **Sam Hambunan (`@SamHambunan`) — Backend** | Canonical SQLite DDL spec ([[Docs/database_schema\|database_schema.md]], 8 tables + 7 indexes), OpenAPI 3.0.3 contracts ([[Contracts/Stage 1/openapi\|openapi.md]], `openapi.yaml`), and `DomainEventEnvelope` schema ([[Contracts/Stage 1/events_schema\|events_schema.md]]) | Frozen C# `Models/` & `Contracts/` interfaces (P2A), SQLite `Data/schema.sql` (`PRAGMA user_version` kept outside SQL script), `SqliteConnectionFactory`, `DatabaseInitializer`, and repositories (P2B & Phase 3) | UI data-binding expectations, [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] monochrome badge/QuestPDF expectations, and QA validation test matrix |
| **Efren Pongase (`@tuboa2`) — Backend, QA & Documentation** | Reconciled Stage 1 examples & validation specs ([[Contracts/Stage 1/examples\|examples.md]], [[Contracts/Stage 1/validation_requirements\|validation_requirements.md]]) plus core `Docs/` specifications (PRD, TRD, SRS, ERD) in the unified `StudioBench` repository | Phase 2 QA verification (`P2D`), Stage 1 unit/integration test matrix covering all 8 error codes, 5 invariants, `fieldErrors[].rule` rules, and user/ops documentation | Frozen error codes ([[Contracts/Stage 1/validation_requirements\|validation_requirements.md]]) and buildable `.NET 8` solution under `StudioBench.sln` (installer verification moves to Phase 4) |

## Contract Change-Control Rules & PR Policy
- **Unified Repo PR Policy:** All changes to `Contracts/Stage 1/*`, `Docs/`, `src/StudioBench/`, or `tests/StudioBench.Tests/` land via Pull Requests targeting `main` in the unified `StudioBench` repository (`https://github.com/rnznly/StudioBench`) with `.github/workflows/ci.yml` passing (`dotnet build` with `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` and `dotnet test`). Direct pushes to protected `main` are disallowed.
- **No Silent Breaking Changes:** Renaming a DTO property, enum value, SQLite column, or event type after Gate A sign-off requires updating the contract files under `Contracts/Stage 1/` (and affected `Docs/` files) first and referencing the PR in the unified `StudioBench` repository.
- **Minor Bumps (`1.x`):** Additive changes only (new optional fields or new event types) that do not break existing WinForms bindings.
- **Major Bumps (`2.0`):** Breaking changes require sign-off from all 3 team members (`Reenznly` `@rnznly`, `Sam Hambunan` `@SamHambunan`, and `Efren Pongase` `@tuboa2`) and a forward SQLite migration step in `DatabaseInitializer`.

## Gate A — Phase 1 Contract Freeze Checklist (Blocks Coding Start)
- [ ] Project name locked (`StudioBench`) and unified repository (`https://github.com/rnznly/StudioBench`, containing `Docs/`, `Contracts/`, `src/StudioBench/`, `tests/StudioBench.Tests/`, and `installer/`) configured with PR checks
- [ ] Canonical SQLite DDL (`8` tables, `7` indexes, C# `decimal`-only arithmetic, programmatic `PRAGMA user_version`) approved in [[Docs/database_schema|database_schema.md]]
- [ ] All `7` core entity schemas, `isOverdue` logic, `Client.activeProjectsCount`, `Invoice.currencySymbol`, project status transition matrix, `fieldErrors[].rule` catalog, and `8` error codes in [[Contracts/Stage 1/validation_requirements|validation_requirements.md]] approved
- [ ] Event envelope ([[Contracts/Stage 1/events_schema|events_schema.md]]), all `21` domain event payload schemas, and `InMemoryEventBus` semantics ([[Contracts/Stage 1/events|events.md]]) approved for `IEventBus`
- [ ] All `18` paths, `24` operations, `16` schemas, and `4` error responses in [[Contracts/Stage 1/openapi|openapi.md]] and `openapi.yaml` (`1.0.3-stage1`) validated with zero broken `$ref` links and 1-to-1 parity
- [ ] Gate A Contract Freeze sign-off completed:
  - Project Lead, Frontend & Backend: `Reenznly` (`@rnznly`) — (Pending)
  - Backend: `Sam Hambunan` (`@SamHambunan`) — (Pending)
  - Backend, QA & Documentation: `Efren Pongase` (`@tuboa2`) — (Pending)

## Gate B — Stage 1 Implementation Exit Gate Checklist (P2A / P2B / P2C / Phase 3)
- [x] Frozen P2A solution (`StudioBench.sln`, `Models/`, `Contracts/`) reconciled to `1.0.3-stage1` and passing `dotnet build` / `dotnet test`
- [x] Embedded SQLite `Data/schema.sql` (`8` tables + `7` indexes, without `PRAGMA user_version`) and first-launch `%LocalAppData%\StudioBench\studio.db` initialization (`DatabaseInitializer.Initialize()` setting `PRAGMA user_version = 1` + `'001_InitialSchema'`) verified
- [x] Stage 1 services (`IDashboardService`, `IStudioService`, `IClientService`, `IProjectService`, `IInvoiceService`, `IPdfExportService`), WinForms UI views ([[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]), and QuestPDF A4 exports verified across unit and integration tests (`Phase3QaAuditTests.cs` & [[Docs/testing-and-qa-stage-2|testing-and-qa-stage-2.md]])
- [ ] Gate B Stage 1 Implementation sign-off completed *(QA verified by `@tuboa2` in `P3C`; PR review pending)*:
  - Project Lead, Frontend & Backend: `Reenznly` (`@rnznly`) — (Pending PR Review)
  - Backend: `Sam Hambunan` (`@SamHambunan`) — (Pending PR Review)
  - Backend, QA & Documentation: `Efren Pongase` (`@tuboa2`) — Verified via `P3C` (`feat/p3c-phase3-qa`)

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Peer Stage 1:** [[Contracts/Stage 1/contracts_stage_1|contracts_stage_1.md]], [[Contracts/Stage 1/openapi|openapi.md]], [[Contracts/Stage 1/events|events.md]], [[Contracts/Stage 1/events_schema|events_schema.md]], [[Contracts/Stage 1/validation_requirements|validation_requirements.md]], [[Contracts/Stage 1/examples|examples.md]]
- **Upstream Docs:** [[Docs/implementation_plan|implementation_plan.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Downstream Stage 2:** [[Contracts/Stage 2/handoff_stage_2|handoff_stage_2.md]]
- **Original Archive:** [[Original/Contracts/Stage 1/handoff|Original Pre-Reconciliation Snapshot]]
