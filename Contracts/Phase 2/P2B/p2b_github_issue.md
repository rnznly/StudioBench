# GitHub Issue Spec — `[P2B] Implement Embedded SQLite Data Layer & Stage 1 Core Backend (StudioProfile, Clients, Dashboard)`

| Field | Value |
| :--- | :--- |
| **Issue Title** | `[P2B] Implement Embedded SQLite Data Layer & Stage 1 Core Backend (StudioProfile, Clients, Dashboard)` |
| **Labels** | `phase-2`, `p2b`, `backend`, `sqlite`, `contracts` |
| **Assignees** | @SamHambunan (`Sam Hambunan` — Backend), @rnznly (`Reenznly` — Project Lead, Frontend & Backend) |
| **QA Reviewer** | @tuboa2 (`Efren Pongase` — Backend, QA & Documentation) |
| **Branch** | `feat/p2b-core-backend` |
| **Dependency** | `Depends on: #[P2A]` ([[Contracts/Phase 2/P2A/p2a_github_issue\|p2a_github_issue.md]]) |
| **Repository** | `https://github.com/rnznly/StudioBench` |
| **Contracts** | [[Contracts/Phase 2/P2B/p2b_openapi\|p2b_openapi.md]] (`Contracts/Phase 2/P2B/p2b_openapi.yaml`, `1.0.2-p2b`) |

---

## Copy-Paste GitHub Issue Body

