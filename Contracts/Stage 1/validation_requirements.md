# Validation Requirements — Stage 1 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE1-VALIDATION` |
| **Contract Version** | `1.0.3-stage1` |
| **Working Project** | `StudioBench` |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

## Global Validation Rules
- **Timestamps & Local Dates (`IDateProvider`):** Stored in SQLite as ISO-8601 UTC strings (`YYYY-MM-DDTHH:MM:SSZ`, supplied by `IDateProvider.UtcNow` as `DateTimeOffset`); date-only fields (`IssueDate`, `DueDate`, `PaymentDate`, `LastOverdueAlertDate`) use `YYYY-MM-DD`. Local calendar date (`IDateProvider.Today` returning `DateOnly`, backed by `DateOnly.FromDateTime(DateTime.Now)` in production) defines `today` for `isOverdue`, `RefreshOverdueStatuses()`, and 7-day `upcomingDeadlines` checks.
- **Currency, Strictly C# `decimal` Math & Rounding:** Always computed and summed using C# `decimal` (never `float` or `double`), rounded to 2 decimal places using `MidpointRounding.AwayFromZero` (`>= 0.00`, `multipleOf: 0.01` in OpenAPI). **SQLite-side `SUM(...)`, `*`, `-`, `+`, or `=` arithmetic/comparisons on `INTEGER` minor-unit money columns are forbidden** to prevent binary floating-point drift.
- **String Sanitization:** Trim leading and trailing whitespace on all string inputs before validation and persistence; whitespace-only required strings become empty (`""`) and fail `REQUIRED` / `MIN_LENGTH`; whitespace-only optional fields normalize to `null` before regex/format validation.
- **Persistence & Referential Integrity:** `StudioBench` uses raw `Microsoft.Data.Sqlite` + `Data/schema.sql` (**8 SQLite tables** = 7 core operational tables + `SchemaMigrations`, plus **7 indexes**, no EF Core). `PRAGMA foreign_keys = ON;` must be enabled on every SQLite connection. `PRAGMA user_version` is kept **out** of `Data/schema.sql` and managed programmatically by `DatabaseInitializer.Initialize()` inside a transaction (set to `1` + baseline `'001_InitialSchema'` only when `user_version == 0`, rejecting `> currentAppVersion`).
- **Backup & Export File Regexes (ECMA-262 Case-Insensitive):** Backup `.db`/`.sqlite` paths match `\.(?:[dD][bB]|[sS][qQ][lL][iI][tT][eE])$` and cannot resolve to the active `studio.db` (or live `-wal`/`-shm` files); logo paths match `\.(?:[pP][nN][gG]|[jJ][pP][eE]?[gG])$`; exported invoice PDF paths match `\.(?:[pP][dD][fF])$`. Both backup and PDF exports return `ExportResult`.

### Invoice and export invariants

Invoice create and draft edit reject archived clients with `409 ERR_INVALID_STATE_TRANSITION`. Inside the write transaction, validate every line, sum the rounded lines, and reject totals above `99,999,999,999.99` (`422 ERR_VALIDATION_FAILED`, `items`, `RANGE`) before allocating an invoice number or changing any rows. Read balances and apply payments under the same write lock. A failed payment emits no event. The same-currency and issued-presentation rules in [[Docs/database_schema]] (`CurrencyLocked` and `IssuedPresentationJson` are persistence-internal SQLite columns enforced by DB triggers rather than exposed in API DTOs) govern every creation, issue and subsequent PDF export. A profile currency change after the first project or invoice returns `409 ERR_INVALID_STATE_TRANSITION`.

Write a PDF or revenue CSV to a unique sibling temporary file. Flush and close the completed file, then atomically replace an existing destination or atomically move into an unused name. Cancellation, rendering errors and I/O failures preserve any previous destination. Remove the temporary file. Return `ExportResult` and publish success only after successful placement.

## Entity Field Contracts

