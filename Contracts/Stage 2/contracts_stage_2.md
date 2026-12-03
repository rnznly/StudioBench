# Stage 2 Contracts Overview — Offline Freelancer & Creative Studio Workspace (Ready for Sign-Off — Pending Exit Gate)

## Contract Metadata

| Field | Value |
| :--- | :--- |
| **Document ID** | `CONTRACTS-STAGE-2` |
| **Contract Version** | `1.0.3-stage2` |
| **Extends** | `CONTRACTS-STAGE-1` (`1.0.3-stage1`) |
| **Working Project** | `StudioBench` (Track B — .NET 8 Windows Forms + Raw `Microsoft.Data.Sqlite` / Embedded SQLite) |
| **Repository** | `StudioBench` (`https://github.com/rnznly/StudioBench` — unified repository with `Docs/`, `Contracts/`, `src/StudioBench/`, `tests/StudioBench.Tests/`, and `installer/`) |
| **Team Roster** | `Reenznly` (`@rnznly` · `https://github.com/rnznly` — Project Lead, Frontend & Backend) · `Sam Hambunan` (`@SamHambunan` · `https://github.com/SamHambunan` — Backend) · `Efren Pongase` (`@tuboa2` · `https://github.com/tuboa2` — Backend, QA & Documentation) |
| **Design System Reference** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] (CodeAnastasya Minimal, adapted from `https://github.com/bryllim/bryl-minimal-design`) |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

## Purpose & Stage 2 Delta Over Stage 1

Stage 2 extends the Stage 1 core contracts (`18` paths, `24` operations, `16` schemas, `21` events, `8` error codes) with the **persistence, detail-lookup, safe-void, restore, and diagnostics contracts** needed for full WinForms production readiness (using raw `Microsoft.Data.Sqlite`, `Data/schema.sql`, `SchemaMigrations` baseline `'001_InitialSchema'`, `8` SQLite tables total = `7` core + `SchemaMigrations`, and `PRAGMA user_version;`, with zero EF Core):
- **+8 Stage 2 Operations (`22` Paths / `32` Total Operations / `19` Schemas in [[Contracts/Stage 2/openapi_stage_2|openapi_stage_2.md]]):** Single-record detail lookups (`GET /clients/{clientId}`, `GET /projects/{projectId}`, `GET /invoices/{invoiceId}`), client financial summary (`GET /clients/{clientId}/summary`), deliverable deletion (`DELETE /deliverables/{deliverableId}`), safe invoice voiding (`POST /invoices/{invoiceId}/void` for `Draft`, `Unpaid`, or `Overdue` invoices with `amountPaid == 0.00`), database restore (`POST /studio/restore`), and local DB health check (`GET /system/health`), alongside carried-forward Stage 1 additions (`POST /clients/{clientId}/unarchive`, `PUT /invoices/{invoiceId}`, `UpdateStudioProfileRequest`, `ExportResult`, `Client.activeProjectsCount`, `Invoice.currencySymbol`, and `IInvoiceService.RefreshOverdueStatuses()`).
- **+4 Stage 2 Events (`25` Total = `21` Stage 1 + `4` Stage 2 in [[Contracts/Stage 2/events_stage_2|events_stage_2.md]]):** `studio.database.restored`, `project.deliverable.deleted`, `invoice.status.voided`, and `system.error.logged`.
- **+2 Stage 2 Error Codes (`10` Total in [[Contracts/Stage 2/validation_requirements_stage_2|validation_requirements_stage_2.md]]):** `ERR_INVALID_BACKUP_FILE` (`422`) and `ERR_DATABASE_LOCKED` (`503`).

## Stage 2 Contract Markdown Files (7 Files)

