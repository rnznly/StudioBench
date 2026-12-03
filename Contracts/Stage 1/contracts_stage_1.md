# Stage 1 Contracts Overview — StudioBench (Ready for Sign-Off — Pending Exit Gate)

## Contract Metadata

| Field | Value |
| :--- | :--- |
| **Document ID** | `CONTRACTS-STAGE-1` |
| **Contract Version** | `1.0.3-stage1` |
| **Working Project** | `StudioBench` (Track B — .NET 8 Windows Forms + Embedded SQLite via `Microsoft.Data.Sqlite`) |
| **Repository** | `StudioBench` (`https://github.com/rnznly/StudioBench` — unified repository containing `Docs/`, `Contracts/`, `src/StudioBench/`, `tests/StudioBench.Tests/`, and `installer/`) |
| **Team Roster** | `Reenznly` ([`@rnznly`](https://github.com/rnznly) — Project Lead, Frontend & Backend), `Sam Hambunan` ([`@SamHambunan`](https://github.com/SamHambunan) — Backend), `Efren Pongase` ([`@tuboa2`](https://github.com/tuboa2) — Backend, QA & Documentation) |
| **Status** | Ready for Sign-Off (Pending Gate A & Gate B) |

## Purpose & Desktop Architecture Note

This contract pack freezes the **data models, validation rules, internal domain events, OpenAPI 3.0.3 service contract, and team handoff criteria** before Stage 2 implementation begins.

Because `StudioBench` is a 100% offline Windows Forms application backed by local SQLite (`%LocalAppData%\StudioBench\studio.db`) accessed via raw `Microsoft.Data.Sqlite` + `Data/schema.sql` + programmatic `PRAGMA user_version;` (no EF Core or EF Core migrations), no remote HTTP server is required at runtime:
- [[Contracts/Stage 1/openapi|openapi.md]] (synced 1-to-1 with `openapi.yaml`) serves as the language-agnostic OpenAPI 3.0.3 service contract whose 24 operations across 18 paths map 1-to-1 to local C# `IService` interfaces.
- [[Contracts/Stage 1/events_schema|events_schema.md]] and [[Contracts/Stage 1/events|events.md]] define the `DomainEventEnvelope` JSON Schema (`schemaVersion: "1.0"` string, distinct from the SQLite `PRAGMA user_version` integer schema version) and 21 event payloads emitted over an in-process C# `IEventBus` (`InMemoryEventBus`) to keep WinForms views (Dashboard KPIs, overdue badges, and grids) synchronized without tight form-to-form coupling.
- UI styling, monochrome palette/inversion, typography, WinForms component conventions, and branded QuestPDF A4 invoice layouts follow [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]] (adapted from `https://github.com/bryllim/bryl-minimal-design`).

## Stage 1 Contract Pack Files (8 Files)

| File | Scope | Primary Owner |
| :--- | :--- | :--- |
| [[Contracts/Stage 1/contracts_stage_1\|contracts_stage_1.md]] | Master overview, architecture mapping, and contract index | Reenznly (`@rnznly`) |
| [[Contracts/Stage 1/events_schema\|events_schema.md]] | `DomainEventEnvelope` JSON Schema (Draft 2020-12) with 21-event enum & nullable `correlationId` | Sam Hambunan (`@SamHambunan`) |
| [[Contracts/Stage 1/events\|events.md]] | Catalog & payload schemas of all 21 canonical domain events, `InMemoryEventBus` semantics, and UI threading rules | Reenznly (`@rnznly`), Sam Hambunan (`@SamHambunan`) & Efren Pongase (`@tuboa2`) |
| [[Contracts/Stage 1/examples\|examples.md]] | Concrete JSON request, response, error, and event payload examples | Efren Pongase (`@tuboa2`) |
| [[Contracts/Stage 1/handoff\|handoff.md]] | Stage 1 → Stage 2 handoff deliverables (Gate A Contract Freeze & Gate B Implementation Exit), PR policy, and checklists | Reenznly (`@rnznly`), Sam Hambunan (`@SamHambunan`) & Efren Pongase (`@tuboa2`) |
| [[Contracts/Stage 1/openapi\|openapi.md]] | Canonical OpenAPI 3.0.3 specification (`1.0.3-stage1`, 18 paths, 24 operations, 16 schemas, 4 error responses) | Sam Hambunan (`@SamHambunan`) |
| `openapi.yaml` | Machine-readable OpenAPI 3.0.3 YAML synced 1-to-1 with [[Contracts/Stage 1/openapi\|openapi.md]] (`1.0.3-stage1`) | Sam Hambunan (`@SamHambunan`) |
| [[Contracts/Stage 1/validation_requirements\|validation_requirements.md]] | Field-level entity schemas (7 core entities; 8 SQLite tables + 7 indexes), 5 invariants, project status transitions, `fieldErrors[].rule` catalog, and 8 error codes | Sam Hambunan (`@SamHambunan`) & Efren Pongase (`@tuboa2`) |

## OpenAPI-to-C# WinForms Mapping

| OpenAPI Tag | C# Service Interface | Backing SQLite Repository (`Microsoft.Data.Sqlite`) |
| :--- | :--- | :--- |
| `Dashboard` | `IDashboardService` | `DashboardRepository` |
| `Studio` | `IStudioService` | `StudioProfileRepository` |
| `Clients` | `IClientService` (includes `UnarchiveClient`) | `ClientRepository` |
| `Projects` | `IProjectService` | `ProjectRepository`, `DeliverableRepository` |
| `Invoices` | `IInvoiceService` (includes `UpdateDraftInvoice` & internal `RefreshOverdueStatuses()`), `IPdfExportService` | `InvoiceRepository`, `PaymentRepository` |

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Peer Stage 1:** [[Contracts/Stage 1/events|events.md]], [[Contracts/Stage 1/events_schema|events_schema.md]], [[Contracts/Stage 1/examples|examples.md]], [[Contracts/Stage 1/handoff|handoff.md]], [[Contracts/Stage 1/openapi|openapi.md]], [[Contracts/Stage 1/validation_requirements|validation_requirements.md]]
- **Upstream Docs:** [[Docs/prd|prd.md]], [[Docs/trd|trd.md]], [[Docs/database_schema|database_schema.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Downstream Stage 2:** [[Contracts/Stage 2/contracts_stage_2|contracts_stage_2.md]]
- **Original Archive:** [[Original/Contracts/Stage 1/contracts_stage_1|Original Pre-Reconciliation Snapshot]]