### `StudioProfile` (Singleton `GET` / `PUT 200` Response, `Id = 1`)
| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `id` | `int` | Yes (`readOnly`) | Always `1` (seeded on first launch) |
| `studioName` | `string` | Yes | 2–100 chars (seeded `'My Creative Studio'`) |
| `ownerName` | `string` | Yes | `0..100` chars on `GET` (`""` on initial unconfigured seed); `UpdateStudioProfileRequest` enforces `2..100` chars on `PUT` |
| `email` | `string` | Optional | Valid email format if provided; max 150 chars |
| `phone` | `string` | Optional | Max 30 chars; pattern `^[0-9 +\-()]+$` |
| `logoPath` | `string` | Optional | Valid local file path matching ECMA-262 pattern `\.(?:[pP][nN][gG]\|[jJ][pP][eE]?[gG])$` if set; QuestPDF export ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) gracefully falls back to a text-only header if the file is absent or unreadable at render time |
| `paymentInstructions` | `string` | Optional | Max 500 chars (e.g., Bank / E-Wallet details for QuestPDF A4 footer) |
| `currencySymbol` | `string` | Yes | 1–5 chars; defaults to `"₱"` |
| `isConfigured` | `bool` | Yes (`readOnly`) | Computed: `!string.IsNullOrWhiteSpace(ownerName)` (`false` until profile is saved with a valid owner name) |

### `UpdateStudioProfileRequest` (`PUT /studio/profile` Input)
| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `studioName` | `string` | Yes | 2–100 chars after trimming |
| `ownerName` | `string` | Yes | 2–100 chars after trimming |
| `email` | `string` | Optional | Valid email format if provided; max 150 chars |
| `phone` | `string` | Optional | Max 30 chars; pattern `^[0-9 +\-()]+$` |
| `logoPath` | `string` | Optional | Valid local file path matching `\.(?:[pP][nN][gG]\|[jJ][pP][eE]?[gG])$` |
| `paymentInstructions` | `string` | Optional | Max 500 chars |
| `currencySymbol` | `string` | Yes | 1–5 chars; defaults to `"₱"` |

### `ExportResult` (`POST /studio/backup` & `POST /invoices/{invoiceId}/export-pdf` `200` Response)
| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `outputPath` | `string` | Yes | Non-empty resolved file path written to disk |
| `bytesWritten` | `long` | Yes | Integer (`int64`) `>= 0` |
| `rowCount` | `int` | Optional | Nullable integer `>= 0` (`null` for single-file SQLite backup or A4 PDF export) |

### `Client`
| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `id` | `int` | Yes (auto) | Auto-increment PK |
| `fullName` | `string` | Yes | 2–100 chars |
| `companyName` | `string` | Optional | Max 120 chars |
| `email` | `string` | Optional | Valid email format if provided; max 150 chars |
| `phone` | `string` | Optional | Max 30 chars; pattern `^[0-9 +\-()]+$` |
| `notes` | `string` | Optional | Max 1000 chars |
| `isArchived` | `bool` | Yes | Default `false` (soft-archive protects linked records; `POST /clients/{clientId}/unarchive` restores `isArchived = false`) |
| `activeProjectsCount` | `int` | Yes (`readOnly`) | Computed integer `>= 0` (default `0`): count of linked projects with `status` in `InProgress` or `ForReview` |
| `createdAt` | `datetime` | Yes (auto) | ISO-8601 UTC timestamp |

