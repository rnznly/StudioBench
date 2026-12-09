# Stage 4 Final Defense & Maintenance Handoff Protocol (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE4-HANDOFF` |
| **Contract Version** | `1.0.3-stage4` |
| **Extends** | `STAGE3-HANDOFF` (`1.0.3-stage3`) |
| **Working Project & Repository** | `StudioBench` (`https://github.com/rnznly/StudioBench` — unified repository with `Docs/`, `Contracts/`, `src/StudioBench/`, `tests/StudioBench.Tests/`, `installer/`, and GitHub Releases; protected `main` via reviewed PRs) |
| **UI & Print Design Spec** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] (adapted from `https://github.com/bryllim/bryl-minimal-design`) |
| **Status** | Ready for Phase 1 Contract Freeze (Gate A) — Phase 4 Release Exit Gate Pending |

## Stage 4 Contract Markdown Pack (8 Files — `1.0.3-stage4`)
- [[Contracts/Stage 4/contracts_stage_4|contracts_stage_4.md]] — Master Stage 4 overview, delta summary, unified `ExportResult` / `UpdateStudioProfileRequest` / `ClearDemoResult` notes, and C# service mapping
- [[Contracts/Stage 4/events_schema_stage_4|events_schema_stage_4.md]] — `DomainEventEnvelope` JSON Schema (Draft 2020-12) with 32-event enum (`schemaVersion: "4.0"`), nullable `correlationId`, and source/payload coupling rules
- [[Contracts/Stage 4/events_stage_4|events_stage_4.md]] — Catalog of all 32 Stage 4 domain, operational & maintenance events, explicit payload schemas, `LastOverdueAlertDate` deduplication, and `IEventBus` (`InMemoryEventBus`) semantics
- [[Contracts/Stage 4/examples_stage_4|examples_stage_4.md]] — 9 numbered Stage 4 JSON request, response, error, and event examples (`GET /system/migrations`, `SeedDemoResult`, `ClearDemoResult`, `ReleaseManifest`, `ExportResult`, `409`/`500` errors, `system.migration.*`, `system.demo_data.*`)
- [[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]] — Canonical Stage 4 OpenAPI 3.0.3 service contract (`31` paths, `41` operations, `29` component schemas)
- [[Contracts/Stage 4/validation_requirements_stage_4|validation_requirements_stage_4.md]] — Stage 1–4 validation rules, migration/seeding/clearing/restore invariants, and all 14 error codes
- [[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]] — 33 boundary-value & edge-case tests (`29` core + `4` variant cases) across all Stage 1–4 contracts
- [[Contracts/Stage 4/handoff_stage_4|handoff_stage_4.md]] — This two-gate Phase 1 Contract Freeze & Phase 4 Release Sign-Off Protocol

## Role-by-Role Final Defense Ownership (3-Member Team)

| Team Role & Member | Stage 4 Final Responsibility | Defense Presentation Ownership |
| :--- | :--- | :--- |
| **Project Lead, Frontend & Backend — `Reenznly` (`@rnznly`)** | Final UI polish following [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] (WCAG AA monochrome Light/Dark palette, 4 bundled fonts, `1280×720`–`1920×1080` DPI-aware scaling, `2px` `! OVERDUE` / `! LIMIT EXCEEDED` badges, QuestPDF A4 invoice styling, `IEventBus` UI subscriptions), demo data seed/clear rehearsal, release coordination, and PR review on protected `main` | Live UI walkthrough (Studio Settings, Clients, Projects/Revisions, Invoices/PDF, Dashboard) & Track B Target Persona / Problem Statement |
| **Backend — `Sam Hambunan` (`@SamHambunan`)** | Verify `v1.0.0` GitHub Release (`StudioBench-Setup-v1.0.0.exe`), `.sha256` digest & install-time `release-manifest.json`, clean-PC zero-setup install + reinstall-over-populated-data upgrade QA (`CloseApplications=yes`), `DatabaseInitializer` / `Data/schema.sql` (`8` tables, `'001_InitialSchema'`) / `DemoSeedService` (`SeedDemoWorkspace`, `ClearDemoWorkspace`) / strict C# `decimal` math / `.bak` restore rollback / `MigrationService` | Architecture (`Microsoft.Data.Sqlite` + `Data/schema.sql` + `PRAGMA user_version`), SQLite zero-setup demo, Inno Setup installer & GitHub Releases walkthrough |
| **Backend, QA & Documentation — `Efren Pongase` (`@tuboa2`)** | Backend support, execute all 33 boundary tests (`29` core + `4` variants, [[Contracts/Stage 4/boundary_tests_stage_4\|boundary_tests_stage_4.md]]), maintain Stage 1–4 contract packs, existing `Docs/` specs ([[Docs/prd\|prd.md]], [[Docs/trd\|trd.md]], [[Docs/database_schema\|database_schema.md]], [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]), and synthesize Phase 4 defense deliverables (`01-SRS/`, `02-Persona-and-Problem/`, `03-Diagrams/`, `04-Wireframes/`, `05-User-Manual/`) from `Docs/` + `Contracts/` | QA/33-test boundary matrix results & `Docs/` + `Contracts/` documentation tour |

