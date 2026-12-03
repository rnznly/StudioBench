# Stage 4 Contracts Overview — Maintenance, Migrations & Defense Readiness (Finalized)

## Contract Metadata

| Field | Value |
| :--- | :--- |
| **Document ID** | `CONTRACTS-STAGE-4` |
| **Contract Version** | `1.0.2-stage4` |
| **Extends** | `CONTRACTS-STAGE-3` (`1.0.2-stage3`) |
| **Working Project** | `[ProjectName]` (Track B — .NET 8 Windows Forms + Embedded SQLite) |
| **Target Repositories** | `[ProjectName]-Docs` (canonical spec) & `[ProjectName]-App` (source + GitHub Releases) |
| **Status** | Finalized |

## Purpose & Stage 4 Delta Over Stage 3

Stage 4 extends the frozen Stage 3 contracts (`34` operations, `24` events, `12` error codes) with **post-release maintainability, safe SQLite schema migrations, defense demo seeding, release manifest verification, and boundary-value test coverage**:
- **+4 Stage 4 Operations (`38` Total in `openapi-stage-4.md`):** Schema migration history (`GET /system/migrations`), transactional migration runner (`POST /system/migrations/apply`), safe defense demo seeding (`POST /system/demo-data/seed`), and release manifest lookup (`GET /system/release/manifest`).
- **+3 Stage 4 Events (`27` Total in `events-stage-4.md`):** `system.migration.applied`, `system.migration.failed`, and `system.demo_data.seeded`.
- **+2 Stage 4 Error Codes (`14` Total in `validation-requirements-stage-4.md`):** `ERR_MIGRATION_FAILED` and `ERR_WORKSPACE_NOT_EMPTY`.
- **+24 Boundary Tests (`boundary-tests-stage-4.md`):** Explicit lower/upper bound, regex, date-edge, rollback, and CSV formula-injection test cases.

## Finalized Stage 4 Contract Markdown Files (8 Files)

| File | Scope | Primary Owner |
| :--- | :--- | :--- |
| `contracts-stage-4.md` | Master Stage 4 overview, delta summary, and C# service mapping | Project Lead |
| `events-schema-stage-4.md` | `DomainEventEnvelope` JSON Schema (Draft 2020-12) with 27-event enum | Backend |
| `events-stage-4.md` | Catalog of all 27 Stage 4 domain, operational, release & maintenance events | Backend + Frontend |
| `examples-stage-4.md` | 6 concrete Stage 4 JSON request, response, error, and event examples | QA + Frontend |
| `handoff-stage-4.md` | Final Project Defense & Post-Release Maintenance Sign-Off Protocol | All 3 Members |
| `openapi-stage-4.md` | Canonical Stage 4 OpenAPI 3.0.3 specification (`1.0.2-stage4`, 38 operations) | Backend |
| `validation-requirements-stage-4.md` | Stage 1–4 validation rules, migration/seeding invariants, and all 14 error codes | Backend + QA |
| `boundary-tests-stage-4.md` | 24 boundary-value & edge-case tests across all Stage 1–4 contracts | QA / Docs |

## OpenAPI-to-C# WinForms Mapping (Stage 4 Additions)

| OpenAPI Tag | C# Service Interface | Backing Component |
| :--- | :--- | :--- |
| `System` (Migrations) | `IMigrationService` | `DatabaseInitializer`, `SchemaMigrationRunner` |
| `System` (Demo / Release) | `IDemoSeedService`, `IReleaseManifestService` | SQLite Repositories, Embedded `release-manifest.json` |
| `Reports` / `Dashboard` / `Studio` / `Clients` / `Projects` / `Invoices` | Inherited unchanged from Stage 3 (`1.0.2-stage3`) | SQLite Repositories, QuestPDF, CSV Writer |


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 4/contracts_stage_4|Updated Version]].