### `Project`
| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `id` | `int` | Yes (auto) | Auto-increment PK |
| `clientId` | `int` | Yes | Must reference an existing non-archived `Client.id` on `createProject` (on `updateProject`, retaining the project's existing archived `Client.id` is allowed; reassigning to a different archived client is rejected) |
| `title` | `string` | Yes | 3–150 chars |
| `category` | `string` | Optional | Max 60 chars (e.g., `Branding`, `Video`, `Web`) |
| `status` | `enum` | Yes | One of: `Lead`, `InProgress`, `ForReview`, `Completed`, `Archived`; DTO/UI default is `Lead` on creation |
| `agreedRate` | `decimal` | Yes | `>= 0.00` and `<= 9999999.99` (`multipleOf: 0.01`) |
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
| `clientId` | `int` | Yes | Must reference an existing **non-archived** `Client.id` (`isArchived == false`) on both `createInvoice` (`POST /invoices`) and `updateDraftInvoice` (`PUT /invoices/{invoiceId}`) |
| `projectId` | `int` | Optional | Must reference an existing `Project.id` owned by `clientId` if provided |
| `invoiceNumber` | `string` | Yes (auto) | Unique via `UX_Invoices_InvoiceNumber`; pattern `^INV-\d{4}-\d{3,}$` (e.g., `INV-2026-001`). Generated sequentially per calendar year (`YYYY` from `issueDate` year) inside a `BEGIN IMMEDIATE` transaction, zero-padded to >= 3 digits; resets to `001` on new-year rollover and never reuses gaps (`Invoices` rows are never hard-deleted) |
| `issueDate` | `date` | Yes | Valid `YYYY-MM-DD` date |
| `dueDate` | `date` | Yes | Must satisfy `dueDate >= issueDate` (`DATE_ORDER`) |
| `status` | `enum` | Yes | One of: `Draft`, `Unpaid`, `Partial`, `Paid`, `Overdue` (creation/draft-update accepts `Draft` or `Unpaid` via `CreateInvoiceStatus`; `RefreshOverdueStatuses()` promotes `Unpaid` with `today > dueDate` to `Overdue`; `Partial` keeps `status = Partial` and sets `isOverdue = true`) |
| `totalAmount` | `decimal` | Yes (calc) | Computed strictly in C# `decimal`: per-line `Math.Round(item.quantity * item.unitPrice, 2, MidpointRounding.AwayFromZero)` summed via `SUM(lineTotal)` (`multipleOf: 0.01`); must be `> 0.00` when created as `Unpaid`, updated to `Unpaid`, issued (`Draft -> Unpaid`), or exported to PDF |
| `currencySymbol` | `string` | Yes (`readOnly`) | 1–5 chars snapshot copied from `StudioProfile.currencySymbol` (defaults to `"₱"`) |
| `amountPaid` | `decimal` | Yes (calc) | C# `decimal` sum of `payments.amountPaid` (`>= 0.00`, `multipleOf: 0.01`) |
| `remainingBalance` | `decimal` | Yes (calc) | C# `decimal` `Math.Max(0.00m, totalAmount - amountPaid)` (`multipleOf: 0.01`) |
| `isOverdue` | `bool` | Yes (calc) | Computed flag: `true` when `today > dueDate` and `status` is `Unpaid`, `Partial`, or `Overdue` |
| `items` | `InvoiceItem[]` | Yes | Must contain at least 1 line item (`minItems: 1`, `MIN_ITEMS`) on `Draft` creation, `Unpaid` creation, and `PUT /invoices/{invoiceId}` (`updateDraftInvoice`) |

> **DB-Internal Column Note (`Invoices.LastOverdueAlertDate`):** Stored as `TEXT NULL` (`YYYY-MM-DD`) in SQLite to deduplicate `invoice.status.overdue_detected` per `(invoiceId, localDate)` across startup `RefreshOverdueStatuses()` and in-session refreshes; not exposed on the `Invoice` API DTO.

### `InvoiceItem`
| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `id` | `int` | Yes (auto) | Auto-increment PK |
| `invoiceId` | `int` | Yes (DB FK only) | Stored on SQLite `InvoiceItems.InvoiceId` foreign key (`REFERENCES Invoices(Id) ON DELETE CASCADE`); omitted from nested `InvoiceItem` JSON/DTO payloads inside `Invoice.items` |
| `description` | `string` | Yes | 2–200 chars |
| `quantity` | `int` | Yes | Integer `>= 1` and `<= 9999` |
| `unitPrice` | `decimal` | Yes | `>= 0.00` and `<= 9999999.99` (`multipleOf: 0.01`) |

### `Payment`
| Field | Type | Required | Validation Rule |
| :--- | :--- | :--- | :--- |
| `id` | `int` | Yes (auto) | Auto-increment PK |
| `invoiceId` | `int` | Yes | Must reference an existing `Invoice.id` (status cannot be `Draft` or `Paid`) |
| `amountPaid` | `decimal` | Yes | `> 0.00`, `<= 99999999999.99`, and `<= (invoice.totalAmount - totalPreviousPayments)` (`multipleOf: 0.01`; OpenAPI 3.0.3 `minimum: 0, exclusiveMinimum: true`) |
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
1. **No Hard Delete on Linked Records (`ERR_ENTITY_IN_USE` Reserved Guard):** Clients with existing projects/invoices use `archiveClient` (`unarchiveClient` reverses it), and `Invoices` rows are **never hard-deleted** (`Draft` invoices are edited via `PUT /invoices/{invoiceId}` — `Draft` only & `Client.isArchived == false` — and Stage 2 adds `voidInvoice` to cancel issued invoices). `ERR_ENTITY_IN_USE` (`409`) is reserved as a SQLite `ON DELETE RESTRICT` safety guard.
2. **Invoice Creation, Draft Update, Issuance & PDF Export Rule:** Every created or updated invoice (`Draft` or `Unpaid`) must contain at least 1 `InvoiceItem` (`minItems: 1`, `MIN_ITEMS`) and belong to an active client (`Client.isArchived == false`). Creating an `Unpaid` invoice, submitting an edited draft as `Unpaid`, transitioning `Draft` → `Unpaid` via `issueInvoice`, or exporting a PDF via `exportInvoicePdf` additionally requires `totalAmount > 0.00` (`ERR_INVOICE_EMPTY` `422`). Exporting a `Draft` invoice via `exportInvoicePdf` or calling `updateDraftInvoice` on a non-`Draft` invoice is rejected with `ERR_INVALID_STATE_TRANSITION` (`409`). If `issueInvoice` (or draft update to `Unpaid`) occurs when `today > dueDate`, the invoice immediately resolves to `Overdue` (`isOverdue = true`) per Invariant #3 while still emitting `invoice.status.issued`.
3. **Automatic Payment, `RefreshOverdueStatuses()` & `LastOverdueAlertDate` Dedup (No `Partial` vs. `Overdue` Conflict):**
   - `SUM(payments) == 0` and `today <= dueDate` (non-`Draft`) → `status = Unpaid`, `isOverdue = false`.
   - `SUM(payments) == 0` and `today > dueDate` (non-`Draft`) → `status = Overdue`, `isOverdue = true`.
   - `0 < SUM(payments) < totalAmount` → `status = Partial`, and `isOverdue = (today > dueDate)` so partial payment progress is preserved while overdue alerts still fire.
   - `SUM(payments) == totalAmount` → `status = Paid`, `isOverdue = false`.
   - `IInvoiceService.RefreshOverdueStatuses()` scans unpaid/partial invoices against `IDateProvider.Today` on startup and refresh, promotes past-due `Unpaid` rows to `Overdue`, updates `Invoices.LastOverdueAlertDate`, and emits `invoice.status.overdue_detected` at most once per `(invoiceId, localDate)`.
   - Recording a payment against a `Draft` or `Paid` invoice returns `ERR_INVALID_STATE_TRANSITION` (`409`).
4. **Overpayment Block:** Reject any payment where `amountPaid > remainingBalance` (`ERR_OVERPAYMENT_NOT_ALLOWED` `422`).
5. **Revision Warning Trigger (`>` Post-Increment):** Logging a revision is allowed even when pre-increment `revisionsUsed >= maxRevisions`, and the service must emit `project.revision.limit_exceeded` whenever post-increment `revisionsUsed > maxRevisions` so the UI highlights the counter with a monochrome inverted warning badge per [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]].

