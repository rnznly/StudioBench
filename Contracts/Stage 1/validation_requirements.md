# Validation Requirements — Stage 1 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE1-VALIDATION` |
| **Contract Version** | `1.0.2-stage1` |
| **Working Project** | `StudioBench` |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

## Global Validation Rules
- **Timestamps & Local Dates:** Stored in SQLite as ISO-8601 UTC strings (`YYYY-MM-DDTHH:MM:SSZ`); date-only fields (`IssueDate`, `DueDate`, `PaymentDate`) use `YYYY-MM-DD`. Local calendar date (`DateOnly.FromDateTime(DateTime.Now)`) defines `today` for `isOverdue` and 7-day `upcomingDeadlines` checks.
- **Currency, Money & Rounding:** Always stored and computed using C# `decimal` (never `float` or `double`), rounded to 2 decimal places using `MidpointRounding.AwayFromZero` (`>= 0.00`).
- **String Sanitization:** Trim leading and trailing whitespace on all string inputs before validation and persistence; whitespace-only required strings become empty (`""`) and fail `REQUIRED` / `MIN_LENGTH`.
- **Persistence & Referential Integrity:** `StudioBench` uses raw `Microsoft.Data.Sqlite` + `Data/schema.sql` (no EF Core). `PRAGMA foreign_keys = ON;` must be enabled on every SQLite connection, and `PRAGMA user_version;` tracks the integer DB schema version (distinct from the string `DomainEventEnvelope.schemaVersion` `"1.0"`).

## Entity Field Contracts

### `StudioProfile` (Singleton row, `Id = 1`)
| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `id` | `int` | Yes | Always `1` (seeded on first launch) |
| `studioName` | `string` | Yes | 2–100 chars |
| `ownerName` | `string` | Yes | 2–100 chars |
| `email` | `string` | Optional | Valid email format if provided; max 150 chars |
| `phone` | `string` | Optional | Max 30 chars; pattern `^[0-9 +\-()]+$` |
| `logoPath` | `string` | Optional | Valid local file path ending in `.png`, `.jpg`, or `.jpeg` (case-insensitive) if set; QuestPDF export ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) gracefully falls back to a text-only header if the file is absent or unreadable at render time |
| `paymentInstructions` | `string` | Optional | Max 500 chars (e.g., Bank / E-Wallet details for QuestPDF A4 footer) |
| `currencySymbol` | `string` | Yes | 1–5 chars; defaults to `"₱"` |

### `Client`
| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `id` | `int` | Yes (auto) | Auto-increment PK |
| `fullName` | `string` | Yes | 2–100 chars |
| `companyName` | `string` | Optional | Max 120 chars |
| `email` | `string` | Optional | Valid email format if provided; max 150 chars |
| `phone` | `string` | Optional | Max 30 chars; pattern `^[0-9 +\-()]+$` |
| `notes` | `string` | Optional | Max 1000 chars |
| `isArchived` | `bool` | Yes | Default `false` (soft-archive protects linked records) |
| `createdAt` | `datetime` | Yes (auto) | ISO-8601 UTC timestamp |

