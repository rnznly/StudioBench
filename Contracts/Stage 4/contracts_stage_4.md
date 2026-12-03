# Stage 4 Contracts Overview — Maintenance, Migrations & Defense Readiness (Ready for Sign-Off — Pending Exit Gate)

## Contract Metadata

| Field | Value |
| :--- | :--- |
| **Document ID** | `CONTRACTS-STAGE-4` |
| **Contract Version** | `1.0.2-stage4` |
| **Extends** | `CONTRACTS-STAGE-3` (`1.0.2-stage3`) |
| **Working Project** | `StudioBench` (Track B — .NET 8 Windows Forms + Embedded `Microsoft.Data.Sqlite`) |
| **Repository** | `StudioBench` (`https://github.com/rnznly/StudioBench` — unified repository with `Docs/`, `Contracts/`, `src/StudioBench/`, `tests/StudioBench.Tests/`, `installer/`, and GitHub Releases) |
| **Team Roster** | `Reenznly` (Project Lead, Frontend & Backend), `Sam` (Backend), `Efren` (Backend, QA & Documentation) |
| **UI & Print Design Spec** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] (adapted from `https://github.com/bryllim/bryl-minimal-design`) |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

## Purpose & Stage 4 Delta Over Stage 3

Stage 4 extends the Stage 3 contracts (`34` operations, `24` events, `12` error codes) with **post-release maintainability, safe raw `Microsoft.Data.Sqlite` schema migrations (`Data/schema.sql`, `PRAGMA user_version;`, and `SchemaMigrations` — zero EF Core), defense demo seeding, release manifest verification, carried-forward Stage 1–3 contract reconciliations, and boundary-value test coverage**:
- **+4 Stage 4 Operations (`38` Total in [[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]]):** Schema migration history (`GET /system/migrations`), transactional migration runner (`POST /system/migrations/apply`), safe defense demo seeding (`POST /system/demo-data/seed`), and release manifest lookup (`GET /system/release/manifest`).
- **Stage 4 Response Schema Upgrade on Inherited Endpoints:** [[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]] upgrades `POST /studio/backup` (`exportDatabaseBackup`) and `POST /invoices/{invoiceId}/export-pdf` (`exportInvoicePdf`) from empty `200` responses in Stages 1–3 to `$ref: '#/components/schemas/ExportResult'` (`outputPath`, `bytesWritten`, `rowCount`). Stage 4 also carries forward all Stage 1–3 fixes (`Invoice.voidReason`, voiding `Overdue` invoices with zero payments, `>` post-increment revision limit trigger, CSV column order/date filter/OWASP formula neutralization, `422`/`409`/`503`/query status enums/`phone` regex, and `POST /system/first-launch/verify` returning `200` with `passed: false` on failed checks).
- **+3 Stage 4 Events (`27` Total in [[Contracts/Stage 4/events_stage_4|events_stage_4.md]]):** `system.migration.applied`, `system.migration.failed`, and `system.demo_data.seeded`, backed by explicit payload schemas for all 27 events and `IEventBus` (`InMemoryEventBus`) bus semantics.
- **+2 Stage 4 Error Codes (`14` Total in [[Contracts/Stage 4/validation_requirements_stage_4|validation_requirements_stage_4.md]]):** `ERR_MIGRATION_FAILED` and `ERR_WORKSPACE_NOT_EMPTY`.
- **+24 Boundary Tests ([[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]]):** Explicit lower/upper bound, regex, date-edge, rollback, and OWASP CSV formula-injection test cases.

## Stage 4 Contract Markdown Files (8 Files — Ready for Sign-Off)

| File | Scope | Primary Owner |
| :--- | :--- | :--- |
| [[Contracts/Stage 4/contracts_stage_4\|contracts_stage_4.md]] | Master Stage 4 overview, delta summary, response upgrade notes, and C# service mapping | `Reenznly` (Project Lead, Frontend & Backend) |
| [[Contracts/Stage 4/events_schema_stage_4\|events_schema_stage_4.md]] | `DomainEventEnvelope` JSON Schema (Draft 2020-12) with 27-event enum (`schemaVersion: "4.0"`) | `Sam` (Backend) |
| [[Contracts/Stage 4/events_stage_4\|events_stage_4.md]] | Catalog of all 27 Stage 4 domain, operational & maintenance events, explicit payload schemas, and `IEventBus` semantics | `Reenznly`, `Sam` & `Efren` |
| [[Contracts/Stage 4/examples_stage_4\|examples_stage_4.md]] | 6 concrete Stage 4 JSON request, response, error, and event examples | `Efren` (Backend, QA & Documentation) & `Reenznly` |
| [[Contracts/Stage 4/handoff_stage_4\|handoff_stage_4.md]] | Final Project Defense & Post-Release Maintenance Sign-Off Protocol | `Reenznly`, `Sam` & `Efren` |
| [[Contracts/Stage 4/openapi_stage_4\|openapi_stage_4.md]] | Canonical Stage 4 OpenAPI 3.0.3 specification (`1.0.2-stage4`, 38 operations) | `Sam` (Backend) |
| [[Contracts/Stage 4/validation_requirements_stage_4\|validation_requirements_stage_4.md]] | Stage 1–4 validation rules, migration/seeding invariants, and all 14 error codes | `Sam` & `Efren` |
| [[Contracts/Stage 4/boundary_tests_stage_4\|boundary_tests_stage_4.md]] | 24 boundary-value & edge-case tests across all Stage 1–4 contracts | `Efren` (Backend, QA & Documentation) |

## OpenAPI-to-C# WinForms Mapping (Stage 4 Complete)

| OpenAPI Tag | C# Service Interface | Backing Component |
| :--- | :--- | :--- |
| `System` (Migrations) | `IMigrationService` | `DatabaseInitializer`, `MigrationService` (`SchemaMigrationRunner`), `SchemaMigrations` table (`PRAGMA user_version`) |
| `System` (Demo / Release) | `IDemoSeedService`, `IReleaseManifestService` | `DemoSeedService`, `Microsoft.Data.Sqlite` Repositories, Embedded `release-manifest.json` |
| `System` (Health / Diagnostics) | `IDatabaseHealthService`, `IAppDiagnosticsService` | `DatabaseInitializer`, `AppLogger` |
| `Reports` / `Dashboard` / `Studio` / `Clients` / `Projects` / `Invoices` | `IReportExportService`, `IDashboardService`, `IStudioService`, `IClientService`, `IProjectService`, `IInvoiceService`, `IPdfExportService` | `Microsoft.Data.Sqlite` Repositories, `InMemoryEventBus`, QuestPDF ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]), RFC 4180 / OWASP CSV Writer |

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream Stage 3:** [[Contracts/Stage 3/contracts_stage_3|contracts_stage_3.md]]
- **Peer Stage 4:** [[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]], [[Contracts/Stage 4/events_stage_4|events_stage_4.md]], [[Contracts/Stage 4/events_schema_stage_4|events_schema_stage_4.md]], [[Contracts/Stage 4/validation_requirements_stage_4|validation_requirements_stage_4.md]], [[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]], [[Contracts/Stage 4/examples_stage_4|examples_stage_4.md]], [[Contracts/Stage 4/handoff_stage_4|handoff_stage_4.md]]
- **Docs:** [[Docs/prd|prd.md]], [[Docs/trd|trd.md]], [[Docs/database_schema|database_schema.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Original Archive:** [[Original/Contracts/Stage 4/contracts_stage_4|Original Pre-Reconciliation Snapshot]]
