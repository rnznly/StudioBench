# UI & Print Wireframes — CodeAnastasya Minimal (`StudioBench`)

> **Document Role:** Structural UI & Print Blueprints (`Docs/04-Wireframes/UI_and_Print_Wireframes.md`)  
> **Design System Reference:** [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]  
> **Implementation Targets:** `src/StudioBench/Forms/` (`MainShellForm`, `DashboardView`, `ClientsView`, `ProjectsView`, `InvoicesView`, `SettingsView`, Modals) & `Services/Pdf/InvoicePdfDocument.cs`

---

## 1. Visual Grammar Applied Across All Screens

- **Zero Accent Hue:** All states derive from `Background` (`#ffffff` Light / `#0c0c0f` Dark), `Ink` (`#0a0a0a` / `#f4f4f5`), `TextMuted` (`#6e6e6e` / `#8a8a92` — WCAG AA `>= 4.5:1`), `ControlBorder` (`#8c8c8c` / `#64646e` — SC 1.4.11 `>= 3.0:1`), and automatic Windows `HighContrast` `SystemColors`.
- **Single Inverted Focal Action:** Solid `Ink` button fill is reserved strictly for one primary CTA per view (`new client`, `new project`, `new invoice`, `save settings`).
- **Critical Alert Framing:** Multi-row or inline alerts (`! OVERDUE`, `! LIMIT EXCEEDED`) use a `Background` capsule pill with a `2px` solid `Ink` border, bold uppercase `Geist Mono` label, and a pulsing status dot (rendered statically when Windows Reduced Motion is active).
- **Filter Pill Accessibility (`MonochromeFilterPill`):** All `MonochromeFilterPill` controls support `TabStop`, measured font dimensions, `AccessibleName`/`AccessibleDescription`, and draw a `2px` `Ink` focus border when `Focused == true`.
- **Responsive Viewport (`ApplicationHighDpiMode.SystemAware`):** `MinimumSize = 800 x 440`; sidebar switches between `224px` (`>= 1024px`) and `60px` compact icon rail (`< 1024px`); `Ctrl+1..5` switches views cleanly while enforcing dirty-form prompts (`DirtyChangesPrompt`) on unsaved edits.

---

## 2. Shell Frame (`MainShellForm`)

```text
+----------------------------------+--------------------------------------------------------------------+
| [LOGO/MONO] studio name     [<]  | <ACTIVE VIEW CANVAS (Dock = Fill, AutoScroll = true)>              |
|             STUDIO WORKSPACE     |   (24px desktop padding / 16px compact padding)                    |
|                                  |                                                                    |
| 01 — WORKSPACE                   |                                                                    |
|   > dashboard     [Ctrl+1]       |                                                                    |
|     clients       [Ctrl+2]       |                                                                    |
|     projects      [Ctrl+3]       |                                                                    |
|     invoices      [Ctrl+4]       |                                                                    |
| -------------------------------- |                                                                    |
| 02 — STUDIO                      |                                                                    |
|     settings      [Ctrl+5]       |                                                                    |
|                                  |                                                                    |
| [ SYSTEM / LIGHT / DARK / HC ]   |                                                                    |
| ● OFFLINE LOCAL DB               |                                                                    |
+----------------------------------+--------------------------------------------------------------------+
|<---------- 224px (>=1024px) ---->|  (Collapses to 60px icon rail [DS / CL / PR / IN / ST] < 1024px)
```

---

## 3. Primary Views & Modal Blueprints

### 3.1 Dashboard (`DashboardView` — `Ctrl+1`)
```text
dashboard                                                                     [░ top-right halftone ░]
  + client →    + project →    + invoice →

01 — overview
--------------------------------------------------------------------------------------------------------
  ACTIVE PROJECTS       |  PENDING DELIVERABLES   |  TOTAL UNPAID BALANCE    |  OVERDUE INVOICES
  [ 04 ]                |  [ 09 ]                 |  [ ₱18,450.00 ]          |  [ 01 ]    ! OVERDUE
  view active →         |  view pending →         |  view unpaid →           |  view overdue →
--------------------------------------------------------------------------------------------------------
  (Reflows automatically into a 2 x 2 hairline-divided matrix below 960px logical width)

02 — upcoming deadlines (next 7 local days)
--------------------------------------------------------------------------------------------------------
  Roastery Identity                                                    2026-07-15         IN PROGRESS

03 — overdue invoices
--------------------------------------------------------------------------------------------------------
  INV-2026-004 · Bayan Roasters · ₱6,200.00                            2026-07-08         ! OVERDUE
```

