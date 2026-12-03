# Stage 2 Contracts Overview — Offline Freelancer & Creative Studio Workspace (Finalized)

## Contract Metadata

| Field | Value |
| :--- | :--- |
| **Document ID** | `CONTRACTS-STAGE-2` |
| **Contract Version** | `1.0.2-stage2` |
| **Extends** | `CONTRACTS-STAGE-1` (`1.0.2-stage1`) |
| **Working Project** | `[ProjectName]` (Track B — .NET 8 Windows Forms + Embedded SQLite) |
| **Target Repositories** | `[ProjectName]-Docs` (canonical spec) & `[ProjectName]-App` (C# implementation) |
| **Status** | Finalized |

## Purpose & Stage 2 Delta Over Stage 1

Stage 2 extends the frozen Stage 1 core contracts (`22` operations, `17` events, `8` error codes) with the **persistence, detail-lookup, safe-void, restore, and diagnostics contracts** needed for full WinForms production readiness:
- **+8 Stage 2 Operations (`30` Total in `openapi-stage-2.md`):** Single-record detail lookups (`GET /clients/{id}`, `GET /projects/{id}`, `GET /invoices/{id}`), client financial summary (`GET /clients/{id}/summary`), deliverable deletion (`DELETE /deliverables/{id}`), safe invoice voiding (`POST /invoices/{id}/void`), database restore (`POST /studio/restore`), and local DB health check (`GET /system/health`).
- **+4 Stage 2 Events (`21` Total in `events-stage-2.md`):** `studio.database.restored`, `project.deliverable.deleted`, `invoice.status.voided`, and `system.error.logged`.
- **+2 Stage 2 Error Codes (`10` Total in `validation-requirements-stage-2.md`):** `ERR_INVALID_BACKUP_FILE` and `ERR_DATABASE_LOCKED`.

## Finalized Stage 2 Contract Markdown Files (7 Files)

| File | Scope | Primary Owner |
| :--- | :--- | :--- |
| `contracts-stage-2.md` | Master Stage 2 overview, delta summary, and C# service mapping | Project Lead |
| `events-schema-stage-2.md` | `DomainEventEnvelope` JSON Schema (Draft 2020-12) with 21-event enum | Backend |
| `events-stage-2.md` | Catalog of all 21 Stage 2 domain & operational events + WinForms threading rules | Backend + Frontend |
| `examples-stage-2.md` | 6 concrete Stage 2 JSON request, response, error, and event payload examples | QA + Frontend |
| `handoff-stage-2.md` | Stage 2 → Stage 3 handoff deliverables, change-control, and exit gate checklist | All 3 Members |
| `openapi-stage-2.md` | Canonical Stage 2 OpenAPI 3.0.3 specification (`1.0.2-stage2`, 30 operations) | Backend |
| `validation-requirements-stage-2.md` | Stage 1 + Stage 2 entity validation rules, invariants, and all 10 error codes | Backend + QA |

## OpenAPI-to-C# WinForms Mapping (Stage 2)

| OpenAPI Tag | C# Service Interface | Backing SQLite Repository / Component |
| :--- | :--- | :--- |
| `System` | `IDatabaseHealthService` | `DatabaseInitializer`, `AppLogger` |
| `Dashboard` | `IDashboardService` | `DashboardRepository` |
| `Studio` | `IStudioService` | `StudioProfileRepository`, `DatabaseInitializer` |
| `Clients` | `IClientService` | `ClientRepository` |
| `Projects` | `IProjectService` | `ProjectRepository`, `DeliverableRepository` |
| `Invoices` | `IInvoiceService`, `IPdfExportService` | `InvoiceRepository`, `PaymentRepository` |


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 2/contracts_stage_2|Updated Version]].