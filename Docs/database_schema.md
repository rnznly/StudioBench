# Database Schema — StudioBench

## 1. Storage & Auto-Setup Policy
- **Engine:** Embedded SQLite (`Microsoft.Data.Sqlite` + `Data/schema.sql`; no ORM)
- **File Location:** `%LocalAppData%\StudioBench\studio.db` (avoids read-only `C:\Program Files` UAC failures)
- **Initialization:** `DatabaseInitializer.Initialize()` creates the directory, generates `studio.db`, executes `Data/schema.sql`, initializes `SchemaMigrations` (`PRAGMA user_version;`), and seeds `StudioProfile (Id = 1)` automatically on first launch.
- **Integrity:** `PRAGMA foreign_keys = ON;` is enforced on every opened connection.
- **Formatting & Precision:** `date` columns use ISO-8601 `YYYY-MM-DD`; `datetime` columns use UTC ISO-8601 timestamps; monetary columns are computed in C# `decimal` rounded to 2 decimal places (`MidpointRounding.AwayFromZero`).

## 2. Entity Relationship Diagram (ERD)

```mermaid
erDiagram
    STUDIOPROFILE {
        int Id PK
        string StudioName
        string OwnerName
        string Email
        string Phone
        string LogoPath
        string PaymentInstructions
        string CurrencySymbol
    }
    CLIENTS {
        int Id PK
        string FullName
        string CompanyName
        string Email
        string Phone
        string Notes
        bool IsArchived
        datetime CreatedAt
    }
    PROJECTS {
        int Id PK
        int ClientId FK
        string Title
        string Category
        string Status
        decimal AgreedRate
        int RevisionsUsed
        int MaxRevisions
        date DueDate
        datetime CreatedAt
    }
    DELIVERABLES {
        int Id PK
        int ProjectId FK
        string Title
        bool IsCompleted
    }
    INVOICES {
        int Id PK
        int ClientId FK
        int ProjectId FK
        string InvoiceNumber
        date IssueDate
        date DueDate
        string Status
        decimal TotalAmount
        string VoidReason
    }
    INVOICEITEMS {
        int Id PK
        int InvoiceId FK
        string Description
        int Quantity
        decimal UnitPrice
    }
    PAYMENTS {
        int Id PK
        int InvoiceId FK
        decimal AmountPaid
        date PaymentDate
        string PaymentMethod
        string ReferenceNo
    }
    SCHEMAMIGRATIONS {
        int Version PK
        string Name
        datetime AppliedAt
        string Checksum
    }

    CLIENTS ||--o{ PROJECTS : commissions
    PROJECTS ||--o{ DELIVERABLES : contains
    CLIENTS ||--o{ INVOICES : billed_to
    PROJECTS ||--o{ INVOICES : linked_to
    INVOICES ||--o{ INVOICEITEMS : details
    INVOICES ||--o{ PAYMENTS : settled_by
```

## 3. Canonical SQLite DDL Constraints & Default Seed

