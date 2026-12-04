# Backend Architecture — StudioBench

## 1. Architectural Style
**StudioBench** uses a **layered, offline-first monolithic desktop architecture** built on **.NET 8 (C# 12)** and **Embedded SQLite** (`Microsoft.Data.Sqlite` + `Data/schema.sql` + `PRAGMA user_version;`; no ORM) by **Reenznly** (`@rnznly`), **Sam Hambunan** (`@SamHambunan`), and **Efren Pongase** (`@tuboa2`). All business logic, validation, persistence, schema migrations, and PDF/CSV rendering execute locally inside the desktop process with zero external servers or cloud dependencies.

```mermaid
flowchart TB
    UI["Presentation Layer (WinForms Views & Modals — CodeAnastasya Minimal)"]
    BUS["In-Process Event Bus (IEventBus / InMemoryEventBus)"]
    SVC["Application & Domain Layer (IService Implementations, Validators, MigrationService)"]
    PDF["Document Layer (QuestPDF IPdfExportService & IReportExportService / ReportExportService)"]
    REPO["Data Access Layer (SQLite Repositories + DatabaseInitializer)"]
    LOG["Local Diagnostics (IAppLogger / AppLogger -> app.log)"]
    DB["Local Storage (%LocalAppData%/StudioBench/studio.db)"]

    UI --> SVC
    UI <--> BUS
    SVC --> BUS
    SVC --> REPO
    SVC --> PDF
    SVC --> LOG
    REPO --> DB
```

## 2. Layer Responsibilities

| Layer | Namespace | Responsibility | Strict Boundary Rules |
| :--- | :--- | :--- | :--- |
| **Presentation** | `StudioBench.Forms` | WinForms layouts styled per [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]], `DataGridView` hairline binding, monochrome `ErrorProvider` display, `InvokeRequired` / `BeginInvoke` marshaling, subscription `Dispose` | Never executes SQL or constructs `SqliteConnection` directly |
| **Contracts** | `StudioBench.Contracts` | Frozen `IService` interfaces (`IAppBootstrapService`, `IContractCatalogService`, `IDatabaseInitializer`, `IEventBus`, `IAppLogger`, `IDateProvider`, `IStudioService`, `IClientService` [incl. `UnarchiveClient`], `IProjectService`, `IInvoiceService` [incl. `UpdateDraftInvoice`, `RefreshOverdueStatuses`], `IPdfExportService`, `IDashboardService`, plus Stage 2–4 `IDatabaseHealthService`, `IAppDiagnosticsService`, `IReportExportService`, `IMigrationService`, `IDemoSeedService` [incl. `ClearDemoWorkspace`], `IReleaseManifestService`), `DomainEventEnvelope`, `DomainEventTypes` (`21` Stage 1 / `32` Stage 4), `ErrorCodes`, `ValidationRuleCodes` | Zero dependency on UI or SQLite |
| **Models** | `StudioBench.Models` | Entities, enums (`ProjectStatus`: `Lead`, `InProgress`, `ForReview`, `Completed`, `Archived`; `CreateInvoiceStatus`: `Draft`, `Unpaid`; `InvoiceStatus`: `Draft`, `Unpaid`, `Partial`, `Paid`, `Overdue`, `Void`; `PaymentMethod`), DTOs (`UpdateStudioProfileRequest`, `StudioProfile` with `IsConfigured`, `Client` with `ActiveProjectsCount`, `Invoice` with `CurrencySymbol`, `ExportResult`, `ClearDemoResult`), `ServiceResult<T>`, `ErrorResponse` | Pure C# POCOs and records; monetary values use `decimal` (`MidpointRounding.AwayFromZero`) |
| **Application / Services** | `StudioBench.Services` | Input trimming/sanitization, validation (`REQUIRED`, `MIN_LENGTH`, `MAX_LENGTH`, `RANGE`, `PATTERN`, `DATE_ORDER`, `MIN_ITEMS`, `REQUIRED_TABLES`, `EMPTY_DATASET`), business invariants, `IInvoiceService.RefreshOverdueStatuses()`, `MigrationService` / `SchemaMigrationRunner`, `DemoSeedService` (`SeedDemoWorkspace`, `ClearDemoWorkspace`), transaction coordination, post-commit event publishing | Returns `ServiceResult<T>`; never throws raw DB errors to UI |
| **Data Access** | `StudioBench.Data` | `SqliteConnectionFactory`, `DatabaseInitializer`, `Data/schema.sql` (`8` tables, `7` indexes), `SchemaMigrations` (`PRAGMA user_version;`), parameterized SQLite CRUD repositories | Enforces `PRAGMA foreign_keys = ON;` on every connection; forbids SQLite-side `SUM`/`*`/`-`/`=` on `INTEGER` minor-unit money columns |
| **Document Engine** | `StudioBench.Services.Pdf` | QuestPDF Light-theme A4 monochrome invoice composition (`IPdfExportService`, [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) and OWASP-neutralized CSV revenue export (`IReportExportService` / `ReportExportService`), returning `ExportResult` | Registers bundled `.ttf` fonts; exception-safe fallback if studio logo is missing or corrupt |

## 3. Cross-Cutting Engineering Patterns
- **Composition Root (`Program.cs`):** Registers bundled fonts (`Geist`, `Geist Mono`, `Geist Pixel`, `Source Serif 4`), configures `Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException)` + `Application.ThreadException` + `AppDomain.CurrentDomain.UnhandledException` → `IAppLogger.LogError` + sanitized error UI, instantiates `AppLogger` and `InMemoryEventBus`, runs `DatabaseInitializer.Initialize()` and pending `SchemaMigrations`, wires repositories into services, runs `IInvoiceService.RefreshOverdueStatuses()`, and launches `MainShellForm`.
- **Result Pattern (`ServiceResult<T>`):** Predictable error handling across all service boundaries using standardized `ErrorResponse` codes (`ERR_VALIDATION_FAILED`, `ERR_NOT_FOUND`, `ERR_INVALID_STATE_TRANSITION`, `ERR_DUPLICATE_INVOICE_NO`, `ERR_INVOICE_EMPTY`, `ERR_OVERPAYMENT_NOT_ALLOWED`, `ERR_ENTITY_IN_USE` `[Reserved — SQLite ON DELETE RESTRICT safety guard; entity lifecycle uses ArchiveClient/VoidInvoice]`, `ERR_INVALID_BACKUP_FILE`, `ERR_DATABASE_LOCKED`, `ERR_INVALID_DATE_RANGE`, `ERR_EMPTY_EXPORT_DATASET`, `ERR_MIGRATION_FAILED`, `ERR_WORKSPACE_NOT_EMPTY`, `ERR_STORAGE_IO`) and `fieldErrors[].rule` codes.
- **Atomic Multi-Table Writes:** Invoice creation (`Invoices` + `InvoiceItems` with gap-free `INV-YYYY-NNN` inside `BEGIN IMMEDIATE`), Draft invoice updates (`PUT /invoices/{id}`), payment logging (`Payments` + `Invoices.Status`), invoice voiding (`Void` + `VoidReason` — invoices are never hard-deleted), `ClearDemoWorkspace()` (deleting sample records only in the isolated demo.db while preserving `SchemaMigrations` and `StudioProfile Id = 1`), and `SchemaMigrations` upgrades (after pre-migration backup) execute inside explicit `SqliteTransaction` blocks.
- **In-Process Event Bus (`IEventBus` / `InMemoryEventBus`):** Services publish `DomainEventEnvelope` records (`schemaVersion` string `"1.0"`–`"4.0"`, distinct from SQLite's integer `PRAGMA user_version`; nullable `CorrelationId` omitted from JSON when null via `["string", "null"]`) **synchronously after DB commit in FIFO order**. Subscriber exceptions are isolated and logged via `AppLogger` so one failing UI handler never breaks other subscribers or rolls back committed writes. WinForms views marshal cross-thread updates via `InvokeRequired` / `BeginInvoke` and unsubscribe on `Dispose`.
- **Overdue Status Synchronization:** `IInvoiceService.RefreshOverdueStatuses()` executes on startup, on demand when navigating to `DashboardView` / `InvoicesView` or loading `DashboardSummary`, and across local midnight boundaries. Past-due `Unpaid` invoices transition `Status` to `Overdue`; past-due `Partial` invoices **preserve `Status = Partial` with `isOverdue = true`**. `invoice.status.overdue_detected` is deduplicated per `(invoiceId, localDate)` and persisted via `Invoices.LastOverdueAlertDate`.
- **Financial Rounding & Currency:** All monetary math executes strictly in C# `decimal` rounded to 2 decimal places (`MidpointRounding.AwayFromZero`, per-line `Round(qty * unitPrice, 2)` → `SUM(lineTotal)`), forbidding SQLite-side float arithmetic on `INTEGER` minor-unit money columns. Default `CurrencySymbol = "₱"` is snapshotted onto `Invoices.CurrencySymbol`.
- **Local Diagnostics:** Unexpected I/O or runtime errors are logged locally via `AppLogger` to `%LocalAppData%\StudioBench\app.log` (and `%USERPROFILE%` / `%LocalAppData%` paths are redacted when exported via diagnostics bundles) while presenting clean monochrome messages in the UI.

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Core Documentation:** [[Docs/trd|TRD]] · [[Docs/database_schema|Database Schema]] · [[Docs/app_flow|Application Flow]] · [[Docs/delivery_integration_contracts|Delivery & Integration Contracts]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Contracts:** [[Contracts/Stage 1/contracts_stage_1|Stage 1 Contracts]] · [[Contracts/Stage 4/contracts_stage_4|Stage 4 Contracts]] · [[Contracts/Phase 2/phase_2_overview|Phase 2 Overview]]
- **Original Archive:** [[Original/Docs/backend_architecture|Original Pre-Reconciliation Snapshot]]
