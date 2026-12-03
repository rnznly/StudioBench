# Validation Requirements — Stage 1 (Finalized)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE1-VALIDATION` |
| **Contract Version** | `1.0.2-stage1` |
| **Status** | Finalized |

## Global Validation Rules
- **Timestamps:** Stored in SQLite as ISO-8601 UTC strings (`YYYY-MM-DDTHH:MM:SSZ`); dates without time (`IssueDate`, `DueDate`, `PaymentDate`) use `YYYY-MM-DD`.
- **Currency & Money:** Always stored and computed using C# `decimal` (never `float` or `double`), rounded to 2 decimal places (`>= 0.00`).
- **String Sanitization:** Trim leading and trailing whitespace on all string inputs before validation and persistence.
- **Referential Integrity:** `PRAGMA foreign_keys = ON;` must be enabled on every SQLite connection.

## Entity Field Contracts

### `StudioProfile` (Singleton row, `Id = 1`)
| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `id` | `int` | Yes | Always `1` (seeded on first launch) |
| `studioName` | `string` | Yes | 2–100 chars |
| `ownerName` | `string` | Yes | 2–100 chars |
| `email` | `string` | Optional | Valid email format if provided; max 150 chars |
| `phone` | `string` | Optional | Max 30 chars; pattern `^[0-9 +\-()]+$` |
| `logoPath` | `string` | Optional | Valid local file path ending in `.png`, `.jpg`, or `.jpeg` if set |
| `paymentInstructions` | `string` | Optional | Max 500 chars (e.g., Bank / E-Wallet details for PDF footer) |
| `currencySymbol` | `string` | Yes | 1–5 chars; defaults to `₱` (or `$`) |

### `Client`
| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `id` | `int` | Yes (auto) | Auto-increment PK |
| `fullName` | `string` | Yes | 2–100 chars |
| `companyName` | `string` | Optional | Max 120 chars |
| `email` | `string` | Optional | Valid email format if provided; max 150 chars |
| `phone` | `string` | Optional | Max 30 chars |
| `notes` | `string` | Optional | Max 1000 chars |
| `isArchived` | `bool` | Yes | Default `false` (soft-archive protects linked records) |
| `createdAt` | `datetime` | Yes (auto) | ISO-8601 UTC timestamp |

### `Project`
| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `id` | `int` | Yes (auto) | Auto-increment PK |
| `clientId` | `int` | Yes | Must reference an existing non-archived `Client.id` |
| `title` | `string` | Yes | 3–150 chars |
| `category` | `string` | Optional | Max 60 chars (e.g., `Branding`, `Video`, `Web`) |
| `status` | `enum` | Yes | One of: `Lead`, `InProgress`, `ForReview`, `Completed`, `Archived` |
| `agreedRate` | `decimal` | Yes | `>= 0.00` and `<= 9999999.99` |
| `revisionsUsed` | `int` | Yes | Integer `>= 0`; defaults to `0` |
| `maxRevisions` | `int` | Yes | Integer `>= 0` and `<= 99`; defaults to `3` |
| `dueDate` | `date` | Optional | Valid `YYYY-MM-DD` date |
| `createdAt` | `datetime` | Yes (auto) | ISO-8601 UTC timestamp |

### `Deliverable`
| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `id` | `int` | Yes (auto) | Auto-increment PK |
| `projectId` | `int` | Yes | Must reference an existing `Project.id` |
| `title` | `string` | Yes | 2–150 chars |
| `isCompleted` | `bool` | Yes | Default `false` |

### `Invoice`
| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `id` | `int` | Yes (auto) | Auto-increment PK |
| `clientId` | `int` | Yes | Must reference an existing `Client.id` |
| `projectId` | `int` | Optional | Must reference an existing `Project.id` owned by `clientId` if provided |
| `invoiceNumber` | `string` | Yes (auto) | Unique; pattern `^INV-\d{4}-\d{3,}$` (e.g., `INV-2026-001`) |
| `issueDate` | `date` | Yes | Valid `YYYY-MM-DD` date |
| `dueDate` | `date` | Yes | Must satisfy `dueDate >= issueDate` |
| `status` | `enum` | Yes | One of: `Draft`, `Unpaid`, `Partial`, `Paid`, `Overdue` |
| `totalAmount` | `decimal` | Yes (calc) | Derived from `SUM(items.quantity * items.unitPrice)`; must be `> 0.00` when issued |
| `amountPaid` | `decimal` | Yes (calc) | Derived from `SUM(payments.amountPaid)`; `>= 0.00` |
| `remainingBalance` | `decimal` | Yes (calc) | Derived from `MAX(0.00, totalAmount - amountPaid)` |
| `isOverdue` | `bool` | Yes (calc) | Computed flag: `true` when `today > dueDate` and `status` is `Unpaid`, `Partial`, or `Overdue` |
| `items` | `InvoiceItem[]` | Yes | Must contain at least 1 line item (`minItems: 1`) on both `Draft` and `Unpaid` invoices |

