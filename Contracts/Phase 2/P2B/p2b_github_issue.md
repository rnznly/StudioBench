# GitHub Issue Spec — `[P2B] Implement Embedded SQLite Data Layer & Stage 1 Core Backend (StudioProfile, Clients, Dashboard)`

| Field | Value |
| :--- | :--- |
| **Issue Title** | `[P2B] Implement Embedded SQLite Data Layer & Stage 1 Core Backend (StudioProfile, Clients, Dashboard)` |
| **Labels** | `phase-2`, `p2b`, `backend`, `sqlite`, `contracts` |
| **Assignees** | @SamHambunan (`Sam Hambunan` — Backend), @rnznly (`Reenznly` — Project Lead, Frontend & Backend) |
| **QA Reviewer** | @tuboa2 (`Efren Pongase` — Backend, QA & Documentation) |
| **Branch** | `feat/p2b-core-backend` |
| **Dependency** | `Depends on: PR #3` ([[Contracts/Phase 2/P2A/p2a_github_issue\|p2a_github_issue.md]]), `PR #4`, and `PR #5` (`1.0.3-p2b` contracts & SQLite regression suite) |
| **Repository** | `https://github.com/rnznly/StudioBench` |
| **Contracts** | [[Contracts/Phase 2/P2B/p2b_openapi\|p2b_openapi.md]] (`Contracts/Phase 2/P2B/p2b_openapi.yaml`, `1.0.3-p2b`) |

---

## Copy-Paste GitHub Issue Body

