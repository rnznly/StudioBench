# Phase 2 Slice B (P2B) OpenAPI Service Contract — Embedded SQLite & Stage 1 Core Backend

| Field | Value |
| :--- | :--- |
| **Document ID** | `PHASE2-P2B-OPENAPI` |
| **Contract Version** | `1.0.2-p2b` |
| **Parent Contracts** | [[Contracts/Stage 1/openapi\|openapi.md]] (`Contracts/Stage 1/openapi.yaml`, `1.0.2-stage1`) & [[Docs/database_schema\|database_schema.md]] |
| **Working Project** | `StudioBench` |
| **Repository** | `https://github.com/rnznly/StudioBench` |
| **Owners** | Sam Hambunan ([`@SamHambunan`](https://github.com/SamHambunan) — Backend) · Reenznly ([`@rnznly`](https://github.com/rnznly) — Project Lead, Frontend & Backend) · Efren Pongase ([`@tuboa2`](https://github.com/tuboa2) — Backend, QA & Documentation) |
| **Status** | Ready for Implementation |

> **Synced Machine-Readable Spec:** `Contracts/Phase 2/P2B/p2b_openapi.yaml` matches the fenced `yaml` specification at the bottom of this note **1-to-1**.

---

## 1. Slice Scope & OpenAPI-to-C# Mapping (`7` Paths / `9` Operations)

Phase 2 Slice B (**P2B**) implements the embedded SQLite persistence layer (`Microsoft.Data.Sqlite` + `Data/schema.sql` + `PRAGMA user_version = 1`) and the Stage 1 core backend services for **System Initialization**, **Dashboard Summary**, **Studio Settings & Backup**, and **Clients CRUD/Archive** — using the frozen interfaces and DTOs defined in [[Contracts/Phase 2/P2A/p2a_openapi|p2a_openapi.md]].

| OpenAPI Tag | Method & Path | `operationId` | C# Interface Method | Implementing Service / Data Component |
| :--- | :--- | :--- | :--- | :--- |
| `System` | `POST /system/database/initialize` | `initializeDatabase` | `IDatabaseInitializer.Initialize()` | `DatabaseInitializer` (`Data/schema.sql`, `SqliteConnectionFactory`) |
| `Dashboard` | `GET /dashboard/summary` | `getDashboardSummary` | `IDashboardService.GetSummary()` | `DashboardService` + `DashboardRepository` |
| `Studio` | `GET /studio/profile` | `getStudioProfile` | `IStudioService.GetProfile()` | `StudioService` + `StudioProfileRepository` |
| `Studio` | `PUT /studio/profile` | `updateStudioProfile` | `IStudioService.UpdateProfile(StudioProfile)` | `StudioService` + `StudioProfileRepository` |
| `Studio` | `POST /studio/backup` | `exportDatabaseBackup` | `IStudioService.ExportBackup(destinationPath)` | `StudioService` (`SqliteConnection.BackupDatabase`) |
| `Clients` | `GET /clients` | `listClients` | `IClientService.ListClients(search, includeArchived)` | `ClientService` + `ClientRepository` |
| `Clients` | `POST /clients` | `createClient` | `IClientService.CreateClient(CreateClientRequest)` | `ClientService` + `ClientRepository` |
| `Clients` | `PUT /clients/{clientId}` | `updateClient` | `IClientService.UpdateClient(clientId, CreateClientRequest)` | `ClientService` + `ClientRepository` |
| `Clients` | `POST /clients/{clientId}/archive` | `archiveClient` | `IClientService.ArchiveClient(clientId)` | `ClientService` + `ClientRepository` |

---

## 2. Embedded SQLite Contract (`Data/schema.sql` + `PRAGMA user_version = 1`)

Per [[Docs/database_schema|database_schema.md]], `DatabaseInitializer.Initialize()` executes `Data/schema.sql` via raw `Microsoft.Data.Sqlite` (zero EF Core) at `%LocalAppData%\StudioBench\studio.db` (or a test-injected path via `SqliteConnectionFactory`):

- **Connection Integrity:** `SqliteConnectionFactory` executes `PRAGMA foreign_keys = ON;` on **every** opened `SqliteConnection`.
- **Canonical 8 Tables & 7 Indexes:**
  - **8 Tables:** `StudioProfile`, `Clients`, `Projects`, `Deliverables`, `Invoices`, `InvoiceItems`, `Payments`, `SchemaMigrations`.
  - **7 Performance Indexes:** `UX_Invoices_InvoiceNumber` (`UNIQUE`), `IX_Projects_ClientId`, `IX_Projects_Status_DueDate`, `IX_Deliverables_ProjectId`, `IX_Invoices_ClientId`, `IX_Invoices_Status_DueDate`, `IX_Payments_InvoiceId`.
- **Initial Seeds & Versioning:**
  - Seeds singleton `StudioProfile (Id = 1)` with `StudioName = 'My Creative Studio'`, `OwnerName = ''`, `Email = ''`, `Phone = ''`, `LogoPath = ''`, `PaymentInstructions = ''`, and `CurrencySymbol = '₱'`.
  - Sets `PRAGMA user_version = 1;` and inserts baseline `SchemaMigrations` row (`Version = 1`, `Name = '001_InitialSchema'`, `AppliedAt` UTC ISO-8601, `Checksum` SHA-256 hex).
- **Version Field Disambiguation:** SQLite `PRAGMA user_version` (`1` in P2B, returned in `DatabaseInitResult.schemaVersion`) is an **integer** database schema version, distinct from `DomainEventEnvelope.schemaVersion` (which is the **string** `"1.0"`).

---

## 3. Validation, Mapping & Business-Logic Contracts

All field constraints, regexes, error codes, and `fieldErrors[].rule` values match [[Contracts/Stage 1/validation_requirements|validation_requirements.md]] and `Contracts/Stage 1/openapi.yaml` verbatim:

1. **Seeded `StudioProfile.OwnerName == ""` vs. `PUT /studio/profile`:**
   - `Data/schema.sql` seeds `StudioProfile (Id = 1)` with `OwnerName = ''`.
   - `GET /studio/profile` (`IStudioService.GetProfile()`) **must never reject** this initial seeded row — return `ownerName: ""` cleanly until configured.
   - `PUT /studio/profile` (`IStudioService.UpdateProfile(...)`) enforces `ownerName` (`2..100` chars) and `studioName` (`2..100` chars) after whitespace trimming.
2. **String Sanitization & SQLite `""` <-> Nullable DTO Mapping:**
   - Trim leading and trailing whitespace on all incoming strings before validation and persistence.
   - Empty or whitespace-only **required** strings fail with `ERR_VALIDATION_FAILED` (`422`, rule `REQUIRED` or `MIN_LENGTH`).
   - Empty or whitespace-only **optional** strings (`email`, `phone`, `logoPath`, `paymentInstructions`, `companyName`, `notes`) normalize to `null` before regex/format validation so blank optional fields never trigger `PATTERN` errors; store `null` as `""` in SQLite `TEXT NOT NULL DEFAULT ''` columns and map `""` back to `null` when reading DTOs.
3. **`DashboardSummary` Local-Date (`IDateProvider`) & `Void`-Exclusion Rules:**
   - Inject `IDateProvider` (`Today` returning `DateOnly`, plus `UtcNow` returning `DateTime`) so `today` uses local calendar time (`DateOnly.FromDateTime(DateTime.Now)` in production; deterministic fake in tests).
   - `activeProjectsCount`: count of `Projects` where `Status IN ('InProgress', 'ForReview')`.
   - `pendingDeliverablesCount`: count of `Deliverables` where `IsCompleted = 0` for projects in `('InProgress', 'ForReview')`.
   - `upcomingDeadlines`: active projects (`InProgress` or `ForReview`) with non-null `DueDate` in `[today, today + 7 days]`.
   - `totalUnpaidAmount` / `overdueInvoicesCount` / `overdueInvoices`: computed across `Invoices` in `('Unpaid', 'Partial', 'Overdue')` — explicitly excluding `'Draft'`, `'Paid'`, and `'Void'` (even though `Data/schema.sql` already includes `'Void'` in `Invoices.Status` for Stage 2 forward compatibility).
   - Monetary sums and `remainingBalance` use C# `decimal` rounded to 2 decimal places via `MidpointRounding.AwayFromZero`.

---

## 4. Active P2B Domain Events (`6` of `17` Stage 1 Events) & `InMemoryEventBus`

All 6 events below conform strictly to [[Contracts/Stage 1/events_schema|events_schema.md]] (`schemaVersion: "1.0"`) and [[Contracts/Stage 1/events|events.md]]:

| Event Type | Producer | Trigger Condition | Canonical Payload Fields (per [[Contracts/Stage 1/events\|events.md]]) |
| :--- | :--- | :--- | :--- |
| `system.database.initialized` | `DatabaseInitializer` | Startup DB check/seed finishes | `databasePath`, `schemaVersion` (`int`), `tableCount` (`8`), `isFirstLaunch` (`bool`), `foreignKeysEnabled` (`bool`) |
| `studio.profile.updated` | `StudioService` | `PUT /studio/profile` succeeds | `studioName`, `ownerName`, `currencySymbol`, optional `logoPath` (`string \| null`) |
| `studio.backup.created` | `StudioService` | `POST /studio/backup` succeeds | `destinationPath`, `bytesWritten` (`long`), optional `tableCount` (`int`) |
| `client.record.created` | `ClientService` | `POST /clients` succeeds | `clientId`, `fullName`, optional `companyName` (`string \| null`) |
| `client.record.updated` | `ClientService` | `PUT /clients/{clientId}` succeeds | `clientId`, `fullName`, optional `companyName` (`string \| null`) |
| `client.record.archived` | `ClientService` | `POST /clients/{clientId}/archive` succeeds | `clientId`, `fullName`, `isArchived` (`true`) |

- **`InMemoryEventBus` Delivery Rules:** Publish events **synchronously in strict FIFO order only after** the SQLite operation/transaction commits. Wrap every subscriber callback in an isolated `try/catch` logged via `AppLogger` so a failing UI listener never aborts other subscribers or rolls back persistence.

---

## 5. Deferred Out of P2B (Strict Slice Boundary)

Do **not** implement any of the following in P2B:
- **Phase 3 (Core Projects, Deliverables, Invoices, Payments & QuestPDF):** `IProjectService`, `IInvoiceService`, `IPdfExportService`, `ProjectRepository`, `DeliverableRepository`, `InvoiceRepository`, `PaymentRepository`, and the remaining 14 Stage 1 endpoints (`/projects*`, `/deliverables/*`, `/invoices*`).
- **Stages 2–4 Operational Capabilities:** Single-record lookups (`GET /{clients,projects,invoices}/{id}`), `GET /clients/{clientId}/summary`, `DELETE /deliverables/{deliverableId}`, `POST /invoices/{invoiceId}/void`, `POST /studio/restore`, `GET /system/health`, `GET /system/version`, `POST /system/first-launch/verify`, `POST /system/diagnostics/export`, `POST /reports/revenue/export-csv`, `MigrationService`, `DemoSeedService`, `GET /system/release-manifest`, `ERR_INVALID_BACKUP_FILE`, `ERR_DATABASE_LOCKED`, or Stage 3–4 error codes.
- **Non-Stage-1 Endpoints:** No `POST /clients/{clientId}/unarchive` endpoint exists in Stage 1.
- **P2C (UI Layer):** CodeAnastasya Minimal views (`DashboardView`, `ClientsView`, `ProjectsView`, `InvoicesView`, `SettingsView`), bundled `Assets/Fonts/*.ttf`, and `ErrorProvider` wiring.
- **P2D (QA & Release Packaging):** Full 24-test boundary suite ([[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]]) and `installer/setup.iss`.

---

## 6. Canonical P2B OpenAPI 3.0.3 Specification (`1.0.2-p2b`)

```yaml
openapi: 3.0.3
info:
  title: StudioBench — Phase 2 Slice B (P2B) Core SQLite & Stage 1 Backend Service Contract
  version: 1.0.2-p2b
  description: >
    Executable Phase 2 Slice B (P2B) local C# .NET 8 WinForms service contract covering
    embedded SQLite initialization (Data/schema.sql + PRAGMA user_version = 1),
    StudioProfile settings/backup, Clients CRUD/archive, and DashboardSummary aggregation.
    Parent contracts: Contracts/Stage 1/openapi.yaml (1.0.2-stage1) and Docs/database_schema.md.
    Note: P2B SQLite PRAGMA user_version (1) is an integer database schema version, distinct from
    DomainEventEnvelope.schemaVersion ("1.0" string).
paths:
  /system/database/initialize:
    post:
      tags: [System]
      operationId: initializeDatabase
      summary: Initialize local SQLite database, run Data/schema.sql, set PRAGMA user_version = 1, and seed StudioProfile (Id = 1)
      description: >
        Creates %LocalAppData%\StudioBench\studio.db (or a test-injected database path),
        enforces PRAGMA foreign_keys = ON;, executes Data/schema.sql (8 tables + 7 indexes +
        StudioProfile Id=1 seed with CurrencySymbol = "₱"), sets PRAGMA user_version = 1
        and baseline SchemaMigrations row (Version = 1), and emits system.database.initialized.
      responses:
        '200':
          description: Database initialization status
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/DatabaseInitResult'
        '500':
          $ref: '#/components/responses/StorageError'

  /dashboard/summary:
    get:
      tags: [Dashboard]
      operationId: getDashboardSummary
      summary: Retrieve KPI totals, upcoming deadlines (7 local days), and overdue invoices
      description: >
        Uses injected IDateProvider for local calendar today checks and excludes Draft, Paid,
        and Void invoices from unpaid/overdue aggregates. Returns zeros and empty arrays on
        a freshly initialized database.
      responses:
        '200':
          description: Dashboard summary payload
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/DashboardSummary'

  /studio/profile:
    get:
      tags: [Studio]
      operationId: getStudioProfile
      summary: Retrieve studio branding and invoice footer settings
      description: >
        Returns the singleton StudioProfile (Id = 1). On an unconfigured seeded database,
        ownerName is "" and optional fields map SQLite "" to null; GET must never reject
        the initial seeded profile.
      responses:
        '200':
          description: Studio profile record
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/StudioProfile'
    put:
      tags: [Studio]
      operationId: updateStudioProfile
      summary: Update studio profile settings
      requestBody:
        required: true
        content:
          application/json:
            schema:
              $ref: '#/components/schemas/StudioProfile'
      responses:
        '200':
          description: Updated studio profile
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/StudioProfile'
        '422':
          $ref: '#/components/responses/ValidationError'

  /studio/backup:
    post:
      tags: [Studio]
      operationId: exportDatabaseBackup
      summary: Export a safe copy of the local SQLite database file
      requestBody:
        required: true
        content:
          application/json:
            schema:
              type: object
              required: [destinationPath]
              properties:
                destinationPath:
                  type: string
                  minLength: 1
                  pattern: '\.(db|DB|sqlite|SQLITE)$'
                  description: Non-empty local destination file path (.db or .sqlite) for the SQLite backup.
      responses:
        '200':
          description: Backup completed
        '422':
          $ref: '#/components/responses/ValidationError'
        '500':
          $ref: '#/components/responses/StorageError'

  /clients:
    get:
      tags: [Clients]
      operationId: listClients
      summary: List clients with optional search text and archive filter
      parameters:
        - name: search
          in: query
          schema: { type: string }
        - name: includeArchived
          in: query
          schema: { type: boolean, default: false }
      responses:
        '200':
          description: List of clients
          content:
            application/json:
              schema:
                type: array
                items:
                  $ref: '#/components/schemas/Client'
    post:
      tags: [Clients]
      operationId: createClient
      summary: Create a new client
      requestBody:
        required: true
        content:
          application/json:
            schema:
              $ref: '#/components/schemas/CreateClientRequest'
      responses:
        '201':
          description: Client created
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/Client'
        '422':
          $ref: '#/components/responses/ValidationError'

  /clients/{clientId}:
    put:
      tags: [Clients]
      operationId: updateClient
      summary: Update client details
      parameters:
        - name: clientId
          in: path
          required: true
          schema: { type: integer }
      requestBody:
        required: true
        content:
          application/json:
            schema:
              $ref: '#/components/schemas/CreateClientRequest'
      responses:
        '200':
          description: Client updated
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/Client'
        '404':
          $ref: '#/components/responses/NotFoundError'
        '422':
          $ref: '#/components/responses/ValidationError'

  /clients/{clientId}/archive:
    post:
      tags: [Clients]
      operationId: archiveClient
      summary: Soft-archive a client while preserving historical projects and invoices
      parameters:
        - name: clientId
          in: path
          required: true
          schema: { type: integer }
      responses:
        '200':
          description: Client archived
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/Client'
        '404':
          $ref: '#/components/responses/NotFoundError'

components:
  schemas:
    DatabaseInitResult:
      type: object
      required: [databasePath, schemaVersion, tableCount, isFirstLaunch, foreignKeysEnabled]
      properties:
        databasePath: { type: string }
        schemaVersion:
          type: integer
          minimum: 1
          description: SQLite PRAGMA user_version integer (1 on P2B baseline, distinct from DomainEventEnvelope.schemaVersion string "1.0").
        tableCount: { type: integer, minimum: 0 }
        isFirstLaunch: { type: boolean }
        foreignKeysEnabled: { type: boolean }

    StudioProfile:
      type: object
      required: [studioName, ownerName, currencySymbol]
      properties:
        id: { type: integer, readOnly: true }
        studioName: { type: string, minLength: 2, maxLength: 100 }
        ownerName: { type: string, minLength: 2, maxLength: 100 }
        email: { type: string, format: email, maxLength: 150, nullable: true }
        phone: { type: string, maxLength: 30, pattern: '^[0-9 +\-()]+$', nullable: true }
        logoPath:
          type: string
          pattern: '\.(png|PNG|jpg|JPG|jpeg|JPEG)$'
          nullable: true
          description: Optional local .png/.jpg/.jpeg path; QuestPDF falls back to a text-only header if missing at render time.
        paymentInstructions: { type: string, maxLength: 500, nullable: true }
        currencySymbol: { type: string, minLength: 1, maxLength: 5, default: '₱' }

    CreateClientRequest:
      type: object
      required: [fullName]
      properties:
        fullName: { type: string, minLength: 2, maxLength: 100 }
        companyName: { type: string, maxLength: 120, nullable: true }
        email: { type: string, format: email, maxLength: 150, nullable: true }
        phone: { type: string, maxLength: 30, pattern: '^[0-9 +\-()]+$', nullable: true }
        notes: { type: string, maxLength: 1000, nullable: true }

    Client:
      allOf:
        - $ref: '#/components/schemas/CreateClientRequest'
        - type: object
          required: [id, isArchived, createdAt]
          properties:
            id: { type: integer }
            isArchived: { type: boolean }
            createdAt: { type: string, format: date-time }

    CreateProjectRequest:
      type: object
      required: [clientId, title, status, agreedRate, maxRevisions]
      properties:
        clientId: { type: integer }
        title: { type: string, minLength: 3, maxLength: 150 }
        category: { type: string, maxLength: 60, nullable: true }
        status:
          type: string
          enum: [Lead, InProgress, ForReview, Completed, Archived]
          default: Lead
          description: Defaults to Lead in StudioBench DTO/UI on project creation.
        agreedRate: { type: number, minimum: 0, maximum: 9999999.99 }
        maxRevisions:
          type: integer
          minimum: 0
          maximum: 99
          default: 3
          description: Defaults to 3 in StudioBench DTO/UI on project creation.
        dueDate: { type: string, format: date, nullable: true }

    Project:
      allOf:
        - $ref: '#/components/schemas/CreateProjectRequest'
        - type: object
          required: [id, revisionsUsed, createdAt]
          properties:
            id: { type: integer }
            revisionsUsed: { type: integer, minimum: 0 }
            createdAt: { type: string, format: date-time }

    InvoiceItemInput:
      type: object
      required: [description, quantity, unitPrice]
      properties:
        description: { type: string, minLength: 2, maxLength: 200 }
        quantity: { type: integer, minimum: 1, maximum: 9999 }
        unitPrice: { type: number, minimum: 0, maximum: 9999999.99 }

    InvoiceItem:
      allOf:
        - $ref: '#/components/schemas/InvoiceItemInput'
        - type: object
          required: [id, lineTotal]
          properties:
            id: { type: integer }
            lineTotal:
              type: number
              minimum: 0
              description: Computed as quantity * unitPrice rounded to 2 decimals via MidpointRounding.AwayFromZero.

    Invoice:
      type: object
      required: [id, invoiceNumber, clientId, issueDate, dueDate, status, totalAmount, amountPaid, remainingBalance, isOverdue, items]
      properties:
        id: { type: integer }
        invoiceNumber:
          type: string
          pattern: '^INV-\d{4}-\d{3,}$'
          description: Auto-generated sequential annual identifier (INV-YYYY-NNN); resets to 001 per calendar year without reusing deleted gaps.
        clientId: { type: integer }
        projectId: { type: integer, nullable: true }
        issueDate: { type: string, format: date }
        dueDate: { type: string, format: date }
        status:
          type: string
          enum: [Draft, Unpaid, Partial, Paid, Overdue]
        totalAmount:
          type: number
          minimum: 0
          description: Sum of lineTotal rounded to 2 decimal places via MidpointRounding.AwayFromZero.
        amountPaid: { type: number, minimum: 0 }
        remainingBalance: { type: number, minimum: 0 }
        isOverdue: { type: boolean }
        items:
          type: array
          items:
            $ref: '#/components/schemas/InvoiceItem'

    DashboardSummary:
      type: object
      required: [activeProjectsCount, pendingDeliverablesCount, totalUnpaidAmount, overdueInvoicesCount, upcomingDeadlines, overdueInvoices]
      properties:
        activeProjectsCount:
          type: integer
          minimum: 0
          description: Count of projects whose status is InProgress or ForReview.
        pendingDeliverablesCount:
          type: integer
          minimum: 0
          description: Count of incomplete deliverables (isCompleted = false) belonging to active (InProgress or ForReview) projects.
        totalUnpaidAmount:
          type: number
          minimum: 0
          description: Sum of remainingBalance across Unpaid, Partial, and Overdue invoices.
        overdueInvoicesCount:
          type: integer
          minimum: 0
          description: Count of invoices where isOverdue is true.
        upcomingDeadlines:
          type: array
          description: Active projects (InProgress or ForReview) with non-null dueDate within [today, today + 7 days] in local calendar time.
          items:
            $ref: '#/components/schemas/Project'
        overdueInvoices:
          type: array
          description: Invoices where isOverdue is true.
          items:
            $ref: '#/components/schemas/Invoice'

    ErrorResponse:
      type: object
      required: [errorCode, message]
      properties:
        errorCode:
          type: string
          enum:
            - ERR_VALIDATION_FAILED
            - ERR_NOT_FOUND
            - ERR_DUPLICATE_INVOICE_NO
            - ERR_ENTITY_IN_USE
            - ERR_INVOICE_EMPTY
            - ERR_OVERPAYMENT_NOT_ALLOWED
            - ERR_INVALID_STATE_TRANSITION
            - ERR_STORAGE_IO
        message: { type: string }
        fieldErrors:
          type: array
          items:
            type: object
            required: [field, rule, message]
            properties:
              field: { type: string }
              rule:
                type: string
                enum:
                  - REQUIRED
                  - MIN_LENGTH
                  - MAX_LENGTH
                  - RANGE
                  - PATTERN
                  - DATE_ORDER
                  - MIN_ITEMS
                  - REQUIRED_TABLES
                  - EMPTY_DATASET
              message: { type: string }

  responses:
    ValidationError:
      description: Validation failed
      content:
        application/json:
          schema:
            $ref: '#/components/schemas/ErrorResponse'
    NotFoundError:
      description: Record not found
      content:
        application/json:
          schema:
            $ref: '#/components/schemas/ErrorResponse'
    ConflictError:
      description: Lifecycle or uniqueness conflict
      content:
        application/json:
          schema:
            $ref: '#/components/schemas/ErrorResponse'
    StorageError:
      description: Local database or file I/O error
      content:
        application/json:
          schema:
            $ref: '#/components/schemas/ErrorResponse'
```

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Phase 2 Slice Docs:** [[Contracts/Phase 2/phase_2_overview|phase_2_overview.md]], [[Contracts/Phase 2/P2B/p2b_github_issue|p2b_github_issue.md]], [[Contracts/Phase 2/P2A/p2a_openapi|p2a_openapi.md]], [[Contracts/Phase 2/P2A/p2a_github_issue|p2a_github_issue.md]]
- **Stage 1 Canonical Baseline:** [[Contracts/Stage 1/contracts_stage_1|Stage 1 Contracts]], [[Contracts/Stage 1/openapi|Stage 1 openapi.md]], [[Contracts/Stage 1/validation_requirements|validation_requirements.md]], [[Contracts/Stage 1/events|events.md]], [[Contracts/Stage 1/events_schema|events_schema.md]]
- **Architecture & Database Docs:** [[Docs/database_schema|database_schema.md]], [[Docs/backend_architecture|backend_architecture.md]], [[Docs/mvp_implementation_plan|mvp_implementation_plan.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]]
