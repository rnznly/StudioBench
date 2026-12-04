# Stage 4 Contracts Overview — Maintenance, Migrations & Defense Readiness (Ready for Sign-Off — Pending Exit Gate)

## Contract Metadata

| Field | Value |
| :--- | :--- |
| **Document ID** | `CONTRACTS-STAGE-4` |
| **Contract Version** | `1.0.3-stage4` |
| **Extends** | `CONTRACTS-STAGE-3` (`1.0.3-stage3`) |
| **Working Project** | `StudioBench` (Track B — .NET 8 Windows Forms + Embedded `Microsoft.Data.Sqlite`) |
| **Repository** | `StudioBench` (`https://github.com/rnznly/StudioBench` — unified repository with `Docs/`, `Contracts/`, `src/StudioBench/`, `tests/StudioBench.Tests/`, `installer/`, and GitHub Releases) |
| **Team Roster** | `Reenznly` (`@rnznly`, `https://github.com/rnznly` — Project Lead, Frontend & Backend), `Sam Hambunan` (`@SamHambunan`, `https://github.com/SamHambunan` — Backend), `Efren Pongase` (`@tuboa2`, `https://github.com/tuboa2` — Backend, QA & Documentation) |
| **UI & Print Design Spec** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] (adapted from `https://github.com/bryllim/bryl-minimal-design`) |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

## Purpose & Stage 4 Delta Over Stage 3

Stage 4 extends the Stage 3 contracts (`26` paths, `36` operations, `23` schemas, `28` events, `12` error codes) with **post-release maintainability, safe raw `Microsoft.Data.Sqlite` schema migrations (`Data/schema.sql`, `PRAGMA user_version;`, and `SchemaMigrations` — zero EF Core), defense demo seeding & safe workspace clearing, install-time release manifest verification, carried-forward Stage 1–3 contract reconciliations, and boundary-value test coverage**:
- **+5 Stage 4 Operations (`31` Paths / `41` Total Operations / `29` Schemas in [[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]]):** Schema migration history (`GET /system/migrations`), transactional migration runner (`POST /system/migrations/apply`), safe defense demo seeding (`POST /system/demo-data/seed`), isolated demo workspace clearing (`POST /system/demo-data/clear` returning `ClearDemoResult` while preserving `SchemaMigrations` & `StudioProfile (Id = 1)`), and install-time release manifest lookup (`GET /system/release/manifest`).
- **Stage 1–4 Unified Response Schemas & Carried-Forward Reconciliations:** `ExportResult` (`outputPath`, `bytesWritten`, `rowCount`) is unified across Stages 1–4 for `POST /studio/backup` (`exportDatabaseBackup`), `POST /invoices/{invoiceId}/export-pdf` (`exportInvoicePdf`), `POST /reports/revenue/export-csv` (`exportRevenueCsv`), and `POST /system/diagnostics/export` (`exportDiagnosticsBundle`). Stage 4 also carries forward all Stage 1–3 reconciliations: `UpdateStudioProfileRequest` (strict `2..100` on `PUT`) vs `StudioProfile` (`id` `readOnly`, `ownerName minLength: 0`, `isConfigured` `readOnly`), `POST /clients/{clientId}/unarchive` (`unarchiveClient`), `PUT /invoices/{invoiceId}` (`updateDraftInvoice`, Draft-only & `Client.isArchived == false`), `IInvoiceService.RefreshOverdueStatuses()`, `Client.activeProjectsCount`, `Invoice.currencySymbol`, strict C# `decimal` (`MidpointRounding.AwayFromZero`) arithmetic, `multipleOf: 0.01`, `RecordPaymentRequest.amountPaid` max `99999999999.99`, `'409'` on `createInvoice`, `ERR_ENTITY_INUSE` (`[Reserved — SQLite ON DELETE RESTRICT safety guard]`), `tableCount: 8` (`7` core + `SchemaMigrations`, baseline `'001_InitialSchema'`), ECMA-262 case-insensitive file regexes, `Draft` + `Void` exclusion & `issueDate` cohort on `ClientFinancialSummary` / `exportRevenueCsv`, `IReportExportService` naming, and full backup/restore integrity + `.bak` rollback checks.
- **+4 Stage 4 Events (`32` Total in [[Contracts/Stage 4/events_stage_4|events_stage_4.md]]):** `system.migration.applied`, `system.migration.failed`, `system.demo_data.seeded`, and `system.demo_data.cleared`, backed by explicit payload schemas for all 32 events and `IEventBus` (`InMemoryEventBus`) bus semantics.
- **+2 Stage 4 Error Codes (`14` Total in [[Contracts/Stage 4/validation_requirements_stage_4|validation_requirements_stage_4.md]]):** `ERR_MIGRATION_FAILED` and `ERR_WORKSPACE_NOT_EMPTY`.
- **`33` Boundary Tests (`29` Core + `4` Required Variant Cases in [[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]]):** Explicit lower/upper bound, integer-cent round-trip, regex, date-edge, concurrency lock/barrier race, restore index/recovery, overdue deduplication, unconfigured profile/currency lock, issued-presentation immutability, atomic PDF/CSV placement, workspace-clear preservation, and OWASP CSV formula-injection test cases.

## Stage 4 Contract Markdown Files (8 Files — Ready for Sign-Off)

