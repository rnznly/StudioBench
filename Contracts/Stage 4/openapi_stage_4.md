# OpenAPI 3.0.3 Service Contract — Stage 4 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE4-OPENAPI` |
| **Contract Version** | `1.0.3-stage4` |
| **Extends** | `STAGE3-OPENAPI` (`1.0.3-stage3`, 36 ops) + 5 Stage 4 ops = **41 Total Operations** (`31` Paths · `29` Schemas) |
| **Working Project** | `StudioBench` (`StudioBench.*` services over raw `Microsoft.Data.Sqlite`) |
| **UI & Print Design Spec** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] (adapted from `https://github.com/bryllim/bryl-minimal-design`) |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

## Stage 4 Added Operations (+5) & Unified Schema Note

| Method & Path | `operationId` | C# Service Method | Purpose |
| :--- | :--- | :--- | :--- |
| `GET /system/migrations` | `listSchemaMigrations` | `IMigrationService.ListSchemaMigrations()` | Lists applied SQLite `PRAGMA user_version` migrations (`SchemaMigrations`, baseline `'001_InitialSchema'`) and pending count |
| `POST /system/migrations/apply` | `applyPendingMigrations` | `IMigrationService.ApplyPendingMigrations()` | Creates pre-migration `.db` backup (when `pendingCount > 0`) and runs pending migrations transactionally via `MigrationService` / `SchemaMigrationRunner` |
| `POST /system/demo-data/seed` | `seedDemoWorkspace` | `IDemoSeedService.SeedDemoWorkspace(request)` | Populates the dedicated demo database with sample records safely via `DemoSeedService` (targets demo.db only; blocks non-empty demo DB unless `forceReset`; `forceReset: true` clears operational rows in the isolated demo database while preserving `SchemaMigrations` and `StudioProfile (Id = 1)`) |
| `POST /system/demo-data/clear` | `clearDemoWorkspace` | `IDemoSeedService.ClearDemoWorkspace()` | Clears operational rows in the isolated demo database (`Payments`, `InvoiceItems`, `Invoices`, `Deliverables`, `Projects`, `Clients`) while preserving `SchemaMigrations` and singleton `StudioProfile (Id = 1)`; returns `ClearDemoResult` and emits `system.demo_data.cleared` |
| `GET /system/release/manifest` | `getReleaseManifest` | `IReleaseManifestService.GetReleaseManifest()` | Returns install-time `release-manifest.json` metadata (`installedAt`, version, `StudioBench-Setup-v*.exe` filename, tag, and CI-published `.sha256` checksum written by Inno Setup) |

> **Stage 1–4 Unified Schema & Version Disambiguation:** Across Stages 1–4, `POST /studio/backup` (`exportDatabaseBackup`), `POST /invoices/{invoiceId}/export-pdf` (`exportInvoicePdf`), `POST /reports/revenue/export-csv` (`exportRevenueCsv`), and `POST /system/diagnostics/export` (`exportDiagnosticsBundle`) are unified on `ExportResult` (`outputPath`, `bytesWritten`, `rowCount`). Across this specification, integer `schemaVersion` (`minimum: 1` on `SystemHealth` and `AppVersionInfo`) and `currentSchemaVersion` (`minimum: 0` on `MigrationStatusResponse`) represent SQLite `PRAGMA user_version` (`8` total tables: `7` core + `SchemaMigrations`), distinct from `DomainEventEnvelope.schemaVersion` (`"4.0"` string in [[Contracts/Stage 4/events_schema_stage_4|events_schema_stage_4.md]]).

## Canonical Stage 4 OpenAPI 3.0.3 Specification (31 Paths / 41 Operations / 29 Schemas)