### `Project`
| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `id` | `int` | Yes (auto) | Auto-increment PK |
| `clientId` | `int` | Yes | Must reference an existing non-archived `Client.id` on `createProject` (on `updateProject`, retaining the project's existing archived `Client.id` is allowed; reassigning to a different archived client is rejected) |
| `title` | `string` | Yes | 3–150 chars |
| `category` | `string` | Optional | Max 60 chars (e.g., `Branding`, `Video`, `Web`) |
| `status` | `enum` | Yes | One of: `Lead`, `InProgress`, `ForReview`, `Completed`, `Archived`; DTO/UI default is `Lead` on creation |
| `agreedRate` | `decimal` | Yes | `>= 0.00` and `<= 9999999.99` |
| `revisionsUsed` | `int` | Yes | Integer `>= 0`; defaults to `0` |
| `maxRevisions` | `int` | Yes | Integer `>= 0` and `<= 99`; DTO/UI default is `3` |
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
| `invoiceNumber` | `string` | Yes (auto) | Unique; pattern `^INV-\d{4}-\d{3,}$` (e.g., `INV-2026-001`). Generated sequentially per calendar year (`YYYY` from `issueDate` year), zero-padded to >= 3 digits; resets to `001` on new-year rollover and never reuses deleted gaps |
| `issueDate` | `date` | Yes | Valid `YYYY-MM-DD` date |
| `dueDate` | `date` | Yes | Must satisfy `dueDate >= issueDate` (`DATE_ORDER`) |
| `status` | `enum` | Yes | One of: `Draft`, `Unpaid`, `Partial`, `Paid`, `Overdue` (creation accepts `Draft` or `Unpaid`; `Unpaid` with `today > dueDate` evaluates to `Overdue`) |
| `totalAmount` | `decimal` | Yes (calc) | Derived from `SUM(items.quantity * items.unitPrice)` rounded via `MidpointRounding.AwayFromZero`; must be `> 0.00` when created as `Unpaid`, issued (`Draft -> Unpaid`), or exported to PDF |
| `amountPaid` | `decimal` | Yes (calc) | Derived from `SUM(payments.amountPaid)`; `>= 0.00` |
| `remainingBalance` | `decimal` | Yes (calc) | Derived from `MAX(0.00, totalAmount - amountPaid)` |
| `isOverdue` | `bool` | Yes (calc) | Computed flag: `true` when `today > dueDate` and `status` is `Unpaid`, `Partial`, or `Overdue` |
| `items` | `InvoiceItem[]` | Yes | Must contain at least 1 line item (`minItems: 1`, `MIN_ITEMS`) on both `Draft` and `Unpaid` invoices |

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

## Project Status Transition Matrix & Dashboard Definitions

### Allowed `Project.status` Transitions
| Current Status | Allowed Target Statuses | Rejected Transitions (`409 ERR_INVALID_STATE_TRANSITION`) |
| :--- | :--- | :--- |
| `Lead` | `InProgress`, `Archived` | `ForReview`, `Completed`, `Lead` (on `PATCH`) |
| `InProgress` | `ForReview`, `Completed`, `Archived` | `Lead`, `InProgress` (on `PATCH`) |
| `ForReview` | `InProgress`, `Completed`, `Archived` | `Lead`, `ForReview` (on `PATCH`) |
| `Completed` | `InProgress`, `Archived` | `Lead`, `ForReview`, `Completed` (on `PATCH`) |
| `Archived` | `Lead`, `InProgress` | `ForReview`, `Completed`, `Archived` (on `PATCH`) |

- `PATCH /projects/{projectId}/status` enforces the matrix above and rejects same-status transitions with `409 ConflictError` (`ERR_INVALID_STATE_TRANSITION`).
- `PUT /projects/{projectId}` allows keeping `status == currentStatus` while updating other metadata; if `status` changes, it enforces the same matrix (`409` on invalid jump) and emits `project.status.changed`.

### `DashboardSummary` Calculation Rules
- **`activeProjectsCount`:** Count of projects where `status` is `InProgress` or `ForReview` (`Lead`, `Completed`, and `Archived` are excluded).
- **`pendingDeliverablesCount`:** Count of deliverables with `isCompleted == false` belonging to active projects (`InProgress` or `ForReview`).
- **`upcomingDeadlines`:** Active projects (`InProgress` or `ForReview`) with non-null `dueDate` in `[today, today + 7 days]` (local calendar date).
- **`totalUnpaidAmount` / `overdueInvoicesCount` / `overdueInvoices`:** Computed across `Unpaid`, `Partial`, and `Overdue` invoices (`Draft` and `Paid` excluded).

## Business Logic Invariants
1. **No Hard Delete on Linked Records:** Clients with existing projects/invoices (`archiveClient` soft-archives instead) and invoices with logged payments cannot be hard-deleted (`ERR_ENTITY_IN_USE` `409`; invoice voiding workflow is introduced in Stage 2).
2. **Invoice Creation, Issuance & PDF Export Rule:** Every created invoice (`Draft` or `Unpaid`) must contain at least 1 `InvoiceItem` (`minItems: 1`, `MIN_ITEMS`). Creating an `Unpaid` invoice, transitioning `Draft` → `Unpaid` via `issueInvoice`, or exporting a PDF via `exportInvoicePdf` additionally requires `totalAmount > 0.00` (`ERR_INVOICE_EMPTY` `422`). Exporting a `Draft` invoice via `exportInvoicePdf` is rejected with `ERR_INVALID_STATE_TRANSITION` (`409`). If `issueInvoice` is called when `today > dueDate`, the invoice immediately resolves to `Overdue` (`isOverdue = true`) per Invariant #3 while still emitting `invoice.status.issued`.
3. **Automatic Payment & Status Recalculation (No `Partial` vs. `Overdue` Conflict):**
   - `SUM(payments) == 0` and `today <= dueDate` (non-`Draft`) → `status = Unpaid`, `isOverdue = false`.
   - `SUM(payments) == 0` and `today > dueDate` (non-`Draft`) → `status = Overdue`, `isOverdue = true`.
   - `0 < SUM(payments) < totalAmount` → `status = Partial`, and `isOverdue = (today > dueDate)` so partial payment progress is preserved while overdue alerts still fire.
   - `SUM(payments) == totalAmount` → `status = Paid`, `isOverdue = false`.
   - Recording a payment against a `Draft` or `Paid` invoice returns `ERR_INVALID_STATE_TRANSITION` (`409`).
4. **Overpayment Block:** Reject any payment where `amountPaid > remainingBalance` (`ERR_OVERPAYMENT_NOT_ALLOWED` `422`).
5. **Revision Warning Trigger (`>` Post-Increment):** Logging a revision is allowed even when pre-increment `revisionsUsed >= maxRevisions`, and the service must emit `project.revision.limit_exceeded` whenever post-increment `revisionsUsed > maxRevisions` so the UI highlights the counter with a monochrome inverted warning badge per [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]].

