# Architecture, Data Model & State Diagrams — StudioBench

> **Document Role:** Phase 3 Architecture & Behavior Visualizations (`Docs/03-Diagrams/Architecture_and_State_Diagrams.md`)  
> **Grounded In:** `src/StudioBench/` (`Data/schema.sql`, `Services/`, `Forms/`) · [[Contracts/Stage 2/contracts_stage_2|Stage 2 Contracts]] · [[Docs/database_schema|Database Schema]]

---

## 1. Layered Offline Desktop Architecture

StudioBench isolates UI views from persistence through service interfaces (`ServiceResult<T>`), deterministic validation/sanitization (`InputSanitizer`, `P2BValidators`, `ProjectValidators`, `InvoiceValidators`), and `InMemoryEventBus` broadcasts (`25` `DomainEventTypes`).

```mermaid
flowchart TD
    UI["WinForms Shell & Views (MainShellForm + 5 Views + Modals)"]
    THEME["UI Theme & Typography (ThemeManager, CodeAnastasyaPalette, TypographyRegistry)"]
    BUS["InMemoryEventBus (IEventBus — 25 DomainEventTypes FIFO)"]
    SVC["Application Services (Studio, Client, Project, Invoice, Dashboard, PdfExport, Health, Bootstrap)"]
    VAL["Validators & Monetary Rounding (MidpointRounding.AwayFromZero)"]
    REPO["SQLite Repositories + SqliteConnectionFactory (BEGIN IMMEDIATE, busy_timeout=5000)"]
    GUARD["DatabaseInitializer & RestoreRecoveryGuard"]
    DB["Local SQLite Database (%LocalAppData%\\StudioBench\\studio.db — 8 Tables, 7 Indexes)"]
    PREFS["Theme Prefs & Assets (ui-prefs.json, assets/, app.log)"]
    PDF["QuestPDF A4 Engine (InvoicePdfDocument + Bundled .ttf Fonts)"]

    UI -->|"User Commands & Queries"| SVC
    UI <-->|"ThemeChanged & IThemeableView"| THEME
    BUS -->|"UI Cross-View Refresh"| UI
    SVC -->|"Validate Inputs"| VAL
    SVC -->|"Publish Events"| BUS
    SVC -->|"Persist & Query"| REPO
    SVC -->|"Render Issued Snapshot"| PDF
    GUARD -->|"Pre-Init Recover & Schema Apply"| DB
    REPO -->|"PRAGMA foreign_keys=ON"| DB
    THEME -->|"Load/Save Theme"| PREFS
    UI -->|"Copy Logo Asset"| PREFS
```

---

## 2. Database Entity Relationship Diagram (8 SQLite Tables)

Directly matching `src/StudioBench/Data/schema.sql` (`7` core domain tables + `SchemaMigrations`, `7` custom indexes, monetary values stored as `INTEGER` minor-unit cents):

```mermaid
erDiagram
    STUDIOPROFILE {
        int Id PK "CHECK (Id = 1)"
        text StudioName
        text OwnerName
        text Email
        text Phone
        text LogoPath
        text PaymentInstructions
        int CurrencyLocked "0 or 1"
        text CurrencySymbol "Default PHP peso"
    }

    CLIENTS {
        int Id PK
        text FullName
        text CompanyName
        text Email
        text Phone
        text Notes
        int IsArchived "0 or 1"
        text CreatedAt
    }

    PROJECTS {
        int Id PK
        int ClientId FK "ON DELETE RESTRICT"
        text Title
        text Category
        text Status "Lead | InProgress | ForReview | Completed | Archived"
        int AgreedRate "INTEGER cents"
        int RevisionsUsed
        int MaxRevisions "Default 3"
        text DueDate
        text CreatedAt
    }

    DELIVERABLES {
        int Id PK
        int ProjectId FK "ON DELETE CASCADE"
        text Title
        int IsCompleted "0 or 1"
    }

    INVOICES {
        int Id PK
        int ClientId FK "ON DELETE RESTRICT"
        int ProjectId FK "Nullable, ON DELETE SET NULL"
        text InvoiceNumber UK "UX_Invoices_InvoiceNumber"
        text IssueDate
        text DueDate "DueDate >= IssueDate"
        text Status "Draft | Unpaid | Partial | Paid | Overdue | Void"
        int TotalAmount "INTEGER cents"
        text CurrencySymbol
        text IssuedPresentationJson "Immutable once non-null"
        text VoidReason
        text LastOverdueAlertDate
    }

    INVOICEITEMS {
        int Id PK
        int InvoiceId FK "ON DELETE CASCADE"
        text Description
        int Quantity
        int UnitPrice "INTEGER cents"
    }

    PAYMENTS {
        int Id PK
        int InvoiceId FK "ON DELETE RESTRICT"
        int AmountPaid "INTEGER cents"
        text PaymentDate
        text PaymentMethod "Cash | BankTransfer | EWallet | Check | Other"
        text ReferenceNo
    }

    SCHEMAMIGRATIONS {
        int Version PK
        text Name "001_InitialSchema"
        text AppliedAt
        text Checksum
    }

    CLIENTS ||--o{ PROJECTS : "has"
    CLIENTS ||--o{ INVOICES : "billed to"
    PROJECTS ||--o{ DELIVERABLES : "tracks"
    PROJECTS |o--o{ INVOICES : "optionally linked"
    INVOICES ||--|{ INVOICEITEMS : "contains"
    INVOICES ||--o{ PAYMENTS : "settles"
```