### 1. Agent Context Summary
**StudioBench** is a 100% offline **.NET 8 (`net8.0-windows`, C# 12) Windows Forms** desktop application backed by **raw `Microsoft.Data.Sqlite`** and `Data/schema.sql` (**NO EF Core**, **NO runtime HTTP server**). OpenAPI paths in [`Contracts/Phase 2/P2B/p2b_openapi.yaml`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2B/p2b_openapi.yaml) and [`Contracts/Phase 2/P2B/p2b_openapi.md`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2B/p2b_openapi.md) (`1.0.2-p2b`) map **1-to-1** to C# service methods frozen in **P2A** ([`Contracts/Phase 2/P2A/p2a_openapi.md`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2A/p2a_openapi.md); see [`Contracts/Phase 2/phase_2_overview.md`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/phase_2_overview.md)).

Slice **P2B** implements the embedded SQLite storage layer (`8` tables, `7` indexes, `PRAGMA user_version = 1`, `StudioProfile (Id = 1)` seed) and the Stage 1 core backend services (`IDatabaseInitializer`, `IAppLogger`, `IEventBus`, `IDateProvider`, `IStudioService`, `IClientService`, `IDashboardService`) plus `Program.cs` composition-root wiring.

This slice is cleanly partitioned into **two zero-overlap tracks** so `@SamHambunan` (Sam Hambunan) and `@rnznly` (Reenznly) — or 1–2 coding agents — can work concurrently without merge conflicts:

- **Track B1 (@SamHambunan — Sam Hambunan — SQLite Schema, Connection Factory & Repositories):**
  - `src/StudioBench/Data/schema.sql`
  - `src/StudioBench/Data/SqliteConnectionFactory.cs`
  - `src/StudioBench/Data/DatabaseInitializer.cs`
  - `src/StudioBench/Data/Repositories/StudioProfileRepository.cs`
  - `src/StudioBench/Data/Repositories/ClientRepository.cs`
  - `src/StudioBench/Data/Repositories/DashboardRepository.cs`
- **Track B2 (@rnznly — Reenznly — Infrastructure, Validators, Services & `Program.cs` Wiring):**
  - `src/StudioBench/Services/AppLogger.cs`
  - `src/StudioBench/Services/InMemoryEventBus.cs`
  - `src/StudioBench/Services/SystemDateProvider.cs`
  - `src/StudioBench/Services/Validation/InputSanitizer.cs`
  - `src/StudioBench/Services/Validation/P2BValidators.cs`
  - `src/StudioBench/Services/StudioService.cs`
  - `src/StudioBench/Services/ClientService.cs`
  - `src/StudioBench/Services/DashboardService.cs`
  - `src/StudioBench/Program.cs`

---

### 2. Exact File Ownership & Boundaries

| Track / Role | Owned Files (Create / Modify) | Strict Do-Not-Touch Boundary |
| :--- | :--- | :--- |
| **Track B1 (@SamHambunan — Sam Hambunan)** | `src/StudioBench/Data/schema.sql`, `SqliteConnectionFactory.cs`, `DatabaseInitializer.cs`, `Repositories/StudioProfileRepository.cs`, `Repositories/ClientRepository.cs`, `Repositories/DashboardRepository.cs`, `tests/StudioBench.Tests/DatabaseInitializerTests.cs` | Do **not** edit `StudioBench.Contracts`, `StudioBench.Models`, `Services/`, `Program.cs`, or `Contracts/` / `Docs/` |
| **Track B2 (@rnznly — Reenznly)** | `src/StudioBench/Services/AppLogger.cs`, `InMemoryEventBus.cs`, `SystemDateProvider.cs`, `Validation/InputSanitizer.cs`, `Validation/P2BValidators.cs`, `StudioService.cs`, `ClientService.cs`, `DashboardService.cs`, `src/StudioBench/Program.cs`, `tests/StudioBench.Tests/{InMemoryEventBusTests,StudioServiceTests,ClientServiceTests,DashboardServiceTests}.cs` | Do **not** edit `Data/`, `StudioBench.Contracts`, `StudioBench.Models`, `MainShellForm.cs`, or `Contracts/` / `Docs/` |
| **QA Support (@tuboa2 — Efren Pongase)** | Review test coverage in `tests/StudioBench.Tests/` against [`Contracts/Stage 1/validation_requirements.md`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Stage%201/validation_requirements.md), [`Contracts/Phase 2/P2B/p2b_openapi.md`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2B/p2b_openapi.md), and [`Contracts/Phase 2/P2B/p2b_openapi.yaml`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Phase%202/P2B/p2b_openapi.yaml) | Do **not** add Stage 2–4 boundary suites (`P2D`) or Phase 3 Projects/Invoices tests yet |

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
├── InMemoryEventBusTests.cs
├── StudioServiceTests.cs
├── ClientServiceTests.cs
└── DashboardServiceTests.cs
```

---

### 3. Technical Contract & Critical Pitfalls (Read Before Coding)

1. **Seeded `OwnerName == ""` on `StudioProfile (Id = 1)` vs. `PUT /studio/profile` Validation:**
   - `Data/schema.sql` seeds `StudioProfile (Id = 1)` with `StudioName = 'My Creative Studio'`, `OwnerName = ''`, `CurrencySymbol = '₱'`.
   - `IStudioService.GetProfile()` (`GET /studio/profile`) **must succeed** on the unconfigured seeded row and return `ownerName: ""` without failing validation.
   - `IStudioService.UpdateProfile(profile)` (`PUT /studio/profile`) validates `studioName` (`2..100` chars), `ownerName` (`2..100` chars), `currencySymbol` (`1..5` chars), and optional fields, returning `ERR_VALIDATION_FAILED` (`422`) when invalid.
2. **Optional Empty/Whitespace Strings vs. Format/Regex Validation:**
   - Always trim leading/trailing whitespace first (`InputSanitizer.TrimOrNull`).
   - Convert empty or whitespace-only optional fields (`email`, `phone`, `logoPath`, `paymentInstructions`, `companyName`, `notes`) to `null` **before** checking email format, `phone` regex (`^[0-9 +\-()]+$`), or `logoPath` regex (`\.(png|PNG|jpg|JPG|jpeg|JPEG)$`), so leaving an optional box blank never raises a `PATTERN` error.
   - Map `null` <-> `""` cleanly at the `StudioProfileRepository` / `ClientRepository` SQLite boundary (`TEXT NOT NULL DEFAULT ''` in `Data/schema.sql`).
3. **Enforce `PRAGMA foreign_keys = ON;` on Every Connection:**
   - SQLite resets `foreign_keys` per connection. `SqliteConnectionFactory.OpenConnection()` **must** execute `PRAGMA foreign_keys = ON;` on every opened `SqliteConnection`, not just inside `DatabaseInitializer.Initialize()`.
4. **Canonical `Data/schema.sql` + `PRAGMA user_version = 1` + `SchemaMigrations`:**
   - Include all **8 tables** (`StudioProfile`, `Clients`, `Projects`, `Deliverables`, `Invoices`, `InvoiceItems`, `Payments`, `SchemaMigrations`) and **7 indexes** verbatim from [`Docs/database_schema.md`](https://github.com/rnznly/StudioBench/blob/main/Docs/database_schema.md).
   - Execute `PRAGMA user_version = 1;` and `INSERT OR IGNORE INTO SchemaMigrations (Version, Name, AppliedAt, Checksum) ...` (`Version = 1`).
   - Do **not** confuse SQLite integer `PRAGMA user_version` (`DatabaseInitResult.schemaVersion = 1`) with `DomainEventEnvelope.schemaVersion` (`"1.0"` string).
5. **Financial Precision (`decimal` + `MidpointRounding.AwayFromZero`):**
   - Never use `float` or `double` for monetary calculations in `DashboardRepository` or `DashboardService`. Round all amounts to 2 decimal places using `MidpointRounding.AwayFromZero`.
6. **Deterministic Local Dates via `IDateProvider`:**
   - Inject `IDateProvider` (`Today` returning `DateOnly` and `UtcNow` returning `DateTime`) into `DashboardRepository` / `DashboardService` (and `CreatedAt` / `AppliedAt` UTC timestamps) so `[today, today + 7 days]` (`upcomingDeadlines`) and `today > dueDate` (`overdueInvoices`) are unit-tested deterministically without relying on `DateTime.Now`.
7. **Post-Commit Synchronous FIFO Events & Exception Isolation:**
   - `StudioService` and `ClientService` emit events (`studio.profile.updated`, `studio.backup.created`, `client.record.created`, `client.record.updated`, `client.record.archived`) via `IEventBus` (`InMemoryEventBus`) **only after** SQLite commits, in strict FIFO order per [`Contracts/Stage 1/events.md`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Stage%201/events.md) and [`Contracts/Stage 1/events_schema.md`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Stage%201/events_schema.md).
   - `InMemoryEventBus` wraps each subscriber invocation in `try/catch` and logs exceptions to `AppLogger` without rolling back SQLite writes or stopping remaining subscribers.
8. **Strict Negative Scope (Do NOT Implement):**
   - **NO EF Core / NO EF Core migrations** (raw `Microsoft.Data.Sqlite` parameterized queries only).
   - **NO `unarchive` endpoint** (`POST /clients/{clientId}/unarchive` does not exist in Stage 1).
   - **NO Phase 3 services/repos** (`IProjectService`, `IInvoiceService`, `IPdfExportService`, `ProjectRepository`, `DeliverableRepository`, `InvoiceRepository`, `PaymentRepository`).
   - **NO Stage 2–4 ops** (`GET /clients/{id}`, `GET /clients/{id}/summary`, `POST /studio/restore`, `GET /system/health`, `POST /invoices/{id}/void`, CSV/diagnostics exports, `MigrationService`, `DemoSeedService`).
   - **NO P2C WinForms UI** (`Assets/Fonts/*.ttf`, CodeAnastasya Minimal views/forms, `ErrorProvider` UI wiring).

---

### 4. Acceptance Criteria Checklist
- [ ] `Data/schema.sql` creates `%LocalAppData%\StudioBench\studio.db` (or test-injected path) idempotently with all 8 tables, 7 indexes, `PRAGMA foreign_keys = ON;`, `PRAGMA user_version = 1`, `SchemaMigrations` row `Version = 1`, and `StudioProfile (Id = 1, CurrencySymbol = '₱')`.
- [ ] `DatabaseInitializer.Initialize()` returns `DatabaseInitResult` (`tableCount == 8`, `schemaVersion == 1`, `foreignKeysEnabled == true`) and publishes `system.database.initialized` (`schemaVersion: "1.0"`).
- [ ] `IStudioService` implements `GetProfile()` (returning seeded `OwnerName == ""` cleanly), `UpdateProfile()` (validating `2..100` `studioName`/`ownerName`, optional `email`/`phone`/`logoPath`, emitting `studio.profile.updated`), and `ExportBackup()` (validating `\.(db|DB|sqlite|SQLITE)$`, using `SqliteConnection.BackupDatabase`, emitting `studio.backup.created`).
- [ ] `IClientService` implements `ListClients(search, includeArchived)` (default `includeArchived = false`), `CreateClient()`, `UpdateClient()` (`404 ERR_NOT_FOUND` on unknown ID), and `ArchiveClient()` (`IsArchived = 1`, preserving linked records, emitting `client.record.archived`).
- [ ] `IDashboardService.GetSummary()` uses `IDateProvider`, aggregates `InProgress | ForReview` projects, 7-day local `upcomingDeadlines`, and `Unpaid | Partial | Overdue` invoices (excluding `Draft`, `Paid`, `Void`), and returns zeroed totals / empty lists on a fresh database.
- [ ] `InMemoryEventBus` delivers events synchronously post-commit in FIFO order and isolates subscriber exceptions via `AppLogger`.
- [ ] Unit and integration tests pass in `tests/StudioBench.Tests/` (`DatabaseInitializerTests`, `InMemoryEventBusTests`, `StudioServiceTests`, `ClientServiceTests`, `DashboardServiceTests`) against isolated temp SQLite DBs and fake `IDateProvider` (validated against [`Contracts/Stage 1/validation_requirements.md`](https://github.com/rnznly/StudioBench/blob/main/Contracts/Stage%201/validation_requirements.md)).
- [ ] `Program.cs` composes `AppLogger`, `InMemoryEventBus`, `SqliteConnectionFactory`, `DatabaseInitializer`, repositories, and services cleanly without breaking the minimal P2A `MainShellForm` build.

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
