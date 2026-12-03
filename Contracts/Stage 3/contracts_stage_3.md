# Stage 3 Contracts Overview — Release, Packaging & Reporting (Ready for Sign-Off — Pending Exit Gate)

## Contract Metadata

| Field | Value |
| :--- | :--- |
| **Document ID** | `CONTRACTS-STAGE-3` |
| **Contract Version** | `1.0.2-stage3` |
| **Extends** | `CONTRACTS-STAGE-1` (`1.0.2-stage1`) & `CONTRACTS-STAGE-2` (`1.0.2-stage2`) |
| **Working Project** | `StudioBench` (Track B — .NET 8 Windows Forms + Raw `Microsoft.Data.Sqlite` + `Data/schema.sql` + `PRAGMA user_version`) |
| **Target Repository** | Unified `StudioBench` repository (`https://github.com/rnznly/StudioBench` — hosts `Docs/`, `Contracts/`, `src/StudioBench/`, `tests/StudioBench.Tests/`, `installer/`, and GitHub Releases) |
| **Team Roster** | `Reenznly` (Project Lead, Frontend & Backend) · `Sam` (Backend) · `Efren` (Backend, QA & Documentation) |
| **UI & PDF Design Spec** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] (monochrome palette/inversion, typography, WinForms styling, and QuestPDF A4 invoice branding; adapted from `https://github.com/bryllim/bryl-minimal-design`) |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

## Purpose & Stage 3 Delta Over Stage 2

Stage 3 extends the Stage 2 contracts (`30` operations, `21` events, `10` error codes) with the **release-verification, diagnostics, and CSV revenue reporting contracts** required for Inno Setup packaging (`StudioBench-Setup-v1.0.0.exe`), clean-PC QA, and final defense:
- **+4 Stage 3 Operations (`34` Total in [[Contracts/Stage 3/openapi_stage_3|openapi_stage_3.md]]):** App version/runtime metadata (`GET /system/version`), zero-manual-setup verification (`POST /system/first-launch/verify`), diagnostics export (`POST /system/diagnostics/export`), and date-range CSV revenue export (`POST /reports/revenue/export-csv`).
- **+3 Stage 3 Events (`24` Total in [[Contracts/Stage 3/events_stage_3|events_stage_3.md]]):** `system.first_launch.verified`, `system.diagnostics.exported`, and `report.revenue_csv.exported`, dispatched over `IEventBus` (`InMemoryEventBus`).
- **+2 Stage 3 Error Codes (`12` Total in [[Contracts/Stage 3/validation_requirements_stage_3|validation_requirements_stage_3.md]]):** `ERR_INVALID_DATE_RANGE` and `ERR_EMPTY_EXPORT_DATASET`.

## Stage 3 Contract Markdown Files (7 Files)

| File | Scope | Primary Owner |
| :--- | :--- | :--- |
| [[Contracts/Stage 3/contracts_stage_3\|contracts_stage_3.md]] | Master Stage 3 overview, delta summary, and `StudioBench.*` C# service mapping | `Reenznly` (Project Lead, Frontend & Backend) |
| [[Contracts/Stage 3/events_schema_stage_3\|events_schema_stage_3.md]] | `DomainEventEnvelope` JSON Schema (Draft 2020-12) with 24-event enum | `Reenznly`, `Sam` & `Efren` (Backend) |
| [[Contracts/Stage 3/events_stage_3\|events_stage_3.md]] | Catalog of all 24 Stage 3 domain, operational & release events, explicit payload schemas, and `IEventBus` (`InMemoryEventBus`) semantics | `Reenznly`, `Sam` & `Efren` |
| [[Contracts/Stage 3/examples_stage_3\|examples_stage_3.md]] | 6 concrete Stage 3 JSON request, response, error, and event examples | `Efren` (Backend, QA & Documentation) |
| [[Contracts/Stage 3/handoff_stage_3\|handoff_stage_3.md]] | Final defense & GitHub Release submission rubric + 3-member sign-off gate | `Reenznly`, `Sam` & `Efren` |
| [[Contracts/Stage 3/openapi_stage_3\|openapi_stage_3.md]] | Canonical Stage 3 OpenAPI 3.0.3 specification (`1.0.2-stage3`, 34 operations, `StudioBench` carried-forward Stage 1–2 fixes + Stage 3 schemas) | `Reenznly`, `Sam` & `Efren` (Backend) |
| [[Contracts/Stage 3/validation_requirements_stage_3\|validation_requirements_stage_3.md]] | Stage 1 + Stage 2 + Stage 3 validation rules, CSV export & sanitization spec, invariants, `fieldErrors[].rule` catalog, and all 12 error codes | `Sam` & `Efren` (Backend, QA & Documentation) |

## OpenAPI-to-C# WinForms Mapping (Stage 3 Additions)

| OpenAPI Tag | C# Service Interface (`StudioBench.*`) | Backing Component |
| :--- | :--- | :--- |
| `System` | `IDatabaseHealthService`, `IAppDiagnosticsService` | `DatabaseInitializer` (`Microsoft.Data.Sqlite`, `Data/schema.sql`, `PRAGMA user_version`), `AppLogger` |
| `Reports` | `IReportExportService` | `InvoiceRepository`, `PaymentRepository`, CSV Writer (OWASP formula-neutralized) |
| `Dashboard` / `Studio` / `Clients` / `Projects` / `Invoices` | Carried forward from Stage 2 (`1.0.2-stage2`) with reconciled Stage 1–2 fixes (`voidReason`, `Overdue` voiding, `>` revision rule, `422`/`409`/`503`/enums/`phone` regex) | Raw `Microsoft.Data.Sqlite` Repositories + QuestPDF (styled per [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) |

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream Stage 2:** [[Contracts/Stage 2/contracts_stage_2|Stage 2 Contracts Overview]]
- **Peer Stage 3:** [[Contracts/Stage 3/openapi_stage_3|openapi_stage_3.md]], [[Contracts/Stage 3/events_stage_3|events_stage_3.md]], [[Contracts/Stage 3/events_schema_stage_3|events_schema_stage_3.md]], [[Contracts/Stage 3/validation_requirements_stage_3|validation_requirements_stage_3.md]], [[Contracts/Stage 3/examples_stage_3|examples_stage_3.md]], [[Contracts/Stage 3/handoff_stage_3|handoff_stage_3.md]]
- **Downstream Stage 4:** [[Contracts/Stage 4/contracts_stage_4|Stage 4 Contracts Overview]]
- **Architecture & Design:** [[Docs/trd|trd.md]], [[Docs/backend_architecture|backend_architecture.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]]
- **Original Archive:** [[Original/Contracts/Stage 3/contracts_stage_3|Original Pre-Reconciliation Snapshot]]
