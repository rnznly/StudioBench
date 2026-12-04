# Database Schema — StudioBench

## 1. Storage & Auto-Setup Policy
- **Engine:** Embedded SQLite (`Microsoft.Data.Sqlite` + `Data/schema.sql`; no ORM)
- **Canonical Table Count:** Exact **8 tables** (`7` core operational tables + `SchemaMigrations`)
- **Maintainers (Unified `StudioBench` Repo):** `Reenznly` (`@rnznly`, Project Lead, Frontend & Backend), `Sam Hambunan` (`@SamHambunan`, Backend & SQLite Layer), `Efren Pongase` (`@tuboa2`, Backend, QA & Documentation)
- **File Location:** `%LocalAppData%\StudioBench\studio.db` (avoids read-only `C:\Program Files` UAC failures)
- **Initialization order.** Acquire the process-wide workspace lock and finish any pending restore recovery before opening the live database. Inspect `PRAGMA user_version` and the schema before executing DDL or seed statements. Reject newer versions and unrecognized, nonempty version-zero files without writing. For a new or empty version-zero database, execute the reference DDL, insert `001_InitialSchema` with its SHA-256 digest, and set `user_version = 1` inside one transaction. On an existing supported version, verify the version-specific layout. Back up before applying each required forward migration. A current database needs no bootstrap DDL.
- **Integrity:** `PRAGMA foreign_keys = ON;` is enforced on every opened connection. `Invoices` rows are **never hard-deleted** (unissued drafts are modified via `PUT /invoices/{invoiceId}` and issued invoices are cancelled via Stage 2 `Status = 'Void'`), allowing gap-free `INV-YYYY-NNN` generation inside `BEGIN IMMEDIATE` transactions without an extra sequence table.
- **Money and invoice limits.** SQLite stores `AgreedRate`, `UnitPrice`, `TotalAmount` and `AmountPaid` as integer cents. API and C# amounts use decimal major units. Reject sub-cent input before conversion, bind a checked `Int64` number of cents and read with `GetInt64` divided by `100m`. Sum and round each invoice in C# decimal. Reject a total above `99,999,999,999.99` on create or draft update with `422 ERR_VALIDATION_FAILED` (`items`, `RANGE`). This same ceiling makes every accepted balance payable in one transaction. Compare, validate and write inside the same `BEGIN IMMEDIATE` transaction.
- **Historical invoices.** The workspace currency symbol becomes fixed on insertion of the first project or invoice (`StudioProfile.CurrencyLocked` and `Invoices.IssuedPresentationJson` remain SQLite persistence-internal columns governed by database triggers rather than serialized API DTO properties). A profile update that changes `CurrencySymbol` thereafter returns `409 ERR_INVALID_STATE_TRANSITION`. Enforce the check in the same write transaction as the change. Persist `IssuedPresentationJson` in the issuance transaction on every path into an issued status, including creation as Unpaid and issue through draft update. Capture a versioned JSON object with studio and billed-client names and contacts, project label, payment instructions and logo bytes encoded as base64 (or the captured text fallback). Validate the snapshot before issuing and during restore. Source paths alone cannot reproduce the issued presentation. Subsequent PDF exports read this snapshot and the invoice's saved currency. Drafts may preview current settings. Other branding edits apply to future issues. Dates are ISO calendar dates and timestamps are UTC.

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
        bool CurrencyLocked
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
        int AgreedRate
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
        int TotalAmount
        string CurrencySymbol
        string IssuedPresentationJson
        string VoidReason
        date LastOverdueAlertDate
    }
    INVOICEITEMS {
        int Id PK
        int InvoiceId FK
        string Description
        int Quantity
        int UnitPrice
    }
    PAYMENTS {
        int Id PK
        int InvoiceId FK
        int AmountPaid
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
    CurrencyLocked      INTEGER NOT NULL DEFAULT 0 CHECK (CurrencyLocked IN (0, 1)),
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
    AgreedRate    INTEGER NOT NULL DEFAULT 0 CHECK (typeof(AgreedRate) = 'integer' AND AgreedRate BETWEEN 0 AND 999999999),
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
    TotalAmount          INTEGER NOT NULL DEFAULT 0 CHECK (typeof(TotalAmount) = 'integer' AND TotalAmount BETWEEN 0 AND 9999999999999),
    CurrencySymbol       TEXT NOT NULL DEFAULT '₱' CHECK (length(trim(CurrencySymbol)) BETWEEN 1 AND 5),
    IssuedPresentationJson TEXT NULL CHECK (
        CASE WHEN IssuedPresentationJson IS NULL THEN 1
             WHEN json_valid(IssuedPresentationJson) THEN json_type(IssuedPresentationJson) = 'object'
             ELSE 0 END
    ),
    VoidReason           TEXT NULL CHECK (VoidReason IS NULL OR length(VoidReason) <= 200),
    LastOverdueAlertDate TEXT NULL,
    CHECK (Status IN ('Draft', 'Void') OR IssuedPresentationJson IS NOT NULL),
    CHECK (DueDate >= IssueDate)
);

CREATE TABLE IF NOT EXISTS InvoiceItems (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    InvoiceId   INTEGER NOT NULL REFERENCES Invoices(Id) ON DELETE CASCADE,
    Description TEXT NOT NULL CHECK (length(trim(Description)) > 0),
    Quantity    INTEGER NOT NULL CHECK (Quantity >= 1 AND Quantity <= 9999),
    UnitPrice   INTEGER NOT NULL CHECK (typeof(UnitPrice) = 'integer' AND UnitPrice BETWEEN 0 AND 999999999)
);

