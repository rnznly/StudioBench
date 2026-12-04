# OpenAPI 3.0.3 Service Contract — Stage 3 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE3-OPENAPI` |
| **Contract Version** | `1.0.3-stage3` |
| **Extends** | `STAGE2-OPENAPI` (`1.0.3-stage2`, 22 paths / 32 ops / 19 schemas) + 4 Stage 3 ops = **26 Paths · 36 Total Operations · 23 Schemas** |
| **Working Project** | `StudioBench` |
| **UI & PDF Design Spec** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

## Stage 3 Added & Carried-Forward Operations (`36` Total)

| Method & Path | `operationId` | C# Service Method (`StudioBench.*`) | Purpose |
| :--- | :--- | :--- | :--- |
| `GET /system/version` | `getAppVersionInfo` | `IAppDiagnosticsService.GetAppVersionInfo()` | Returns `StudioBench` app version, self-contained `win-x64` target, integer `PRAGMA user_version`, and DB path |
| `POST /system/first-launch/verify` | `verifyFirstLaunchSetup` | `IDatabaseHealthService.VerifyFirstLaunchSetup()` | Proves zero-manual-setup DB rule (`200` with `passed: true` and `tableCount: 8` on full pass; `200` with `passed: false` otherwise) |
| `POST /system/diagnostics/export` | `exportDiagnosticsBundle` | `IAppDiagnosticsService.ExportDiagnosticsBundle(request)` | Exports sanitized health JSON (OS username path segments `<redacted>`) + redacted `app.log` via `ExportDiagnosticsBundleRequest` returning `ExportResult` |
| `POST /reports/revenue/export-csv` | `exportRevenueCsv` | `IReportExportService.ExportRevenueCsv(request)` | Exports inclusive `Invoice.issueDate` cohort revenue CSV (`OWASP`-neutralized, C# `decimal` `AwayFromZero` sums) via `ExportRevenueCsvRequest` returning `ExportResult` |
| `POST /clients/{clientId}/unarchive` *(Stage 1 carried forward)* | `unarchiveClient` | `IClientService.UnarchiveClient(clientId)` | Restores a soft-archived client into active client selectors and emits `client.record.unarchived` |
| `PUT /invoices/{invoiceId}` *(Stage 1 carried forward)* | `updateDraftInvoice` | `IInvoiceService.UpdateDraftInvoice(invoiceId, request)` | Updates a `Draft` invoice (lines, dates, active non-archived client, or `Draft -> Unpaid` transition) and emits `invoice.record.updated` |

## Canonical Stage 3 OpenAPI 3.0.3 Specification (26 Paths · 36 Operations · 23 Schemas)

```yaml
openapi: 3.0.3
info:
  title: StudioBench Offline Freelancer & Creative Studio Workspace Service Contract (Stage 3 — Ready for Sign-Off)
  version: 1.0.3-stage3
  description: >
    Complete Stage 3 local C# WinForms service contract for StudioBench (32 Stage 2 operations with carried-forward
    Stage 1–2 fixes + 4 Stage 3 release/reporting operations = 36 ops across 26 paths and 23 schemas). Backed by raw
    Microsoft.Data.Sqlite, Data/schema.sql (8 tables = 7 core + SchemaMigrations, baseline '001_InitialSchema'), and
    C#-only decimal arithmetic (MidpointRounding.AwayFromZero). WinForms UI and QuestPDF A4 invoice rendering follow
    Docs/CodeAnastasyaMinimal.md. Note: SystemHealth.schemaVersion and AppVersionInfo.schemaVersion are integer SQLite
    PRAGMA user_version values, whereas DomainEventEnvelope.schemaVersion in events_schema_stage_3.md is the string "3.0".
paths:
  /system/health:
    get:
      tags: [System]
      operationId: getSystemHealth
      summary: Verify local SQLite database path, PRAGMA user_version, foreign keys, and table count (8 tables)
      responses:
        '200':
          description: Local system health status
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/SystemHealth'

  /system/version:
    get:
      tags: [System]
      operationId: getAppVersionInfo
      summary: Retrieve StudioBench application version, self-contained runtime target, PRAGMA user_version, and database path
      responses:
        '200':
          description: Application version metadata
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/AppVersionInfo'

  /system/first-launch/verify:
    post:
      tags: [System]
      operationId: verifyFirstLaunchSetup
      summary: Verify zero-manual-setup database initialization (8 tables = 7 core + SchemaMigrations, foreign keys, integrity check, seed)
      description: >
        Returns HTTP 200 with passed: true (and emits system.first_launch.verified) only when databaseFileCreated,
        foreignKeysEnabled, integrityCheckOk, tableCount == 8, and studioProfileSeeded are all true. Returns HTTP 200
        with passed: false (and suppresses system.first_launch.verified) if any check fails without an unhandled I/O error.
        Returns 500 StorageError only on unhandled disk/I/O failures, or 503 DatabaseLockedError if SQLite remains locked.
      responses:
        '200':
          description: First-launch verification result (passed true or false)
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/FirstLaunchVerificationResult'
        '500':
          $ref: '#/components/responses/StorageError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /system/diagnostics/export:
    post:
      tags: [System]
      operationId: exportDiagnosticsBundle
      summary: Export sanitized system health JSON (redacted OS username paths) and redacted app.log bundle to a chosen file path
      requestBody:
        required: true
        content:
          application/json:
            schema:
              $ref: '#/components/schemas/ExportDiagnosticsBundleRequest'
      responses:
        '200':
          description: Diagnostics bundle exported successfully
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/ExportResult'
        '422':
          $ref: '#/components/responses/ValidationError'
        '500':
          $ref: '#/components/responses/StorageError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /reports/revenue/export-csv:
    post:
      tags: [Reports]
      operationId: exportRevenueCsv
      summary: Export invoice revenue summary filtered inclusively by Invoice.issueDate to an OWASP-neutralized CSV file
      description: >
        Write to a unique temporary file in the destination directory. Flush and close it, then atomically replace or create the destination. Return success and publish the event only after placement. A failure or cancellation preserves any existing file and removes the temporary file.
        Filters invoices inclusively by Invoice.issueDate cohort (fromDate <= issueDate <= toDate; NOT Payment.paymentDate).
        Exports columns in exact order:
        InvoiceNumber,IssueDate,DueDate,ClientName,ProjectTitle,Status,TotalAmount,AmountPaid,RemainingBalance,ClientNotes.
        Applies OWASP formula neutralization (prefix leading =, +, -, @, \t, or \r with single quote ', then RFC 4180 quoting).
        totalCollected equals C#-computed SUM(AmountPaid) across exported cohort rows. Rejects toDate < fromDate with
        422 ERR_INVALID_DATE_RANGE and rejects zero matching rows (including Void-only ranges when includeVoided is false)
        with 422 ERR_EMPTY_EXPORT_DATASET.
      requestBody:
        required: true
        content:
          application/json:
            schema:
              $ref: '#/components/schemas/ExportRevenueCsvRequest'
      responses:
        '200':
          description: Revenue CSV exported successfully
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/ExportResult'
        '422':
          $ref: '#/components/responses/ValidationError'
        '500':
          $ref: '#/components/responses/StorageError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /dashboard/summary:
    get:
      tags: [Dashboard]
      operationId: getDashboardSummary
      summary: Retrieve KPI totals (active InProgress|ForReview projects, 7-day deadlines, unpaid/overdue excluding Draft, Paid from balance, and Void)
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
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /studio/backup:
    post:
      tags: [Studio]
      operationId: exportDatabaseBackup
      summary: Export a safe online copy of the local SQLite database file
      description: Uses SqliteConnection.BackupDatabase via a temp file; rejects overwriting active studio.db with 422 ValidationError.
      requestBody:
        required: true
        content:
          application/json:
            schema:
              type: object
              required: [destinationPath]
              properties:
                destinationPath: { type: string, pattern: '\.(?:[dD][bB]|[sS][qQ][lL][iI][tT][eE])$' }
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
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /studio/restore:
    post:
      tags: [Studio]
      operationId: restoreDatabaseBackup
      summary: Stage and validate integrity, foreign keys, expected columns across all 8 tables, SchemaMigrations, and PRAGMA user_version before restoring a backup
      requestBody:
        required: true
        content:
          application/json:
            schema:
              $ref: '#/components/schemas/RestoreDatabaseRequest'
      responses:
        '200':
          description: Database restored successfully
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/SystemHealth'
        '422':
          $ref: '#/components/responses/ValidationError'
        '500':
          $ref: '#/components/responses/StorageError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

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
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /clients/{clientId}:
    get:
      tags: [Clients]
      operationId: getClientById
      summary: Retrieve a single client record by ID
      parameters:
        - name: clientId
          in: path
          required: true
          schema: { type: integer }
      responses:
        '200':
          description: Client record
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/Client'
        '404':
          $ref: '#/components/responses/NotFoundError'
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
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /clients/{clientId}/summary:
    get:
      tags: [Clients]
      operationId: getClientSummary
      summary: Retrieve client project counts and total billed, paid, and unpaid amounts (excluding Void invoices)
      parameters:
        - name: clientId
          in: path
          required: true
          schema: { type: integer }
      responses:
        '200':
          description: Client financial summary
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/ClientFinancialSummary'
        '404':
          $ref: '#/components/responses/NotFoundError'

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
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /clients/{clientId}/unarchive:
    post:
      tags: [Clients]
      operationId: unarchiveClient
      summary: Restore a soft-archived client so it appears in active client selectors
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
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /projects:
    get:
      tags: [Projects]
      operationId: listProjects
      summary: List projects filtered by status or client
      parameters:
        - name: status
          in: query
          schema:
            type: string
            enum: [Lead, InProgress, ForReview, Completed, Archived]
        - name: clientId
          in: query
          schema: { type: integer }
      responses:
        '200':
          description: List of projects
          content:
            application/json:
              schema:
                type: array
                items:
                  $ref: '#/components/schemas/Project'
    post:
      tags: [Projects]
      operationId: createProject
      summary: Create a new project
      requestBody:
        required: true
        content:
          application/json:
            schema:
              $ref: '#/components/schemas/CreateProjectRequest'
      responses:
        '201':
          description: Project created
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/Project'
        '422':
          $ref: '#/components/responses/ValidationError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /projects/{projectId}:
    get:
      tags: [Projects]
      operationId: getProjectById
      summary: Retrieve a single project record by ID
      parameters:
        - name: projectId
          in: path
          required: true
          schema: { type: integer }
      responses:
        '200':
          description: Project record
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/Project'
        '404':
          $ref: '#/components/responses/NotFoundError'
    put:
      tags: [Projects]
      operationId: updateProject
      summary: Update project metadata
      parameters:
        - name: projectId
          in: path
          required: true
          schema: { type: integer }
      requestBody:
        required: true
        content:
          application/json:
            schema:
              $ref: '#/components/schemas/CreateProjectRequest'
      responses:
        '200':
          description: Project updated
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/Project'
        '404':
          $ref: '#/components/responses/NotFoundError'
        '409':
          $ref: '#/components/responses/ConflictError'
        '422':
          $ref: '#/components/responses/ValidationError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /projects/{projectId}/status:
    patch:
      tags: [Projects]
      operationId: updateProjectStatus
      summary: Transition a project status and emit project.status.changed
      parameters:
        - name: projectId
          in: path
          required: true
          schema: { type: integer }
      requestBody:
        required: true
        content:
          application/json:
            schema:
              type: object
              required: [status]
              properties:
                status:
                  type: string
                  enum: [Lead, InProgress, ForReview, Completed, Archived]
      responses:
        '200':
          description: Project status updated
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/Project'
        '404':
          $ref: '#/components/responses/NotFoundError'
        '409':
          $ref: '#/components/responses/ConflictError'
        '422':
          $ref: '#/components/responses/ValidationError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /projects/{projectId}/revisions:
    post:
      tags: [Projects]
      operationId: logProjectRevision
      summary: Increment revisionsUsed (allowed even when pre-increment revisionsUsed >= maxRevisions) and emit project.revision.limit_exceeded when post-increment revisionsUsed > maxRevisions
      parameters:
        - name: projectId
          in: path
          required: true
          schema: { type: integer }
      responses:
        '200':
          description: Updated project revision state
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/Project'
        '404':
          $ref: '#/components/responses/NotFoundError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /projects/{projectId}/deliverables:
    get:
      tags: [Projects]
      operationId: listDeliverables
      summary: List all deliverables for a specific project
      parameters:
        - name: projectId
          in: path
          required: true
          schema: { type: integer }
      responses:
        '200':
          description: List of deliverables
          content:
            application/json:
              schema:
                type: array
                items:
                  $ref: '#/components/schemas/Deliverable'
        '404':
          $ref: '#/components/responses/NotFoundError'
    post:
      tags: [Projects]
      operationId: addDeliverable
      summary: Add a deliverable checklist item to a project
      parameters:
        - name: projectId
          in: path
          required: true
          schema: { type: integer }
      requestBody:
        required: true
        content:
          application/json:
            schema:
              type: object
              required: [title]
              properties:
                title: { type: string, minLength: 2, maxLength: 150 }
      responses:
        '201':
          description: Deliverable added
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/Deliverable'
        '404':
          $ref: '#/components/responses/NotFoundError'
        '422':
          $ref: '#/components/responses/ValidationError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /deliverables/{deliverableId}:
    patch:
      tags: [Projects]
      operationId: toggleDeliverable
      summary: Toggle a deliverable completion state
      parameters:
        - name: deliverableId
          in: path
          required: true
          schema: { type: integer }
      requestBody:
        required: true
        content:
          application/json:
            schema:
              type: object
              required: [isCompleted]
              properties:
                isCompleted: { type: boolean }
      responses:
        '200':
          description: Deliverable updated
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/Deliverable'
        '404':
          $ref: '#/components/responses/NotFoundError'
        '422':
          $ref: '#/components/responses/ValidationError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'
    delete:
      tags: [Projects]
      operationId: deleteDeliverable
      summary: Delete a deliverable checklist item and emit project.deliverable.deleted
      parameters:
        - name: deliverableId
          in: path
          required: true
          schema: { type: integer }
      responses:
        '204':
          description: Deliverable deleted
        '404':
          $ref: '#/components/responses/NotFoundError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /invoices:
    get:
      tags: [Invoices]
      operationId: listInvoices
      summary: List invoices with optional status or client filter
      parameters:
        - name: status
          in: query
          schema:
            type: string
            enum: [Draft, Unpaid, Partial, Paid, Overdue, Void]
        - name: clientId
          in: query
          schema: { type: integer }
      responses:
        '200':
          description: List of invoices
          content:
            application/json:
              schema:
                type: array
                items:
                  $ref: '#/components/schemas/Invoice'
    post:
      tags: [Invoices]
      operationId: createInvoice
      summary: Create a new invoice with line items
      description: >
        Requires an active non-archived Client.isArchived == false and generates a gap-free INV-YYYY-NNN sequence inside BEGIN IMMEDIATE (returning 409 ConflictError on duplicate collision).
        Reject a computed invoice total above 99999999999.99 with 422 ERR_VALIDATION_FAILED (items, RANGE) before allocating a number or modifying any rows. An archived client returns 409 ERR_INVALID_STATE_TRANSITION.
      requestBody:
        required: true
        content:
          application/json:
            schema:
              $ref: '#/components/schemas/CreateInvoiceRequest'
      responses:
        '201':
          description: Invoice created
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/Invoice'
        '409':
          $ref: '#/components/responses/ConflictError'
        '422':
          $ref: '#/components/responses/ValidationError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /invoices/{invoiceId}:
    get:
      tags: [Invoices]
      operationId: getInvoiceById
      summary: Retrieve a single invoice with line items, currencySymbol, voidReason, and calculated balances
      parameters:
        - name: invoiceId
          in: path
          required: true
          schema: { type: integer }
      responses:
        '200':
          description: Invoice record
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/Invoice'
        '404':
          $ref: '#/components/responses/NotFoundError'
    put:
      tags: [Invoices]
      operationId: updateDraftInvoice
      summary: Update an existing Draft invoice (lines, client, project, dates, or Draft -> Unpaid transition)
      description: >
        Editable only while invoice status is Draft (non-Draft invoices fail with 409 ERR_INVALID_STATE_TRANSITION). Requires active non-archived Client.isArchived == false and recalculates lineTotals via C# decimal AwayFromZero rounding.
        Reject a computed invoice total above 99999999999.99 with 422 ERR_VALIDATION_FAILED (items, RANGE) before allocating a number or modifying any rows. An archived client returns 409 ERR_INVALID_STATE_TRANSITION.
      parameters:
        - name: invoiceId
          in: path
          required: true
          schema: { type: integer }
      requestBody:
        required: true
        content:
          application/json:
            schema:
              $ref: '#/components/schemas/CreateInvoiceRequest'
      responses:
        '200':
          description: Draft invoice updated
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/Invoice'
        '404':
          $ref: '#/components/responses/NotFoundError'
        '409':
          $ref: '#/components/responses/ConflictError'
        '422':
          $ref: '#/components/responses/ValidationError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /invoices/{invoiceId}/issue:
    post:
      tags: [Invoices]
      operationId: issueInvoice
      summary: Transition a Draft invoice to Unpaid (requires totalAmount > 0.00)
      parameters:
        - name: invoiceId
          in: path
          required: true
          schema: { type: integer }
      responses:
        '200':
          description: Invoice issued
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/Invoice'
        '404':
          $ref: '#/components/responses/NotFoundError'
        '409':
          $ref: '#/components/responses/ConflictError'
        '422':
          $ref: '#/components/responses/ValidationError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /invoices/{invoiceId}/void:
    post:
      tags: [Invoices]
      operationId: voidInvoice
      summary: Void a Draft, Unpaid, or Overdue invoice that has zero logged payments (amountPaid == 0.00)
      parameters:
        - name: invoiceId
          in: path
          required: true
          schema: { type: integer }
      requestBody:
        required: false
        content:
          application/json:
            schema:
              type: object
              properties:
                reason: { type: string, maxLength: 200, nullable: true }
      responses:
        '200':
          description: Invoice voided (persists optional voidReason)
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/Invoice'
        '404':
          $ref: '#/components/responses/NotFoundError'
        '409':
          $ref: '#/components/responses/ConflictError'
        '422':
          $ref: '#/components/responses/ValidationError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /invoices/{invoiceId}/payments:
    get:
      tags: [Invoices]
      operationId: listInvoicePayments
      summary: Retrieve payment history for a specific invoice
      parameters:
        - name: invoiceId
          in: path
          required: true
          schema: { type: integer }
      responses:
        '200':
          description: List of payments recorded against the invoice
          content:
            application/json:
              schema:
                type: array
                items:
                  $ref: '#/components/schemas/Payment'
        '404':
          $ref: '#/components/responses/NotFoundError'
    post:
      tags: [Invoices]
      operationId: recordPayment
      summary: Record a partial or full payment against an invoice
      parameters:
        - name: invoiceId
          in: path
          required: true
          schema: { type: integer }
      requestBody:
        required: true
        content:
          application/json:
            schema:
              $ref: '#/components/schemas/RecordPaymentRequest'
      responses:
        '201':
          description: Payment recorded and invoice recalculated
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/Invoice'
        '404':
          $ref: '#/components/responses/NotFoundError'
        '409':
          $ref: '#/components/responses/ConflictError'
        '422':
          $ref: '#/components/responses/ValidationError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /invoices/{invoiceId}/export-pdf:
    post:
      tags: [Invoices]
      operationId: exportInvoicePdf
      summary: Render a branded A4 PDF invoice via QuestPDF (per Docs/CodeAnastasyaMinimal.md) to a local file path (rejects Draft and Void invoices)
      parameters:
        - name: invoiceId
          in: path
          required: true
          schema: { type: integer }
      requestBody:
        required: true
        content:
          application/json:
            schema:
              type: object
              required: [outputPath]
              properties:
                outputPath: { type: string, pattern: '\.(?:[pP][dD][fF])$' }
      description: >
        Write to a unique temporary file in the destination directory. Flush and close it, then atomically replace or create the destination. Return success and publish the event only after placement. A failure or cancellation preserves any existing file and removes the temporary file.
      responses:
        '200':
          description: PDF exported successfully
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/ExportResult'
        '404':
          $ref: '#/components/responses/NotFoundError'
        '409':
          $ref: '#/components/responses/ConflictError'
        '422':
          $ref: '#/components/responses/ValidationError'
        '500':
          $ref: '#/components/responses/StorageError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

components:
  schemas:
    SystemHealth:
      type: object
      required: [status, databasePath, schemaVersion, foreignKeysEnabled, tableCount]
      properties:
        status: { type: string, enum: [Healthy, Degraded] }
        databasePath: { type: string }
        schemaVersion:
          type: integer
          minimum: 1
          description: Integer SQLite PRAGMA user_version (distinct from DomainEventEnvelope.schemaVersion string "3.0").
        foreignKeysEnabled: { type: boolean }
        tableCount:
          type: integer
          minimum: 0
          description: "Total SQLite tables (8 expected: 7 core domain tables + SchemaMigrations with '001_InitialSchema')."

    AppVersionInfo:
      type: object
      required: [appName, appVersion, runtimeTarget, deploymentMode, schemaVersion, databasePath]
      properties:
        appName:
          type: string
          description: Canonical application name (StudioBench).
        appVersion: { type: string, pattern: '^\d+\.\d+\.\d+$' }
        runtimeTarget: { type: string, enum: [win-x64] }
        deploymentMode: { type: string, enum: [self-contained, framework-dependent] }
        schemaVersion:
          type: integer
          minimum: 1
          description: Integer SQLite PRAGMA user_version (distinct from DomainEventEnvelope.schemaVersion string "3.0").
        databasePath:
          type: string
          description: Active database path (redacts OS username segments when serialized inside exported DiagnosticsBundles).

    FirstLaunchVerificationResult:
      type: object
      description: >
        Returned with HTTP 200 on both pass (passed: true, tableCount == 8) and check failure (passed: false; suppresses
        system.first_launch.verified).
      required: [passed, databaseFileCreated, foreignKeysEnabled, integrityCheckOk, tableCount, studioProfileSeeded]
      properties:
        passed: { type: boolean }
        databaseFileCreated: { type: boolean }
        foreignKeysEnabled: { type: boolean }
        integrityCheckOk: { type: boolean }
        tableCount: { type: integer, minimum: 0 }
        studioProfileSeeded: { type: boolean }

    ExportDiagnosticsBundleRequest:
      type: object
      description: >
        Requests export of a diagnostics bundle containing sanitized SystemHealth and AppVersionInfo JSON
        (no client PII, notes, or financial amounts; OS username path segments in %USERPROFILE%/%LocalAppData%
        redacted as <redacted>) paired with redacted app.log entries. Plain text for .txt/.log, or ZIP archive
        containing health.json + app.log for .zip.
      required: [outputPath]
      properties:
        outputPath:
          type: string
          pattern: '\.(?:[tT][xX][tT]|[lL][oO][gG]|[zZ][iI][pP])$'
          description: Writable local output path ending in .txt, .log, or .zip (case-insensitive).

    ExportResult:
      type: object
      required: [outputPath, bytesWritten]
      properties:
        outputPath: { type: string }
        bytesWritten: { type: integer, format: int64, minimum: 0 }
        rowCount: { type: integer, minimum: 0, nullable: true }

    ExportRevenueCsvRequest:
      type: object
      description: >
        Inclusive Invoice.issueDate cohort filter (fromDate <= issueDate <= toDate; NOT Payment.paymentDate). Exports columns
        InvoiceNumber,IssueDate,DueDate,ClientName,ProjectTitle,Status,TotalAmount,AmountPaid,RemainingBalance,ClientNotes
        with OWASP CSV formula neutralization (prefix leading =, +, -, @, \t, or \r with single quote ', then RFC 4180 quoting).
        totalCollected equals C#-computed SUM(AmountPaid) across exported cohort rows. Empty datasets (including Void-only ranges when includeVoided
        is false) return 422 ERR_EMPTY_EXPORT_DATASET.
      required: [fromDate, toDate, outputPath]
      properties:
        fromDate: { type: string, format: date }
        toDate: { type: string, format: date }
        outputPath: { type: string, pattern: '\.(?:[cC][sS][vV])$' }
        includeVoided: { type: boolean, default: false }

    RestoreDatabaseRequest:
      type: object
      description: Local SQLite backup path copied to staging and validated for integrity, foreign keys, expected columns across all 8 tables (7 core + SchemaMigrations), SchemaMigrations integrity, cross-table consistency, and PRAGMA user_version compatibility before restoring.
      required: [sourceBackupPath]
      properties:
        sourceBackupPath: { type: string, pattern: '\.(?:[dD][bB]|[sS][qQ][lL][iI][tT][eE])$' }

    UpdateStudioProfileRequest:
      type: object
      description: Strict PUT payload requiring studioName and ownerName between 2 and 100 characters.
      required: [studioName, ownerName, currencySymbol]
      properties:
        studioName: { type: string, minLength: 2, maxLength: 100 }
        ownerName: { type: string, minLength: 2, maxLength: 100 }
        email: { type: string, format: email, maxLength: 150, nullable: true }
        phone: { type: string, maxLength: 30, pattern: '^[0-9 +\-()]+$', nullable: true }
        logoPath: { type: string, pattern: '\.(?:[pP][nN][gG]|[jJ][pP][eE]?[gG])$', nullable: true }
        paymentInstructions: { type: string, maxLength: 500, nullable: true }
        currencySymbol: { type: string, minLength: 1, maxLength: 5, default: '₱' }

    StudioProfile:
      type: object
      required: [id, studioName, ownerName, currencySymbol, isConfigured]
      properties:
        id: { type: integer, readOnly: true }
        studioName: { type: string, minLength: 2, maxLength: 100 }
        ownerName:
          type: string
          minLength: 0
          maxLength: 100
          description: May be empty string ("") on unconfigured first-launch seed; requires minLength 2 on PUT via UpdateStudioProfileRequest.
        email: { type: string, format: email, maxLength: 150, nullable: true }
        phone: { type: string, maxLength: 30, pattern: '^[0-9 +\-()]+$', nullable: true }
        logoPath: { type: string, pattern: '\.(?:[pP][nN][gG]|[jJ][pP][eE]?[gG])$', nullable: true }
        paymentInstructions: { type: string, maxLength: 500, nullable: true }
        currencySymbol: { type: string, minLength: 1, maxLength: 5, default: '₱' }
        isConfigured:
          type: boolean
          readOnly: true
          description: Read-only flag indicating ownerName has been configured (!string.IsNullOrWhiteSpace(ownerName)).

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

    ClientFinancialSummary:
      type: object
      description: Client project counts and monetary totals computed in C# decimal (AwayFromZero), excluding Draft and Void invoices across all monetary fields (totalUnpaidBalance sums Unpaid, Partial, and Overdue invoices).
      required: [clientId, fullName, totalProjectsCount, activeProjectsCount, totalBilledAmount, totalPaidAmount, totalUnpaidBalance]
      properties:
        clientId: { type: integer }
        fullName: { type: string }
        companyName: { type: string, nullable: true }
        totalProjectsCount: { type: integer, minimum: 0 }
        activeProjectsCount: { type: integer, minimum: 0 }
        totalBilledAmount: { type: number, minimum: 0, multipleOf: 0.01 }
        totalPaidAmount: { type: number, minimum: 0, multipleOf: 0.01 }
        totalUnpaidBalance: { type: number, minimum: 0, multipleOf: 0.01 }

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
        agreedRate: { type: number, minimum: 0, maximum: 9999999.99, multipleOf: 0.01 }
        maxRevisions: { type: integer, minimum: 0, maximum: 99, default: 3 }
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
            lineTotal: { type: number, minimum: 0, multipleOf: 0.01 }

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
        invoiceNumber: { type: string, pattern: '^INV-\d{4}-\d{3,}$' }
        clientId: { type: integer }
        projectId: { type: integer, nullable: true }
        issueDate: { type: string, format: date }
        dueDate: { type: string, format: date }
        status:
          type: string
          enum: [Draft, Unpaid, Partial, Paid, Overdue, Void]
        voidReason: { type: string, maxLength: 200, nullable: true }
        currencySymbol:
          type: string
          minLength: 1
          maxLength: 5
          default: '₱'
          readOnly: true
        totalAmount: { type: number, minimum: 0, maximum: 99999999999.99, multipleOf: 0.01 }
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
        amountPaid: { type: number, minimum: 0, exclusiveMinimum: true, maximum: 99999999999.99, multipleOf: 0.01 }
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
      description: Active projects = InProgress | ForReview; upcomingDeadlines = next 7 local days; Draft, Paid, and Void invoices are excluded from totalUnpaidAmount (which sums Unpaid, Partial, and Overdue), and Draft and Void are excluded from overdueInvoicesCount and overdueInvoices.
      required: [activeProjectsCount, pendingDeliverablesCount, totalUnpaidAmount, overdueInvoicesCount, upcomingDeadlines, overdueInvoices]
      properties:
        activeProjectsCount: { type: integer, minimum: 0 }
        pendingDeliverablesCount: { type: integer, minimum: 0 }
        totalUnpaidAmount: { type: number, minimum: 0, multipleOf: 0.01 }
        overdueInvoicesCount: { type: integer, minimum: 0 }
        upcomingDeadlines:
          type: array
          items:
            $ref: '#/components/schemas/Project'
        overdueInvoices:
          type: array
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
            - ERR_INVALID_BACKUP_FILE
            - ERR_DATABASE_LOCKED
            - ERR_INVALID_DATE_RANGE
            - ERR_EMPTY_EXPORT_DATASET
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
    DatabaseLockedError:
      description: SQLite database remained locked beyond busy_timeout (ERR_DATABASE_LOCKED)
      content:
        application/json:
          schema:
            $ref: '#/components/schemas/ErrorResponse'
```

## Canonical `fieldErrors[].rule` Catalog & `schemaVersion` Disambiguation
- **`fieldErrors[].rule` Values:** `REQUIRED` (missing/null/whitespace-only), `MIN_LENGTH`, `MAX_LENGTH`, `RANGE`, `PATTERN`, `DATE_ORDER`, `MIN_ITEMS`, `REQUIRED_TABLES`, `EMPTY_DATASET` (see [[Contracts/Stage 3/validation_requirements_stage_3|validation_requirements_stage_3.md]] for full definitions).
- **`schemaVersion` Disambiguation:** `SystemHealth.schemaVersion` and `AppVersionInfo.schemaVersion` expose the **integer** SQLite `PRAGMA user_version` (`>= 1`), whereas `DomainEventEnvelope.schemaVersion` in [[Contracts/Stage 3/events_schema_stage_3|events_schema_stage_3.md]] is the **string** `"3.0"` identifying the Stage 3 event contract envelope.

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream Stage 2:** [[Contracts/Stage 2/openapi_stage_2|Stage 2 OpenAPI Specification]]
- **Peer Stage 3:** [[Contracts/Stage 3/validation_requirements_stage_3|validation_requirements_stage_3.md]], [[Contracts/Stage 3/examples_stage_3|examples_stage_3.md]], [[Contracts/Stage 3/events_stage_3|events_stage_3.md]], [[Contracts/Stage 3/contracts_stage_3|contracts_stage_3.md]]
- **Downstream Stage 4:** [[Contracts/Stage 4/openapi_stage_4|Stage 4 OpenAPI Specification]], [[Contracts/Stage 4/boundary_tests_stage_4|Stage 4 Boundary Tests]]
- **Architecture & Schema:** [[Docs/trd|trd.md]], [[Docs/database_schema|database_schema.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]]
- **Original Archive:** [[Original/Contracts/Stage 3/openapi_stage_3|Original Pre-Reconciliation Snapshot]]
