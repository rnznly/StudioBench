# Backend Architecture — Offline Freelancer & Creative Studio Workspace

## 1. Architectural Style
`[ProjectName]` uses a **layered, offline-first monolithic desktop architecture** built on **.NET 8 (C#)** and **Embedded SQLite**. All business logic, validation, persistence, and PDF rendering execute locally inside the desktop process with zero external servers or cloud dependencies.

```mermaid
flowchart TB
    UI["Presentation Layer (WinForms Views & Modals)"]
    BUS["In-Process Event Bus (IEventBus / InMemoryEventBus)"]
    SVC["Application & Domain Layer (IService Implementations + Validators)"]
    PDF["Document Layer (QuestPDF IPdfExportService)"]
    REPO["Data Access Layer (SQLite Repositories + DatabaseInitializer)"]
    DB["Local Storage (%LocalAppData%/[ProjectName]/studio.db)"]

    UI --> SVC
    UI <--> BUS
    SVC --> BUS
    SVC --> REPO
    SVC --> PDF
    REPO --> DB
```

## 2. Layer Responsibilities

| Layer | Namespace | Responsibility | Strict Boundary Rules |
| :--- | :--- | :--- | :--- |
| **Presentation** | `StudioWorkspace.Forms` | WinForms layouts, `DataGridView` binding, `ErrorProvider` display, `BeginInvoke` thread marshaling | Never executes SQL or constructs `SqliteConnection` directly |
| **Contracts** | `StudioWorkspace.Contracts` | Frozen `IService` interfaces, `IEventBus`, `DomainEventEnvelope`, `DomainEventTypes` | Zero dependency on UI or SQLite |
| **Models** | `StudioWorkspace.Models` | Entities, enums, request DTOs, `ServiceResult<T>`, `ErrorResponse` | Pure C# POCOs and records |
| **Application / Services** | `StudioWorkspace.Services` | Input sanitization, field validation, business invariants, transaction coordination, event publishing | Returns `ServiceResult<T>`; never throws raw DB errors to UI |
| **Data Access** | `StudioWorkspace.Data` | `DatabaseInitializer`, `schema.sql`, parameterized SQLite CRUD repositories | Enforces `PRAGMA foreign_keys = ON;` on every connection |
| **Document Engine** | `StudioWorkspace.Services.Pdf` | QuestPDF branded A4 invoice composition | Graceful fallback if studio logo file is missing |

## 3. Cross-Cutting Engineering Patterns
- **Composition Root (`Program.cs`):** Instantiates `InMemoryEventBus`, runs `DatabaseInitializer.Initialize()`, wires repositories into services, runs `RefreshOverdueStatuses()`, and launches `MainShellForm`.
- **Result Pattern (`ServiceResult<T>`):** Predictable error handling across all service boundaries using standardized error codes (`ERR_VALIDATION_FAILED`, `ERR_OVERPAYMENT_NOT_ALLOWED`, `ERR_ENTITY_IN_USE`, etc.).
- **Atomic Multi-Table Writes:** Invoice creation (`Invoices` + `InvoiceItems`) and payment logging (`Payments` + `Invoices.Status` update) execute inside explicit `SqliteTransaction` blocks.
- **Event-Driven UI Sync:** Services publish domain events only after a database commit succeeds; subscribed WinForms views refresh KPIs and grids automatically without tight form-to-form references.
- **Local Diagnostics:** Unexpected I/O or runtime errors are logged locally to `%LocalAppData%\[ProjectName]\app.log` while presenting clean messages in the UI.


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Docs/backend_architecture|Updated Version]].