```yaml
openapi: 3.0.3
info:
  title: StudioBench — Offline Freelancer & Creative Studio Workspace Service Contract (Stage 4 — Complete)
  version: 1.0.3-stage4
  description: >
    Complete Stage 4 local C# WinForms (StudioBench) service contract over raw Microsoft.Data.Sqlite
    (36 Stage 3 operations + 5 Stage 4 maintenance/demo operations = 41 operations across 31 paths
    with 29 component schemas). Stages 1-4 are unified on ExportResult for export operations and carry
    forward UpdateStudioProfileRequest, Client unarchive, Draft invoice update, decimal arithmetic,
    and full SQLite safety checks. UI and QuestPDF monochrome A4 branding follow Docs/CodeAnastasyaMinimal.md.
paths:
  /system/health:
    get:
      tags: [System]
      operationId: getSystemHealth
      summary: Verify local SQLite database path, PRAGMA user_version, foreign keys, and table count (8 expected when Healthy)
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

  /system/release/manifest:
    get:
      tags: [System]
      operationId: getReleaseManifest
      summary: Retrieve install-time release manifest (installedAt, tag, installerFileName, and CI SHA-256 checksum; 404 ERR_NOT_FOUND if manifest missing)
      responses:
        '200':
          description: Release manifest metadata
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/ReleaseManifest'
        '404':
          $ref: '#/components/responses/NotFoundError'

  /system/migrations:
    get:
      tags: [System]
      operationId: listSchemaMigrations
      summary: List applied SQLite schema migrations (SchemaMigrations, baseline 001_InitialSchema) and pending migration count
      responses:
        '200':
          description: Migration status summary
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/MigrationStatusResponse'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /system/migrations/apply:
    post:
      tags: [System]
      operationId: applyPendingMigrations
      summary: >
        When pendingCount > 0, create a pre-migration SQLite backup and apply pending schema migrations transactionally
        (rolls back and returns 500 ERR_MIGRATION_FAILED on failure); when pendingCount == 0, return 200 idempotently
        without creating a duplicate backup or emitting system.migration.applied.
      responses:
        '200':
          description: Migrations applied successfully (or already at latest version)
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/MigrationStatusResponse'
        '500':
          $ref: '#/components/responses/StorageError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /system/demo-data/seed:
    post:
      tags: [System]
      operationId: seedDemoWorkspace
      summary: >
        Seed sample clients, projects, deliverables, invoices, and payments for defense demo.
        Targets the dedicated demo.db connection. Rejects non-empty demo data with 409 ERR_WORKSPACE_NOT_EMPTY unless forceReset=true
        (which clears operational rows in the isolated demo database while preserving SchemaMigrations and singleton StudioProfile Id=1).
      requestBody:
        required: true
        content:
          application/json:
            schema:
              $ref: '#/components/schemas/SeedDemoRequest'
      responses:
        '200':
          description: Demo workspace seeded
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/SeedDemoResult'
        '409':
          $ref: '#/components/responses/ConflictError'
        '422':
          $ref: '#/components/responses/ValidationError'
        '500':
          $ref: '#/components/responses/StorageError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /system/demo-data/clear:
    post:
      tags: [System]
      operationId: clearDemoWorkspace
      summary: >
        Clear demo.db sample records (Payments, InvoiceItems, Invoices, Deliverables, Projects, Clients)
        in demo.db only, preserving its SchemaMigrations and singleton StudioProfile. Live studio.db stays untouched.
      responses:
        '200':
          description: Demo workspace records cleared
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/ClearDemoResult'
        '500':
          $ref: '#/components/responses/StorageError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /system/first-launch/verify:
    post:
      tags: [System]
      operationId: verifyFirstLaunchSetup
      summary: >
        Verify zero-manual-setup database initialization (8 tables: 7 core + SchemaMigrations, foreign keys, integrity check, seed).
        Returns 200 with passed=false if any check fails (suppressing system.first_launch.verified);
        returns 500 StorageError only on unhandled I/O failure.
      responses:
        '200':
          description: First-launch verification result (passed=true or passed=false)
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
      summary: Export sanitized SystemHealth JSON and username-redacted app.log to a chosen file path (.txt, .log, or .zip)
      requestBody:
        required: true
        content:
          application/json:
            schema:
              $ref: '#/components/schemas/ExportDiagnosticsBundleRequest'
      responses:
        '200':
          description: Diagnostics exported successfully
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
      summary: >
        Export invoice and payment revenue summary filtered inclusively on Invoice.issueDate
        (Draft always excluded; Void excluded unless includeVoided=true; columns:
        InvoiceNumber,IssueDate,DueDate,ClientName,ProjectTitle,Status,TotalAmount,AmountPaid,RemainingBalance,ClientNotes)
        with OWASP CSV formula neutralization (' prefix on =,+,-,@,\t,\r + RFC 4180 quoting).
      requestBody:
        required: true
        content:
          application/json:
            schema:
              $ref: '#/components/schemas/ExportRevenueCsvRequest'
      description: >
        Write to a unique temporary file in the destination directory. Flush and close it, then atomically replace or create the destination. Return success and publish the event only after placement. A failure or cancellation preserves any existing file and removes the temporary file.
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
      summary: Retrieve KPI totals (active=InProgress|ForReview, upcomingDeadlines=next 7 local days, Draft & Void excluded from totals), and overdue invoices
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
      summary: Retrieve studio branding and invoice footer settings (ownerName may be empty and isConfigured=false on fresh launch)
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
      summary: Update studio profile settings (enforces strict 2..100 ownerName & studioName via UpdateStudioProfileRequest)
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
      summary: Export a safe online copy of studio.db via SqliteConnection.BackupDatabase to a temp staging file before atomic move (rejects overwriting active studio.db with 422; returns ExportResult)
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
      summary: Stage backup on live volume, validate PRAGMA integrity_check, PRAGMA foreign_key_check, reference-DDL tables/triggers/indexes/migrations, cross-table/currency/snapshot invariants, and PRAGMA user_version compatibility before same-volume File.Replace swap and durable recovery per Docs/database_schema.md Section 6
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
      summary: Retrieve client project counts and total billed, paid, and unpaid amounts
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
      summary: Restore an archived client (IsArchived = false) and emit client.record.unarchived
      parameters:
        - name: clientId
          in: path
          required: true
          schema: { type: integer }
      responses:
        '200':
          description: Client restored from archive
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
      summary: Update project metadata and emit project.record.updated (rejects disallowed status changes with 409)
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
      summary: Transition a project status (per allowed transition matrix) and emit project.status.changed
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
      summary: Increment revisionsUsed (allowed even when pre-increment revisionsUsed >= maxRevisions) and emit project.revision.limit_exceeded if post-increment revisionsUsed > maxRevisions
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
      summary: Add a deliverable checklist item to a project and emit project.deliverable.created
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
      summary: Create a new invoice with line items (requires Client.isArchived == false; generates gapless INV-YYYY-NNN inside BEGIN IMMEDIATE)
      requestBody:
        required: true
        content:
          application/json:
            schema:
              $ref: '#/components/schemas/CreateInvoiceRequest'
      description: >
        Reject a computed invoice total above 99999999999.99 with 422 ERR_VALIDATION_FAILED (items, RANGE) before allocating a number or modifying any rows. An archived client returns 409 ERR_INVALID_STATE_TRANSITION.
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
      summary: Retrieve a single invoice with line items and calculated balances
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
      summary: >
        Update a Draft invoice's metadata, status (Draft or Unpaid), and line items
        (Draft-only and requires Client.isArchived == false; rejects non-Draft or archived client with 409;
        emits invoice.record.updated and invoice.status.issued if submitted as Unpaid).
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
      description: >
        Reject a computed invoice total above 99999999999.99 with 422 ERR_VALIDATION_FAILED (items, RANGE) before allocating a number or modifying any rows. An archived client returns 409 ERR_INVALID_STATE_TRANSITION.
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
      summary: Transition a Draft invoice to Unpaid (or Overdue if today > dueDate; requires totalAmount > 0.00)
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
          description: Invoice voided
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
      summary: Render a monochrome A4 branded PDF invoice via QuestPDF (Docs/CodeAnastasyaMinimal.md) to a local file path (returns ExportResult; rejects Draft or Void)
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
          description: SQLite PRAGMA user_version integer (minimum 1 when initialized; distinct from DomainEventEnvelope.schemaVersion string).
        foreignKeysEnabled: { type: boolean }
        tableCount:
          type: integer
          minimum: 0
          description: "Total SQLite table count (8 expected when Healthy: 7 core tables + SchemaMigrations)."

    AppVersionInfo:
      type: object
      required: [appName, appVersion, runtimeTarget, deploymentMode, schemaVersion, databasePath]
      properties:
        appName: { type: string }
        appVersion: { type: string, pattern: '^\d+\.\d+\.\d+$' }
        runtimeTarget: { type: string, enum: [win-x64] }
        deploymentMode: { type: string, enum: [self-contained, framework-dependent] }
        schemaVersion:
          type: integer
          minimum: 1
          description: SQLite PRAGMA user_version integer (minimum 1 when initialized; distinct from DomainEventEnvelope.schemaVersion string).
        databasePath: { type: string }

    ReleaseManifest:
      type: object
      required: [appVersion, installerFileName, sha256Checksum, releaseTag, installedAt]
      description: >
        Metadata from release-manifest.json written by Inno Setup at install time (stamping installedAt,
        installerFileName, appVersion, releaseTag, and the CI-published .sha256 digest passed externally rather
        than computing a self-referential hash inside the installer executable).
      properties:
        appVersion: { type: string, pattern: '^\d+\.\d+\.\d+$' }
        installerFileName: { type: string, pattern: '^StudioBench-Setup-v\d+\.\d+\.\d+\.exe$' }
        sha256Checksum: { type: string, pattern: '^[a-fA-F0-9]{64}$' }
        releaseTag: { type: string, pattern: '^v\d+\.\d+\.\d+$' }
        installedAt: { type: string, format: date-time }

    MigrationRecord:
      type: object
      required: [version, name, appliedAt, checksum]
      properties:
        version: { type: integer, minimum: 1 }
        name: { type: string, description: "Migration identifier (e.g., '001_InitialSchema')." }
        appliedAt: { type: string, format: date-time }
        checksum: { type: string, pattern: '^[a-fA-F0-9]{64}$' }

    MigrationStatusResponse:
      type: object
      required: [currentSchemaVersion, pendingCount, appliedMigrations]
      properties:
        currentSchemaVersion:
          type: integer
          minimum: 0
          description: SQLite PRAGMA user_version integer (0 if uninitialized; 1 after baseline 001_InitialSchema; distinct from DomainEventEnvelope.schemaVersion string).
        pendingCount: { type: integer, minimum: 0 }
        appliedMigrations:
          type: array
          items:
            $ref: '#/components/schemas/MigrationRecord'

    SeedDemoRequest:
      type: object
      required: [forceReset]
      description: >
        Seed the isolated demo.db file, independently of the live workspace. When forceReset is true,
        sample records (Payments, InvoiceItems, Invoices, Deliverables, Projects, Clients)
        are cleared in one transaction before seeding while preserving SchemaMigrations and singleton StudioProfile (Id = 1).
      properties:
        forceReset: { type: boolean, default: false }
        includeOverdueSample: { type: boolean, default: true }

    SeedDemoResult:
      type: object
      required: [clientsSeeded, projectsSeeded, invoicesSeeded, paymentsSeeded]
      properties:
        clientsSeeded: { type: integer, minimum: 0 }
        projectsSeeded: { type: integer, minimum: 0 }
        invoicesSeeded: { type: integer, minimum: 0 }
        paymentsSeeded: { type: integer, minimum: 0 }

    ClearDemoResult:
      type: object
      required: [clientsDeleted, projectsDeleted, invoicesDeleted, paymentsDeleted]
      description: >
        Summary of demo.db sample records deleted by IDemoSeedService.ClearDemoWorkspace().
        Preserves SchemaMigrations and singleton StudioProfile (Id = 1).
      properties:
        clientsDeleted: { type: integer, minimum: 0 }
        projectsDeleted: { type: integer, minimum: 0 }
        invoicesDeleted: { type: integer, minimum: 0 }
        paymentsDeleted: { type: integer, minimum: 0 }

    FirstLaunchVerificationResult:
      type: object
      required: [passed, databaseFileCreated, foreignKeysEnabled, integrityCheckOk, tableCount, studioProfileSeeded]
      description: Verifies zero-manual-setup DB readiness across all 8 required tables (7 core + SchemaMigrations).
      properties:
        passed: { type: boolean }
        databaseFileCreated: { type: boolean }
        foreignKeysEnabled: { type: boolean }
        integrityCheckOk: { type: boolean }
        tableCount: { type: integer, minimum: 0, description: 'Expected 8 when passed is true (7 core + SchemaMigrations).' }
        studioProfileSeeded: { type: boolean }

    ExportDiagnosticsBundleRequest:
      type: object
      required: [outputPath]
      description: >
        Requests export of a sanitized diagnostics bundle containing SystemHealth JSON
        (no PII or client records) and a redacted app.log excerpt with %USERPROFILE% and %LocalAppData%
        username segments stripped (no raw C:\Users\<username> leaks) in .txt, .log, or .zip format.
      properties:
        outputPath: { type: string, pattern: '\.(?:[tT][xX][tT]|[lL][oO][gG]|[zZ][iI][pP])$' }

    ExportResult:
      type: object
      required: [outputPath, bytesWritten]
      properties:
        outputPath: { type: string }
        bytesWritten: { type: integer, minimum: 0 }
        rowCount: { type: integer, minimum: 0, nullable: true }

    ExportRevenueCsvRequest:
      type: object
      required: [fromDate, toDate, outputPath]
      description: >
        Inclusive date filter on Invoice.issueDate (Draft invoices always excluded; Void invoices excluded
        unless includeVoided=true). Exports columns InvoiceNumber,IssueDate,DueDate,ClientName,ProjectTitle,
        Status,TotalAmount,AmountPaid,RemainingBalance,ClientNotes with OWASP CSV formula neutralization
        (' prefix on =,+,-,@,\t,\r + RFC 4180 quoting).
      properties:
        fromDate: { type: string, format: date }
        toDate: { type: string, format: date }
        outputPath: { type: string, pattern: '\.(?:[cC][sS][vV])$' }
        includeVoided: { type: boolean, default: false }

    RestoreDatabaseRequest:
      type: object
      required: [sourceBackupPath]
      properties:
        sourceBackupPath: { type: string, pattern: '\.(?:[dD][bB]|[sS][qQ][lL][iI][tT][eE])$' }

    UpdateStudioProfileRequest:
      type: object
      required: [studioName, ownerName, currencySymbol]
      description: >
        Strict write payload for PUT /studio/profile. While GET /studio/profile returns StudioProfile
        with empty ownerName ('') and isConfigured: false on first launch, saving settings requires
        both studioName and ownerName to be 2..100 characters after trimming.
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
      description: >
        Studio branding and invoice footer settings aligned with Docs/CodeAnastasyaMinimal.md.
        On fresh database initialization, ownerName is empty ('') and isConfigured is false until saved.
        Missing or unreadable logoPath files on disk fall back gracefully to a text-only header in UI and QuestPDF.
      properties:
        id: { type: integer, default: 1, readOnly: true }
        studioName: { type: string, minLength: 2, maxLength: 100 }
        ownerName: { type: string, minLength: 0, maxLength: 100 }
        email: { type: string, format: email, maxLength: 150, nullable: true }
        phone: { type: string, maxLength: 30, pattern: '^[0-9 +\-()]+$', nullable: true }
        logoPath: { type: string, pattern: '\.(?:[pP][nN][gG]|[jJ][pP][eE]?[gG])$', nullable: true }
        paymentInstructions: { type: string, maxLength: 500, nullable: true }
        currencySymbol: { type: string, minLength: 1, maxLength: 5, default: '₱' }
        isConfigured: { type: boolean, readOnly: true }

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
              description: Count of linked Projects with Status IN (InProgress, ForReview).
            createdAt: { type: string, format: date-time }

    ClientFinancialSummary:
      type: object
      required: [clientId, fullName, totalProjectsCount, activeProjectsCount, totalBilledAmount, totalPaidAmount, totalUnpaidBalance]
      description: >
        Aggregated client counts and C# decimal (MidpointRounding.AwayFromZero) monetary totals
        (Draft and Void invoices excluded from all billed, paid, and unpaid totals).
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
      description: Request payload for creating an invoice or updating an existing Draft invoice (requires Client.isArchived == false).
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
      required: [id, invoiceNumber, clientId, issueDate, dueDate, status, totalAmount, amountPaid, remainingBalance, isOverdue, currencySymbol, items]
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
        totalAmount: { type: number, minimum: 0, maximum: 99999999999.99, multipleOf: 0.01 }
        amountPaid: { type: number, minimum: 0, multipleOf: 0.01 }
        remainingBalance: { type: number, minimum: 0, multipleOf: 0.01 }
        isOverdue: { type: boolean }
        currencySymbol: { type: string, minLength: 1, maxLength: 5, default: '₱', readOnly: true }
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
      description: >
        Dashboard summary metrics calculated via C# decimal (activeProjectsCount = InProgress|ForReview;
        upcomingDeadlines = InProgress|ForReview within next 7 local days; Draft and Void invoices
        excluded from totalUnpaidAmount).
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
          description: >
            Standardized error code (ERR_ENTITY_INUSE is [Reserved — SQLite ON DELETE RESTRICT safety guard;
            entity lifecycle uses archiveClient/voidInvoice]).
          enum:
            - ERR_VALIDATION_FAILED
            - ERR_NOT_FOUND
            - ERR_DUPLICATE_INVOICE_NO
            - ERR_ENTITY_INUSE
            - ERR_INVOICE_EMPTY
            - ERR_OVERPAYMENT_NOT_ALLOWED
            - ERR_INVALID_STATE_TRANSITION
            - ERR_INVALID_BACKUP_FILE
            - ERR_DATABASE_LOCKED
            - ERR_INVALID_DATE_RANGE
            - ERR_EMPTY_EXPORT_DATASET
            - ERR_WORKSPACE_NOT_EMPTY
            - ERR_MIGRATION_FAILED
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
      description: Record or required local resource not found (ERR_NOT_FOUND)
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
      description: Local database, migration rollback, or file I/O error (ERR_STORAGE_IO / ERR_MIGRATION_FAILED)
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


## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream Stage 3:** [[Contracts/Stage 3/openapi_stage_3|openapi_stage_3.md]]
- **Peer Stage 4:** [[Contracts/Stage 4/contracts_stage_4|contracts_stage_4.md]], [[Contracts/Stage 4/validation_requirements_stage_4|validation_requirements_stage_4.md]], [[Contracts/Stage 4/boundary_tests_stage_4|boundary_tests_stage_4.md]], [[Contracts/Stage 4/examples_stage_4|examples_stage_4.md]], [[Contracts/Stage 4/events_stage_4|events_stage_4.md]], [[Contracts/Stage 4/events_schema_stage_4|events_schema_stage_4.md]], [[Contracts/Stage 4/handoff_stage_4|handoff_stage_4.md]]
- **Docs:** [[Docs/prd|prd.md]], [[Docs/trd|trd.md]], [[Docs/database_schema|database_schema.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Original Archive:** [[Original/Contracts/Stage 4/openapi_stage_4|Original Pre-Reconciliation Snapshot]]
