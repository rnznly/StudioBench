# OpenAPI 3.0.3 Service Contract — Stage 4 (Finalized)

| Field                | Value                                                                               |
| :------------------- | :---------------------------------------------------------------------------------- |
| **Document ID**      | `STAGE4-OPENAPI`                                                                    |
| **Contract Version** | `1.0.2-stage4`                                                                      |
| **Extends**          | `STAGE3-OPENAPI` (`1.0.2-stage3`, 34 ops) + 4 Stage 4 ops = **38 Total Operations** |
| **Status**           | Finalized                                                                           |

## Stage 4 Added Operations (+4)

| Method & Path | `operationId` | C# Service Method | Purpose |
| :--- | :--- | :--- | :--- |
| `GET /system/migrations` | `listSchemaMigrations` | `IMigrationService.ListSchemaMigrations()` | Lists applied SQLite `PRAGMA user_version` migrations and pending count |
| `POST /system/migrations/apply` | `applyPendingMigrations` | `IMigrationService.ApplyPendingMigrations()` | Creates pre-migration `.db` backup and runs pending migrations transactionally |
| `POST /system/demo-data/seed` | `seedDemoWorkspace` | `IDemoSeedService.SeedDemoWorkspace(request)` | Populates sample defense demo records safely (blocks non-empty DB unless `forceReset`) |
| `GET /system/release/manifest` | `getReleaseManifest` | `IReleaseManifestService.GetReleaseManifest()` | Returns installed release version, installer filename, tag, and SHA-256 checksum |

## Canonical Stage 4 OpenAPI 3.0.3 Specification (38 Operations)

