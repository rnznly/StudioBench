# OpenAPI 3.0.3 Service Contract — Stage 1 (Finalized)

| Field | Value | 
| ----- | ----- | 
| **Document ID** | `STAGE1-OPENAPI` | 
| **Contract Version** | `1.0.2-stage1` | 
| **Total Operations** | 22 Operations across 5 Modules | 
| **Status** | Finalized | 

## OpenAPI-to-C# WinForms Mapping

Because `[ProjectName]` is a 100% offline Windows Forms application backed by local SQLite, each OpenAPI path maps 1-to-1 to a local C# `IService` method rather than a remote HTTP endpoint.

| OpenAPI Tag | C# Service Interface | Backing SQLite Repository | 
| ----- | ----- | ----- | 
| `Dashboard` | `IDashboardService` | `DashboardRepository` | 
| `Studio` | `IStudioService` | `StudioProfileRepository` | 
| `Clients` | `IClientService` | `ClientRepository` | 
| `Projects` | `IProjectService` | `ProjectRepository`, `DeliverableRepository` | 
| `Invoices` | `IInvoiceService`, `IPdfExportService` | `InvoiceRepository`, `PaymentRepository` | 

## Canonical OpenAPI 3.0.3 Specification

```
openapi: 3.0.3
info:
  title: Offline Freelancer & Creative Studio Workspace Service Contract
  version: 1.0.2-stage1
  description: >
    Canonical Stage 1 contract for local C# WinForms services and SQLite repositories.
    Paths map 1-to-1 to C# IService methods.
paths:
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
      responses:
        '200':
          description: Backup completed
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
        '422':
          $ref: '#/components/responses/ValidationError'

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
      summary: Create a new invoice with line items (minItems 1 for Draft and Unpaid)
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

  /invoices/{invoiceId}/issue:
    post:
      tags: [Invoices]
      operationId: issueInvoice
      summary: Transition a Draft invoice to Unpaid (requires totalAmount > 0.00) and emit invoice.status.issued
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
        '404':
          $ref: '#/components/responses/NotFoundError'
        '422':
          $ref: '#/components/responses/ValidationError'
        '500':
          $ref: '#/components/responses/StorageError'

components:
  schemas:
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
          enum: [Draft, Unpaid, Partial, Paid, Overdue]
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
          description: Active projects due within the next 7 days.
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

```


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 1/openapi|Updated Version]].