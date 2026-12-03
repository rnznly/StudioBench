# Database Schema — StudioBench

## 1. Storage & Auto-Setup Policy
- **Engine:** Embedded SQLite (`Microsoft.Data.Sqlite` + `Data/schema.sql`; no ORM)
- **Canonical Table Count:** Exact **8 tables** (`7` core operational tables + `SchemaMigrations`)
- **Maintainers (Unified `StudioBench` Repo):** `Reenznly` (`@rnznly`, Project Lead, Frontend & Backend), `Sam Hambunan` (`@SamHambunan`, Backend & SQLite Layer), `Efren Pongase` (`@tuboa2`, Backend, QA & Documentation)
- **File Location:** `%LocalAppData%\StudioBench\studio.db` (avoids read-only `C:\Program Files` UAC failures)
- **Initialization Contract:** `DatabaseInitializer.Initialize()` creates `%LocalAppData%\StudioBench\`, generates `studio.db` if absent, executes `Data/schema.sql` (`CREATE TABLE IF NOT EXISTS ...` and `CREATE [UNIQUE] INDEX IF NOT EXISTS ...`, plus idempotent `StudioProfile (Id = 1)` seed), and **keeps `PRAGMA user_version` strictly OUT of `Data/schema.sql`**. Inside a transaction, `DatabaseInitializer.Initialize()` reads `PRAGMA user_version;`:
  - If `user_version == 0`: sets `PRAGMA user_version = 1;` and inserts the baseline row into `SchemaMigrations` (`Version = 1`, `Name = '001_InitialSchema'`, `AppliedAt = UtcNow`, `Checksum = 64-hex SHA-256` of `Data/schema.sql`).
  - If `0 < user_version < currentAppVersion`: runs deterministic forward migrations sequentially after taking a pre-migration backup.
  - If `user_version > currentAppVersion`: fails fast with an incompatible-newer-schema error instead of overwriting user data.
- **Integrity:** `PRAGMA foreign_keys = ON;` is enforced on every opened connection. `Invoices` rows are **never hard-deleted** (unissued drafts are modified via `PUT /invoices/{invoiceId}` and issued invoices are cancelled via Stage 2 `Status = 'Void'`), allowing gap-free `INV-YYYY-NNN` generation inside `BEGIN IMMEDIATE` transactions without an extra sequence table.
- **Formatting & Strictly C# Decimal Money Policy:** `date` columns use ISO-8601 `YYYY-MM-DD`; `datetime` columns use UTC ISO-8601 timestamps; SQLite `NUMERIC` columns hold exact decimal/real literals, so **SQLite-side `SUM(...)`, `*`, `-`, `+`, or `=` arithmetic/comparisons on money columns are strictly forbidden** (prevents IEEE-754 binary float drift). All line totals (`Math.Round(quantity * unitPrice, 2, MidpointRounding.AwayFromZero)`), invoice totals, payment totals, remaining balances, and dashboard revenue aggregates MUST be read into C# `decimal` and summed/rounded strictly in C# (`MidpointRounding.AwayFromZero`).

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
        string CurrencySymbol
        string VoidReason
        date LastOverdueAlertDate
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
    PROJECTS |o--o{ INVOICES : linked_to
    INVOICES ||--o{ INVOICEITEMS : details
    INVOICES ||--o{ PAYMENTS : settled_by
```

## 3. Canonical SQLite DDL Constraints & Default Seed (`Data/schema.sql`, 8 Tables + 7 Indexes)

> [!IMPORTANT]
> `PRAGMA user_version` is deliberately kept **OUT** of `Data/schema.sql`. `DatabaseInitializer.Initialize()` reads and updates `PRAGMA user_version;` and inserts the baseline `SchemaMigrations` (`Version = 1, Name = '001_InitialSchema'`) row programmatically inside a transaction only when `user_version == 0`.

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
    CurrencySymbol      TEXT NOT NULL DEFAULT '₱' CHECK (length(trim(CurrencySymbol)) BETWEEN 1 AND 5)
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
    Id                   INTEGER PRIMARY KEY AUTOINCREMENT,
    ClientId             INTEGER NOT NULL REFERENCES Clients(Id) ON DELETE RESTRICT,
    ProjectId            INTEGER NULL REFERENCES Projects(Id) ON DELETE SET NULL,
    InvoiceNumber        TEXT NOT NULL,
    IssueDate            TEXT NOT NULL,
    DueDate              TEXT NOT NULL,
    Status               TEXT NOT NULL DEFAULT 'Draft' CHECK (Status IN ('Draft', 'Unpaid', 'Partial', 'Paid', 'Overdue', 'Void')),
    TotalAmount          NUMERIC NOT NULL DEFAULT 0 CHECK (TotalAmount >= 0),
    CurrencySymbol       TEXT NOT NULL DEFAULT '₱' CHECK (length(trim(CurrencySymbol)) BETWEEN 1 AND 5),
    VoidReason           TEXT NULL CHECK (VoidReason IS NULL OR length(VoidReason) <= 200),
    LastOverdueAlertDate TEXT NULL,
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
    AmountPaid    NUMERIC NOT NULL CHECK (AmountPaid > 0 AND AmountPaid <= 99999999999.99),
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

