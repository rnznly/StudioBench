# GitHub Issue Spec — `[P3B] Implement Invoices, Payments, Voiding, Overdue Sync, QuestPDF A4 Export & Stage 2 Restore`

| Field | Value |
| :--- | :--- |
| **Issue Title** | `[P3B] Implement Invoices, Payments, Voiding, Overdue Sync, QuestPDF A4 Export & Stage 2 Restore` |
| **Labels** | `phase-3`, `p3b`, `invoices`, `questpdf`, `sqlite`, `stage-2`, `winforms` |
| **Assignees** | `@SamHambunan` (`Sam Hambunan` — Backend & Stage 2 Contracts, Track B1), `@rnznly` (`Reenznly` — WinForms UI & QuestPDF, Track B2) |
| **QA Reviewer** | `@tuboa2` (`Efren Pongase` — Backend, QA & Documentation) |
| **Branch** | `feat/invoices-pdf` |
| **Dependency** | `Depends on: P3A` (`feat/projects-revisions` merged to `main`) |
| **Repository** | `https://github.com/rnznly/StudioBench` |
| **Contracts & Specs** | [[Contracts/Phase 3/phase_3_overview\|phase_3_overview.md]] · [[Contracts/Stage 2/contracts_stage_2\|Stage 2 Contracts]] (`1.0.3-stage2`) · [[Contracts/Stage 2/openapi_stage_2\|Stage 2 OpenAPI]] · [[Docs/database_schema\|database_schema.md]] §6 · [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] §7 |

---

## Copy-Paste GitHub Issue Body

### 1. Agent Context Summary
With **P3A** (`feat/projects-revisions`) merged into `main`, `StudioBench` has live Settings, Clients, Dashboard, and Projects — leaving `InvoicesView` (`Ctrl+4`) as the final `Phase3PlaceholderView` plus Stage 2's Void, Restore, Client Financial Summary, Health, and QuestPDF A4 export capabilities.

