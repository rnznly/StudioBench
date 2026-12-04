# Phase 2 Slice B (P2B) OpenAPI Service Contract — Embedded SQLite & Stage 1 Core Backend

| Field | Value |
| :--- | :--- |
| **Document ID** | `PHASE2-P2B-OPENAPI` |
| **Contract Version** | `1.0.3-p2b` |
| **Parent Contracts** | [[Contracts/Stage 1/openapi\|openapi.md]] (`Contracts/Stage 1/openapi.yaml`, `1.0.3-stage1`) & [[Docs/database_schema\|database_schema.md]] |
| **Working Project** | `StudioBench` |
| **Repository** | `https://github.com/rnznly/StudioBench` |
| **Owners** | Sam Hambunan ([`@SamHambunan`](https://github.com/SamHambunan) — Backend) · Reenznly ([`@rnznly`](https://github.com/rnznly) — Project Lead, Frontend & Backend) · Efren Pongase ([`@tuboa2`](https://github.com/tuboa2) — Backend, QA & Documentation) |
| **Status** | Ready for Implementation |

> **Synced Machine-Readable Spec:** `Contracts/Phase 2/P2B/p2b_openapi.yaml` matches the fenced `yaml` specification at the bottom of this note **1-to-1**.

---

## 1. Slice Scope & OpenAPI-to-C# Mapping (`8` Paths / `10` Operations)

Phase 2 Slice B (**P2B**) implements the embedded SQLite persistence layer (`Microsoft.Data.Sqlite` + `Data/schema.sql` + programmatic `PRAGMA user_version = 1`) and the Stage 1 core backend services for **System Initialization**, **Dashboard Summary**, **Studio Settings & Backup**, and **Clients CRUD/Archive/Unarchive** — using the frozen interfaces and DTOs defined in [[Contracts/Phase 2/P2A/p2a_openapi|p2a_openapi.md]] (`1.0.3-p2a`, merged PR #3 / `3b5c87e` + `1.0.3` updates). Track B1 (`@SamHambunan`) also owns `tests/StudioBench.Tests/SolutionScaffoldSmokeTests.cs` in P2B to upgrade P2A's placeholder assertion into an 8-table + 7-index `Data/schema.sql` verification check.

| OpenAPI Tag | Method & Path | `operationId` | C# Interface Method | Implementing Service / Data Component |
| :--- | :--- | :--- | :--- | :--- |
| `System` | `POST /system/database/initialize` | `initializeDatabase` | `IDatabaseInitializer.Initialize()` | `DatabaseInitializer` (`Data/schema.sql`, `SqliteConnectionFactory`) |
| `Dashboard` | `GET /dashboard/summary` | `getDashboardSummary` | `IDashboardService.GetSummary()` | `DashboardService` + `DashboardRepository` |
| `Studio` | `GET /studio/profile` | `getStudioProfile` | `IStudioService.GetProfile()` | `StudioService` + `StudioProfileRepository` |
| `Studio` | `PUT /studio/profile` | `updateStudioProfile` | `IStudioService.UpdateProfile(UpdateStudioProfileRequest)` | `StudioService` + `StudioProfileRepository` |
| `Studio` | `POST /studio/backup` | `exportDatabaseBackup` | `IStudioService.ExportBackup(destinationPath)` -> `ServiceResult<ExportResult>` | `StudioService` (`SqliteConnection.BackupDatabase` via temp path) |
| `Clients` | `GET /clients` | `listClients` | `IClientService.ListClients(search, includeArchived)` | `ClientService` + `ClientRepository` |
| `Clients` | `POST /clients` | `createClient` | `IClientService.CreateClient(CreateClientRequest)` | `ClientService` + `ClientRepository` |
| `Clients` | `PUT /clients/{clientId}` | `updateClient` | `IClientService.UpdateClient(clientId, CreateClientRequest)` | `ClientService` + `ClientRepository` |
| `Clients` | `POST /clients/{clientId}/archive` | `archiveClient` | `IClientService.ArchiveClient(clientId)` | `ClientService` + `ClientRepository` |
| `Clients` | `POST /clients/{clientId}/unarchive` | `unarchiveClient` | `IClientService.UnarchiveClient(clientId)` | `ClientService` + `ClientRepository` |

---

## 2. Embedded SQLite Contract (`Data/schema.sql` + Programmatic `PRAGMA user_version = 1`)

Per [[Docs/database_schema|database_schema.md]], `DatabaseInitializer.Initialize()` executes `Data/schema.sql` via raw `Microsoft.Data.Sqlite` (zero EF Core) at `%LocalAppData%\StudioBench\studio.db` (or a test-injected path via `SqliteConnectionFactory`):

- **Connection Integrity:** `SqliteConnectionFactory` executes `PRAGMA foreign_keys = ON;` on **every** opened `SqliteConnection`.
- **Canonical 8 Tables, 7 Indexes & 4 Triggers:**
  - **8 Tables:** `StudioProfile` (incl. persistence-internal `CurrencyLocked`), `Clients`, `Projects`, `Deliverables`, `Invoices` (incl. persistence-internal `IssuedPresentationJson` + JSON/issuance `CHECK`), `InvoiceItems`, `Payments`, `SchemaMigrations`.
  - **7 Performance Indexes (in `Data/schema.sql`):** `UX_Invoices_InvoiceNumber` (`UNIQUE`, replacing inline `UNIQUE` on `Invoices.InvoiceNumber`), `IX_Projects_ClientId`, `IX_Projects_Status_DueDate`, `IX_Deliverables_ProjectId`, `IX_Invoices_ClientId`, `IX_Invoices_Status_DueDate`, `IX_Payments_InvoiceId`.
  - **4 Immutability & Currency-Lock Triggers:** `TR_Projects_LockCurrency`, `TR_Invoices_LockCurrency`, `TR_StudioProfile_RetainCurrency`, and `TR_Invoices_RetainPresentation` verbatim from [[Docs/database_schema|database_schema.md]].
- **Initial Seeds & Programmatic Versioning (`PRAGMA user_version` Kept Out of `Data/schema.sql`):**
  - Seeds singleton `StudioProfile (Id = 1)` with `StudioName = 'My Creative Studio'`, `OwnerName = ''`, `Email = ''`, `Phone = ''`, `LogoPath = ''`, `PaymentInstructions = ''`, `CurrencyLocked = 0`, and `CurrencySymbol = '₱'`.
  - `DatabaseInitializer.Initialize()` acquires the cross-process workspace lock, recovers any interrupted restore marker first, reads `PRAGMA user_version;`, and rejects newer unsupported versions (`> currentAppVersion`) or non-empty unrecognized `user_version == 0` files without writing. Only on an empty `user_version == 0` DB does it execute `Data/schema.sql`, set `PRAGMA user_version = 1;`, and insert baseline `SchemaMigrations` (`Version = 1`, `Name = '001_InitialSchema'`, `AppliedAt = UtcNow`, `Checksum = 64-hex SHA-256`) inside one transaction.
- **Version Field Disambiguation:** SQLite `PRAGMA user_version` (`1` in P2B, returned in `DatabaseInitResult.schemaVersion`) is an **integer** database schema version, distinct from `DomainEventEnvelope.schemaVersion` (which is the **string** `"1.0"`).

---

## 3. Validation, Mapping & Business-Logic Contracts

All field constraints, regexes, error codes, and `fieldErrors[].rule` values match [[Contracts/Stage 1/validation_requirements|validation_requirements.md]] and `Contracts/Stage 1/openapi.yaml` (`1.0.3-stage1`) verbatim:

1. **Seeded `StudioProfile.OwnerName == ""` vs. `UpdateStudioProfileRequest`:**
   - `Data/schema.sql` seeds `StudioProfile (Id = 1)` with `OwnerName = ''`.
   - `GET /studio/profile` (`IStudioService.GetProfile()`) **must never reject** this initial seeded row — return `ownerName: ""` and `isConfigured: false` cleanly until configured.
   - `PUT /studio/profile` accepts `UpdateStudioProfileRequest` (`studioName` `2..100` and `ownerName` `2..100` after whitespace trimming, plus `currencySymbol` `1..5`), returns the persisted `StudioProfile` (`id` `readOnly`, `isConfigured: true`), and returns `409 ERR_INVALID_STATE_TRANSITION` if `currencySymbol` is changed after any project or invoice exists (`CurrencyLocked == 1`).
2. **String Sanitization, ECMA-262 Regexes & `Client.activeProjectsCount`:**
   - Trim leading and trailing whitespace on all incoming strings before validation and persistence.
   - Empty or whitespace-only **required** strings fail with `ERR_VALIDATION_FAILED` (`422`, rule `REQUIRED` or `MIN_LENGTH`).
   - Empty or whitespace-only **optional** strings (`email`, `phone`, `logoPath`, `paymentInstructions`, `companyName`, `notes`) normalize to `null` before regex/format validation so blank optional fields never trigger `PATTERN` errors; store `null` as `""` in SQLite `TEXT NOT NULL DEFAULT ''` columns and map `""` back to `null` when reading DTOs.
   - File extension regexes use ECMA-262 case-insensitive character classes: backup `destinationPath` (`\.(?:[dD][bB]|[sS][qQ][lL][iI][tT][eE])$`) and `logoPath` (`\.(?:[pP][nN][gG]|[jJ][pP][eE]?[gG])$`).
   - `ExportBackup(destinationPath)` rejects paths resolving to active `studio.db` (or live `-wal`/`-shm` files), copies via `SqliteConnection.BackupDatabase(...)` to a temp staging file, swaps atomically, and returns `ExportResult`.
   - `ClientRepository` populates `Client.ActiveProjectsCount` using `LEFT JOIN Projects ON Projects.ClientId = Clients.Id AND Projects.Status IN ('InProgress', 'ForReview')`.
3. **`DashboardSummary`, `IDateProvider.UtcNow` (`DateTimeOffset`) & C#-Only Decimal Math:**
   - Inject `IDateProvider` (`Today` returning `DateOnly`, `UtcNow` returning `DateTimeOffset`) so `today` uses local calendar time (`DateOnly.FromDateTime(DateTime.Now)` in production; deterministic fake in tests).
   - `activeProjectsCount`: count of `Projects` where `Status IN ('InProgress', 'ForReview')`.
   - `pendingDeliverablesCount`: count of `Deliverables` where `IsCompleted = 0` for projects in `('InProgress', 'ForReview')`.
   - `upcomingDeadlines`: active projects (`InProgress` or `ForReview`) with non-null `DueDate` in `[today, today + 7 days]`.
   - `totalUnpaidAmount` / `overdueInvoicesCount` / `overdueInvoices`: computed across `Invoices` in `('Unpaid', 'Partial', 'Overdue')` — explicitly excluding `'Draft'`, `'Paid'`, and `'Void'` (even though `Data/schema.sql` already includes `'Void'` in `Invoices.Status` for Stage 2 forward compatibility).
   - **Forbidden SQLite Money Arithmetic:** Do not execute SQLite-side `SUM`, `*`, `-`, `+`, or `=` math on `INTEGER` minor-unit money columns. Read Int64 cents and divide by 100m in C# `decimal`, compute aggregates and `remainingBalance` in C#, and round to 2 decimal places via `MidpointRounding.AwayFromZero` (`multipleOf: 0.01`).

---

## 4. Active P2B Domain Events (`7` of `21` Stage 1 Events) & `InMemoryEventBus`

All 7 events below conform strictly to [[Contracts/Stage 1/events_schema|events_schema.md]] (`schemaVersion: "1.0"`, `correlationId` nullable `["string", "null"]`) and [[Contracts/Stage 1/events|events.md]], published via `IEventBus.Publish(DomainEventEnvelope)`:

| Event Type | Producer | Trigger Condition | Canonical Payload Fields (per [[Contracts/Stage 1/events\|events.md]]) |
| :--- | :--- | :--- | :--- |
| `system.database.initialized` | `DatabaseInitializer` | Startup DB check/seed finishes | `databasePath`, `schemaVersion` (`int`), `tableCount` (`8`), `isFirstLaunch` (`bool`), `foreignKeysEnabled` (`bool`) |
| `studio.profile.updated` | `StudioService` | `PUT /studio/profile` succeeds | `studioName`, `ownerName`, `currencySymbol`, optional `logoPath` (`string \| null`) |
| `studio.backup.created` | `StudioService` | `POST /studio/backup` succeeds | `destinationPath`, `bytesWritten` (`long`), optional `tableCount` (`int`) |
| `client.record.created` | `ClientService` | `POST /clients` succeeds | `clientId`, `fullName`, optional `companyName` (`string \| null`) |
| `client.record.updated` | `ClientService` | `PUT /clients/{clientId}` succeeds | `clientId`, `fullName`, optional `companyName` (`string \| null`) |
| `client.record.archived` | `ClientService` | `POST /clients/{clientId}/archive` succeeds | `clientId`, `fullName`, `isArchived` (`true`) |
| `client.record.unarchived` | `ClientService` | `POST /clients/{clientId}/unarchive` succeeds | `clientId`, `fullName`, `isArchived` (`false`) |

- **`InMemoryEventBus` Delivery Rules:** Publish `DomainEventEnvelope` instances **synchronously in strict FIFO order only after** the SQLite operation/transaction commits. Wrap every subscriber callback in an isolated `try/catch` logged via `IAppLogger` (`AppLogger`) so a failing UI listener never aborts other subscribers or rolls back persistence.

---

## 5. Deferred Out of P2B (Strict Slice Boundary)

Do **not** implement any of the following in P2B:
- **Phase 3 (Core Projects, Deliverables, Invoices, Payments & QuestPDF):** `IProjectService`, `IInvoiceService` (including `PUT /invoices/{invoiceId}` and `RefreshOverdueStatuses()`), `IPdfExportService`, `ProjectRepository`, `DeliverableRepository`, `InvoiceRepository`, `PaymentRepository`, and the remaining `11` Stage 1 paths / `15` operations (`/projects*`, `/deliverables/*`, `/invoices*`).
- **Stages 2–4 Operational Capabilities:** Single-record lookups (`GET /{clients,projects,invoices}/{id}`), `GET /clients/{clientId}/summary`, `DELETE /deliverables/{deliverableId}`, `POST /invoices/{invoiceId}/void`, `POST /studio/restore`, `GET /system/health`, `GET /system/version`, `POST /system/first-launch/verify`, `POST /system/diagnostics/export`, `POST /reports/revenue/export-csv`, `POST /system/demo-data/clear`, `MigrationService`, `DemoSeedService`, `GET /system/release/manifest`, `ERR_INVALID_BACKUP_FILE`, `ERR_DATABASE_LOCKED`, or Stage 3–4 error codes.
- **P2C (UI Layer):** CodeAnastasya Minimal views (`DashboardView`, `ClientsView`, `ProjectsView`, `InvoicesView`, `SettingsView`), bundled `Assets/Fonts/*.ttf`, and `ErrorProvider` wiring.
- **P2D (Phase 2 QA Only) & Phase 4 (Full Suite & Release Packaging):** `P2D` owns Phase 2 QA verification ONLY; the full `33`-test Stage 4 boundary suite (`29` core + `4` variant cases in [[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]]) and final `installer/setup.iss` `v1.0.0` release belong to **Phase 4**.

---

## 6. Canonical P2B OpenAPI 3.0.3 Specification (`1.0.3-p2b`)

```yaml
openapi: 3.0.3
info:
  title: StudioBench — Phase 2 Slice B (P2B) Core SQLite & Stage 1 Backend Service Contract
  version: 1.0.3-p2b
  description: >
    Executable Phase 2 Slice B (P2B) local C# .NET 8 WinForms service contract covering
    embedded SQLite initialization (Data/schema.sql + programmatic PRAGMA user_version = 1),
    StudioProfile settings/backup, Clients CRUD/archive/unarchive, and DashboardSummary aggregation.
    Parent contracts: Contracts/Stage 1/openapi.yaml (1.0.3-stage1) and Docs/database_schema.md.
    Note: P2B SQLite PRAGMA user_version (1) is an integer database schema version, distinct from
    DomainEventEnvelope.schemaVersion ("1.0" string).
paths:
  /system/database/initialize:
    post:
      tags: [System]
      operationId: initializeDatabase
      summary: Initialize or verify the workspace database
      description: >
        Recover any interrupted restore first. Read user_version and inspect the existing schema
        before running DDL or seed statements. Reject newer versions and nonempty unversioned
        databases without writing. For an empty database create eight tables, seven indexes,
        currency and presentation triggers and the singleton profile in one transaction with
        user_version = 1 and the 001_InitialSchema migration row. Validate an existing database
        against its version. Emit system.database.initialized only after initialization succeeds.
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
        ownerName is "", isConfigured is false, and optional fields map SQLite "" to null;
        GET must never reject the initial seeded profile.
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
              $ref: '#/components/schemas/UpdateStudioProfileRequest'
      description: >
        Changing currencySymbol after the first project or invoice returns 409 ERR_INVALID_STATE_TRANSITION. Other profile edits remain available.
      responses:
        '200':
          description: Updated studio profile
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/StudioProfile'
        '409':
          $ref: '#/components/responses/ConflictError'
        '422':
          $ref: '#/components/responses/ValidationError'

  /studio/backup:
    post:
      tags: [Studio]
      operationId: exportDatabaseBackup
      summary: Export a safe copy of the local SQLite database file
      description: >
        Rejects destination paths that resolve to the active studio.db (or live -wal/-shm files),
        copies via SqliteConnection.BackupDatabase to a temp staging file, swaps atomically, and
        returns ExportResult.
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
                  pattern: '\.(?:[dD][bB]|[sS][qQ][lL][iI][tT][eE])$'
                  description: Non-empty local destination file path (.db or .sqlite) for the SQLite backup; cannot equal active studio.db.
      responses:
        '200':
          description: Backup completed
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/ExportResult'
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

  /clients/{clientId}/unarchive:
    post:
      tags: [Clients]
      operationId: unarchiveClient
      summary: Restore an archived client to active status
      parameters:
        - name: clientId
          in: path
          required: true
          schema: { type: integer }
      responses:
        '200':
          description: Client unarchived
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
        tableCount:
          type: integer
          minimum: 0
          description: Canonical SQLite table count (8 total tables — 7 core + SchemaMigrations).
        isFirstLaunch: { type: boolean }
        foreignKeysEnabled: { type: boolean }

    ExportResult:
      type: object
      required: [outputPath, bytesWritten]
      properties:
        outputPath: { type: string }
        bytesWritten: { type: integer, format: int64, minimum: 0 }
        rowCount: { type: integer, minimum: 0, nullable: true }

    UpdateStudioProfileRequest:
      type: object
      required: [studioName, ownerName, currencySymbol]
      properties:
        studioName: { type: string, minLength: 2, maxLength: 100 }
        ownerName: { type: string, minLength: 2, maxLength: 100 }
        email: { type: string, format: email, maxLength: 150, nullable: true }
        phone: { type: string, maxLength: 30, pattern: '^[0-9 +\-()]+$', nullable: true }
        logoPath:
          type: string
          pattern: '\.(?:[pP][nN][gG]|[jJ][pP][eE]?[gG])$'
          nullable: true
          description: Optional local .png/.jpg/.jpeg path; QuestPDF falls back to a text-only header if missing or unreadable at render time.
        paymentInstructions: { type: string, maxLength: 500, nullable: true }
        currencySymbol: { type: string, minLength: 1, maxLength: 5, default: '₱' }

    StudioProfile:
      type: object
      required: [id, studioName, ownerName, currencySymbol, isConfigured]
      properties:
        id: { type: integer, readOnly: true }
        studioName: { type: string, minLength: 2, maxLength: 100 }
        ownerName: { type: string, minLength: 0, maxLength: 100 }
        email: { type: string, format: email, maxLength: 150, nullable: true }
        phone: { type: string, maxLength: 30, pattern: '^[0-9 +\-()]+$', nullable: true }
        logoPath:
          type: string
          pattern: '\.(?:[pP][nN][gG]|[jJ][pP][eE]?[gG])$'
          nullable: true
          description: Optional local .png/.jpg/.jpeg path; QuestPDF falls back to a text-only header if missing or unreadable at render time.
        paymentInstructions: { type: string, maxLength: 500, nullable: true }
        currencySymbol: { type: string, minLength: 1, maxLength: 5, default: '₱' }
        isConfigured:
          type: boolean
          readOnly: true
          description: Computed as !string.IsNullOrWhiteSpace(ownerName).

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
          required: [id, isArchived, activeProjectsCount, createdAt]
          properties:
            id: { type: integer }
            isArchived: { type: boolean }
            activeProjectsCount:
              type: integer
              minimum: 0
              default: 0
              readOnly: true
              description: Count of linked Projects where Status IN ('InProgress', 'ForReview') computed via LEFT JOIN.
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
        agreedRate: { type: number, minimum: 0, maximum: 9999999.99, multipleOf: 0.01 }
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
        unitPrice: { type: number, minimum: 0, maximum: 9999999.99, multipleOf: 0.01 }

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
              multipleOf: 0.01
              description: Computed as quantity * unitPrice rounded to 2 decimals via MidpointRounding.AwayFromZero.

    Invoice:
      type: object
      required: [id, invoiceNumber, clientId, issueDate, dueDate, status, totalAmount, currencySymbol, amountPaid, remainingBalance, isOverdue, items]
      properties:
        id: { type: integer }
        invoiceNumber:
          type: string
          pattern: '^INV-\d{4}-\d{3,}$'
          description: Auto-generated sequential annual identifier (INV-YYYY-NNN); resets to 001 per calendar year without reusing gaps (Invoices are never hard-deleted).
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
          maximum: 99999999999.99
          multipleOf: 0.01
          description: Sum of lineTotal computed strictly in C# decimal and rounded to 2 decimal places via MidpointRounding.AwayFromZero.
        currencySymbol:
          type: string
          minLength: 1
          maxLength: 5
          default: '₱'
          readOnly: true
        amountPaid: { type: number, minimum: 0, multipleOf: 0.01 }
        remainingBalance: { type: number, minimum: 0, multipleOf: 0.01 }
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
          multipleOf: 0.01
          description: Sum of remainingBalance computed strictly in C# decimal across Unpaid, Partial, and Overdue invoices (excluding Draft, Paid, and Void).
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
            - ERR_ENTITY_IN_USE # [Reserved — SQLite ON DELETE RESTRICT safety guard; entity lifecycle uses ArchiveClient/VoidInvoice]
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