## Standardized Error Codes

| Error Code | Service Status | Meaning |
| :--- | :--- | :--- |
| `ERR_VALIDATION_FAILED` | `422` | One or more field, path, query enum, or request constraints failed |
| `ERR_NOT_FOUND` | `404` | Target entity ID does not exist |
| `ERR_DUPLICATE_INVOICE_NO` | `409` | Generated or supplied invoice number already exists |
| `ERR_ENTITY_IN_USE` | `409` | Cannot delete record referenced by active child records |
| `ERR_INVOICE_EMPTY` | `422` | Cannot issue, create as Unpaid, or export an invoice with zero line items or zero total |
| `ERR_OVERPAYMENT_NOT_ALLOWED` | `422` | Payment exceeds remaining invoice balance |
| `ERR_INVALID_STATE_TRANSITION` | `409` | Requested status change or lifecycle action (e.g., invalid project transition, paying Draft/Paid, exporting Draft PDF) violates lifecycle rules |
| `ERR_STORAGE_IO` | `500` | SQLite write, backup, or QuestPDF file export I/O error |

## Canonical `fieldErrors[].rule` Catalog

| Rule Code | Meaning |
| :--- | :--- |
| `REQUIRED` | Missing required field or whitespace-only string after trimming |
| `MIN_LENGTH` | String length shorter than schema `minLength` |
| `MAX_LENGTH` | String length exceeds schema `maxLength` |
| `RANGE` | Numeric value outside allowed `minimum`/`exclusiveMinimum` and `maximum` bounds |
| `PATTERN` | String fails required regex or format (`email`, `phone`, `logoPath`, `invoiceNumber`) |
| `DATE_ORDER` | Chronological ordering constraint failed (e.g., `dueDate < issueDate`) |
| `MIN_ITEMS` | Array contains fewer elements than `minItems` (e.g., `items` < 1) |
| `REQUIRED_TABLES` | Required SQLite tables missing during schema/startup checks |
| `EMPTY_DATASET` | Operation or export query yields zero qualifying rows |

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Peer Stage 1:** [[Contracts/Stage 1/openapi|openapi.md]], [[Contracts/Stage 1/examples|examples.md]], [[Contracts/Stage 1/contracts_stage_1|contracts_stage_1.md]]
- **Upstream Docs:** [[Docs/prd|prd.md]], [[Docs/database_schema|database_schema.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Downstream Stage 2:** [[Contracts/Stage 2/validation_requirements_stage_2|validation_requirements_stage_2.md]]
- **Original Archive:** [[Original/Contracts/Stage 1/validation_requirements|Original Pre-Reconciliation Snapshot]]