Slice **P3B** (`feat/invoices-pdf`, **Slice 4** of [`Docs/mvp_implementation_plan.md`](https://github.com/rnznly/StudioBench/blob/main/Docs/mvp_implementation_plan.md) + Stage 2 hardening) completes all remaining **Stage 1 + Stage 2** runtime contracts (`1.0.3-stage2`, `32` operations across `22` OpenAPI paths, `25` events, `10` error codes) across two non-overlapping tracks (`Track B1` before `Track B2`):

- **Track B1 (`@SamHambunan` — `1.0.3-stage2` Contract Cutover, Repositories, Business Services, QuestPDF Renderer & Restore):**
  - Upgrade `StudioBench.Contracts/` and `StudioBench.Models/` cleanly from `1.0.3-stage1` to `1.0.3-stage2` (adding `InvoiceStatus.Void`, `Invoice.VoidReason`, `VoidInvoiceRequest`, `ClientFinancialSummary`, `SystemHealth`, `RestoreDatabaseRequest`, `IDatabaseHealthService`, `IStudioService.RestoreDatabaseBackup`, `IClientService.GetClientById`/`GetClientSummary`, `IInvoiceService.GetInvoiceById`/`VoidInvoice`, `ERR_INVALID_BACKUP_FILE`, `ERR_DATABASE_LOCKED`, `DomainEventSources.AppLogger`, and all 25 Stage 2 event constants + `"2.0"` schema alignment) and update `ContractCatalogService` / `SolutionScaffoldSmokeTests` cleanly.
  - Add `CommandTimeout = 5` & `PRAGMA busy_timeout = 5000;` on `SqliteConnectionFactory` mapping SQLite lock timeouts (`SQLITE_BUSY` / `SQLITE_LOCKED`) to `503 ERR_DATABASE_LOCKED`.
  - Implement `InvoiceRepository`, `PaymentRepository`, `InvoiceService`, `PdfExportService` (Light-theme A4 QuestPDF rendered from `IssuedPresentationJson` using sibling-temp atomic placement -> `ExportResult`), `StudioService.RestoreDatabaseBackup` (wiring `ReferenceSchemaValidator` & `RestoreRecoveryGuard` via same-volume `File.Replace`), `DatabaseHealthService` (`GetSystemHealth`), and `ClientService.GetClientById` / `GetClientSummary`.
- **Track B2 (`@rnznly` — `InvoicesView`, Modals, Clients Financial Drawer, Settings Restore UI, QuestPDF Fonts & Live Overdue Sync):**
  - Replace the Invoices `Phase3PlaceholderView` (`Ctrl+4`) with `InvoicesView` (ledger, status filters incl. `UNPAID/OPEN` & `OVERDUE`, `new invoice`, `edit draft →`, `issue →`, `log payment →`, `void`, `export pdf ↗`, and `2px` `Ink`-bordered `! OVERDUE` pill on both `Overdue` and past-due `Partial`).
  - Add `ClientsView` (`02 — client detail` financial summary drawer calling `IClientService.GetClientSummary`), enable `restore database →` inside `SettingsView` (confirmation + full reload on `studio.database.restored`), register bundled `.ttf` fonts with `QuestPDF.Drawing.FontManager` in `Program.cs`, and wire startup/demand `IInvoiceService.RefreshOverdueStatuses()` in `Program.cs` & `DashboardView` + `QuickAddInvoiceRequested` in `MainShellForm`.

---

### 2. Exact File Ownership & Boundaries

| Track / Role | Owned Files (Create / Modify) | Strict Do-Not-Touch Boundary |
| :--- | :--- | :--- |
| **Track B1 (`@SamHambunan`)** | `src/StudioBench/Contracts/` (`ErrorCodes.cs`, `DomainEventTypes.cs`, `DomainEventSources.cs`, `IDatabaseHealthService.cs`, `IStudioService.cs`, `IClientService.cs`, `IInvoiceService.cs`), `src/StudioBench/Models/` (`Enums.cs`, `InvoiceDtos.cs`, `ClientDtos.cs`, `SystemDtos.cs`, `DomainEventEnvelope.cs`, `ContractCatalog.cs`, `BootstrapRuntimeInfo.cs`), `src/StudioBench/Data/` (`SqliteConnectionFactory.cs`, `Repositories/InvoiceRepository.cs`, `Repositories/PaymentRepository.cs`, `Repositories/ClientRepository.cs`, `Repositories/StudioProfileRepository.cs` if needed for restore), `src/StudioBench/Services/` (`InvoiceService.cs`, `PdfExportService.cs`, `Pdf/InvoicePdfDocument.cs`, `DatabaseHealthService.cs`, `StudioService.cs`, `ClientService.cs`, `ContractCatalogService.cs`, `AppBootstrapService.cs`, `AppLogger.cs` if publishing `system.error.logged`), `tests/StudioBench.Tests/` (`SolutionScaffoldSmokeTests.cs`, `InvoiceServiceTests.cs`, `PdfExportServiceTests.cs`, `RestoreAndHealthTests.cs`) | Do **not** edit `Forms/Views/ProjectsView.cs`, `ProjectService.cs`, `DeliverableRepository.cs`, WinForms UI forms (`Forms/**` owned by Track B2), or Phase 4 CSV/Diagnostics/DemoSeed/InnoSetup artifacts |
| **Track B2 (`@rnznly`)** | `src/StudioBench/Forms/Views/InvoicesView.cs`, `src/StudioBench/Forms/Modals/{InvoiceEditorModal,RecordPaymentModal,VoidInvoiceModal}.cs`, `src/StudioBench/Forms/Views/ClientsView.cs` (`02 — client detail` financial summary panel), `src/StudioBench/Forms/Views/SettingsView.cs` (`restore database →` workflow + `studio.database.restored` reload), `src/StudioBench/Forms/Views/DashboardView.cs` (`QuickAddInvoiceRequested`, live overdue refresh), `src/StudioBench/Forms/MainShellForm.cs` (replace `_invoicesView` placeholder, reload all 5 views on `studio.database.restored`, delete `Phase3PlaceholderView.cs` if unused), `src/StudioBench/Program.cs` (QuestPDF font registration, inject `InvoiceService`/`PdfExportService`, execute `RefreshOverdueStatuses()` at startup), `tests/StudioBench.Tests/MainShellAndViewsTests.cs` (`InvoicesViewInstance`), and `tests/StudioBench.Tests/InvoicesViewTests.cs` | Do **not** alter `Data/schema.sql`, `Contracts/Stage 1..4/*`, or Phase 4 features (`IReportExportService`, CSV, Diagnostics bundle, `DemoSeedService`, `33`-test Stage 4 boundary suite, `setup.iss`) |
| **QA Reviewer (`@tuboa2`)** | Review PR diff & run full verification suite before merge to `main` | Formal Gate B QA & companion docs run in **P3C** after merge |

---

### 3. Technical Contract & Critical Pitfalls (Read Before Coding)

1. **Gap-Free Sequential `INV-YYYY-NNN`, Same-Currency & C# `decimal` Math:**
   - Compute line totals (`Math.Round(qty * unitPrice, 2, MidpointRounding.AwayFromZero)`) and invoice total (`SUM(lineTotal)`) strictly in C# `decimal` (`MoneyConverter`), rejecting totals `> 99999999999.99m` (`422 ERR_VALIDATION_FAILED`, `items`, `RANGE`) **before** allocating `InvoiceNumber` or modifying SQLite inside a `BEGIN IMMEDIATE` transaction.
   - `InvoiceNumber` (`^INV-\d{4}-\d{3,}$`) is derived per `IssueDate.Year`, zero-padded to >= 3 digits, gap-free (`Invoices` are never hard-deleted), catching collisions as `409 ERR_DUPLICATE_INVOICE_NO`.
   - `CreateInvoice` and `UpdateDraftInvoice` require an active non-archived client (`409 ERR_INVALID_STATE_TRANSITION` if archived), optional `ProjectId` owned by that `ClientId` (`422 ERR_VALIDATION_FAILED` on mismatch), `DueDate >= IssueDate` (`DATE_ORDER`), `Items.Count >= 1` (`MIN_ITEMS`), and snapshot `StudioProfile.CurrencySymbol` onto `Invoices.CurrencySymbol` (matching trigger `TR_Invoices_LockCurrency`).
   - Issuing (`Draft -> Unpaid`, or `Overdue` when `today > dueDate`) via `CreateInvoice(Unpaid)`, `UpdateDraftInvoice(..., Unpaid)`, or `IssueInvoice(invoiceId)` **requires `TotalAmount > 0.00m`** (`422 ERR_INVOICE_EMPTY`) and **captures `IssuedPresentationJson` cleanly** (never mutated afterward — enforced by trigger `TR_Invoices_RetainPresentation`).
2. **Payments, Past-Due `Partial`, Overdue Deduplication & Safe Voiding:**
   - `RecordPayment(invoiceId, request)` is permitted only when `Status` is `Unpaid`, `Partial`, or `Overdue` (`409 ERR_INVALID_STATE_TRANSITION` on `Draft`, `Paid`, `Void`), validates `0 < AmountPaid <= RemainingBalance` (`422 ERR_OVERPAYMENT_NOT_ALLOWED` if greater), runs balance reads + payment insert inside one write transaction, sets `Status = Paid` when `RemainingBalance == 0.00m` (`invoice.payment.recorded` then `invoice.status.paid_in_full`), or keeps **`Status = Partial` with `IsOverdue = today > DueDate`**! No event on failure.
   - `IInvoiceService.RefreshOverdueStatuses()` promotes `Unpaid` invoices with `today > DueDate` to `Overdue`, keeps past-due `Partial` invoices at `Status = Partial` (`IsOverdue = true`), and emits `invoice.status.overdue_detected` **at most once per `(invoiceId, localDate)`** stored via `Invoices.LastOverdueAlertDate` (`yyyy-MM-dd`).
   - `VoidInvoice(invoiceId, reason)` succeeds **only when `Status IN {Draft, Unpaid, Overdue}` AND `AmountPaid == 0.00m`** (rejecting `Partial`, `Paid`, `Void` with `409 ERR_INVALID_STATE_TRANSITION`), trims `reason` (max `200`, blank -> `null`) onto `VoidReason`, clears `IsOverdue`, excludes `Draft` & `Void` from all `DashboardSummary` and `ClientFinancialSummary` metrics (`Draft`/`Paid`/`Void` excluded from `totalUnpaidAmount`), and emits `invoice.status.voided`.
3. **QuestPDF Light-Theme A4 Export & Sibling-Temp Atomic Placement:**
   - Follow [`Docs/CodeAnastasyaMinimal.md`](https://github.com/rnznly/StudioBench/blob/main/Docs/CodeAnastasyaMinimal.md) §7 (`210 × 297 mm` A4, **always Light palette `#ffffff`/`#0a0a0a`/`#6e6e6e`**, never `#a3a3a3` text).
   - Validate `outputPath` matches `\.(?:[pP][dD][fF])$`; reject `Draft` or `Void` invoices with `409 ERR_INVALID_STATE_TRANSITION` and zero-total invoices with `422 ERR_INVOICE_EMPTY`.
   - Render issuer identity, studio logo, bill-to client details, and payment instructions strictly from `Invoices.IssuedPresentationJson` captured at issuance (showing live paid amount & remaining balance alongside), catching missing/corrupt logo files safely without throwing.
   - Generate into a unique sibling temp file, flush/close cleanly, then atomically replace/move into `outputPath` so cancellation or I/O errors never corrupt an existing file, returning `ExportResult` (`outputPath`, `bytesWritten`, `rowCount: null`) and publishing `invoice.pdf.exported`.
   - Register all 7 `Assets/Fonts/*.ttf` streams cleanly with `QuestPDF.Drawing.FontManager.RegisterFont` during `Program.cs` startup (guarded so missing test fonts degrade safely).
4. **Stage 2 Safe SQLite Restore (`POST /studio/restore`) & `IDatabaseHealthService`:**
   - Implement [`Docs/database_schema.md`](https://github.com/rnznly/StudioBench/blob/main/Docs/database_schema.md) §6 using `SqliteConnectionFactory.AcquireWorkspaceLock()`, staging the `.db`/`.sqlite` source on the live volume, validating `PRAGMA user_version`, `PRAGMA integrity_check == ok`, `PRAGMA foreign_key_check;`, `ReferenceSchemaValidator`, `Invoices.ClientId == Projects.ClientId`, valid `IssuedPresentationJson`/currency agreements, quiescing pools, writing `RestoreRecoveryGuard` marker, executing same-volume `File.Replace`, re-verifying (rolling back automatically to `ERR_STORAGE_IO` on post-swap verification failure), deleting temp/marker on success, and emitting `studio.database.restored` -> triggering full reload across all 5 WinForms views (`MainShellForm` header + active views). Invalid backup candidates reject pre-swap with `422 ERR_INVALID_BACKUP_FILE`.
5. **SQLite Busy Guard & Stage 2 Event Publishing:**
   - Configure `CommandTimeout = 5` and `PRAGMA busy_timeout = 5000;` on opened SQLite connections; translate busy/lock `SqliteException` (`SQLITE_BUSY = 5`, `SQLITE_LOCKED = 6`) cleanly to `503 ERR_DATABASE_LOCKED`.
   - Ensure `AppLogger` avoids recursive event loops when publishing `system.error.logged` (`InMemoryEventBus` subscriber exception handling must not recurse).
   - Keep `MainShellForm` default/optional constructors working so all existing `MainShellAndViewsTests` and `Phase2QaAuditTests` stay compatible.

---

### 4. Acceptance Criteria Checklist
- [ ] `StudioBench.Contracts` & `StudioBench.Models` cleanly upgrade to `1.0.3-stage2` (`22` paths / `32` ops semantics, `10` error codes, `25` events, `InvoiceStatus.Void`, `ClientFinancialSummary`, `SystemHealth`, `IDatabaseHealthService`), and `SolutionScaffoldSmokeTests` passes cleanly.
- [ ] `InvoiceRepository`, `PaymentRepository`, `InvoiceService`, and validators pass tests covering gap-free `INV-YYYY-NNN`, `> 99,999,999,999.99` total guard, C# `decimal` rounding, Draft editing (`PUT`), `IssuedPresentationJson` immutability, partial/full payment + past-due `Partial`, overpayment guard (`422`), voiding (`409` on `Partial`/`Paid`/`Void`), and daily deduplicated `RefreshOverdueStatuses()`.
- [ ] `PdfExportService` generates Light-theme A4 QuestPDF invoices from `IssuedPresentationJson` using registered offline fonts, handles missing/corrupt logos gracefully, writes via sibling-temp atomic placement, returns `ExportResult`, and emits `invoice.pdf.exported`.
- [ ] `StudioService.RestoreDatabaseBackup` + `DatabaseHealthService` + `SettingsView` `restore database →` flow validate corrupt/unrecognized/bad-FK/bad-currency backups pre-swap (`422 ERR_INVALID_BACKUP_FILE`), atomically swap with `File.Replace` + `RestoreRecoveryGuard`, handle busy locks (`503 ERR_DATABASE_LOCKED`), and refresh all 5 WinForms views on `studio.database.restored`.
- [ ] `InvoicesView` (`Ctrl+4`), `InvoiceEditorModal`, `RecordPaymentModal`, `VoidInvoiceModal`, `ClientsView` `02 — client detail` financial summary drawer, and `Program.cs` startup `RefreshOverdueStatuses()` match `CodeAnastasyaMinimal.md` AA/HighContrast/DPI rules and live-sync `DashboardView`.
- [ ] `node tests/validate-contracts.cjs`, `python tests/validate_reference_schema.py -v`, `dotnet build StudioBench.sln -c Release --no-restore` (`0` warnings, `0` errors), and `dotnet test StudioBench.sln -c Release --no-build --verbosity normal` pass `100%`.

---

### 5. Verification Commands
```powershell
python tests/validate_reference_schema.py -v
node tests/validate-contracts.cjs
dotnet restore StudioBench.sln
dotnet build StudioBench.sln -c Release --no-restore
dotnet test StudioBench.sln -c Release --no-build --verbosity normal
```

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Phase 3 Slice Specs:** [[Contracts/Phase 3/phase_3_overview|phase_3_overview.md]] · [[Contracts/Phase 3/P3A/p3a_github_issue|p3a_github_issue.md]] · [[Contracts/Phase 3/P3C/p3c_github_issue|p3c_github_issue.md]]
- **Stage 2 Contracts & Design:** [[Contracts/Stage 2/contracts_stage_2|contracts_stage_2.md]] · [[Contracts/Stage 2/openapi_stage_2|openapi_stage_2.md]] · [[Contracts/Stage 2/events_stage_2|events_stage_2.md]] · [[Contracts/Stage 2/validation_requirements_stage_2|validation_requirements_stage_2.md]] · [[Docs/database_schema|database_schema.md]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
