# Stage 4 Boundary & Edge-Case Test Matrix (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE4-BOUNDARY-TESTS` |
| **Contract Version** | `1.0.3-stage4` |
| **Working Project** | `StudioBench` (`%LocalAppData%\StudioBench\studio.db`) |
| **Covers** | Stage 1–4 Validation ([[Contracts/Stage 4/validation_requirements_stage_4\|validation_requirements_stage_4.md]]), OpenAPI 3.0.3 Constraints ([[Contracts/Stage 4/openapi_stage_4\|openapi_stage_4.md]]), SQLite `CHECK` Limits, Events ([[Contracts/Stage 4/events_stage_4\|events_stage_4.md]]) & Safety Guards (`33` Boundary Tests: `29` Core + `4` Variant Cases) |
| **UI & Print Design Spec** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] (adapted from `https://github.com/bryllim/bryl-minimal-design`) |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

## 1. String Length & Trimming Boundaries

| Test ID | Target Field / Endpoint | Boundary Input | Expected Outcome |
| :--- | :--- | :--- | :--- |
| `BT-STR-01` | `Client.fullName` (`POST /clients`) | `"A"` (1 char) or `"   "` (whitespace only) | Reject `422` (`ERR_VALIDATION_FAILED`, rule `MIN_LENGTH` / `REQUIRED` after trim; minLength 2) |
| `BT-STR-02` | `Client.fullName` (`POST /clients`) | `"Jo"` (2 chars) and 100-char string | Accept `201` (exact lower and upper bounds) |
| `BT-STR-03` | `Client.fullName` (`POST /clients`) | 101-char string | Reject `422` (`ERR_VALIDATION_FAILED`, rule `MAX_LENGTH`, maxLength 100) |
| `BT-STR-04` | `Project.title` (`POST /projects`) | `"AB"` (2 chars) vs `"ABC"` (3 chars) vs 151 chars | Reject `422` on 2 & 151 chars; accept `201` on 3 chars |
| `BT-STR-05` | `UpdateStudioProfileRequest.currencySymbol` (`PUT /studio/profile`) | `""` (0 chars), `"₱"` (1 char), `"PHP$1"` (5 chars), `"123456"` (6 chars) | Reject `422` on 0 & 6 chars; accept `200` on 1 & 5 chars |

## 2. Numeric, Money & Quantity Boundaries

| Test ID | Target Field / Endpoint | Boundary Input | Expected Outcome |
| :--- | :--- | :--- | :--- |
| `BT-NUM-01` | `Project.agreedRate` (`POST /projects`) | `-0.01`, `0.00`, `9999999.99`, `10000000.00` | Reject `422` (rule `RANGE` and SQLite `CHECK`) on `-0.01` & `10000000.00`; accept `0.00` & `9999999.99` |
| `BT-NUM-02` | `Project.maxRevisions` (`POST /projects`) | `-1`, `0`, `99`, `100` | Reject `422` on `-1` & `100`; accept `0` & `99` |
| `BT-NUM-03` | `InvoiceItem.quantity` (`POST /invoices`) | `0`, `1`, `9999`, `10000` | Reject `422` on `0` & `10000`; accept `1` & `9999` |
| `BT-NUM-04` | `RecordPaymentRequest.amountPaid` (`POST /invoices/{id}/payments`) | `0.00`, `0.01`, exact `remainingBalance` (up to `99999999999.99`, `multipleOf: 0.01`), `remainingBalance + 0.01` | Reject `422` on `0.00` (`ERR_VALIDATION_FAILED`, `RANGE` under `minimum: 0` + `exclusiveMinimum: true`) and `+0.01` (`ERR_OVERPAYMENT_NOT_ALLOWED`); accept `0.01` and exact balance (transitions to `Paid`) |
| `BT-NUM-05` | `Project.revisionsUsed` (`POST /projects/{id}/revisions`) | Post-increment `revisionsUsed == maxRevisions` vs `maxRevisions + 1` (allowed even when pre-increment `revisionsUsed >= maxRevisions`) | At equality: emits only `project.revision.logged`; at `+1`: emits both `project.revision.logged` and `project.revision.limit_exceeded` |

## 3. Date & Overdue Boundaries

| Test ID | Target Field / Endpoint | Boundary Input | Expected Outcome |
| :--- | :--- | :--- | :--- |
| `BT-DAT-01` | `Invoice.dueDate` (`POST /invoices`) | `dueDate == issueDate` vs `dueDate == issueDate - 1 day` | Accept `201` on equality; reject `422` (`ERR_VALIDATION_FAILED`, rule `DATE_ORDER`) on `-1 day` |
| `BT-DAT-02` | `Invoice.isOverdue` (computed) | `today == dueDate` vs `today == dueDate + 1 day` (on `Unpaid` & `Partial`) | `isOverdue = false` on due date; at `+1 day`, `isOverdue = true` (`Unpaid` transitions to `Overdue`; `Partial` preserves `Partial` status) |
| `BT-DAT-03` | `ExportRevenueCsvRequest` (`POST /reports/revenue/export-csv`) | `toDate == fromDate` vs `toDate == fromDate - 1 day` (inclusive filter on `Invoice.issueDate`; `Draft` always excluded) | Accept `200` on single-day range (if matching issued rows exist); reject `422` (`ERR_INVALID_DATE_RANGE`, rule `DATE_ORDER`) on `-1 day` |
| `BT-DAT-04` | `ExportRevenueCsvRequest` (`POST /reports/revenue/export-csv`) | Valid date range with 0 matching invoices (or only `Draft`/`Void` rows when `includeVoided: false`) | Reject `422` (`ERR_EMPTY_EXPORT_DATASET`, rule `EMPTY_DATASET`); no empty CSV written |