```yaml
openapi: 3.0.3
info:
  title: Offline Freelancer & Creative Studio Workspace Service Contract (Stage 4 — Complete)
  version: 1.0.2-stage4
  description: >
    Complete Stage 4 local C# WinForms service contract (34 Stage 3 operations + 4 Stage 4 maintenance/demo operations).
paths:
  /system/health:
    get:
      tags: [System]
      operationId: getSystemHealth
      summary: Verify local SQLite database path, schema version, foreign keys, and table count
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
      summary: Retrieve application version, self-contained runtime target, and database path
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
      summary: Retrieve installed release tag, installer filename, and SHA-256 checksum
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
      summary: List applied SQLite schema migrations and pending migration count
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
      summary: Create a pre-migration SQLite backup and apply pending schema migrations transactionally
      responses:
        '200':
          description: Migrations applied successfully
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
      summary: Seed sample clients, projects, deliverables, invoices, and payments for defense demo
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
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /system/first-launch/verify:
    post:
      tags: [System]
      operationId: verifyFirstLaunchSetup
      summary: Verify zero-manual-setup database initialization (7 tables, foreign keys, integrity check, seed)
      responses:
        '200':
          description: First-launch verification result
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
      summary: Export local app.log and sanitized system health summary to a chosen file path
      requestBody:
        required: true
        content:
          application/json:
            schema:
              type: object
              required: [outputPath]
              properties:
                outputPath: { type: string, pattern: '\.(txt|TXT|log|LOG|zip|ZIP)$' }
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

  /reports/revenue/export-csv:
    post:
      tags: [Reports]
      operationId: exportRevenueCsv
      summary: Export invoice and payment revenue summary for a date range to a local CSV file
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

  /dashboard/summary:
    get:
      tags: [Dashboard]
      operationId: getDashboardSummary
      summary: Retrieve KPI totals, upcoming deadlines (7 days), and overdue invoices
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
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /studio/backup:
    post:
      tags: [Studio]
      operationId: exportDatabaseBackup
      summary: Export a safe online copy of the local SQLite database file
      requestBody:
        required: true
        content:
          application/json:
            schema:
              type: object
              required: [destinationPath]
              properties:
                destinationPath: { type: string }
      responses:
        '200':
          description: Backup completed
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/ExportResult'
        '500':
          $ref: '#/components/responses/StorageError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /studio/restore:
    post:
      tags: [Studio]
      operationId: restoreDatabaseBackup
      summary: Validate all 7 required tables and restore a local SQLite backup file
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

  /projects:
    get:
      tags: [Projects]
      operationId: listProjects
      summary: List projects filtered by status or client
      parameters:
        - name: status
          in: query
          schema: { type: string }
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
        '422':
          $ref: '#/components/responses/ValidationError'
        '503':
          $ref: '#/components/responses/DatabaseLockedError'

  /projects/{projectId}/revisions:
    post:
      tags: [Projects]
      operationId: logProjectRevision
      summary: Increment revisionsUsed and emit warning event if maxRevisions exceeded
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
          schema: { type: string }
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
      summary: Void a Draft or Unpaid invoice that has zero logged payments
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
      summary: Render a branded PDF invoice via QuestPDF to a local file path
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
                outputPath: { type: string }
      responses:
        '200':
          description: PDF exported successfully
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/ExportResult'
        '404':
          $ref: '#/components/responses/NotFoundError'
        '422':
          $ref: '#/components/responses/ValidationError'
        '500':
          $ref: '#/components/responses/StorageError'

components:
  schemas:
    SystemHealth:
      type: object
      required: [status, databasePath, schemaVersion, foreignKeysEnabled, tableCount]
      properties:
        status: { type: string, enum: [Healthy, Degraded] }
        databasePath: { type: string }
        schemaVersion: { type: integer, minimum: 1 }
        foreignKeysEnabled: { type: boolean }
        tableCount: { type: integer, minimum: 0 }

    AppVersionInfo:
      type: object
      required: [appName, appVersion, runtimeTarget, deploymentMode, schemaVersion, databasePath]
      properties:
        appName: { type: string }
        appVersion: { type: string, pattern: '^\d+\.\d+\.\d+$' }
        runtimeTarget: { type: string, enum: [win-x64] }
        deploymentMode: { type: string, enum: [self-contained, framework-dependent] }
        schemaVersion: { type: integer, minimum: 1 }
        databasePath: { type: string }

    ReleaseManifest:
      type: object
      required: [appVersion, installerFileName, sha256Checksum, releaseTag, installedAt]
      properties:
        appVersion: { type: string, pattern: '^\d+\.\d+\.\d+$' }
        installerFileName: { type: string }
        sha256Checksum: { type: string, pattern: '^[a-fA-F0-9]{64}$' }
        releaseTag: { type: string, pattern: '^v\d+\.\d+\.\d+$' }
        installedAt: { type: string, format: date-time }

    MigrationRecord:
      type: object
      required: [version, name, appliedAt, checksum]
      properties:
        version: { type: integer, minimum: 1 }
        name: { type: string }
        appliedAt: { type: string, format: date-time }
        checksum: { type: string }

    MigrationStatusResponse:
      type: object
      required: [currentSchemaVersion, pendingCount, appliedMigrations]
      properties:
        currentSchemaVersion: { type: integer, minimum: 1 }
        pendingCount: { type: integer, minimum: 0 }
        appliedMigrations:
          type: array
          items:
            $ref: '#/components/schemas/MigrationRecord'

    SeedDemoRequest:
      type: object
      required: [forceReset]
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

    FirstLaunchVerificationResult:
      type: object
      required: [passed, databaseFileCreated, foreignKeysEnabled, integrityCheckOk, tableCount, studioProfileSeeded]
      properties:
        passed: { type: boolean }
        databaseFileCreated: { type: boolean }
        foreignKeysEnabled: { type: boolean }
        integrityCheckOk: { type: boolean }
        tableCount: { type: integer, minimum: 0 }
        studioProfileSeeded: { type: boolean }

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
      properties:
        fromDate: { type: string, format: date }
        toDate: { type: string, format: date }
        outputPath: { type: string, pattern: '\.(csv|CSV)$' }
        includeVoided: { type: boolean, default: false }

    RestoreDatabaseRequest:
      type: object
      required: [sourceBackupPath]
      properties:
        sourceBackupPath: { type: string, pattern: '\.(db|DB|sqlite|SQLITE)$' }

    StudioProfile:
      type: object
      required: [studioName, ownerName, currencySymbol]
      properties:
        id: { type: integer, readOnly: true }
        studioName: { type: string, minLength: 2, maxLength: 100 }
        ownerName: { type: string, minLength: 2, maxLength: 100 }
        email: { type: string, format: email, maxLength: 150, nullable: true }
        phone: { type: string, maxLength: 30, pattern: '^[0-9 +\-()]+$', nullable: true }
        logoPath: { type: string, pattern: '\.(png|PNG|jpg|JPG|jpeg|JPEG)$', nullable: true }
        paymentInstructions: { type: string, maxLength: 500, nullable: true }
        currencySymbol: { type: string, minLength: 1, maxLength: 5 }

    CreateClientRequest:
      type: object
      required: [fullName]
      properties:
        fullName: { type: string, minLength: 2, maxLength: 100 }
        companyName: { type: string, maxLength: 120, nullable: true }
        email: { type: string, format: email, maxLength: 150, nullable: true }
        phone: { type: string, maxLength: 30, nullable: true }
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

    ClientFinancialSummary:
      type: object
      required: [clientId, fullName, totalProjectsCount, activeProjectsCount, totalBilledAmount, totalPaidAmount, totalUnpaidBalance]
      properties:
        clientId: { type: integer }
        fullName: { type: string }
        companyName: { type: string, nullable: true }
        totalProjectsCount: { type: integer, minimum: 0 }
        activeProjectsCount: { type: integer, minimum: 0 }
        totalBilledAmount: { type: number, minimum: 0 }
        totalPaidAmount: { type: number, minimum: 0 }
        totalUnpaidBalance: { type: number, minimum: 0 }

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
        agreedRate: { type: number, minimum: 0, maximum: 9999999.99 }
        maxRevisions: { type: integer, minimum: 0, maximum: 99 }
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
        unitPrice: { type: number, minimum: 0, maximum: 9999999.99 }

    InvoiceItem:
      allOf:
        - $ref: '#/components/schemas/InvoiceItemInput'
        - type: object
          required: [id, lineTotal]
          properties:
            id: { type: integer }
            lineTotal: { type: number, minimum: 0 }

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
        items:
          type: array
          minItems: 1
          items:
            $ref: '#/components/schemas/InvoiceItemInput'

    Invoice:
      type: object
      required: [id, invoiceNumber, clientId, issueDate, dueDate, status, totalAmount, amountPaid, remainingBalance, isOverdue, items]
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
        totalAmount: { type: number, minimum: 0 }
        amountPaid: { type: number, minimum: 0 }
        remainingBalance: { type: number, minimum: 0 }
        isOverdue: { type: boolean }
        items:
          type: array
          items:
            $ref: '#/components/schemas/InvoiceItem'

    RecordPaymentRequest:
      type: object
      required: [amountPaid, paymentDate, paymentMethod]
      properties:
        amountPaid: { type: number, exclusiveMinimum: 0, maximum: 9999999.99 }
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
        activeProjectsCount: { type: integer, minimum: 0 }
        pendingDeliverablesCount: { type: integer, minimum: 0 }
        totalUnpaidAmount: { type: number, minimum: 0 }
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
        errorCode: { type: string }
        message: { type: string }
        fieldErrors:
          type: array
          items:
            type: object
            required: [field, rule, message]
            properties:
              field: { type: string }
              rule: { type: string }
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


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 4/openapi_stage_4|Updated Version]].