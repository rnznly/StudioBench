# OpenAPI 3.0.3 Service Contract — Stage 1 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| ----- | ----- |
| **Document ID** | `STAGE1-OPENAPI` |
| **Contract Version** | `1.0.3-stage1` |
| **Working Project** | `StudioBench` |
| **Total Operations** | 24 Operations across 18 Paths and 5 Modules |
| **Status** | Ready for Sign-Off (Pending Gate A & Gate B) |

## OpenAPI-to-C# WinForms Mapping

Because `StudioBench` is a 100% offline Windows Forms (.NET 8) application backed by local SQLite (`%LocalAppData%\StudioBench\studio.db` via raw `Microsoft.Data.Sqlite` + `Data/schema.sql` + programmatic `PRAGMA user_version;`), each OpenAPI path maps 1-to-1 to a local C# `IService` method rather than a remote HTTP endpoint. Invoice PDF branding follows [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]. This document is mirrored 1-to-1 by `openapi.yaml`.

| OpenAPI Tag | C# Service Interface | Backing SQLite Repository (`Microsoft.Data.Sqlite`) |
| ----- | ----- | ----- |
| `Dashboard` | `IDashboardService` | `DashboardRepository` |
| `Studio` | `IStudioService` | `StudioProfileRepository` |
| `Clients` | `IClientService` (includes `UnarchiveClient`) | `ClientRepository` |
| `Projects` | `IProjectService` | `ProjectRepository`, `DeliverableRepository` |
| `Invoices` | `IInvoiceService` (includes `UpdateDraftInvoice` & internal `RefreshOverdueStatuses()`), `IPdfExportService` | `InvoiceRepository`, `PaymentRepository` |

## Canonical OpenAPI 3.0.3 Specification

