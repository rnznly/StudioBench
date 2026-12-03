# Stage 4 Final Defense & Maintenance Handoff Protocol (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE4-HANDOFF` |
| **Contract Version** | `1.0.2-stage4` |
| **Extends** | `STAGE3-HANDOFF` (`1.0.2-stage3`) |
| **Working Project & Repository** | `StudioBench` (`https://github.com/rnznly/StudioBench` — unified repository with `Docs/`, `Contracts/`, `src/StudioBench/`, `tests/StudioBench.Tests/`, `installer/`, and GitHub Releases) |
| **UI & Print Design Spec** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] (adapted from `https://github.com/bryllim/bryl-minimal-design`) |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

## Stage 4 Contract Markdown Pack (8 Files — Ready for Sign-Off)
- [[Contracts/Stage 4/contracts_stage_4|contracts_stage_4.md]] — Master Stage 4 overview, delta summary, `ExportResult` upgrade note, and C# service mapping
- [[Contracts/Stage 4/events_schema_stage_4|events_schema_stage_4.md]] — `DomainEventEnvelope` JSON Schema (Draft 2020-12) with 27-event enum (`schemaVersion: "4.0"`)
- [[Contracts/Stage 4/events_stage_4|events_stage_4.md]] — Catalog of all 27 Stage 4 domain, operational & maintenance events, explicit payload schemas, and `IEventBus` (`InMemoryEventBus`) semantics
- [[Contracts/Stage 4/examples_stage_4|examples_stage_4.md]] — 6 concrete Stage 4 JSON request, response, error, and event examples
- [[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]] — Canonical Stage 4 OpenAPI 3.0.3 service contract (`38` operations)
- [[Contracts/Stage 4/validation_requirements_stage_4|validation_requirements_stage_4.md]] — Stage 1–4 validation rules, migration/seeding invariants, and all 14 error codes
- [[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]] — 24 boundary-value & edge-case tests across all Stage 1–4 contracts
- [[Contracts/Stage 4/handoff_stage_4|handoff_stage_4.md]] — This final defense & post-release maintenance sign-off protocol

## Role-by-Role Final Defense Ownership (3-Member Team)

| Team Role & Member | Stage 4 Final Responsibility | Defense Presentation Ownership |
| :--- | :--- | :--- |
| **Project Lead, Frontend & Backend — `Reenznly`** | Final UI polish following [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] (monochrome Light/Dark palette, 4 bundled fonts, `1280x720`–`1920x1080` scaling, QuestPDF A4 invoice styling, `IEventBus` UI subscriptions), demo data seeding test, release packaging coordination | Live UI walkthrough (Studio Settings, Clients, Projects/Revisions, Invoices/PDF, Dashboard) & Track B Target Persona / Problem Statement |
| **Backend — `Sam`** | Verify `v1.0.0` GitHub Release (`StudioBench-Setup-v1.0.0.exe`), SHA-256 checksum, clean-PC zero-setup install (`%LocalAppData%\StudioBench\studio.db`), `DatabaseInitializer` / `Data/schema.sql` / `SchemaMigrations` / QuestPDF exporter, and `MigrationService` (`SchemaMigrationRunner`) rollback safety | Architecture (`Microsoft.Data.Sqlite` + `Data/schema.sql` + `PRAGMA user_version`), SQLite zero-setup demo, Inno Setup installer & GitHub Releases walkthrough |
| **Backend, QA & Documentation — `Efren`** | Backend support, execute all 24 boundary tests ([[Contracts/Stage 4/boundary_tests_stage_4\|boundary_tests_stage_4.md]]), maintain Stage 1–4 contract packs (`contracts_stage_*.md`, etc.), existing repository docs ([[Docs/prd\|prd.md]], [[Docs/trd\|trd.md]], [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]), and planned `Docs/` companion folders (`01-SRS/`, `02-Persona-and-Problem/`, `03-Diagrams/` ERD, `04-Wireframes/`, `05-User-Manual/`) in `StudioBench` | QA/boundary test results & `Docs/` + `Contracts/` documentation tour |

## Final Defense Exit Gate Checklist
- [ ] All 38 operations in [[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]] (`1.0.2-stage4`) verified with zero broken `$ref` links
- [ ] All 27 events in [[Contracts/Stage 4/events_stage_4|events_stage_4.md]] match [[Contracts/Stage 4/events_schema_stage_4|events_schema_stage_4.md]] (`schemaVersion: "4.0"`)
- [ ] All 14 error codes in [[Contracts/Stage 4/validation_requirements_stage_4|validation_requirements_stage_4.md]] verified (including `ERR_MIGRATION_FAILED` and `ERR_WORKSPACE_NOT_EMPTY`)
- [ ] All 24 boundary tests in [[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]] executed and marked PASS
- [ ] Clean-PC installer test passed and `v1.0.0` `StudioBench-Setup-v1.0.0.exe` published under GitHub Releases in the unified `StudioBench` repository
- [ ] Unified `StudioBench` repository (`https://github.com/rnznly/StudioBench`) verified accessible with `Docs/` and `Contracts/` folders, updated `README.md` links, and [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]] references
- [ ] Final Team Sign-Off:
  - Project Lead, Frontend & Backend: `Reenznly`
  - Backend: `Sam`
  - Backend, QA & Documentation: `Efren`

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream Stage 3:** [[Contracts/Stage 3/handoff_stage_3|handoff_stage_3.md]]
- **Peer Stage 4:** [[Contracts/Stage 4/contracts_stage_4|contracts_stage_4.md]], [[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]], [[Contracts/Stage 4/events_stage_4|events_stage_4.md]], [[Contracts/Stage 4/events_schema_stage_4|events_schema_stage_4.md]], [[Contracts/Stage 4/validation_requirements_stage_4|validation_requirements_stage_4.md]], [[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]], [[Contracts/Stage 4/examples_stage_4|examples_stage_4.md]]
- **Docs:** [[Docs/prd|prd.md]], [[Docs/trd|trd.md]], [[Docs/database_schema|database_schema.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Original Archive:** [[Original/Contracts/Stage 4/handoff_stage_4|Original Pre-Reconciliation Snapshot]]