CREATE UNIQUE INDEX IF NOT EXISTS UX_Invoices_InvoiceNumber ON Invoices(InvoiceNumber);
CREATE INDEX IF NOT EXISTS IX_Projects_ClientId ON Projects(ClientId);
CREATE INDEX IF NOT EXISTS IX_Projects_Status_DueDate ON Projects(Status, DueDate);
CREATE INDEX IF NOT EXISTS IX_Deliverables_ProjectId ON Deliverables(ProjectId);
CREATE INDEX IF NOT EXISTS IX_Invoices_ClientId ON Invoices(ClientId);
CREATE INDEX IF NOT EXISTS IX_Invoices_Status_DueDate ON Invoices(Status, DueDate);
CREATE INDEX IF NOT EXISTS IX_Payments_InvoiceId ON Payments(InvoiceId);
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

## 5. Performance Indexes (Defined in `Data/schema.sql`)
- `UX_Invoices_InvoiceNumber` (`UNIQUE`) on `Invoices(InvoiceNumber)` — explicitly named unique index (replaces inline `UNIQUE` on `Invoices.InvoiceNumber`)
- `IX_Projects_ClientId` on `Projects(ClientId)`
- `IX_Projects_Status_DueDate` on `Projects(Status, DueDate)`
- `IX_Deliverables_ProjectId` on `Deliverables(ProjectId)`
- `IX_Invoices_ClientId` on `Invoices(ClientId)`
- `IX_Invoices_Status_DueDate` on `Invoices(Status, DueDate)`
- `IX_Payments_InvoiceId` on `Payments(InvoiceId)`

## 6. Backup, Restore & Schema Evolution
- **Backup (`ExportBackup` -> `ExportResult`):**
  - Rejects `destinationPath` if its canonicalized path resolves to the active `studio.db` (or any live companion `-wal`/`-shm` file) to prevent self-overwrite corruption.
  - Performs an online SQLite copy via `SqliteConnection.BackupDatabase(...)` into a temporary staging path first, then moves/replaces atomically into `destinationPath` and returns `ExportResult` (`outputPath`, `bytesWritten`, `rowCount: null`).
- **Restore Safety Gate (`RestoreDatabase` -> `RestoreResult`):**
  1. Validates source file extension against ECMA-262 case-insensitive pattern `\.(?:[dD][bB]|[sS][qQ][lL][iI][tT][eE])$` and readability, then copies the candidate file to an isolated temp staging file before opening it in SQLite.
  2. Executes `PRAGMA integrity_check;` (must return `'ok'`) AND `PRAGMA foreign_keys = ON; PRAGMA foreign_key_check;` (must return `0` rows).
  3. Verifies all **8 canonical tables** (`StudioProfile`, `Clients`, `Projects`, `Deliverables`, `Invoices`, `InvoiceItems`, `Payments`, `SchemaMigrations`) exist in `sqlite_master` (`tableCount: 8`), verifies expected columns via `PRAGMA table_info(<table>)` (including `StudioProfile (Id = 1)` presence and `Invoices.CurrencySymbol` / `Invoices.LastOverdueAlertDate` on v1+ schemas), verifies `SchemaMigrations` integrity (`Version >= 1`, `'001_InitialSchema'`, 64-hex `Checksum`), and validates cross-table link consistency (`Invoices.ClientId == Projects.ClientId` for all rows where `Invoices.ProjectId IS NOT NULL`).
  4. Validates `PRAGMA user_version;`: rejects uninitialized/corrupt (`<= 0`) or newer unsupported schemas (`> currentAppVersion`) with `ERR_INVALID_BACKUP_FILE`; if `0 < user_version < currentAppVersion`, runs deterministic forward migrations on the temp staging database before swapping.
  5. **Atomic Swap & `.bak` Rollback:** Acquires the single-writer synchronization mutex, disposes active application connections, calls `SqliteConnection.ClearAllPools()`, renames the existing `studio.db` to a timestamped `.bak` rollback copy, moves the validated staging database into `%LocalAppData%\StudioBench\studio.db`, re-runs `DatabaseInitializer.Initialize()` and `IInvoiceService.RefreshOverdueStatuses()`, and **automatically restores the `.bak` file if post-swap verification fails**.
- **Schema Evolution (`PRAGMA user_version;` & `SchemaMigrations`):** `DatabaseInitializer.Initialize()` executes `Data/schema.sql` inside an explicit transaction check without running `PRAGMA user_version` in the SQL script itself. Only when `PRAGMA user_version == 0` does `Initialize()` set `PRAGMA user_version = 1;` and insert `SchemaMigrations (Version = 1, Name = '001_InitialSchema', AppliedAt, Checksum = 64-hex SHA-256)`. Future v1.1+ updates execute deterministic forward migrations inside transactions after creating a pre-migration backup. Note that SQLite's integer `PRAGMA user_version` (`schemaVersion` in `SystemHealth` / `AppVersionInfo`) is distinct from `DomainEventEnvelope.schemaVersion` string (`"1.0"`–`"4.0"`).

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Core Documentation:** [[offline_freelancer_workspace_proposal|Project Proposal]] · [[Docs/trd|TRD]] · [[Docs/backend_architecture|Backend Architecture]] · [[Docs/delivery_integration_contracts|Delivery & Integration Contracts]]
- **Contracts:** [[Contracts/Stage 1/validation_requirements|Stage 1 Validation Requirements]] · [[Contracts/Stage 2/validation_requirements_stage_2|Stage 2 Validation Requirements]] · [[Contracts/Stage 4/validation_requirements_stage_4|Stage 4 Validation Requirements]] · [[Contracts/Stage 4/boundary_tests_stage_4|Stage 4 Boundary Tests]]
- **Original Archive:** [[Original/Docs/database_schema|Original Pre-Reconciliation Snapshot]]
