# Database Schema — Offline Freelancer & Creative Studio Workspace

## 1. Storage & Auto-Setup Policy
- **Engine:** Embedded SQLite (`Microsoft.Data.Sqlite`)
- **File Location:** `%LocalAppData%\[ProjectName]\studio.db` (avoids read-only `C:\Program Files` UAC failures)
- **Initialization:** `DatabaseInitializer.Initialize()` creates the folder, generates `studio.db`, runs `Data/schema.sql`, and seeds `StudioProfile (Id = 1)` automatically on first launch.
- **Integrity:** `PRAGMA foreign_keys = ON;` enforced on every connection.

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

    CLIENTS ||--o{ PROJECTS : commissions
    PROJECTS ||--o{ DELIVERABLES : contains
    CLIENTS ||--o{ INVOICES : billed_to
    PROJECTS ||--o{ INVOICES : linked_to
    INVOICES ||--o{ INVOICEITEMS : details
    INVOICES ||--o{ PAYMENTS : settled_by
```

## 3. Referential Integrity & Delete Rules

| Parent Table | Child Table | Foreign Key Rule | Rationale |
| :--- | :--- | :--- | :--- |
| `Clients` | `Projects` | `ON DELETE RESTRICT` | Prevents orphaning projects; use `IsArchived = 1` instead |
| `Clients` | `Invoices` | `ON DELETE RESTRICT` | Preserves financial audit trail |
| `Projects` | `Deliverables` | `ON DELETE CASCADE` | Removing a draft project cleans up its checklist items |
| `Projects` | `Invoices` | `ON DELETE SET NULL` | Keeps invoice record intact if project link is removed |
| `Invoices` | `InvoiceItems` | `ON DELETE CASCADE` | Line items belong exclusively to their invoice |
| `Invoices` | `Payments` | `ON DELETE RESTRICT` | Protects recorded payment history |

## 4. Performance Indexes
- `IX_Projects_ClientId` on `Projects(ClientId)`
- `IX_Projects_Status_DueDate` on `Projects(Status, DueDate)`
- `IX_Deliverables_ProjectId` on `Deliverables(ProjectId)`
- `IX_Invoices_ClientId` on `Invoices(ClientId)`
- `IX_Invoices_Status_DueDate` on `Invoices(Status, DueDate)`
- `IX_Payments_InvoiceId` on `Payments(InvoiceId)`

## 5. Backup, Restore & Schema Evolution
- **Backup:** Online SQLite backup via `SqliteConnection.BackupDatabase(...)` ensures zero file-lock corruption.
- **Restore:** Verifies all 7 required table names exist in the target `.db` file before swapping.
- **Future Migrations:** Track schema version with `PRAGMA user_version;` so v1.1+ updates can run incremental `ALTER TABLE` scripts safely on startup.


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Docs/database_schema|Updated Version]].