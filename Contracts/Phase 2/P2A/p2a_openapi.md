# Phase 2 Slice A (P2A) OpenAPI 3.0.3 & C# Contract Freeze — StudioBench

| Field | Value |
| :--- | :--- |
| **Document ID** | `PHASE2-P2A-OPENAPI` |
| **Contract Version** | `1.0.3-p2a` |
| **Parent Contract** | [[Contracts/Stage 1/openapi\|Contracts/Stage 1/openapi.md]] / `Contracts/Stage 1/openapi.yaml` (`1.0.3-stage1`) |
| **Working Project** | `StudioBench` |
| **Repository** | `StudioBench` (`https://github.com/rnznly/StudioBench`) |
| **Team Roster** | Reenznly ([@rnznly](https://github.com/rnznly) — Project Lead, Frontend & Backend), Sam Hambunan ([@SamHambunan](https://github.com/SamHambunan) — Backend), and Efren Pongase ([@tuboa2](https://github.com/tuboa2) — Backend, QA & Documentation) |
| **Total Operations** | 3 Slice Operations (`2` Tags) + 21 Frozen Schemas & 4 Canonical Error Responses |
| **Status** | Merged & Reconciled (PR #3 / 3b5c87e + 1.0.3) |

## Purpose & Architecture Alignment

This contract governs **Phase 2 Slice A (P2A — Solution Scaffold & Frozen Contracts)** for `StudioBench`, a 100% offline .NET 8 Windows Forms desktop application backed by raw `Microsoft.Data.Sqlite` (`%LocalAppData%\StudioBench\studio.db`, `Data/schema.sql`, and `PRAGMA user_version;`) with zero EF Core / ORM usage and zero runtime HTTP server.

P2A freezes the `.NET 8` solution layout, NuGet packages, namespaces, `StudioBench.Models` POCOs/DTOs/enums, `StudioBench.Contracts` interfaces, `DomainEventEnvelope` constants (`schemaVersion: "1.0"`), and `ErrorResponse` / `FieldError` contracts verbatim from [[Contracts/Stage 1/openapi|Contracts/Stage 1/openapi.md]] (`Contracts/Stage 1/openapi.yaml`) and [[Contracts/Stage 1/events_schema|Contracts/Stage 1/events_schema.md]] before P2B implements SQLite persistence and Stage 1 services. This document is mirrored 1-to-1 by `p2a_openapi.yaml`.

## C# Solution, Project, Namespace & Package Freeze

### Solution, Project & CI Settings (`StudioBench.sln`)
- **Application Project (`src/StudioBench/StudioBench.csproj`):**
  - `OutputType`: `WinExe`
  - `TargetFramework`: `net8.0-windows`
  - `UseWindowsForms`: `true`
  - `LangVersion`: `12.0`
  - `Nullable`: `enable`
  - `ImplicitUsings`: `enable`
  - `TreatWarningsAsErrors`: `true` (`<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`)
  - `ApplicationHighDpiMode`: `SystemAware`
  - **NuGet Packages:** `Microsoft.Data.Sqlite` (raw SQLite only — **no EF Core**), `QuestPDF` (Community License)
  - **Content & Asset Copy Rules:** `CopyToOutputDirectory = PreserveNewest` on `Data\schema.sql` (`Data/schema.sql`), `Assets\Fonts\.gitkeep` (ensuring `FontsDirectoryReady == true` in P2A output), and `Assets\Fonts\*.ttf`
  - **Friend Assembly:** `InternalsVisibleTo="StudioBench.Tests"` (`<InternalsVisibleTo Include="StudioBench.Tests" />`)
- **Test Project (`tests/StudioBench.Tests/StudioBench.Tests.csproj`):**
  - `TargetFramework`: `net8.0-windows`
  - `UseWindowsForms`: `true`
  - `LangVersion`: `12.0`, `Nullable`: `enable`, `ImplicitUsings`: `enable`, `IsPackable`: `false`, `TreatWarningsAsErrors`: `true`
  - **NuGet Packages:** `Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio`
  - **Project Reference:** `..\..\src\StudioBench\StudioBench.csproj`
- **GitHub Actions CI (`.github/workflows/ci.yml`):**
  - `runs-on: windows-latest`, triggers on `push: branches: [main]` and `pull_request: branches: [main]`
  - Uses `actions/checkout@v4` + `actions/setup-dotnet@v4` (`dotnet-version: '8.0.x'`)
  - Executes `dotnet restore StudioBench.sln`, `dotnet build StudioBench.sln -c Release --no-restore`, and `dotnet test StudioBench.sln -c Release --no-build --verbosity normal`

### Canonical Layer & Namespace Freeze (per [[Docs/backend_architecture|Docs/backend_architecture.md]] & [[Docs/trd|Docs/trd.md]])

| Layer / Project | Namespace | P2A Freeze Scope |
| :--- | :--- | :--- |
| **Contracts** | `StudioBench.Contracts` | Frozen `IService` interfaces, `IEventBus`, `IAppLogger`, `IDateProvider`, `DomainEventTypes` (`21` events), `DomainEventSources` (`6` sources), `ErrorCodes` (`8` codes), `ValidationRuleCodes` (`9` codes) |
| **Models** | `StudioBench.Models` | Frozen Stage 1 POCOs, `UpdateStudioProfileRequest`, `ExportResult`, DTOs, enums (`ProjectStatus`, `CreateInvoiceStatus`, `InvoiceStatus`, `PaymentMethod`), `ServiceResult<T>`, `DomainEventEnvelope`, `ErrorResponse`, `FieldError`, P2A bootstrap/catalog DTOs |
| **Application / Bootstrap** | `StudioBench.Services` | Minimal P2A implementations for `IAppBootstrapService` (accepts optional `IEventBus?`, checks `app.log` append safety, returns sanitized I/O errors) & `IContractCatalogService` |
| **Document Engine (Stub)** | `StudioBench.Services.Pdf` | Namespace & `IPdfExportService` (`ExportInvoicePdf -> ServiceResult<ExportResult>`) contract frozen only (QuestPDF rendering deferred to Phase 3) |
| **Data Access (Placeholder)** | `StudioBench.Data` | Minimal `Data/schema.sql` placeholder comment only (SQLite DDL & repositories deferred to P2B) |
| **Presentation (Stub)** | `StudioBench.Forms` | Minimal compilable `MainShellForm.cs` WinForms stub (`MinimumSize (800, 440)`, `AutoScroll = true`, working-area bounds clamping) and `Program.cs` global exception handlers (`SetUnhandledExceptionMode`, `ThreadException`, `UnhandledException`) |
| **Tests** | `StudioBench.Tests` | `SolutionScaffoldSmokeTests.cs` verifying frozen contract metadata, `21` events, `12` interfaces, DTO defaults/serialization, `MainShellForm` bounds, error sanitization, and `Data/schema.sql` output copy |

## Frozen C# Interfaces & Result Envelope (`StudioBench.Contracts` / `StudioBench.Models`)

| Type / Interface | Role | Freeze Notes |
| :--- | :--- | :--- |
| `IAppBootstrapService` | P2A Bootstrap | `GetRuntimeInfo()` and `VerifyScaffold()` (optional `IEventBus? eventBus = null`, append-only `app.log` probe, sanitized I/O errors) |
| `IContractCatalogService` | P2A Contract Catalog | `GetCatalog()` returning `1.0.3-stage1`, code catalogs, `21` events, and `12` frozen service interfaces |
| `IDatabaseInitializer` | P2B SQLite Init | Signature frozen in P2A (`Initialize()`); implemented in P2B |
| `IEventBus` | In-Process Event Bus | `Publish(DomainEventEnvelope domainEvent)`, `Subscribe(string eventType, Action<DomainEventEnvelope> handler)`, `SubscribeAll(Action<DomainEventEnvelope> handler)`; `InMemoryEventBus` implemented in P2B |
| `IAppLogger` | Local File Logger | Logs diagnostics to `%LocalAppData%\StudioBench\app.log`; implemented in P2B |
| `IDateProvider` | Local Calendar Abstraction | Deterministic `Today` (`DateOnly`) & `UtcNow` (`DateTimeOffset`) provider for overdue/7-day deadline logic |
| `IStudioService` | Stage 1 Studio Module | `GetProfile()`, `UpdateProfile(UpdateStudioProfileRequest request)`, and `ExportBackup(string destinationPath)` returning `ServiceResult<ExportResult>`; implemented in P2B |
| `IClientService` | Stage 1 Clients Module | `ListClients`, `CreateClient`, `UpdateClient`, `ArchiveClient`, and `UnarchiveClient(int clientId)`; implemented in P2B |
| `IProjectService` | Stage 1 Projects Module | Project CRUD/status/revisions/deliverables signatures; implemented in Phase 3 |
| `IInvoiceService` | Stage 1 Invoices Module | `ListInvoices`, `CreateInvoice`, `UpdateDraftInvoice`, `IssueInvoice`, `ListInvoicePayments`, `RecordPayment`, and `RefreshOverdueStatuses()`; implemented in Phase 3 |
| `IPdfExportService` | Stage 1 QuestPDF Exporter | `ExportInvoicePdf(int invoiceId, string outputPath)` returning `ServiceResult<ExportResult>`; implemented in Phase 3 |
| `IDashboardService` | Stage 1 Dashboard Module | `GetSummary()` signature returning `DashboardSummary`; implemented in P2B |
| `ServiceResult<T>` | Cross-Layer Result Wrapper | `IsSuccess`, `Data`, `Error` (`ErrorResponse?`), and factory helpers `Ok(T)` / `Fail(ErrorResponse)` |

## OpenAPI-to-C# Mapping Table (`1.0.3-p2a`)

| OpenAPI Tag | Path & HTTP Method | `operationId` | C# Interface & Method |
| :--- | :--- | :--- | :--- |
| `Bootstrap` | `GET /bootstrap/runtime-info` | `getBootstrapRuntimeInfo` | `IAppBootstrapService.GetRuntimeInfo()` |
| `Bootstrap` | `POST /bootstrap/verify-scaffold` | `verifySolutionScaffold` | `IAppBootstrapService.VerifyScaffold()` |
| `Contracts` | `GET /contracts/catalog` | `getStage1ContractCatalog` | `IContractCatalogService.GetCatalog()` |

> **Downstream Domain Contract Parity:** The `15` Stage 1 domain DTO schemas (`UpdateStudioProfileRequest` through `DashboardSummary`), `DomainEventEnvelope` (`21` events, `6` sources, `"1.0"`), `ErrorResponse` / `FieldError` (`8` error codes with `ERR_ENTITY_IN_USE` `[Reserved — SQLite ON DELETE RESTRICT safety guard; entity lifecycle uses ArchiveClient/VoidInvoice]`, `9` validation rule codes), and `3` P2A bootstrap/catalog schemas (`21` total schemas) embedded below match `Contracts/Stage 1/openapi.yaml` (`1.0.3-stage1`) and [[Contracts/Stage 1/events_schema|Contracts/Stage 1/events_schema.md]] verbatim so P2B (`p2b_openapi.yaml`) and Phase 3 build directly against frozen P2A C# models.

## Canonical OpenAPI 3.0.3 Specification (`1.0.3-p2a`)

```yaml
openapi: 3.0.3
info:
  title: StudioBench — Phase 2 Slice A (P2A) Solution Scaffold & Frozen Contracts
  version: 1.0.3-p2a
  description: >
    Phase 2 Slice A (P2A) execution contract for StudioBench (.NET 8 WinForms + raw Microsoft.Data.Sqlite).
    Defines scaffold verification and Stage 1 contract catalog operations alongside all frozen Stage 1 DTOs,
    DomainEventEnvelope, error codes, and validation rule codes. Parent contract is
    Contracts/Stage 1/openapi.yaml (1.0.3-stage1).
paths:
  /bootstrap/runtime-info:
    get:
      tags: [Bootstrap]
      operationId: getBootstrapRuntimeInfo
      summary: Retrieve StudioBench runtime paths, bundled asset readiness, and P2B backend wiring status
      responses:
        '200':
          description: Runtime scaffold metadata and local AppData path layout
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/BootstrapRuntimeInfo'

  /bootstrap/verify-scaffold:
    post:
      tags: [Bootstrap]
      operationId: verifySolutionScaffold
      summary: Verify local AppData directory, Data/schema.sql output copy, optional IEventBus registration, and app.log append writability
      responses:
        '200':
          description: Solution scaffold verification completed
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/ScaffoldCheckResult'
        '500':
          $ref: '#/components/responses/StorageError'

  /contracts/catalog:
    get:
      tags: [Contracts]
      operationId: getStage1ContractCatalog
      summary: Retrieve frozen Stage 1 contract metadata, error codes, validation rule codes, event types, and C# service interfaces
      responses:
        '200':
          description: Frozen Stage 1 contract catalog snapshot
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/ContractCatalog'

components:
  schemas:
    BootstrapRuntimeInfo:
      type: object
      required:
        - appName
        - contractVersion
        - targetFramework
        - databasePath
        - logPath
        - uiPrefsPath
        - schemaSqlPresent
        - fontsDirectoryReady
        - isP2BBackendWired
      properties:
        appName:
          type: string
          enum: [StudioBench]
        contractVersion:
          type: string
          minLength: 1
          description: Active frozen contract version (1.0.3-stage1 / 1.0.3-p2a).
        targetFramework:
          type: string
          enum: [net8.0-windows]
        databasePath:
          type: string
          minLength: 1
          description: Resolved SQLite path under %LocalAppData%\StudioBench\studio.db.
        logPath:
          type: string
          minLength: 1
          description: Resolved log path under %LocalAppData%\StudioBench\app.log.
        uiPrefsPath:
          type: string
          minLength: 1
          description: Resolved UI preferences path under %LocalAppData%\StudioBench\ui-prefs.json.
        schemaSqlPresent:
          type: boolean
        fontsDirectoryReady:
          type: boolean
          description: True when Assets\Fonts exists in output directory (seeded in P2A via Assets\Fonts\.gitkeep copy rule).
        isP2BBackendWired:
          type: boolean
          description: False during P2A scaffold; true once P2B repositories and services are wired.

    ScaffoldCheckResult:
      type: object
      required:
        - passed
        - dataDirectoryReady
        - schemaSqlCopied
        - eventBusRegistered
        - loggerWritable
        - checkedAt
      properties:
        passed: { type: boolean }
        dataDirectoryReady: { type: boolean }
        schemaSqlCopied: { type: boolean }
        eventBusRegistered:
          type: boolean
          description: Optional in P2A (true when AppBootstrapService receives a non-null IEventBus); required true in P2B once InMemoryEventBus is wired.
        loggerWritable:
          type: boolean
          description: Verified by opening app.log in append mode without creating temporary probe files.
        checkedAt: { type: string, format: date-time }
        notes:
          type: array
          items: { type: string }

    ContractCatalog:
      type: object
      required:
        - contractVersion
        - eventEnvelopeSchemaVersion
        - errorCodes
        - validationRuleCodes
        - eventTypes
        - serviceInterfaces
      properties:
        contractVersion:
          type: string
          enum: ['1.0.3-stage1']
        eventEnvelopeSchemaVersion:
          type: string
          enum: ['1.0']
        errorCodes:
          type: array
          uniqueItems: true
          minItems: 8
          maxItems: 8
          items:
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
        validationRuleCodes:
          type: array
          uniqueItems: true
          minItems: 9
          maxItems: 9
          items:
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
        eventTypes:
          type: array
          uniqueItems: true
          minItems: 21
          maxItems: 21
          items:
            type: string
            enum:
              - system.database.initialized
              - studio.profile.updated
              - studio.backup.created
              - client.record.created
              - client.record.updated
              - client.record.archived
              - client.record.unarchived
              - project.record.created
              - project.record.updated
              - project.status.changed
              - project.revision.logged
              - project.revision.limit_exceeded
              - project.deliverable.created
              - project.deliverable.toggled
              - invoice.record.created
              - invoice.record.updated
              - invoice.status.issued
              - invoice.status.overdue_detected
              - invoice.payment.recorded
              - invoice.status.paid_in_full
              - invoice.pdf.exported
        serviceInterfaces:
          type: array
          uniqueItems: true
          minItems: 12
          maxItems: 12
          items:
            type: string
            enum:
              - IAppBootstrapService
              - IContractCatalogService
              - IDatabaseInitializer
              - IEventBus
              - IAppLogger
              - IDateProvider
              - IStudioService
              - IClientService
              - IProjectService
              - IInvoiceService
              - IPdfExportService
              - IDashboardService

    DomainEventEnvelope:
      type: object
      required:
        - eventId
        - eventType
        - schemaVersion
        - occurredAt
        - source
        - payload
      additionalProperties: false
      properties:
        eventId:
          type: string
          format: uuid
          description: Unique identifier for this event instance.
        eventType:
          type: string
          pattern: '^[a-z]+\.[a-z_]+\.[a-z_]+$'
          enum:
            - system.database.initialized
            - studio.profile.updated
            - studio.backup.created
            - client.record.created
            - client.record.updated
            - client.record.archived
            - client.record.unarchived
            - project.record.created
            - project.record.updated
            - project.status.changed
            - project.revision.logged
            - project.revision.limit_exceeded
            - project.deliverable.created
            - project.deliverable.toggled
            - invoice.record.created
            - invoice.record.updated
            - invoice.status.issued
            - invoice.status.overdue_detected
            - invoice.payment.recorded
            - invoice.status.paid_in_full
            - invoice.pdf.exported
          description: Canonical Stage 1 event name (<domain>.<entity>.<action>).
        schemaVersion:
          type: string
          enum: ['1.0']
          description: Event envelope contract version string ('1.0' in Stage 1), distinct from SQLite PRAGMA user_version integer.
        occurredAt:
          type: string
          format: date-time
          description: UTC ISO-8601 timestamp when the event was emitted.
        source:
          type: string
          enum:
            - DatabaseInitializer
            - StudioService
            - ClientService
            - ProjectService
            - InvoiceService
            - PdfExportService
        correlationId:
          type: string
          format: uuid
          nullable: true
          description: Optional ID linking a user UI action to cascading events; omitted when null by System.Text.Json and allows null per events_schema.md.
        payload:
          type: object
          additionalProperties: true
          description: Event-specific data object whose field schema is defined per eventType in Contracts/Stage 1/events.md.

    FieldError:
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

    ErrorResponse:
      type: object
      required: [errorCode, message]
      properties:
        errorCode:
          type: string
          description: Canonical Stage 1 error code (ERR_ENTITY_IN_USE is reserved as a SQLite ON DELETE RESTRICT safety guard; entity lifecycle uses ArchiveClient/VoidInvoice).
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
            $ref: '#/components/schemas/FieldError'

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
          description: Derived indicator true when ownerName is non-whitespace.

    ExportResult:
      type: object
      required: [outputPath, bytesWritten]
      properties:
        outputPath: { type: string, minLength: 1 }
        bytesWritten: { type: integer, format: int64, minimum: 0 }
        rowCount: { type: integer, minimum: 0, nullable: true }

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
              description: Count of client projects in InProgress or ForReview status.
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

    Deliverable:
      type: object
      required: [id, projectId, title, isCompleted]
      properties:
        id: { type: integer }
        projectId: { type: integer }
        title: { type: string, minLength: 2, maxLength: 150 }
        isCompleted: { type: boolean }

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

    CreateInvoiceRequest:
      type: object
      required: [clientId, issueDate, dueDate, status, items]
      properties:
        clientId: { type: integer }
        projectId: { type: integer, nullable: true }
        issueDate: { type: string, format: date }
        dueDate: { type: string, format: date }
        status:
          type: string
          enum: [Draft, Unpaid]
          default: Draft
        items:
          type: array
          minItems: 1
          items:
            $ref: '#/components/schemas/InvoiceItemInput'

    Invoice:
      type: object
      required: [id, invoiceNumber, clientId, issueDate, dueDate, status, currencySymbol, totalAmount, amountPaid, remainingBalance, isOverdue, items]
      properties:
        id: { type: integer }
        invoiceNumber:
          type: string
          pattern: '^INV-\d{4}-\d{3,}$'
          description: Auto-generated sequential annual identifier (INV-YYYY-NNN); invoices are never hard-deleted so annual numbering remains gap-free.
        clientId: { type: integer }
        projectId: { type: integer, nullable: true }
        issueDate: { type: string, format: date }
        dueDate: { type: string, format: date }
        status:
          type: string
          enum: [Draft, Unpaid, Partial, Paid, Overdue]
        currencySymbol:
          type: string
          minLength: 1
          maxLength: 5
          default: '₱'
          readOnly: true
        totalAmount:
          type: number
          minimum: 0
          maximum: 99999999999.99
          multipleOf: 0.01
          description: Sum of lineTotal rounded to 2 decimal places via MidpointRounding.AwayFromZero.
        amountPaid: { type: number, minimum: 0, multipleOf: 0.01 }
        remainingBalance: { type: number, minimum: 0, multipleOf: 0.01 }
        isOverdue: { type: boolean }
        items:
          type: array
          items:
            $ref: '#/components/schemas/InvoiceItem'

    RecordPaymentRequest:
      type: object
      required: [amountPaid, paymentDate, paymentMethod]
      properties:
        amountPaid:
          type: number
          minimum: 0
          exclusiveMinimum: true
          maximum: 99999999999.99
          multipleOf: 0.01
        paymentDate: { type: string, format: date }
        paymentMethod:
          type: string
          enum: [Cash, BankTransfer, EWallet, Check, Other]
        referenceNo: { type: string, maxLength: 80, nullable: true }

    Payment:
      allOf:
        - $ref: '#/components/schemas/RecordPaymentRequest'
        - type: object
          required: [id, invoiceId]
          properties:
            id: { type: integer }
            invoiceId: { type: integer }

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
- **Phase 2 Contracts:** [[Contracts/Phase 2/phase_2_overview|phase_2_overview.md]], [[Contracts/Phase 2/P2A/p2a_github_issue|p2a_github_issue.md]], [[Contracts/Phase 2/P2B/p2b_openapi|p2b_openapi.md]], [[Contracts/Phase 2/P2B/p2b_github_issue|p2b_github_issue.md]]
- **Parent Stage 1 Contracts:** [[Contracts/Stage 1/contracts_stage_1|contracts_stage_1.md]], [[Contracts/Stage 1/openapi|openapi.md]], [[Contracts/Stage 1/events_schema|events_schema.md]], [[Contracts/Stage 1/validation_requirements|validation_requirements.md]]
- **Architecture & Delivery Docs:** [[Docs/trd|trd.md]], [[Docs/backend_architecture|backend_architecture.md]], [[Docs/implementation_plan|implementation_plan.md]], [[Docs/mvp_implementation_plan|mvp_implementation_plan.md]]