| File | Scope | Primary Owner |
| :--- | :--- | :--- |
| [[Contracts/Stage 2/contracts_stage_2\|contracts_stage_2.md]] | Master Stage 2 overview, delta summary, and C# service mapping | Project Lead, Frontend & Backend (`Reenznly` `@rnznly`) |
| [[Contracts/Stage 2/events_schema_stage_2\|events_schema_stage_2.md]] | `DomainEventEnvelope` JSON Schema (Draft 2020-12) with 25-event enum | Backend (`Sam Hambunan` `@SamHambunan`, `Reenznly` `@rnznly`, `Efren Pongase` `@tuboa2`) |
| [[Contracts/Stage 2/events_stage_2\|events_stage_2.md]] | Catalog & payload schemas of all 25 Stage 2 domain & operational events + `IEventBus` & WinForms threading rules | Backend & Frontend (`Sam Hambunan` `@SamHambunan`, `Reenznly` `@rnznly`, `Efren Pongase` `@tuboa2`) |
| [[Contracts/Stage 2/examples_stage_2\|examples_stage_2.md]] | 8 concrete Stage 2 JSON request, response, error, and event payload examples | Backend, QA & Documentation (`Efren Pongase` `@tuboa2`) |
| [[Contracts/Stage 2/handoff_stage_2\|handoff_stage_2.md]] | Stage 2 -> Stage 3 handoff deliverables, change-control, Gate A / Gate B split, and exit gate checklist | All 3 Members (`Reenznly` `@rnznly`, `Sam Hambunan` `@SamHambunan`, `Efren Pongase` `@tuboa2`) |
| [[Contracts/Stage 2/openapi_stage_2\|openapi_stage_2.md]] | Canonical Stage 2 OpenAPI 3.0.3 specification (`1.0.3-stage2`, 22 paths, 32 operations, 19 schemas) | Backend (`Sam Hambunan` `@SamHambunan`, `Reenznly` `@rnznly`, `Efren Pongase` `@tuboa2`) |
| [[Contracts/Stage 2/validation_requirements_stage_2\|validation_requirements_stage_2.md]] | Stage 1 + Stage 2 entity validation rules, invariants, `fieldErrors[].rule` catalog, and all 10 error codes | Backend & QA (`Sam Hambunan` `@SamHambunan`, `Efren Pongase` `@tuboa2`) |

## OpenAPI-to-C# WinForms Mapping (Stage 2)

UI styling across `MainShellForm` and all 5 WinForms views (`DashboardView`, `ClientsView`, `ProjectsView`, `InvoicesView`, `SettingsView`) plus QuestPDF A4 branded invoice exports follow [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]. Service contracts align with [[Contracts/Stage 1/contracts_stage_1|contracts_stage_1.md]] (`1.0.3-stage1`), adding `IStudioService.UpdateProfile(UpdateStudioProfileRequest)` & `ServiceResult<ExportResult>` (`ExportBackup`, `ExportInvoicePdf`), `IClientService.UnarchiveClient`, and `IInvoiceService.UpdateDraftInvoice` / `RefreshOverdueStatuses()`, plus Stage 2 operations (`GetSystemHealth`, `RestoreDatabaseBackup`, `GetClientById`, `GetClientSummary`, `GetProjectById`, `DeleteDeliverable`, `GetInvoiceById`, `VoidInvoice`).

| OpenAPI Tag | C# Service Interface | Backing SQLite Repository / Component |
| :--- | :--- | :--- |
| `System` | `IDatabaseHealthService` | `DatabaseInitializer`, `AppLogger` |
| `Dashboard` | `IDashboardService` | `DashboardRepository` |
| `Studio` | `IStudioService` | `StudioProfileRepository`, `DatabaseInitializer` |
| `Clients` | `IClientService` | `ClientRepository` |
| `Projects` | `IProjectService` | `ProjectRepository`, `DeliverableRepository` |
| `Invoices` | `IInvoiceService`, `IPdfExportService` | `InvoiceRepository`, `PaymentRepository` |

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream (Stage 1):** [[Contracts/Stage 1/contracts_stage_1|contracts_stage_1.md]]
- **Peer (Stage 2):** [[Contracts/Stage 2/openapi_stage_2|openapi_stage_2.md]], [[Contracts/Stage 2/events_stage_2|events_stage_2.md]], [[Contracts/Stage 2/events_schema_stage_2|events_schema_stage_2.md]], [[Contracts/Stage 2/validation_requirements_stage_2|validation_requirements_stage_2.md]], [[Contracts/Stage 2/examples_stage_2|examples_stage_2.md]], [[Contracts/Stage 2/handoff_stage_2|handoff_stage_2.md]]
- **Downstream (Stage 3):** [[Contracts/Stage 3/contracts_stage_3|contracts_stage_3.md]]
- **Architecture & Design Docs:** [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]], [[Docs/database_schema|database_schema.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]]
- **Original Archive:** [[Original/Contracts/Stage 2/contracts_stage_2|Original Pre-Reconciliation Snapshot]]