## 4. Regex, File Path & Format Boundaries

| Test ID | Target Field / Schema | Boundary Input | Expected Outcome |
| :--- | :--- | :--- | :--- |
| `BT-FMT-01` | `Invoice.invoiceNumber` | `"INV-2026-001"`, `"INV-2026-1000"` vs `"INV-26-01"` | Valid on 4-digit year + 3+ digits; reject malformed (`PATTERN`) |
| `BT-FMT-02` | `StudioProfile.logoPath` / `UpdateStudioProfileRequest.logoPath` | `"C:\a.png"`, `"C:\a.JPEG"` vs `"C:\a.gif"`, `"C:\a.exe"` (`\.(?:[pP][nN][gG]\|[jJ][pP][eE]?[gG])$`) | Accept `.png`/`.jpg`/`.jpeg` (case-insensitive); reject others `422` (`PATTERN`); missing/corrupt image file degrades gracefully per [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] |
| `BT-FMT-03` | `RestoreDatabaseRequest.sourceBackupPath` | `"D:\b.db"`, `"D:\b.SQLITE"` vs `"D:\b.txt"` (`\.(?:[dD][bB]\|[sS][qQ][lL][iI][tT][eE])$`) | Accept `.db`/`.sqlite` (case-insensitive); reject `.txt` or backup path matching active `studio.db` `422` (`PATTERN` / validation) |
| `BT-FMT-04` | `ReleaseManifest.sha256Checksum` & `MigrationRecord.checksum` | 63 hex chars, 64 hex chars, 65 hex chars, non-hex `'g'` | Accept only exact 64 hex chars (`^[a-fA-F0-9]{64}$`) |
| `BT-FMT-05` | `ReleaseManifest.releaseTag` & `installerFileName` | `"v1.0.0"` vs `"1.0.0"` vs `"v1.0"`; `"StudioBench-Setup-v1.0.0.exe"` | Accept only `^v\d+\.\d+\.\d+$` and `^StudioBench-Setup-v\d+\.\d+\.\d+\.exe$` |

## 5. Stage 4 State, Security & Recovery Boundaries (`10` Tests)