## Standardized Error Codes

| Error Code | Service Status | Meaning |
| :--- | :--- | :--- |
| `ERR_VALIDATION_FAILED` | `422` | One or more field, path, query enum, backup self-overwrite, or request constraints failed |
| `ERR_NOT_FOUND` | `404` | Target entity ID does not exist |
| `ERR_DUPLICATE_INVOICE_NO` | `409` | Generated invoice number already exists (returned by `createInvoice`) |
| `ERR_ENTITY_IN_USE` | `409` | `[Reserved — SQLite ON DELETE RESTRICT safety guard]` Cannot hard-delete record referenced by active child records; entity lifecycle uses `archiveClient` / Stage 2 `voidInvoice` |
| `ERR_INVOICE_EMPTY` | `422` | Cannot issue, create/submit as Unpaid, or export an invoice with zero line items or zero total |
| `ERR_OVERPAYMENT_NOT_ALLOWED` | `422` | Payment exceeds remaining invoice balance |
| `ERR_INVALID_STATE_TRANSITION` | `409` | Requested status change or lifecycle action (e.g., invalid project transition, `createInvoice`/`updateDraftInvoice` on archived client, editing non-`Draft` invoice, changing profile currency after first project/invoice, paying `Draft`/`Paid`, exporting `Draft` PDF) violates lifecycle rules |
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