CREATE TABLE IF NOT EXISTS Payments (
    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
    InvoiceId     INTEGER NOT NULL REFERENCES Invoices(Id) ON DELETE RESTRICT,
    AmountPaid    INTEGER NOT NULL CHECK (typeof(AmountPaid) = 'integer' AND AmountPaid BETWEEN 1 AND 9999999999999),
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

CREATE TRIGGER IF NOT EXISTS TR_Projects_LockCurrency AFTER INSERT ON Projects
BEGIN
    UPDATE StudioProfile SET CurrencyLocked = 1 WHERE Id = 1 AND CurrencyLocked = 0;
END;

CREATE TRIGGER IF NOT EXISTS TR_Invoices_LockCurrency AFTER INSERT ON Invoices
BEGIN
    SELECT CASE WHEN NEW.CurrencySymbol <> (SELECT CurrencySymbol FROM StudioProfile WHERE Id = 1)
        THEN RAISE(ABORT, 'Invoice currency differs from workspace currency') END;
    UPDATE StudioProfile SET CurrencyLocked = 1 WHERE Id = 1 AND CurrencyLocked = 0;
END;

CREATE TRIGGER IF NOT EXISTS TR_StudioProfile_RetainCurrency
BEFORE UPDATE OF CurrencySymbol, CurrencyLocked ON StudioProfile
WHEN OLD.CurrencyLocked = 1 AND (NEW.CurrencyLocked <> 1 OR NEW.CurrencySymbol <> OLD.CurrencySymbol)
BEGIN
    SELECT RAISE(ABORT, 'Workspace currency is locked');
END;

CREATE TRIGGER IF NOT EXISTS TR_Invoices_RetainPresentation
BEFORE UPDATE OF IssuedPresentationJson, CurrencySymbol ON Invoices
WHEN NEW.CurrencySymbol <> OLD.CurrencySymbol OR
    (OLD.IssuedPresentationJson IS NOT NULL AND NEW.IssuedPresentationJson IS NOT OLD.IssuedPresentationJson)
BEGIN
    SELECT RAISE(ABORT, 'Issued presentation and invoice currency are immutable');
END;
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
- **Restore Safety Gate (`RestoreDatabaseBackup` -> `SystemHealth`):**
  1. Reject the live database and its aliases as a source. Copy a stable backup into a unique staging file on the live volume. Open the source read-only. Inspect the staged `user_version` first and reject zero or a newer unsupported version. For a supported older version validate its own layout, apply known migrations to the writable staging copy, then validate the current layout.
  2. Require `PRAGMA integrity_check` to return `ok` and `PRAGMA foreign_key_check` to return no rows. Compare all eight application tables and their columns, types, nullability, primary keys, defaults, foreign keys and CHECK constraints with a reference built from the matching release DDL. Compare the definitions of the currency and snapshot triggers with the reference. Check every named index using `index_list` and `index_xinfo`, including uniqueness, columns, order and absence of a partial predicate on `UX_Invoices_InvoiceNumber`. Compare the expected migration history and checksums for that version. Require the singleton profile, consistent invoice/project clients, valid issued snapshots, the currency lock on populated workspaces and agreement between each invoice currency and the singleton profile.
  3. Hold the cross-process workspace lock across replacement and verification. Quiesce readers and writers, checkpoint and close SQLite connections, clear pools and ensure both database files are self-contained with no pending WAL. Flush staging and record a durable restore-in-progress marker containing the original file identity and the unique staging and backup names. While the app is closed to other callers, use same-volume `File.Replace(staged, live, rollbackBackup)` to preserve the old file and replace the live path in one operation.
  4. Reopen and verify the replaced file before marking the restore complete. If verification fails, restore the known-good backup with atomic replacement. On interruption, startup takes the same lock and resolves the marker before initialization. When no backup exists, verify that the live file is the recorded original before treating replacement as pending. If the original cannot be identified, stop and retain the recovery files. If the backup exists and completion is unconfirmed, recover it even if the candidate opens. Use fresh names for every restore and keep enough marker state to repeat recovery after a second interruption. Keep the marker and recovery files if recovery fails and report the error. Never initialize an empty workspace over an interrupted restore.
- **Schema evolution.** `user_version` is the SQLite layout version. Event envelopes have an independent string version. Compare older layouts with their release DDL before migrating. An unrecognized layout, including a pre-release decimal prototype with a conflicting version tag, must be rejected intact. Never reinterpret a decimal major-unit column as integer cents.

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Core Documentation:** [[offline_freelancer_workspace_proposal|Project Proposal]] · [[Docs/trd|TRD]] · [[Docs/backend_architecture|Backend Architecture]] · [[Docs/delivery_integration_contracts|Delivery & Integration Contracts]]
- **Contracts:** [[Contracts/Stage 1/validation_requirements|Stage 1 Validation Requirements]] · [[Contracts/Stage 2/validation_requirements_stage_2|Stage 2 Validation Requirements]] · [[Contracts/Stage 4/validation_requirements_stage_4|Stage 4 Validation Requirements]] · [[Contracts/Stage 4/boundary_tests_stage_4|Stage 4 Boundary Tests]]
- **Original Archive:** [[Original/Docs/database_schema|Original Pre-Reconciliation Snapshot]]