---

## 3. Domain State Machines

### 3.1 Project Lifecycle Transition Matrix (`IProjectService`)

```mermaid
stateDiagram-v2
    [*] --> Lead : CreateProject (default)
    Lead --> InProgress : Start work
    Lead --> Archived : Archive lead
    InProgress --> ForReview : Submit review
    InProgress --> Completed : Finish directly
    InProgress --> Archived : Pause/archive
    ForReview --> InProgress : Revision requested
    ForReview --> Completed : Client approved
    ForReview --> Archived : Archive project
    Completed --> InProgress : Reopen work
    Completed --> Archived : Archive completed
    Archived --> Lead : Restore to Lead
    Archived --> InProgress : Resume active
```

> **Note:** Self-transitions and unlisted jumps return `409 ERR_INVALID_STATE_TRANSITION`. `LogRevision` succeeds regardless of `MaxRevisions` and emits `project.revision.limit_exceeded` whenever post-increment `RevisionsUsed > MaxRevisions`.

### 3.2 Invoice Lifecycle & Overdue Evaluation (`IInvoiceService`)

```mermaid
stateDiagram-v2
    [*] --> Draft : CreateInvoice (Draft)
    [*] --> Unpaid : CreateInvoice (Unpaid, today <= dueDate)
    [*] --> Overdue : CreateInvoice (Unpaid, today > dueDate)

    Draft --> Draft : UpdateDraftInvoice (PUT)
    Draft --> Unpaid : IssueInvoice (today <= dueDate)
    Draft --> Overdue : IssueInvoice (today > dueDate)
    Draft --> Void : VoidInvoice (AmountPaid == 0)

    Unpaid --> Overdue : RefreshOverdueStatuses (today > dueDate)
    Unpaid --> Partial : RecordPayment (0 < paid < total)
    Unpaid --> Paid : RecordPayment (paid == total)
    Unpaid --> Void : VoidInvoice (AmountPaid == 0)

    Overdue --> Partial : RecordPayment (0 < paid < total, IsOverdue = today > dueDate)
    Overdue --> Paid : RecordPayment (paid == total)
    Overdue --> Void : VoidInvoice (AmountPaid == 0)

    Partial --> Paid : RecordPayment (remaining == 0)
```

> **Key Rule:** Past-due `Partial` invoices preserve `Status = Partial` while reporting computed `IsOverdue = true`. Only `Draft`, `Unpaid`, or `Overdue` invoices with `AmountPaid == 0.00` can transition to `Void`; `Void` and `Draft` invoices are excluded from all Dashboard and `ClientFinancialSummary` metrics.

---

## 4. Staged Backup, Atomic Restore & Startup Recovery Sequence

```mermaid
sequenceDiagram
    participant U as SettingsView / User
    participant SS as StudioService
    participant DB as studio.db / Temp Staging
    participant RG as RestoreRecoveryGuard
    participant BUS as InMemoryEventBus
    participant SHELL as MainShellForm (All 5 Views)

    U->>SS: RestoreDatabaseBackup(sourceBackupPath)
    SS->>SS: Validate .db/.sqlite extension & non-live path (422)
    SS->>DB: Copy candidate to same-volume temp file
    SS->>DB: Run PRAGMA integrity_check, foreign_key_check & DDL checks
    alt Pre-swap validation fails
        SS-->>U: Return 422 ERR_INVALID_BACKUP_FILE (live DB untouched)
    else Pre-swap validation passes
        SS->>DB: Write .restore-in-progress.json marker + rollback copy
        SS->>DB: File.Replace(stagedTemp, studio.db, rollbackCopy)
        SS->>DB: Post-swap health verify (user_version, tables)
        alt Process crashed mid-swap before completion marker
            Note over RG,DB: Next startup calls DatabaseInitializer.Initialize()
            RG->>DB: Restore rollback copy over studio.db, clean WAL/SHM & marker
        end
        SS->>BUS: Publish studio.database.restored
        BUS->>SHELL: Reload sidebar + Dashboard, Clients, Projects, Invoices, Settings
        SS-->>U: Return Healthy SystemHealth
    end
```

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Specs & Contracts:** [[Docs/01-SRS/SRS|SRS]] · [[Docs/database_schema|Database Schema]] · [[Contracts/Stage 2/events_stage_2|Stage 2 Events]]
- **Companion Docs:** [[Docs/02-Persona-and-Problem/Persona_and_Problem_Statement|Persona & Problem Statement]] · [[Docs/04-Wireframes/UI_and_Print_Wireframes|UI & Print Wireframes]] · [[Docs/testing-and-qa-stage-2|Stage 2 Testing & QA Report]]
