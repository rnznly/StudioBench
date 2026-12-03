# Stage 1 Contracts Overview — Offline Freelancer & Creative Studio Workspace (Finalized)

## Contract Metadata

| Field | Value |
| :--- | :--- |
| **Document ID** | `CONTRACTS-STAGE-1` |
| **Contract Version** | `1.0.2-stage1` |
| **Working Project** | `[ProjectName]` (Track B — .NET 8 Windows Forms + Embedded SQLite) |
| **Target Repositories** | `[ProjectName]-Docs` (canonical spec) & `[ProjectName]-App` (C# implementation) |
| **Status** | Finalized |

## Purpose & Desktop Architecture Note

This contract pack freezes the **data models, validation rules, internal domain events, OpenAPI 3.0.3 service contract, and team handoff criteria** before Stage 2 implementation begins.

Because `[ProjectName]` is a 100% offline Windows Forms application backed by local SQLite (`%LocalAppData%\[ProjectName]\studio.db`), no remote HTTP server is required at runtime:
- `openapi.md` serves as the language-agnostic OpenAPI 3.0.3 service contract whose 22 operations map 1-to-1 to local C# `IService` interfaces.
- `events-schema.md` and `events.md` define the `DomainEventEnvelope` JSON Schema and 17 payloads emitted over an in-process C# `IEventBus` to keep WinForms views (Dashboard KPIs, overdue badges, and grids) synchronized without tight form-to-form coupling.

## Finalized Stage 1 Markdown Files (7 Files)

| File | Scope | Primary Owner |
| :--- | :--- | :--- |
| `contracts-stage-1.md` | Master overview, architecture mapping, and contract index | Project Lead |
| `events-schema.md` | `DomainEventEnvelope` JSON Schema (Draft 2020-12) with 17-event enum | Backend |
| `events.md` | Catalog of all 17 canonical domain events and UI threading rules | Backend + Frontend |
| `examples.md` | 6 concrete JSON request, response, error, and event payload examples | QA + Frontend |
| `handoff.md` | Stage 1 → Stage 2 handoff deliverables, change-control, and exit gate | All 3 Members |
| `openapi.md` | Canonical OpenAPI 3.0.3 specification (`1.0.2-stage1`, 22 operations) | Backend |
| `validation-requirements.md` | Field-level entity schemas (7 tables), 5 invariants, and 8 error codes | Backend + QA |

## OpenAPI-to-C# WinForms Mapping

| OpenAPI Tag | C# Service Interface | Backing SQLite Repository |
| :--- | :--- | :--- |
| `Dashboard` | `IDashboardService` | `DashboardRepository` |
| `Studio` | `IStudioService` | `StudioProfileRepository` |
| `Clients` | `IClientService` | `ClientRepository` |
| `Projects` | `IProjectService` | `ProjectRepository`, `DeliverableRepository` |
| `Invoices` | `IInvoiceService`, `IPdfExportService` | `InvoiceRepository`, `PaymentRepository` |


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 1/contracts_stage_1|Updated Version]].