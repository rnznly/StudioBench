# Stage 4 Boundary & Edge-Case Test Matrix (Finalized)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE4-BOUNDARY-TESTS` |
| **Contract Version** | `1.0.2-stage4` |
| **Covers** | Stage 1–4 Validation, OpenAPI 3.0.3 Constraints, SQLite `CHECK` Limits, Events & Safety Guards |
| **Status** | Finalized |

## 1. String Length & Trimming Boundaries

| Test ID | Target Field / Endpoint | Boundary Input | Expected Outcome |
| :--- | :--- | :--- | :--- |
| `BT-STR-01` | `Client.fullName` (`POST /clients`) | `"A"` (1 char) or `"   "` (whitespace only) | Reject `422` (`ERR_VALIDATION_FAILED`, minLength 2 after trim) |
| `BT-STR-02` | `Client.fullName` (`POST /clients`) | `"Jo"` (2 chars) and 100-char string | Accept `201` (exact lower and upper bounds) |
| `BT-STR-03` | `Client.fullName` (`POST /clients`) | 101-char string | Reject `422` (`ERR_VALIDATION_FAILED`, maxLength 100) |
| `BT-STR-04` | `Project.title` (`POST /projects`) | `"AB"` (2 chars) vs `"ABC"` (3 chars) vs 151 chars | Reject `422` on 2 & 151 chars; accept `201` on 3 chars |
| `BT-STR-05` | `StudioProfile.currencySymbol` (`PUT /studio/profile`) | `""` (0 chars), `"₱"` (1 char), `"PHP$1"` (5 chars), `"123456"` (6 chars) | Reject `422` on 0 & 6 chars; accept `200` on 1 & 5 chars |

## 2. Numeric, Money & Quantity Boundaries

| Test ID | Target Field / Endpoint | Boundary Input | Expected Outcome |
| :--- | :--- | :--- | :--- |
| `BT-NUM-01` | `Project.agreedRate` (`POST /projects`) | `-0.01`, `0.00`, `9999999.99`, `10000000.00` | Reject `422` (and SQLite `CHECK`) on `-0.01` & `10000000.00`; accept `0.00` & `9999999.99` |
| `BT-NUM-02` | `Project.maxRevisions` (`POST /projects`) | `-1`, `0`, `99`, `100` | Reject `422` on `-1` & `100`; accept `0` & `99` |
| `BT-NUM-03` | `InvoiceItem.quantity` (`POST /invoices`) | `0`, `1`, `9999`, `10000` | Reject `422` on `0` & `10000`; accept `1` & `9999` |
| `BT-NUM-04` | `Payment.amountPaid` (`POST /invoices/{id}/payments`) | `0.00`, `0.01`, exact `remainingBalance`, `remainingBalance + 0.01` | Reject `422` on `0.00` (`ERR_VALIDATION_FAILED`) and `+0.01` (`ERR_OVERPAYMENT_NOT_ALLOWED`); accept `0.01` and exact balance (transitions to `Paid`) |
| `BT-NUM-05` | `Project.revisionsUsed` (`POST /projects/{id}/revisions`) | `revisionsUsed == maxRevisions` vs `maxRevisions + 1` | At equality: emits only `project.revision.logged`; at `+1`: emits both `project.revision.logged` and `project.revision.limit_exceeded` |

## 3. Date & Overdue Boundaries

| Test ID | Target Field / Endpoint | Boundary Input | Expected Outcome |
| :--- | :--- | :--- | :--- |
| `BT-DAT-01` | `Invoice.dueDate` (`POST /invoices`) | `dueDate == issueDate` vs `dueDate == issueDate - 1 day` | Accept `201` on equality; reject `422` (`DATE_ORDER`) on `-1 day` |
| `BT-DAT-02` | `Invoice.isOverdue` (computed) | `today == dueDate` vs `today == dueDate + 1 day` (on `Unpaid` & `Partial`) | `isOverdue = false` on due date; `isOverdue = true` at `+1 day` (while preserving `Partial` status) |
| `BT-DAT-03` | `ExportRevenueCsvRequest` (`POST /reports/revenue/export-csv`) | `toDate == fromDate` vs `toDate == fromDate - 1 day` | Accept `200` on single-day range (if rows exist); reject `422` (`ERR_INVALID_DATE_RANGE`) on `-1 day` |
| `BT-DAT-04` | `ExportRevenueCsvRequest` (`POST /reports/revenue/export-csv`) | Valid date range with 0 matching invoices | Reject `422` (`ERR_EMPTY_EXPORT_DATASET`); no empty CSV written |

## 4. Regex, File Path & Format Boundaries

| Test ID | Target Field / Schema | Boundary Input | Expected Outcome |
| :--- | :--- | :--- | :--- |
| `BT-FMT-01` | `Invoice.invoiceNumber` | `"INV-2026-001"`, `"INV-2026-1000"` vs `"INV-26-01"` | Valid on 4-digit year + 3+ digits; reject malformed |
| `BT-FMT-02` | `StudioProfile.logoPath` | `"C:\a.png"`, `"C:\a.JPEG"` vs `"C:\a.gif"`, `"C:\a.exe"` | Accept `.png`/`.jpg`/`.jpeg` (case-insensitive); reject others `422` |
| `BT-FMT-03` | `RestoreDatabaseRequest.sourceBackupPath` | `"D:\b.db"`, `"D:\b.SQLITE"` vs `"D:\b.txt"` | Accept `.db`/`.sqlite`; reject `.txt` `422` |
| `BT-FMT-04` | `ReleaseManifest.sha256Checksum` | 63 hex chars, 64 hex chars, 65 hex chars, non-hex `'g'` | Accept only exact 64 hex chars (`^[a-fA-F0-9]{64}$`) |
| `BT-FMT-05` | `ReleaseManifest.releaseTag` | `"v1.0.0"` vs `"1.0.0"` vs `"v1.0"` | Accept only `^v\d+\.\d+\.\d+$` |

## 5. Stage 4 State, Security & Recovery Boundaries

| Test ID | Target Operation | Boundary Scenario | Expected Outcome |
| :--- | :--- | :--- | :--- |
| `BT-ST4-01` | `POST /system/demo-data/seed` | DB has 1 existing client and `forceReset = false` | Reject `409` (`ERR_WORKSPACE_NOT_EMPTY`); existing records untouched |
| `BT-ST4-02` | `POST /system/demo-data/seed` | Empty DB with `forceReset = false` | Accept `200`; emits `system.demo_data.seeded` (`schemaVersion: "4.0"`) |
| `BT-ST4-03` | `POST /system/migrations/apply` | `pendingCount == 0` (already at latest schema version) | Idempotent `200`; no duplicate backup or schema change |
| `BT-ST4-04` | `POST /system/migrations/apply` | Simulated SQL error mid-migration | Transaction rolls back, pre-migration backup intact, emits `system.migration.failed`, returns `500` (`ERR_MIGRATION_FAILED`) |
| `BT-ST4-05` | `POST /reports/revenue/export-csv` | Client name `"=HYPERLINK(\"http://bad\")"` or `"+CMD"` | Cell sanitized with leading `'` / safe quoting to block Excel formula injection |


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 4/boundary_tests_stage_4|Updated Version]].