### 3.2 Clients (`ClientsView` — `Ctrl+2` + `02 — client detail` & `ClientEditorModal`)
```text
clients
01 — directory
--------------------------------------------------------------------------------------------------------
  [ Search name, company, email...   ]   [ ] show archived                               [ new client ]
--------------------------------------------------------------------------------------------------------
  CLIENT               COMPANY            EMAIL                    ACTIVE PROJECTS   STATUS    [Actions]
> Mateo Villanueva     Bayan Roasters     mateo@bayanroasters.ph   2                 ACTIVE    [edit][..]
  Clara Santos         Studio Clara       clara@studioclara.ph     0                 ARCHIVED  [edit][..]
--------------------------------------------------------------------------------------------------------
02 — client detail
  Mateo Villanueva · Bayan Roasters
  [ ACTIVE / TOTAL PROJECTS: 2 / 3 ]  [ TOTAL BILLED: ₱45,000.00 ]  [ TOTAL PAID: ₱30,000.00 ]  [ UNPAID: ₱15,000.00 ]
  (Monetary totals in ClientFinancialSummary strictly exclude Draft and Void invoices)
```
*Modal (`ClientEditorModal`, `CancelButton`/`Escape`, `WorkingArea - 64` clamped):* Full Name (req), Company Name, Email (`ErrorProvider` icon gutter), Phone, Notes, `DirtyChangesPrompt` guard + Save / `cancel`.

### 3.3 Projects (`ProjectsView` — `Ctrl+3` + `ProjectEditorModal`)
```text
projects
01 — active work
--------------------------------------------------------------------------------------------------------
  (ALL) (ACTIVE) (PENDING DELIVERABLES) (LEAD) (IN PROGRESS) (FOR REVIEW) (COMPLETED) (ARCHIVED) [ new project ]
--------------------------------------------------------------------------------------------------------
  PROJECT                   CLIENT         STATUS       REV     DUE         RATE
> Roastery Identity         Bayan Co.      FOR REVIEW   3 / 2   2026-07-15  ₱45,000.00
--------------------------------------------------------------------------------------------------------
  SPLIT DETAIL PANE: Roastery Identity  [ FOR REVIEW ]  edit project →
    Status Transitions: [ InProgress ] [ Completed ] [ Archived ]
  02 — deliverables                         03 — revisions
  [ Add deliverable title...    ] [ add → ]   3 / 2 REVISIONS   [ +1 revision ]   [ ● ! LIMIT EXCEEDED ]
  [ ] Primary Wordmark SVG         [delete]   (2px solid Ink border on ! LIMIT EXCEEDED; static when Reduced Motion)
  [x] Packaging Mockups            [delete]
```

### 3.4 Invoices (`InvoicesView` — `Ctrl+4` + `InvoiceEditorModal` / `RecordPaymentModal` / `VoidInvoiceModal`)
```text
invoices
01 — ledger
--------------------------------------------------------------------------------------------------------
  (ALL) (UNPAID/OPEN) (OVERDUE) (DRAFT) (UNPAID) (PARTIAL) (PAID) (VOID)                 [ new invoice ]
--------------------------------------------------------------------------------------------------------
  INVOICE #      CLIENT          DUE         TOTAL       BALANCE     STATUS
> INV-2026-001   Bayan Co.       2026-07-13  ₱1,251.00   ₱1,051.00   PARTIAL [! OVERDUE]
--------------------------------------------------------------------------------------------------------
  SPLIT DETAIL PANE: INV-2026-001   [ PARTIAL ]  [ ! OVERDUE ]   Meta + optional VoidReason
    Action Bar: [ edit draft → ] [ issue → ] [ log payment → ] [ void ] [ export pdf ↗ ]
  LINE ITEMS:
    Brand Identity System   2 x ₱500.25 = ₱1,000.50
  02 — payments & export
    2026-07-11  BankTransfer  BPI-001  ₱200.00
    (Export banner shows saved PDF path / error message cleanly)
```