| File | Scope | Primary Owner |
| :--- | :--- | :--- |
| [[Contracts/Stage 4/contracts_stage_4\|contracts_stage_4.md]] | Master Stage 4 overview, delta summary, unified schema notes, and C# service mapping | `Reenznly` (`@rnznly` — Project Lead, Frontend & Backend) |
| [[Contracts/Stage 4/events_schema_stage_4\|events_schema_stage_4.md]] | `DomainEventEnvelope` JSON Schema (Draft 2020-12) with 32-event enum (`schemaVersion: "4.0"`), nullable `correlationId`, and source/payload coupling rules | `Sam Hambunan` (`@SamHambunan` — Backend) |
| [[Contracts/Stage 4/events_stage_4\|events_stage_4.md]] | Catalog of all 32 Stage 4 domain, operational & maintenance events, explicit payload schemas, `LastOverdueAlertDate` dedup, and `IEventBus` semantics | `Reenznly` (`@rnznly`), `Sam Hambunan` (`@SamHambunan`) & `Efren Pongase` (`@tuboa2`) |
| [[Contracts/Stage 4/examples_stage_4\|examples_stage_4.md]] | Concrete Stage 4 JSON examples (`9` numbered sections covering `GET /system/migrations`, `SeedDemoResult`, `ClearDemoResult`, `ExportResult`, `ReleaseManifest`, `409`/`500` errors, `system.migration.*`, and `system.demo_data.*`) | `Efren Pongase` (`@tuboa2` — Backend, QA & Documentation) & `Reenznly` (`@rnznly`) |
| [[Contracts/Stage 4/handoff_stage_4\|handoff_stage_4.md]] | Phase 1 Contract Freeze (Gate A) vs Phase 4 Implementation & Release Exit Gate (Gate B) Sign-Off Protocol | `Reenznly` (`@rnznly`), `Sam Hambunan` (`@SamHambunan`) & `Efren Pongase` (`@tuboa2`) |
| [[Contracts/Stage 4/openapi_stage_4\|openapi_stage_4.md]] | Canonical Stage 4 OpenAPI 3.0.3 specification (`1.0.3-stage4`, `31` paths, `41` operations, `29` schemas) | `Sam Hambunan` (`@SamHambunan` — Backend) |
| [[Contracts/Stage 4/validation_requirements_stage_4\|validation_requirements_stage_4.md]] | Stage 1–4 validation rules, migration/seeding/clearing/restore invariants, and all 14 error codes | `Sam Hambunan` (`@SamHambunan`) & `Efren Pongase` (`@tuboa2`) |
| [[Contracts/Stage 4/boundary_tests_stage_4\|boundary_tests_stage_4.md]] | 33 boundary-value & edge-case tests (`29` core + `4` variants) across all Stage 1–4 contracts | `Efren Pongase` (`@tuboa2` — Backend, QA & Documentation) |

## OpenAPI-to-C# WinForms Mapping (Stage 4 Complete)

| OpenAPI Tag | C# Service Interface | Backing Component |
| :--- | :--- | :--- |
| `System` (Migrations) | `IMigrationService` | `DatabaseInitializer`, `MigrationService` (`SchemaMigrationRunner`), `SchemaMigrations` table (`PRAGMA user_version`, baseline `'001_InitialSchema'`) |
| `System` (Demo / Release) | `IDemoSeedService` (`SeedDemoWorkspace`, `ClearDemoWorkspace`), `IReleaseManifestService` | `DemoSeedService`, `Microsoft.Data.Sqlite` Repositories, Inno Setup install-time `release-manifest.json` |
| `System` (Health / Diagnostics) | `IDatabaseHealthService`, `IAppDiagnosticsService` | `DatabaseInitializer`, `AppLogger` (redacts `%USERPROFILE%` / `%LocalAppData%` username segments) |
| `Reports` / `Dashboard` / `Studio` / `Clients` / `Projects` / `Invoices` | `IReportExportService`, `IDashboardService`, `IStudioService` (`UpdateProfile(UpdateStudioProfileRequest)`), `IClientService` (+`UnarchiveClient`), `IProjectService`, `IInvoiceService` (+`UpdateDraftInvoice`, `RefreshOverdueStatuses`), `IPdfExportService` | `Microsoft.Data.Sqlite` Repositories, strict C# `decimal` (`MidpointRounding.AwayFromZero`), `InMemoryEventBus`, QuestPDF ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]), RFC 4180 / OWASP CSV Writer |

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream Stage 3:** [[Contracts/Stage 3/contracts_stage_3|contracts_stage_3.md]]
- **Peer Stage 4:** [[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]], [[Contracts/Stage 4/events_stage_4|events_stage_4.md]], [[Contracts/Stage 4/events_schema_stage_4|events_schema_stage_4.md]], [[Contracts/Stage 4/validation_requirements_stage_4|validation_requirements_stage_4.md]], [[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]], [[Contracts/Stage 4/examples_stage_4|examples_stage_4.md]], [[Contracts/Stage 4/handoff_stage_4|handoff_stage_4.md]]
- **Docs:** [[Docs/prd|prd.md]], [[Docs/trd|trd.md]], [[Docs/database_schema|database_schema.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Original Archive:** [[Original/Contracts/Stage 4/contracts_stage_4|Original Pre-Reconciliation Snapshot]]