## Two-Gate Sign-Off Protocol

### Gate A — Phase 1 Contract Freeze Sign-Off (Spec Readiness — Target First)
- [ ] `(Pending)` All `31` paths, `41` operations, and `29` schemas in [[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]] (`1.0.3-stage4`) verified with zero broken `$ref` links
- [ ] `(Pending)` All `32` events in [[Contracts/Stage 4/events_stage_4|events_stage_4.md]] match [[Contracts/Stage 4/events_schema_stage_4|events_schema_stage_4.md]] (`schemaVersion: "4.0"`, nullable `correlationId`, source/payload coupling)
- [ ] `(Pending)` All `14` error codes (`ERR_MIGRATION_FAILED`, `ERR_WORKSPACE_NOT_EMPTY`, `[Reserved]` `ERR_ENTITY_INUSE`) and invariants in [[Contracts/Stage 4/validation_requirements_stage_4|validation_requirements_stage_4.md]] verified
- [ ] `(Pending)` Unified `StudioBench` repository (`https://github.com/rnznly/StudioBench`), evaluator sign-off in [[Docs/mvp_delivery_scope|mvp_delivery_scope.md]] (recording single unified vs. two-repo rubric approval), protected-`main` PR policy, Obsidian wikilinks, and [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]] alignment verified
- [ ] `(Pending)` **Phase 1 Contract Freeze Sign-Off:** `Reenznly` (`@rnznly`) · `Sam Hambunan` (`@SamHambunan`) · `Efren Pongase` (`@tuboa2`)

### Gate B — Phase 4 Implementation & Release Exit Gate (Build, QA & Packaging Readiness — Pending)
- [ ] `(Pending)` All `33` boundary tests (`29` core + `4` variant cases) in [[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]] executed and marked PASS (`dotnet test StudioBench.sln -c Release`, `0` warnings under `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`)
- [ ] `(Pending)` Clean-PC install test and reinstall-over-populated-data upgrade QA (`CloseApplications=yes`) passed; `v1.0.0` `StudioBench-Setup-v1.0.0.exe`, `.sha256`, and install-time `release-manifest.json` verified under GitHub Releases
- [ ] `(Pending)` `Docs/` companion defense runbooks (`01-SRS/`, `02-Persona-and-Problem/`, `03-Diagrams/`, `04-Wireframes/`, `05-User-Manual/`), `ClearDemoWorkspace()` / `SeedDemoWorkspace()` demo rehearsal, and `README.md` release links verified
- [ ] `(Pending)` **Final Defense Exit Gate Sign-Off:** `Reenznly` (`@rnznly`) · `Sam Hambunan` (`@SamHambunan`) · `Efren Pongase` (`@tuboa2`)

## Related Documents
- [[Docs/05-User-Manual/user-manual|User manual]] and [[Docs/user-manual-stage-3|App usage and RC walkthrough]]
- [[Docs/packaging-and-installer-stage-3|Packaging and installation]] and [[Docs/release-and-deployment-stage-3|Release and deployment]]
- [v1.0.0 release destination](https://github.com/rnznly/StudioBench/releases/tag/v1.0.0)
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream Stage 3:** [[Contracts/Stage 3/handoff_stage_3|handoff_stage_3.md]]
- **Peer Stage 4:** [[Contracts/Stage 4/contracts_stage_4|contracts_stage_4.md]], [[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]], [[Contracts/Stage 4/events_stage_4|events_stage_4.md]], [[Contracts/Stage 4/events_schema_stage_4|events_schema_stage_4.md]], [[Contracts/Stage 4/validation_requirements_stage_4|validation_requirements_stage_4.md]], [[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]], [[Contracts/Stage 4/examples_stage_4|examples_stage_4.md]]
- **Docs:** [[Docs/prd|prd.md]], [[Docs/trd|trd.md]], [[Docs/database_schema|database_schema.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Original Archive:** [[Original/Contracts/Stage 4/handoff_stage_4|Original Pre-Reconciliation Snapshot]]