### 3.5 Studio Settings (`SettingsView` — `Ctrl+5`, Single `672px` Vertical Editorial Measure)
```text
settings
01 — studio profile
--------------------------------------------------------------------------------------------------------
  [ 60x60 Preview ]  [ choose logo → ]  [ clear logo ]
                     <logo path or fallback note>
  Studio Name          [ Kamunggay Creative                               ]
  Owner Name           [ Anastasya Santos                                 ]
  Email                [ hello@kamunggay.ph                               ]
  Phone                [ +63 917 555 0100                                 ]
  Currency Symbol      [ ₱ ]   (Locked after first project/invoice -> 409 error on change)
  Payment Instructions [ GCash / BPI Ref #001245                          ]
  [ save settings ]

02 — appearance
--------------------------------------------------------------------------------------------------------
  [ SYSTEM ]   [ LIGHT ]   [ DARK ]
  (Shows High Contrast override notice automatically when SystemInformation.HighContrast == true)

03 — local database
--------------------------------------------------------------------------------------------------------
  DB PATH: %LocalAppData%\StudioBench\studio.db
  Note: .db database backups export SQLite records only and do not bundle ui-prefs.json or external logo asset files.
  [ backup database ↗ ]   [ restore database → ]
  <status feedback banner>
```

---

## 4. Branded Print Blueprint (`InvoicePdfDocument` — Light A4 QuestPDF)

Exported invoices render strictly in Light-theme monochrome (`#ffffff` canvas, `#0a0a0a` primary ink, `#6e6e6e` micro-labels/headers) from the **immutable `IssuedPresentationJson` snapshot** (`schemaVersion = 1` + `logoBytesBase64` with path/wordmark fallback) paired with live database payment balances (`ShowEntire()` keeps payment notes & totals together):

```text
+---------------------------------------------------------------------------------+
| [46x46 Logo]  kamunggay creative                         [░░░ halftone 90x38 ░] |
|               Anastasya Santos                                         invoice  |
|               hello@kamunggay.ph · +63 917 555 0100               INV-2026-001  |
|                                                         [ PARTIAL · ! OVERDUE ] |
| ------------------------------------------------------------------------------- |
| 01 — BILL TO                                  02 — DETAILS                      |
| Mateo V. Villanueva                           ISSUE DATE   2026-07-10           |
| Bayan Roasters Co.                            DUE DATE     2026-07-13           |
| mateo@bayanroasters.ph                        PROJECT      Roastery Identity    |
| ------------------------------------------------------------------------------- |
| 03 — LINE ITEMS                                                                 |
| DESCRIPTION                                      QTY    UNIT PRICE   LINE TOTAL |
| ------------------------------------------------------------------------------- |
| Brand Identity System                              2       ₱500.25    ₱1,000.50 |
| Packaging Guidelines                               1       ₱250.50      ₱250.50 |
| ------------------------------------------------------------------------------- |
| 04 — PAYMENT INSTRUCTIONS                 +-----------------------------------+ |
| GCash / BPI Ref #001245                   | SUBTOTAL                ₱1,251.00 | |
|                                           | PAID                      ₱200.00 | |
|                                           | --------------------------------- | |
|                                           | BALANCE DUE             ₱1,051.00 | |
|                                           +-----------------------------------+ |
| ------------------------------------------------------------------------------- |
| GENERATED OFFLINE BY STUDIOBENCH · CODEANASTASYA MINIMAL             PAGE 1 / 1 |
+---------------------------------------------------------------------------------+
```

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Design System Spec:** [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Companion Docs:** [[Docs/01-SRS/SRS|SRS]] · [[Docs/02-Persona-and-Problem/Persona_and_Problem_Statement|Persona & Problem Statement]] · [[Docs/03-Diagrams/Architecture_and_State_Diagrams|Architecture & State Diagrams]] · [[Docs/testing-and-qa-stage-2|Stage 2 Testing & QA Report]]