### 1. Agent Context Summary
**StudioBench** is a 100% offline **.NET 8 (`net8.0-windows`, C# 12) Windows Forms** desktop application backed by **raw `Microsoft.Data.Sqlite`** and `Data/schema.sql` (**NO EF Core**, **NO runtime HTTP server**). OpenAPI paths in [`Contracts/Phase 2/P2B/p2b_openapi.yaml`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2B/p2b_openapi.yaml) and [`Contracts/Phase 2/P2B/p2b_openapi.md`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2B/p2b_openapi.md) (`1.0.3-p2b`) map **1-to-1** to C# service methods frozen in **P2A** ([`Contracts/Phase 2/P2A/p2a_openapi.md`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2A/p2a_openapi.md); see [`Contracts/Phase 2/phase_2_overview.md`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/phase_2_overview.md)).

Slice **P2B** implements the embedded SQLite storage layer (`8` tables, `7` indexes, programmatic `PRAGMA user_version = 1`, `StudioProfile (Id = 1)` seed) and the Stage 1 core backend services (`IDatabaseInitializer`, `IAppLogger`, `IEventBus`, `IDateProvider`, `IStudioService`, `IClientService` including `UnarchiveClient`, `IDashboardService`) plus `Program.cs` composition-root wiring (global unhandled exception logging to `IAppLogger` and a Phase 3 hook placeholder for `IInvoiceService.RefreshOverdueStatuses()`).

This slice is cleanly partitioned into **two zero-file-overlap tracks** (Track B1 defines/delivers concrete `Data/Repositories/*.cs` signatures consumed by Track B2 services, because `StudioBench.Contracts` freezes only the 12 service/infra interfaces):

- **Track B1 (@SamHambunan — Sam Hambunan — SQLite Schema, Connection Factory & Repositories):**
  - `src/StudioBench/Data/schema.sql`
  - `src/StudioBench/Data/SqliteConnectionFactory.cs`
  - `src/StudioBench/Data/DatabaseInitializer.cs`
  - `src/StudioBench/Data/Repositories/StudioProfileRepository.cs`
  - `src/StudioBench/Data/Repositories/ClientRepository.cs`
  - `src/StudioBench/Data/Repositories/DashboardRepository.cs`
  - `tests/StudioBench.Tests/DatabaseInitializerTests.cs`
  - `tests/StudioBench.Tests/SolutionScaffoldSmokeTests.cs` (update P2A's placeholder check to verify all 8 tables, 7 indexes & 4 currency/snapshot triggers in `Data/schema.sql`)
- **Track B2 (@rnznly — Reenznly — Infrastructure, Validators, Services & `Program.cs` Wiring):**
  - `src/StudioBench/Services/AppLogger.cs`
  - `src/StudioBench/Services/InMemoryEventBus.cs`
  - `src/StudioBench/Services/SystemDateProvider.cs`
  - `src/StudioBench/Services/Validation/InputSanitizer.cs`
  - `src/StudioBench/Services/Validation/P2BValidators.cs`
  - `src/StudioBench/Services/StudioService.cs`
  - `src/StudioBench/Services/ClientService.cs`
  - `src/StudioBench/Services/DashboardService.cs`
  - `src/StudioBench/Services/AppBootstrapService.cs` (pass `isP2BBackendWired: true` when wired in `Program.cs`)
  - `src/StudioBench/Program.cs`

---

### 2. Exact File Ownership & Boundaries

| Track / Role | Owned Files (Create / Modify) | Strict Do-Not-Touch Boundary |
| :--- | :--- | :--- |
| **Track B1 (@SamHambunan — Sam Hambunan)** | `src/StudioBench/Data/schema.sql`, `SqliteConnectionFactory.cs`, `DatabaseInitializer.cs`, `Repositories/StudioProfileRepository.cs`, `Repositories/ClientRepository.cs`, `Repositories/DashboardRepository.cs`, `tests/StudioBench.Tests/DatabaseInitializerTests.cs`, `tests/StudioBench.Tests/SolutionScaffoldSmokeTests.cs` | Do **not** edit `StudioBench.Contracts`, `StudioBench.Models`, `Services/`, `Program.cs`, or `Contracts/` / `Docs/` |
| **Track B2 (@rnznly — Reenznly)** | `src/StudioBench/Services/AppLogger.cs`, `InMemoryEventBus.cs`, `SystemDateProvider.cs`, `Validation/InputSanitizer.cs`, `Validation/P2BValidators.cs`, `StudioService.cs`, `ClientService.cs`, `DashboardService.cs`, `AppBootstrapService.cs`, `src/StudioBench/Program.cs`, `tests/StudioBench.Tests/{InMemoryEventBusTests,StudioServiceTests,ClientServiceTests,DashboardServiceTests}.cs` | Do **not** edit `Data/`, `StudioBench.Contracts`, `StudioBench.Models`, `MainShellForm.cs`, `SolutionScaffoldSmokeTests.cs`, or `Contracts/` / `Docs/` *(note: Track B2 compiles against Track B1's `Data/Repositories/*.cs` signatures, so align/stage B1 signatures first)* |
| **QA Support (@tuboa2 — Efren Pongase)** | Review test coverage in `tests/StudioBench.Tests/` against [`Contracts/Stage 1/validation_requirements.md`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Stage%201/validation_requirements.md), [`Contracts/Phase 2/P2B/p2b_openapi.md`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2B/p2b_openapi.md), and [`Contracts/Phase 2/P2B/p2b_openapi.yaml`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2B/p2b_openapi.yaml) | **P2D owns Phase 2 QA only** — do **not** add Phase 4 Stage 2–4 boundary suites (`33` tests: `29` core + `4` variants) or Phase 3 Projects/Invoices tests yet |

#### Target Repository Layout (P2B Additions)
```text
src/StudioBench/
├── Data/
│   ├── schema.sql
│   ├── SqliteConnectionFactory.cs
│   ├── DatabaseInitializer.cs
│   └── Repositories/
│       ├── StudioProfileRepository.cs
│       ├── ClientRepository.cs
│       └── DashboardRepository.cs
├── Services/
│   ├── AppLogger.cs
│   ├── InMemoryEventBus.cs
│   ├── SystemDateProvider.cs
│   ├── StudioService.cs
│   ├── ClientService.cs
│   ├── DashboardService.cs
│   └── Validation/
│       ├── InputSanitizer.cs
│       └── P2BValidators.cs
└── Program.cs
tests/StudioBench.Tests/
├── DatabaseInitializerTests.cs
├── SolutionScaffoldSmokeTests.cs  # Track B1 updates placeholder check -> 8 tables + 7 indexes
├── InMemoryEventBusTests.cs
├── StudioServiceTests.cs
├── ClientServiceTests.cs
└── DashboardServiceTests.cs
```

---

### 3. Technical Contract & Critical Pitfalls (Read Before Coding)

1. **Seeded `OwnerName == ""` on `StudioProfile (Id = 1)` vs. `UpdateStudioProfileRequest`:**
   - `Data/schema.sql` seeds `StudioProfile (Id = 1)` with `StudioName = 'My Creative Studio'`, `OwnerName = ''`, `CurrencySymbol = '₱'`.
   - `IStudioService.GetProfile()` (`GET /studio/profile`) **must succeed** on the unconfigured seeded row and return `ownerName: ""` and `IsConfigured == false` without failing validation.
   - `IStudioService.UpdateProfile(UpdateStudioProfileRequest request)` (`PUT /studio/profile`) validates `studioName` (`2..100` chars), `ownerName` (`2..100` chars), `currencySymbol` (`1..5` chars), and optional fields, returning `ERR_VALIDATION_FAILED` (`422`) when invalid, `409 ERR_INVALID_STATE_TRANSITION` if `currencySymbol` changes after any project or invoice locks `CurrencyLocked` (within the write transaction), and `StudioProfile` (`Id = 1`, `IsConfigured == true`) on success.
   - `IStudioService.ExportBackup(destinationPath)` rejects paths resolving to active `studio.db` (or live `-wal`/`-shm` files), copies via `SqliteConnection.BackupDatabase(...)` through a temp staging path, and returns `ServiceResult<ExportResult>`.
2. **Optional Empty/Whitespace Strings, ECMA-262 Regexes & `Client.ActiveProjectsCount`:**
   - Always trim leading/trailing whitespace first (`InputSanitizer.TrimOrNull`).
   - Convert empty or whitespace-only optional fields (`email`, `phone`, `logoPath`, `paymentInstructions`, `companyName`, `notes`) to `null` **before** checking email format, `phone` regex (`^[0-9 +\-()]+$`), or `logoPath` ECMA-262 regex (`\.(?:[pP][nN][gG]|[jJ][pP][eE]?[gG])$`), so leaving an optional box blank never raises a `PATTERN` error.
   - Backup `destinationPath` uses ECMA-262 case-insensitive pattern `\.(?:[dD][bB]|[sS][qQ][lL][iI][tT][eE])$`.
   - Map `null` <-> `""` cleanly at the `StudioProfileRepository` / `ClientRepository` SQLite boundary (`TEXT NOT NULL DEFAULT ''` in `Data/schema.sql`), and compute `Client.ActiveProjectsCount` in `ClientRepository` via `LEFT JOIN Projects ON Projects.ClientId = Clients.Id AND Projects.Status IN ('InProgress', 'ForReview')`.
3. **Enforce `PRAGMA foreign_keys = ON;` on Every Connection:**
   - SQLite resets `foreign_keys` per connection. `SqliteConnectionFactory.OpenConnection()` **must** execute `PRAGMA foreign_keys = ON;` on every opened `SqliteConnection`, not just inside `DatabaseInitializer.Initialize()`.
4. **Canonical `Data/schema.sql` (`8` Tables, `7` Indexes, `4` Triggers) & Programmatic `PRAGMA user_version = 1`:**
   - Include all **8 tables** (`StudioProfile` with persistence-internal `CurrencyLocked`, `Clients`, `Projects`, `Deliverables`, `Invoices` with persistence-internal `IssuedPresentationJson` + JSON/status `CHECK`, `InvoiceItems`, `Payments`, `SchemaMigrations`), all **7 `CREATE [UNIQUE] INDEX IF NOT EXISTS`** statements (`UX_Invoices_InvoiceNumber` without inline `UNIQUE`), and all **4 triggers** (`TR_Projects_LockCurrency`, `TR_Invoices_LockCurrency`, `TR_StudioProfile_RetainCurrency`, `TR_Invoices_RetainPresentation`) verbatim from [`Docs/database_schema.md`](https://github.com/rnznly/StudioBench/blob/main/Docs/database_schema.md).
   - Keep `PRAGMA user_version` **OUT** of `Data/schema.sql`. Before any schema or seed write, `DatabaseInitializer.Initialize()` acquires the workspace lock, recovers interrupted restores, reads `PRAGMA user_version;`, and rejects newer unsupported versions (`> currentAppVersion`) or non-empty unrecognized `user_version == 0` files without writing. Only on an empty `user_version == 0` DB does it execute `Data/schema.sql`, set `PRAGMA user_version = 1;`, and insert `SchemaMigrations` (`Version = 1`, `Name = '001_InitialSchema'`, `AppliedAt = UtcNow`, `Checksum = 64-hex SHA-256`) inside one transaction.
   - Do **not** confuse SQLite integer `PRAGMA user_version` (`DatabaseInitResult.schemaVersion = 1`) with `DomainEventEnvelope.schemaVersion` (`"1.0"` string).
5. **Financial Precision (Strictly C# `decimal` + `MidpointRounding.AwayFromZero` & `INTEGER` Cents):**
   - Persist `AgreedRate`, `UnitPrice`, `TotalAmount`, and `AmountPaid` in SQLite as checked `Int64` minor-unit cents (read via `GetInt64 / 100m`, rejecting sub-cent input before conversion); never use `float`, `double`, or SQLite-side `SUM`/`*`/`-`/`=` arithmetic on `INTEGER` minor-unit money columns. Compute and sum all monetary values strictly in C# `decimal` rounded to 2 decimal places using `MidpointRounding.AwayFromZero`.
6. **Deterministic Local Dates via `IDateProvider` (`DateTimeOffset UtcNow`):**
   - Inject `IDateProvider` (`Today` returning `DateOnly` and `UtcNow` returning `DateTimeOffset`) into `DatabaseInitializer`, `DashboardRepository`, `DashboardService`, and repositories (`CreatedAt` / `AppliedAt` UTC timestamps) so `[today, today + 7 days]` (`upcomingDeadlines`) and `today > dueDate` (`overdueInvoices`) are unit-tested deterministically without relying on `DateTime.Now`.
7. **Post-Commit Synchronous FIFO Events, `Publish(DomainEventEnvelope)` & Global Exception Wiring:**
   - `StudioService` and `ClientService` emit the `7` active P2B events (`system.database.initialized`, `studio.profile.updated`, `studio.backup.created`, `client.record.created`, `client.record.updated`, `client.record.archived`, `client.record.unarchived`) via `IEventBus.Publish(DomainEventEnvelope)` **only after** SQLite commits, in strict FIFO order per [`Contracts/Stage 1/events.md`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Stage%201/events.md) and [`Contracts/Stage 1/events_schema.md`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Stage%201/events_schema.md).
   - `InMemoryEventBus` wraps each subscriber invocation in `try/catch` and logs exceptions to `IAppLogger` (`AppLogger`) without rolling back SQLite writes or stopping remaining subscribers.
   - `Program.cs` wires `Application.ThreadException` and `AppDomain.CurrentDomain.UnhandledException` to log unhandled errors via `IAppLogger.LogError(...)` and display a sanitized, non-leaking error dialog, constructs `AppBootstrapService(..., eventBus: bus, isP2BBackendWired: true)`, and includes a Phase 3 hook comment showing where `IInvoiceService.RefreshOverdueStatuses()` executes after startup `DatabaseInitializer.Initialize()`.
8. **Strict Negative Scope (Do NOT Implement):**
   - **NO EF Core / NO EF Core migrations** (raw `Microsoft.Data.Sqlite` parameterized queries only).
   - **NO Phase 3 services/repos** (`IProjectService`, `IInvoiceService` including `PUT /invoices/{invoiceId}` and `RefreshOverdueStatuses()`, `IPdfExportService`, `ProjectRepository`, `DeliverableRepository`, `InvoiceRepository`, `PaymentRepository`).
   - **NO Stage 2–4 ops** (`GET /clients/{id}`, `GET /clients/{id}/summary`, `POST /studio/restore`, `GET /system/health`, `GET /system/release/manifest`, `POST /invoices/{id}/void`, CSV/diagnostics/demo-data ops, `MigrationService`, `DemoSeedService`).
   - **NO P2C WinForms UI** (`Assets/Fonts/*.ttf`, CodeAnastasya Minimal views/forms, `ErrorProvider` UI wiring).

---

### 4. Acceptance Criteria Checklist
- [ ] `Data/schema.sql` creates `%LocalAppData%\StudioBench\studio.db` (or test-injected path) idempotently with all 8 tables (`CurrencyLocked` on `StudioProfile`, `CurrencySymbol` + `IssuedPresentationJson` + `LastOverdueAlertDate` on `Invoices`, no inline `UNIQUE` on `InvoiceNumber`), all 7 indexes (`UX_Invoices_InvoiceNumber` etc.), all 4 triggers (`TR_Projects_LockCurrency`, `TR_Invoices_LockCurrency`, `TR_StudioProfile_RetainCurrency`, `TR_Invoices_RetainPresentation`), `PRAGMA foreign_keys = ON;`, and `StudioProfile (Id = 1, CurrencySymbol = '₱', CurrencyLocked = 0)`, while keeping `PRAGMA user_version` OUT of `Data/schema.sql`; `SolutionScaffoldSmokeTests.cs` verifies the 8 tables, 7 indexes, and 4 triggers.
- [ ] `DatabaseInitializer.Initialize()` recovers any interrupted restore, rejects newer unsupported versions and non-empty unrecognized `user_version == 0` files without writing, reads `PRAGMA user_version;` inside a transaction, sets `PRAGMA user_version = 1;` + inserts `SchemaMigrations (Version = 1, Name = '001_InitialSchema')` only when `user_version == 0`, returns `DatabaseInitResult` (`tableCount == 8`, `schemaVersion == 1`, `foreignKeysEnabled == true`), and calls `IEventBus.Publish(DomainEventEnvelope)` for `system.database.initialized` (`schemaVersion: "1.0"`).
- [ ] `IStudioService` implements `GetProfile()` (returning seeded `OwnerName == ""` and `IsConfigured == false` cleanly), `UpdateProfile(UpdateStudioProfileRequest)` (validating `2..100` `studioName`/`ownerName`, enforcing `409 ERR_INVALID_STATE_TRANSITION` if `currencySymbol` changes after first project/invoice, optional `email`/`phone`/`logoPath`, emitting `studio.profile.updated`), and `ExportBackup(destinationPath)` returning `ServiceResult<ExportResult>` (validating `\.(?:[dD][bB]|[sS][qQ][lL][iI][tT][eE])$`, blocking active `studio.db` overwrite, using `SqliteConnection.BackupDatabase` via temp path, emitting `studio.backup.created`).
- [ ] `IClientService` implements `ListClients(search, includeArchived)` (default `includeArchived = false`, populating `Client.ActiveProjectsCount`), `CreateClient()`, `UpdateClient()` (`404 ERR_NOT_FOUND` on unknown ID), `ArchiveClient()` (`IsArchived = 1`, emitting `client.record.archived`), and `UnarchiveClient()` (`IsArchived = 0`, emitting `client.record.unarchived`).
- [ ] `IDashboardService.GetSummary()` uses `IDateProvider` (`DateOnly Today`, `DateTimeOffset UtcNow`), aggregates `InProgress | ForReview` projects, 7-day local `upcomingDeadlines`, and C# `decimal` sums across `Unpaid | Partial | Overdue` invoices (excluding `Draft`, `Paid`, `Void`), and returns zeroed totals / empty lists on a fresh database.
- [ ] `InMemoryEventBus` delivers `DomainEventEnvelope` instances synchronously post-commit in FIFO order and isolates subscriber exceptions via `IAppLogger`.
- [ ] Unit and integration tests pass in `tests/StudioBench.Tests/` (`DatabaseInitializerTests`, updated `SolutionScaffoldSmokeTests`, `InMemoryEventBusTests`, `StudioServiceTests`, `ClientServiceTests`, `DashboardServiceTests`) against isolated temp SQLite DBs and fake `IDateProvider` (validated against [`Contracts/Stage 1/validation_requirements.md`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Stage%201/validation_requirements.md)).
- [ ] `Program.cs` composes `AppLogger`, `InMemoryEventBus`, `SqliteConnectionFactory`, `DatabaseInitializer`, repositories, services, `AppBootstrapService(..., eventBus, isP2BBackendWired: true)`, global exception handlers (`Application.ThreadException` / `UnhandledException` -> `IAppLogger.LogError`), and the Phase 3 `RefreshOverdueStatuses()` startup hook comment cleanly without breaking `MainShellForm`.

---

### 5. Verification Commands
```powershell
dotnet restore StudioBench.sln
dotnet build StudioBench.sln -c Release --no-restore
dotnet test StudioBench.sln -c Release --no-build --verbosity normal
```

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Phase 2 Slice Docs:** [[Contracts/Phase 2/phase_2_overview|phase_2_overview.md]], [[Contracts/Phase 2/P2B/p2b_openapi|p2b_openapi.md]], [[Contracts/Phase 2/P2A/p2a_openapi|p2a_openapi.md]], [[Contracts/Phase 2/P2A/p2a_github_issue|p2a_github_issue.md]]
- **Stage 1 Canonical Baseline:** [[Contracts/Stage 1/contracts_stage_1|Stage 1 Contracts]], [[Contracts/Stage 1/openapi|Stage 1 openapi.md]], [[Contracts/Stage 1/validation_requirements|validation_requirements.md]], [[Contracts/Stage 1/events|events.md]], [[Contracts/Stage 1/events_schema|events_schema.md]]
- **Architecture & Database Docs:** [[Docs/database_schema|database_schema.md]], [[Docs/backend_architecture|backend_architecture.md]], [[Docs/mvp_implementation_plan|mvp_implementation_plan.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]]