### `InvoiceItem`
| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `id` | `int` | Yes (auto) | Auto-increment PK |
| `invoiceId` | `int` | Yes | Must reference an existing `Invoice.id` |
| `description` | `string` | Yes | 2–200 chars |
| `quantity` | `int` | Yes | Integer `>= 1` and `<= 9999` |
| `unitPrice` | `decimal` | Yes | `>= 0.00` and `<= 9999999.99` |

### `Payment`
| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `id` | `int` | Yes (auto) | Auto-increment PK |
| `invoiceId` | `int` | Yes | Must reference an existing `Invoice.id` (status cannot be `Draft` or `Paid`) |
| `amountPaid` | `decimal` | Yes | `> 0.00` and `<= (invoice.totalAmount - totalPreviousPayments)` |
| `paymentDate` | `date` | Yes | Valid `YYYY-MM-DD` date |
| `paymentMethod` | `enum` | Yes | One of: `Cash`, `BankTransfer`, `EWallet`, `Check`, `Other` |
| `referenceNo` | `string` | Optional | Max 80 chars |

## Business Logic Invariants
1. **No Hard Delete on Linked Records:** Clients with existing projects/invoices and invoices with logged payments cannot be hard-deleted; use archive or void workflows instead (`ERR_ENTITY_IN_USE`).
2. **Invoice Creation & Issuance Rule:** Every created invoice (`Draft` or `Unpaid`) must contain at least 1 `InvoiceItem` (`minItems: 1`). Transitioning `Draft` → `Unpaid` (or exporting an issued PDF) additionally requires `totalAmount > 0.00` (`ERR_INVOICE_EMPTY`).
3. **Automatic Payment & Status Recalculation (No `Partial` vs. `Overdue` Conflict):**
   - `SUM(payments) == 0` and `today <= dueDate` (non-`Draft`) → `status = Unpaid`, `isOverdue = false`.
   - `SUM(payments) == 0` and `today > dueDate` (non-`Draft`) → `status = Overdue`, `isOverdue = true`.
   - `0 < SUM(payments) < totalAmount` → `status = Partial`, and `isOverdue = (today > dueDate)` so partial payment progress is preserved while overdue alerts still fire.
   - `SUM(payments) == totalAmount` → `status = Paid`, `isOverdue = false`.
4. **Overpayment Block:** Reject any payment where `amountPaid > remainingBalance` (`ERR_OVERPAYMENT_NOT_ALLOWED`).
5. **Revision Warning Trigger:** Logging a revision is allowed when `revisionsUsed >= maxRevisions`, but the service must emit `project.revision.limit_exceeded` so the UI highlights the counter in warning color.

## Standardized Error Codes

| Error Code | Service Status | Meaning |
| :--- | :--- | :--- |
| `ERR_VALIDATION_FAILED` | `422` | One or more field constraints failed |
| `ERR_NOT_FOUND` | `404` | Target entity ID does not exist |
| `ERR_DUPLICATE_INVOICE_NO` | `409` | Generated or supplied invoice number already exists |
| `ERR_ENTITY_IN_USE` | `409` | Cannot delete record referenced by active child records |
| `ERR_INVOICE_EMPTY` | `422` | Cannot issue or export an invoice with zero line items or zero total |
| `ERR_OVERPAYMENT_NOT_ALLOWED` | `422` | Payment exceeds remaining invoice balance |
| `ERR_INVALID_STATE_TRANSITION` | `409` | Requested status change violates lifecycle rules |
| `ERR_STORAGE_IO` | `500` | SQLite write, backup, or PDF file export I/O error |


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 1/validation_requirements|Updated Version]].