| Test ID | Target Operation | Boundary Scenario | Expected Outcome |
| :--- | :--- | :--- | :--- |
| `BT-ST4-01` | `POST /system/demo-data/seed` | Demo DB has 1 existing client (or invoice) and `forceReset = false` | Reject `409` (`ERR_WORKSPACE_NOT_EMPTY`); existing records untouched |
| `BT-ST4-02` | `POST /system/demo-data/seed` | Empty `demo.db` with `forceReset = false` | Accept `200`; emits `system.demo_data.seeded` (`schemaVersion: "4.0"`) |
| `BT-ST4-03` | `POST /system/migrations/apply` | `pendingCount == 0` (already at latest `PRAGMA user_version`) | Idempotent `200`; skips duplicate pre-migration backup and suppresses `system.migration.applied` |
| `BT-ST4-04` | `POST /system/migrations/apply` | Simulated SQL error mid-migration | Transaction rolls back, `%LocalAppData%\StudioBench\backups\pre-v{target}.db` intact, emits `system.migration.failed` (`schemaVersion: "4.0"`), returns `500` (`ERR_MIGRATION_FAILED`) |
| `BT-ST4-05` | `POST /reports/revenue/export-csv` | Client/project/notes cell starting with `=`, `+`, `-`, `@`, `\t`, or `\r` (e.g., `"=HYPERLINK(\"http://bad\")"`, `"+CMD"`) | OWASP CSV formula neutralization prefixes cell with `'` and applies RFC 4180 quoting |
| `BT-ST4-06` | `POST /invoices` (or any write op) | Active external SQLite writer lock exceeds `5000 ms` `PRAGMA busy_timeout` | Rejects cleanly with `503` (`ERR_DATABASE_LOCKED`), leaves transaction uncommitted, logs sanitized error via `AppLogger` without app crash |
| `BT-ST4-07` | `POST /studio/restore` | Selected backup fails `PRAGMA foreign_key_check;` or cross-table `Invoices.ClientId != Projects.ClientId`, or fails post-swap verification | Pre-swap failure rejects with `422` (`ERR_INVALID_BACKUP_FILE`); post-swap verification failure atomically restores prior `studio.db` via same-volume `File.Replace` & recovery marker per [[Docs/database_schema#6. Backup, Restore & Schema Evolution]] |
| `BT-ST4-08` | `IInvoiceService.RefreshOverdueStatuses()` | Startup, cross-midnight, and repeated manual scans on same local calendar day (`today > dueDate` on `Unpaid` & `Partial`) | Persists `Invoices.LastOverdueAlertDate` and emits `invoice.status.overdue_detected` at most once per `(invoiceId, localDate)` (re-eligible next local day) |
| `BT-ST4-09` | `GET /studio/profile` vs `PUT /studio/profile` | Fresh DB returns `ownerName: ""` (`isConfigured: false`) vs submitting `""` or `"A"` via `PUT` (`UpdateStudioProfileRequest`) | `GET` returns `200` (`isConfigured: false`); `PUT` rejects `< 2` chars with `422` (`ERR_VALIDATION_FAILED`, `MIN_LENGTH`/`REQUIRED`); valid `2..100` `PUT` sets `isConfigured: true` |
| `BT-ST4-10` | Demo clear and confirmed force-reset | Populate both live and demo workspaces, with overlapping IDs. Capture live invoice numbers, rows, branding and next number. Also try an absent demo and a demo path aliasing live. | Clear only demo rows and retain its profile/history. Live data and the next live invoice number are unchanged after both operations. Absent demo clears with zero counts. Alias fails closed before any write. |

## 6. Stage 4 Required Variant Boundary Cases (`4` Tests)

| Test ID | Base Case / Area | Variant Scenario | Expected Outcome |
| :--- | :--- | :--- | :--- |
| `BT-NUM-04B` | `BT-NUM-04` (`CreateInvoice` / `UpdateDraftInvoice` / `RecordPayment`) | Accept an invoice totaling `99,999,999,999.99` and settle the whole amount; reject create and draft edit at one cent above that limit (`+0.01`, e.g., two lines of `9,999 × 9,999,999.99`); round-trip `0.01` and `99,999,999,999.99` through `INTEGER` minor-unit cent storage | Accepted at cap (`<= 99,999,999,999.99`); rejected `422 ERR_VALIDATION_FAILED` (`items`, `RANGE`) above cap preserving draft, `INV-YYYY-NNN` sequence, and event count; exact `0.01` and `99,999,999,999.99` integer-cent round-trip |
| `BT-ST4-06B` | `BT-ST4-06` (Concurrent SQLite Writers) | Start two independent writer connections at a barrier: race two valid invoice creations for the same calendar year; race two full-balance payments against the same invoice | Both creations commit once with consecutive unique `INV-YYYY-NNN` numbers; one payment commits (`Paid`), while the second rejects cleanly under payment/state rules after rereading committed balance; stored sum, status, sequence, and post-commit events match (retaining the separate `503` timeout scenario in `BT-ST4-06`) |
| `BT-ST4-07B` | `BT-ST4-07` (Restore Indexes, Interruption & Version Checks) | Remove `UX_Invoices_InvoiceNumber` from an otherwise healthy staged copy, then substitute an index with the same name and wrong columns; interrupt process before and after `File.Replace`; open a newer `PRAGMA user_version` database | Both index defects fail pre-replacement (`422 ERR_INVALID_BACKUP_FILE`); startup pre-init recovery resolves durable marker to original data cleanly; opening a newer-version file leaves its bytes and `SchemaMigrations` untouched |
| `BT-ST4-09B` | `BT-ST4-09` (Currency Lock, Issued Snapshot & Atomic Exports) | Change `currencySymbol` before creating financial records, then attempt change after first project or invoice; issue invoice, modify branding/contact/logo/payment instructions, re-export PDF; inject write failure before PDF/CSV placement | Pre-activity currency change returns `200`; post-activity change returns `409 ERR_INVALID_STATE_TRANSITION`; re-exported PDF preserves initial `IssuedPresentationJson`; injected PDF/CSV write failure leaves prior destination byte-for-byte intact and suppresses success events |

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream Stage 3:** [[Contracts/Stage 3/validation_requirements_stage_3|validation_requirements_stage_3.md]]
- **Peer Stage 4:** [[Contracts/Stage 4/contracts_stage_4|contracts_stage_4.md]], [[Contracts/Stage 4/validation_requirements_stage_4|validation_requirements_stage_4.md]], [[Contracts/Stage 4/openapi_stage_4|openapi_stage_4.md]], [[Contracts/Stage 4/events_stage_4|events_stage_4.md]], [[Contracts/Stage 4/events_schema_stage_4|events_schema_stage_4.md]], [[Contracts/Stage 4/examples_stage_4|examples_stage_4.md]], [[Contracts/Stage 4/handoff_stage_4|handoff_stage_4.md]]
- **Docs:** [[Docs/database_schema|database_schema.md]], [[Docs/prd|prd.md]], [[Docs/trd|trd.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Original Archive:** [[Original/Contracts/Stage 4/boundary_tests_stage_4|Original Pre-Reconciliation Snapshot]]