```sql
PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS StudioProfile (
    Id                  INTEGER PRIMARY KEY CHECK (Id = 1),
    StudioName          TEXT NOT NULL DEFAULT 'My Creative Studio',
    OwnerName           TEXT NOT NULL DEFAULT '',
    Email               TEXT NOT NULL DEFAULT '',
    Phone               TEXT NOT NULL DEFAULT '',
    LogoPath            TEXT NOT NULL DEFAULT '',
    PaymentInstructions TEXT NOT NULL DEFAULT '',
    CurrencySymbol      TEXT NOT NULL DEFAULT '₱'
);

INSERT OR IGNORE INTO StudioProfile (
    Id, StudioName, OwnerName, Email, Phone, LogoPath, PaymentInstructions, CurrencySymbol
) VALUES (
    1, 'My Creative Studio', '', '', '', '', '', '₱'
);

CREATE TABLE IF NOT EXISTS Clients (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    FullName    TEXT NOT NULL CHECK (length(trim(FullName)) > 0),
    CompanyName TEXT NOT NULL DEFAULT '',
    Email       TEXT NOT NULL DEFAULT '',
    Phone       TEXT NOT NULL DEFAULT '',
    Notes       TEXT NOT NULL DEFAULT '',
    IsArchived  INTEGER NOT NULL DEFAULT 0 CHECK (IsArchived IN (0, 1)),
    CreatedAt   TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Projects (
    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
    ClientId      INTEGER NOT NULL REFERENCES Clients(Id) ON DELETE RESTRICT,
    Title         TEXT NOT NULL CHECK (length(trim(Title)) > 0),
    Category      TEXT NOT NULL DEFAULT '',
    Status        TEXT NOT NULL DEFAULT 'Lead' CHECK (Status IN ('Lead', 'InProgress', 'ForReview', 'Completed', 'Archived')),
    AgreedRate    NUMERIC NOT NULL DEFAULT 0 CHECK (AgreedRate >= 0 AND AgreedRate <= 9999999.99),
    RevisionsUsed INTEGER NOT NULL DEFAULT 0 CHECK (RevisionsUsed >= 0),
    MaxRevisions  INTEGER NOT NULL DEFAULT 3 CHECK (MaxRevisions >= 0 AND MaxRevisions <= 99),
    DueDate       TEXT NULL,
    CreatedAt     TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Deliverables (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    ProjectId   INTEGER NOT NULL REFERENCES Projects(Id) ON DELETE CASCADE,
    Title       TEXT NOT NULL CHECK (length(trim(Title)) > 0),
    IsCompleted INTEGER NOT NULL DEFAULT 0 CHECK (IsCompleted IN (0, 1))
);

CREATE TABLE IF NOT EXISTS Invoices (
    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
    ClientId      INTEGER NOT NULL REFERENCES Clients(Id) ON DELETE RESTRICT,
    ProjectId     INTEGER NULL REFERENCES Projects(Id) ON DELETE SET NULL,
    InvoiceNumber TEXT NOT NULL UNIQUE,
    IssueDate     TEXT NOT NULL,
    DueDate       TEXT NOT NULL,
    Status        TEXT NOT NULL DEFAULT 'Draft' CHECK (Status IN ('Draft', 'Unpaid', 'Partial', 'Paid', 'Overdue', 'Void')),
    TotalAmount   NUMERIC NOT NULL DEFAULT 0 CHECK (TotalAmount >= 0),
    VoidReason    TEXT NULL CHECK (VoidReason IS NULL OR length(VoidReason) <= 200),
    CHECK (DueDate >= IssueDate)
);

CREATE TABLE IF NOT EXISTS InvoiceItems (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    InvoiceId   INTEGER NOT NULL REFERENCES Invoices(Id) ON DELETE CASCADE,
    Description TEXT NOT NULL CHECK (length(trim(Description)) > 0),
    Quantity    INTEGER NOT NULL CHECK (Quantity >= 1 AND Quantity <= 9999),
    UnitPrice   NUMERIC NOT NULL CHECK (UnitPrice >= 0 AND UnitPrice <= 9999999.99)
);

CREATE TABLE IF NOT EXISTS Payments (
    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
    InvoiceId     INTEGER NOT NULL REFERENCES Invoices(Id) ON DELETE RESTRICT,
    AmountPaid    NUMERIC NOT NULL CHECK (AmountPaid > 0),
    PaymentDate   TEXT NOT NULL,
    PaymentMethod TEXT NOT NULL CHECK (PaymentMethod IN ('Cash', 'BankTransfer', 'EWallet', 'Check', 'Other')),
    ReferenceNo   TEXT NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS SchemaMigrations (
    Version   INTEGER PRIMARY KEY,
    Name      TEXT NOT NULL,
    AppliedAt TEXT NOT NULL,
    Checksum  TEXT NOT NULL
);
```

