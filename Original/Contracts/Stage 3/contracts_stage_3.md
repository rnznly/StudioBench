# Stage 3 Contracts Overview — Release, Packaging & Reporting (Finalized)

## Contract Metadata

| Field | Value |
| :--- | :--- |
| **Document ID** | `CONTRACTS-STAGE-3` |
| **Contract Version** | `1.0.2-stage3` |
| **Extends** | `CONTRACTS-STAGE-1` (`1.0.2-stage1`) & `CONTRACTS-STAGE-2` (`1.0.2-stage2`) |
| **Working Project** | `[ProjectName]` (Track B — .NET 8 Windows Forms + Embedded SQLite) |
| **Target Repositories** | `[ProjectName]-Docs` (canonical spec) & `[ProjectName]-App` (source + GitHub Releases) |
| **Status** | Finalized |

## Purpose & Stage 3 Delta Over Stage 2

Stage 3 extends the frozen Stage 2 contracts (`30` operations, `21` events, `10` error codes) with the **release-verification, diagnostics, and CSV revenue reporting contracts** required for Inno Setup packaging, clean-PC QA, and final defense:
- **+4 Stage 3 Operations (`34` Total in `openapi-stage-3.md`):** App version/runtime metadata (`GET /system/version`), zero-manual-setup verification (`POST /system/first-launch/verify`), diagnostics export (`POST /system/diagnostics/export`), and date-range CSV revenue export (`POST /reports/revenue/export-csv`).
- **+3 Stage 3 Events (`24` Total in `events-stage-3.md`):** `system.first_launch.verified`, `system.diagnostics.exported`, and `report.revenue_csv.exported`.
- **+2 Stage 3 Error Codes (`12` Total in `validation-requirements-stage-3.md`):** `ERR_INVALID_DATE_RANGE` and `ERR_EMPTY_EXPORT_DATASET`.

## Finalized Stage 3 Contract Markdown Files (7 Files)

| File | Scope | Primary Owner |
| :--- | :--- | :--- |
| `contracts-stage-3.md` | Master Stage 3 overview, delta summary, and C# service mapping | Project Lead |
| `events-schema-stage-3.md` | `DomainEventEnvelope` JSON Schema (Draft 2020-12) with 24-event enum | Backend |
| `events-stage-3.md` | Catalog of all 24 Stage 3 domain, operational & release events | Backend + Frontend |
| `examples-stage-3.md` | 6 concrete Stage 3 JSON request, response, error, and event examples | QA + Frontend |
| `handoff-stage-3.md` | Final defense & GitHub Release submission rubric + 3-member sign-off | All 3 Members |
| `openapi-stage-3.md` | Canonical Stage 3 OpenAPI 3.0.3 specification (`1.0.2-stage3`, 34 operations) | Backend |
| `validation-requirements-stage-3.md` | Stage 1 + Stage 2 + Stage 3 validation rules, invariants, and all 12 error codes | Backend + QA |

## OpenAPI-to-C# WinForms Mapping (Stage 3 Additions)

| OpenAPI Tag | C# Service Interface | Backing Component |
| :--- | :--- | :--- |
| `System` | `IDatabaseHealthService`, `IAppDiagnosticsService` | `DatabaseInitializer`, `AppLogger` |
| `Reports` | `IReportExportService` | `InvoiceRepository`, `PaymentRepository`, CSV Writer |
| `Dashboard` / `Studio` / `Clients` / `Projects` / `Invoices` | Inherited unchanged from Stage 2 (`1.0.2-stage2`) | SQLite Repositories + QuestPDF |


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 3/contracts_stage_3|Updated Version]].