# Backend Architecture — StudioBench

## 1. Architectural Style
**StudioBench** uses a **layered, offline-first monolithic desktop architecture** built on **.NET 8 (C# 12)** and **Embedded SQLite** (`Microsoft.Data.Sqlite` + `Data/schema.sql` + `PRAGMA user_version;`; no ORM). All business logic, validation, persistence, schema migrations, and PDF/CSV rendering execute locally inside the desktop process with zero external servers or cloud dependencies.

```mermaid
flowchart TB
    UI["Presentation Layer (WinForms Views & Modals — CodeAnastasya Minimal)"]
    BUS["In-Process Event Bus (IEventBus / InMemoryEventBus)"]
    SVC["Application & Domain Layer (IService Implementations, Validators, MigrationService)"]
    PDF["Document Layer (QuestPDF IPdfExportService & CsvExportService)"]
    REPO["Data Access Layer (SQLite Repositories + DatabaseInitializer)"]
    LOG["Local Diagnostics (AppLogger -> app.log)"]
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
| **Contracts** | `StudioBench.Contracts` | Frozen `IService` interfaces, `IEventBus`, `DomainEventEnvelope`, `DomainEventTypes` | Zero dependency on UI or SQLite |
| **Models** | `StudioBench.Models` | Entities, enums (`ProjectStatus`: `Lead`, `InProgress`, `ForReview`, `Completed`, `Archived`; `InvoiceStatus`: `Draft`, `Unpaid`, `Partial`, `Paid`, `Overdue`, `Void`), request/response DTOs, `ServiceResult<T>`, `ErrorResponse` | Pure C# POCOs and records; monetary values use `decimal` |
| **Application / Services** | `StudioBench.Services` | Input trimming/sanitization, validation (`REQUIRED`, `MIN_LENGTH`, `MAX_LENGTH`, `RANGE`, `PATTERN`, `DATE_ORDER`, `MIN_ITEMS`, `REQUIRED_TABLES`, `EMPTY_DATASET`), business invariants, `MigrationService` / `SchemaMigrationRunner`, `DemoSeedService`, transaction coordination, post-commit event publishing | Returns `ServiceResult<T>`; never throws raw DB errors to UI |
| **Data Access** | `StudioBench.Data` | `DatabaseInitializer`, `Data/schema.sql`, `SchemaMigrations` (`PRAGMA user_version;`), parameterized SQLite CRUD repositories | Enforces `PRAGMA foreign_keys = ON;` on every connection |
| **Document Engine** | `StudioBench.Services.Pdf` | QuestPDF Light-theme A4 monochrome invoice composition ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) and OWASP-neutralized CSV export | Registers bundled `.ttf` fonts; graceful fallback if studio logo file is missing |

## 3. Cross-Cutting Engineering Patterns
- **Composition Root (`Program.cs`):** Registers bundled fonts (`Geist`, `Geist Mono`, `Geist Pixel`, `Source Serif 4`), instantiates `AppLogger` and `InMemoryEventBus`, runs `DatabaseInitializer.Initialize()` and pending `SchemaMigrations`, wires repositories into services, runs `RefreshOverdueStatuses()`, and launches `MainShellForm`.
- **Result Pattern (`ServiceResult<T>`):** Predictable error handling across all service boundaries using standardized `ErrorResponse` codes (`ERR_VALIDATION_FAILED`, `ERR_NOT_FOUND`, `ERR_INVALID_STATE_TRANSITION`, `ERR_DUPLICATE_INVOICE_NO`, `ERR_OVERPAYMENT_NOT_ALLOWED`, `ERR_ENTITY_IN_USE`, `ERR_WORKSPACE_NOT_EMPTY`, `ERR_EMPTY_EXPORT_DATASET`, `ERR_STORAGE_IO`, `ERR_DATABASE_LOCKED`, etc.) and `fieldErrors[].rule` codes.
- **Atomic Multi-Table Writes:** Invoice creation (`Invoices` + `InvoiceItems`), payment logging (`Payments` + `Invoices.Status`), invoice voiding (`Void` + `VoidReason`), and `SchemaMigrations` upgrades (after pre-migration backup) execute inside explicit `SqliteTransaction` blocks.
- **In-Process Event Bus (`IEventBus` / `InMemoryEventBus`):** Services publish `DomainEventEnvelope` records (`schemaVersion` string `"1.0"`–`"4.0"`, distinct from SQLite's integer `PRAGMA user_version`) **synchronously after DB commit in FIFO order**. Subscriber exceptions are isolated and logged via `AppLogger` so one failing UI handler never breaks other subscribers or rolls back committed writes. WinForms views marshal cross-thread updates via `InvokeRequired` / `BeginInvoke` and unsubscribe on `Dispose`.
- **Overdue Status Synchronization:** `RefreshOverdueStatuses()` executes on startup, on demand when navigating to `DashboardView` / `InvoicesView` or loading `DashboardSummary`, and across local midnight boundaries, deduplicating `invoice.status.overdue_detected` per invoice per local day.
- **Financial Rounding & Currency:** All monetary math uses C# `decimal` rounded to 2 decimal places (`MidpointRounding.AwayFromZero`), with default `CurrencySymbol = "₱"`.
- **Local Diagnostics:** Unexpected I/O or runtime errors are logged locally via `AppLogger` to `%LocalAppData%\StudioBench\app.log` (and redacted when exported via diagnostics bundles) while presenting clean monochrome messages in the UI.

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Core Documentation:** [[Docs/trd|TRD]] · [[Docs/database_schema|Database Schema]] · [[Docs/app_flow|Application Flow]] · [[Docs/delivery_integration_contracts|Delivery & Integration Contracts]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Contracts:** [[Contracts/Stage 1/contracts_stage_1|Stage 1 Contracts]] · [[Contracts/Stage 4/contracts_stage_4|Stage 4 Contracts]]
- **Original Archive:** [[Original/Docs/backend_architecture|Original Pre-Reconciliation Snapshot]]