```yaml
openapi: 3.0.3
info:
  title: StudioBench — Offline Freelancer & Creative Studio Workspace Service Contract
  version: 1.0.3-stage1
  description: >
    Canonical Stage 1 contract for StudioBench local C# .NET 8 WinForms services
    and Microsoft.Data.Sqlite repositories (Data/schema.sql 8 tables + 7 indexes +
    programmatic PRAGMA user_version). Paths map 1-to-1 to C# IService methods.
    PDF branding follows Docs/CodeAnastasyaMinimal.md.
paths:
  /dashboard/summary:
    get:
      tags: [Dashboard]
      operationId: getDashboardSummary
      summary: Retrieve KPI totals, upcoming deadlines (7 local days), and overdue invoices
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

  /studio/backup:
    post:
      tags: [Studio]
      operationId: exportDatabaseBackup
      summary: Export a safe copy of the local SQLite database file
      description: >
        Rejects destination paths resolving to active studio.db (or live -wal/-shm files),
        copies via SqliteConnection.BackupDatabase to a temp staging file, and swaps atomically.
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

  /projects/{projectId}:
    put:
      tags: [Projects]
      operationId: updateProject
      summary: Update project metadata (title, category, rate, maxRevisions, dueDate, status)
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

  /projects/{projectId}/status:
    patch:
      tags: [Projects]
      operationId: updateProjectStatus
      summary: Transition a project status per the allowed lifecycle matrix and emit project.status.changed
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

  /projects/{projectId}/revisions:
    post:
      tags: [Projects]
      operationId: logProjectRevision
      summary: Increment revisionsUsed and emit project.revision.limit_exceeded if post-increment revisionsUsed > maxRevisions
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

  /deliverables/{deliverableId}:
    patch:
      tags: [Projects]
      operationId: toggleDeliverable
      summary: Toggle a deliverable completion state and emit project.deliverable.toggled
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
            enum: [Draft, Unpaid, Partial, Paid, Overdue]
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
      summary: Create a new invoice with line items (minItems 1 for Draft and Unpaid)
      description: >
        Reject a computed invoice total above 99999999999.99 with 422 ERR_VALIDATION_FAILED (items, RANGE) before allocating a number or modifying any rows. An archived client returns 409 ERR_INVALID_STATE_TRANSITION.
        Enforces Client.isArchived == false (422 ERR_VALIDATION_FAILED if archived) and generates
        the gap-free annual INV-YYYY-NNN number inside a BEGIN IMMEDIATE SQLite transaction.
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

  /invoices/{invoiceId}:
    put:
      tags: [Invoices]
      operationId: updateDraftInvoice
      summary: Replace draft invoice metadata and line items (Draft status only & Client.isArchived == false)
      description: >
        Reject a computed invoice total above 99999999999.99 with 422 ERR_VALIDATION_FAILED (items, RANGE) before allocating a number or modifying any rows. An archived client returns 409 ERR_INVALID_STATE_TRANSITION.
        Edits an existing Draft invoice cleanly (preserving its assigned INV-YYYY-NNN number since
        Invoices rows are never hard-deleted). Emits invoice.record.updated, followed by
        invoice.status.issued if submitted with status = Unpaid.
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

  /invoices/{invoiceId}/issue:
    post:
      tags: [Invoices]
      operationId: issueInvoice
      summary: Transition a Draft invoice to Unpaid (or Overdue if today > dueDate), requiring totalAmount > 0.00, and emit invoice.status.issued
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

  /invoices/{invoiceId}/export-pdf:
    post:
      tags: [Invoices]
      operationId: exportInvoicePdf
      summary: Render a branded A4 PDF invoice (per Docs/CodeAnastasyaMinimal.md) via QuestPDF to a local file path
      description: >
        Write to a unique temporary file in the destination directory. Flush and close it, then atomically replace or create the destination. Return success and publish the event only after placement. A failure or cancellation preserves any existing file and removes the temporary file.
        Rejects Draft invoices with 409 ConflictError (ERR_INVALID_STATE_TRANSITION)
        and zero-total invoices with 422 ValidationError (ERR_INVOICE_EMPTY).
        If StudioProfile.logoPath points to a missing or unreadable image at render time,
        QuestPDF gracefully falls back to a text-only studio header.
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
                  minLength: 1
                  pattern: '\.(?:[pP][dD][fF])$'
                  description: Non-empty local output file path (.pdf) for the exported PDF.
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

components:
  schemas:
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
              description: Count of linked Projects with Status IN ('InProgress', 'ForReview').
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
        items:
          type: array
          minItems: 1
          items:
            $ref: '#/components/schemas/InvoiceItemInput'

    Invoice:
      type: object
      required: [id, invoiceNumber, clientId, issueDate, dueDate, status, totalAmount, currencySymbol, amountPaid, remainingBalance, isOverdue, items]
      properties:
        id: { type: integer }
        invoiceNumber:
          type: string
          pattern: '^INV-\d{4}-\d{3,}$'
          description: Auto-generated sequential annual identifier (INV-YYYY-NNN) inside BEGIN IMMEDIATE; resets to 001 per calendar year without reusing gaps (Invoices are never hard-deleted).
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
          description: Sum of remainingBalance computed strictly in C# decimal across Unpaid, Partial, and Overdue invoices (excluding Draft and Paid).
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
            - ERR_ENTITY_IN_USE # [Reserved — SQLite ON DELETE RESTRICT safety guard; entity lifecycle uses archiveClient/voidInvoice]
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
- **Peer Stage 1:** [[Contracts/Stage 1/validation_requirements|validation_requirements.md]], [[Contracts/Stage 1/examples|examples.md]], [[Contracts/Stage 1/contracts_stage_1|contracts_stage_1.md]], [[Contracts/Stage 1/events|events.md]]
- **Upstream Docs:** [[Docs/trd|trd.md]], [[Docs/backend_architecture|backend_architecture.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Downstream Stage 2:** [[Contracts/Stage 2/openapi_stage_2|openapi_stage_2.md]]
- **Original Archive:** [[Original/Contracts/Stage 1/openapi|Original Pre-Reconciliation Snapshot]]