## 4. Referential Integrity & Delete Rules

| Parent Table | Child Table | Foreign Key Rule | Rationale |
| :--- | :--- | :--- | :--- |
| `Clients` | `Projects` | `ON DELETE RESTRICT` | Prevents orphaning projects; use `IsArchived = 1` instead |
| `Clients` | `Invoices` | `ON DELETE RESTRICT` | Preserves financial audit trail |
| `Projects` | `Deliverables` | `ON DELETE CASCADE` | Removing a draft project cleans up its checklist items |
| `Projects` | `Invoices` | `ON DELETE SET NULL` | Keeps invoice record intact if project link is removed |
| `Invoices` | `InvoiceItems` | `ON DELETE CASCADE` | Line items belong exclusively to their invoice |
| `Invoices` | `Payments` | `ON DELETE RESTRICT` | Protects recorded payment history; unpaid invoices use `Status = 'Void'` |

## 5. Performance Indexes
- `UX_Invoices_InvoiceNumber` (`UNIQUE`) on `Invoices(InvoiceNumber)`
- `IX_Projects_ClientId` on `Projects(ClientId)`
- `IX_Projects_Status_DueDate` on `Projects(Status, DueDate)`
- `IX_Deliverables_ProjectId` on `Deliverables(ProjectId)`
- `IX_Invoices_ClientId` on `Invoices(ClientId)`
- `IX_Invoices_Status_DueDate` on `Invoices(Status, DueDate)`
- `IX_Payments_InvoiceId` on `Payments(InvoiceId)`

## 6. Backup, Restore & Schema Evolution
- **Backup:** Online SQLite backup via `SqliteConnection.BackupDatabase(...)` ensures zero file-lock corruption.
- **Restore Safety Gate:**
  1. Validates target file extension (`.db` / `.sqlite`, case-insensitive) and readability.
  2. Executes `PRAGMA integrity_check;` on the candidate database (must return `ok`).
  3. Verifies all **7 core data tables** (`StudioProfile`, `Clients`, `Projects`, `Deliverables`, `Invoices`, `InvoiceItems`, `Payments`) exist in `sqlite_master` and validates `PRAGMA user_version` / `SchemaMigrations` compatibility (rejecting backups from newer unsupported schema versions).
  4. **Active Connection Disposal:** Closes/disposes all active application `SqliteConnection` instances and calls `SqliteConnection.ClearAllPools()` before swapping `studio.db` atomically (preserving a rollback backup if file replacement fails), then re-runs `DatabaseInitializer.Initialize()` and `RefreshOverdueStatuses()`.
- **Schema Evolution (`PRAGMA user_version;` & `SchemaMigrations`):** Track integer database schema version via `PRAGMA user_version;` alongside `SchemaMigrations` (`Version` PK, `Name`, `AppliedAt`, `Checksum`) so v1.1+ updates execute deterministic forward migrations inside transactions after creating a pre-migration backup. Note that SQLite's integer `PRAGMA user_version` (`schemaVersion` in `SystemHealth` / `AppVersionInfo`) is distinct from `DomainEventEnvelope.schemaVersion` string (`"1.0"`–`"4.0"`).

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Core Documentation:** [[offline_freelancer_workspace_proposal|Project Proposal]] · [[Docs/trd|TRD]] · [[Docs/backend_architecture|Backend Architecture]] · [[Docs/delivery_integration_contracts|Delivery & Integration Contracts]]
- **Contracts:** [[Contracts/Stage 1/validation_requirements|Stage 1 Validation Requirements]] · [[Contracts/Stage 2/validation_requirements_stage_2|Stage 2 Validation Requirements]] · [[Contracts/Stage 4/validation_requirements_stage_4|Stage 4 Validation Requirements]] · [[Contracts/Stage 4/boundary_tests_stage_4|Stage 4 Boundary Tests]]
- **Original Archive:** [[Original/Docs/database_schema|Original Pre-Reconciliation Snapshot]]
