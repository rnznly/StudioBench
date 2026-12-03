# OpenAPI 3.0.3 Service Contract — Stage 2 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE2-OPENAPI` |
| **Contract Version** | `1.0.2-stage2` |
| **Extends** | `STAGE1-OPENAPI` (`1.0.2-stage1`, 22 ops) + 8 Stage 2 ops = **30 Total Operations** |
| **Design System Reference** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] (QuestPDF A4 invoice branding & WinForms UI) |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

## Stage 2 Added Operations (+8)

| Method & Path | `operationId` | C# Service Method | Purpose |
| :--- | :--- | :--- | :--- |
| `GET /system/health` | `getSystemHealth` | `IDatabaseHealthService.GetSystemHealth()` | Verifies SQLite file, `PRAGMA foreign_keys`, `PRAGMA user_version` (`schemaVersion`), and 7 tables |
| `POST /studio/restore` | `restoreDatabaseBackup` | `IStudioService.RestoreDatabaseBackup(path)` | Validates `PRAGMA integrity_check`, `PRAGMA user_version`, and all 7 tables, then restores a local `.db`/`.sqlite` backup |
| `GET /clients/{clientId}` | `getClientById` | `IClientService.GetClientById(clientId)` | Loads a single client for editing |
| `GET /clients/{clientId}/summary` | `getClientSummary` | `IClientService.GetClientSummary(clientId)` | Returns project counts and total billed/paid/unpaid (excluding `Void` invoices) for Client detail drawer |
| `GET /projects/{projectId}` | `getProjectById` | `IProjectService.GetProjectById(projectId)` | Loads a single project with its metadata |
| `DELETE /deliverables/{deliverableId}` | `deleteDeliverable` | `IProjectService.DeleteDeliverable(id)` | Removes a deliverable checklist item |
| `GET /invoices/{invoiceId}` | `getInvoiceById` | `IInvoiceService.GetInvoiceById(invoiceId)` | Loads a full invoice with `items[]` and `voidReason` |
| `POST /invoices/{invoiceId}/void` | `voidInvoice` | `IInvoiceService.VoidInvoice(invoiceId, reason)` | Safely voids a `Draft`, `Unpaid`, or `Overdue` invoice with zero payments and persists `voidReason` |

## Canonical Stage 2 OpenAPI 3.0.3 Specification (30 Operations)

```yaml
openapi: 3.0.3
info:
  title: StudioBench — Offline Freelancer & Creative Studio Workspace Service Contract (Stage 2)
  version: 1.0.2-stage2
  description: >
    Complete Stage 2 local C# WinForms service contract (22 Stage 1 operations + 8 Stage 2 operations)
    backed by raw Microsoft.Data.Sqlite, Data/schema.sql, and PRAGMA user_version.
    Note: SystemHealth.schemaVersion is an integer (SQLite PRAGMA user_version), distinct from
    DomainEventEnvelope.schemaVersion ("2.0" string). PDF invoice exports follow Docs/CodeAnastasyaMinimal.md.
paths:
  /system/health:
    get:
      tags: [System]
      operationId: getSystemHealth
      summary: Verify local SQLite database path, PRAGMA user_version (schemaVersion), foreign keys, and table count
      description: Returns 200 with status Healthy or Degraded (no 5xx on missing/corrupt schema checks).
      responses:
        '200':
          description: Local system health status
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/SystemHealth'

  /dashboard/summary:
    get:
      tags: [Dashboard]
      operationId: getDashboardSummary
      summary: Retrieve KPI totals, upcoming deadlines (7 local days), and overdue invoices (excluding Void)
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
                destinationPath:
                  type: string
                  pattern: '\.(db|DB|sqlite|SQLITE)$'
      responses:
        '200':
          description: Backup completed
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
      summary: Validate SQLite integrity, schemaVersion compatibility, and all 7 required tables before restoring a backup file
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
      summary: Transition a project status per allowed matrix and emit project.status.changed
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
      summary: Increment revisionsUsed (allowed when pre-increment revisionsUsed >= maxRevisions) and emit project.revision.limit_exceeded if post-increment revisionsUsed > maxRevisions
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
      summary: Retrieve a single invoice with line items, voidReason, and calculated balances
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
      description: Persists optional trimmed reason onto Invoice.voidReason, sets isOverdue to false, and rejects Partial, Paid, or already Void invoices with 409 ConflictError.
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
      summary: Render a branded A4 PDF invoice via QuestPDF (per Docs/CodeAnastasyaMinimal.md) to a local file path
      description: Rejects Draft or Void invoices with 409 ConflictError (ERR_INVALID_STATE_TRANSITION) and zero-total invoices with 422 ValidationError (ERR_INVOICE_EMPTY).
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
                outputPath:
                  type: string
                  pattern: '\.(pdf|PDF)$'
      responses:
        '200':
          description: PDF exported successfully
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
          description: SQLite PRAGMA user_version integer (distinct from DomainEventEnvelope.schemaVersion string "2.0").
        foreignKeysEnabled: { type: boolean }
        tableCount: { type: integer, minimum: 0 }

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
        logoPath:
          type: string
          pattern: '\.(png|PNG|jpg|JPG|jpeg|JPEG)$'
          nullable: true
          description: Local studio logo path; missing file on disk falls back gracefully in WinForms and QuestPDF per Docs/CodeAnastasyaMinimal.md.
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

    ClientFinancialSummary:
      type: object
      description: Client project counts and financial totals excluding Void invoices across all monetary fields.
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
      description: Project create/update payload (WinForms UI defaults status to Lead and maxRevisions to 3).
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
        voidReason:
          type: string
          maxLength: 200
          nullable: true
          description: Optional reason persisted when status is Void; trimmed and normalized to null if blank.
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
      description: Active projects are InProgress or ForReview; upcomingDeadlines covers next 7 local days; Void invoices are excluded from totalUnpaidAmount, overdueInvoicesCount, and overdueInvoices.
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

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream (Stage 1):** [[Contracts/Stage 1/openapi|Stage 1 openapi.md]]
- **Peer (Stage 2):** [[Contracts/Stage 2/contracts_stage_2|contracts_stage_2.md]], [[Contracts/Stage 2/validation_requirements_stage_2|validation_requirements_stage_2.md]], [[Contracts/Stage 2/examples_stage_2|examples_stage_2.md]], [[Contracts/Stage 2/events_stage_2|events_stage_2.md]]
- **Downstream (Stage 3):** [[Contracts/Stage 3/openapi_stage_3|openapi_stage_3.md]]
- **Architecture & Design Docs:** [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]], [[Docs/database_schema|database_schema.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]]
- **Original Archive:** [[Original/Contracts/Stage 2/openapi_stage_2|Original Pre-Reconciliation Snapshot]]
