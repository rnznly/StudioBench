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
