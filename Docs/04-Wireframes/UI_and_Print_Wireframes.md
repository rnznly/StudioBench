# UI & Print Wireframes — CodeAnastasya Minimal (`StudioBench`)

> **Document Role:** Structural UI & Print Blueprints (`Docs/04-Wireframes/UI_and_Print_Wireframes.md`)  
> **Design System Reference:** [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]  
> **Implementation Targets:** `src/StudioBench/Forms/` (`MainShellForm`, `DashboardView`, `ClientsView`, `ProjectsView`, `InvoicesView`, `SettingsView`, Modals) & `Services/Pdf/InvoicePdfDocument.cs`

---

## 1. Visual Grammar Applied Across All Screens

- **Zero Accent Hue:** All states derive from `Background` (`#ffffff` Light / `#0c0c0f` Dark), `Ink` (`#0a0a0a` / `#f4f4f5`), `TextMuted` (`#6e6e6e` / `#8a8a92` — WCAG AA `>= 4.5:1`), `ControlBorder` (`#8c8c8c` / `#64646e` — SC 1.4.11 `>= 3.0:1`), and automatic Windows `HighContrast` `SystemColors`.
- **Single Inverted Focal Action:** Solid `Ink` button fill is reserved strictly for one primary CTA per view (`new client`, `new project`, `new invoice`, `save settings`).
- **Critical Alert Framing:** Multi-row or inline alerts (`! OVERDUE`, `! LIMIT EXCEEDED`) use a `Background` pill with a `2px` solid `Ink` border, bold uppercase `Geist Mono` label, and a pulsing status dot (rendered statically when Windows Reduced Motion is active).
- **Responsive Viewport (`ApplicationHighDpiMode.SystemAware`):** `MinimumSize = 800 x 440`; sidebar automatically switches between `224px` (`>= 1024px`) and `60px` compact icon rail (`< 1024px`); `Ctrl+1..5` switches views cleanly while enforcing dirty-form prompts when leaving unsaved edits.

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
dashboard                                                                     (Geist Pixel, lowercase)
01 — overview
--------------------------------------------------------------------------------------------------------
  ACTIVE PROJECTS       |  PENDING DELIVERABLES   |  TOTAL UNPAID BALANCE    |  OVERDUE INVOICES
  [ 4 ]                 |  [ 9 ]                  |  [ ₱18,450.00 ]          |  [ 1 ]    ! OVERDUE
  InProgress/ForReview  |  Incomplete checklist   |  Unpaid+Partial+Overdue  |  Click to inspect ->
--------------------------------------------------------------------------------------------------------
  (Wraps cleanly into a 2 x 2 hairline-divided matrix below 960px logical width)

02 — upcoming deadlines (next 7 days)              03 — overdue invoices
-----------------------------------------          -----------------------------------------------------
  Roastery Identity     2026-07-15  IN PROGRESS      INV-2026-004   Bayan Co.   ₱6,200.00   [ ! OVERDUE ]

04 — quick actions
--------------------------------------------------------------------------------------------------------
  [ + new client -> ]     [ + new project -> ]     [ + new invoice -> ]
```

### 3.2 Clients (`ClientsView` — `Ctrl+2` + Detail Drawer & `ClientEditorModal`)
```text
clients
01 — client directory
--------------------------------------------------------------------------------------------------------
  [ Search name, company, email...   ]   [ ] show archived                               [ + new client ]
--------------------------------------------------------------------------------------------------------
  NAME                 COMPANY            EMAIL                    ACTIVE PROJECTS   STATUS
> Mateo Villanueva     Bayan Roasters     mateo@bayanroasters.ph   2                 [ ACTIVE ]
  Clara Santos         Studio Clara       clara@studioclara.ph     0                 [ ARCHIVED ]
--------------------------------------------------------------------------------------------------------
  DETAIL DRAWER: Mateo Villanueva · Bayan Roasters (edit · archive/unarchive)
    Projects: 3 total / 2 active   |   Billed (excl. Draft/Void): ₱45,000.00   |   Paid: ₱30,000.00
    Unpaid Balance: ₱15,000.00
```
*Modal (`ClientEditorModal`, clamped width):* Full Name (req), Company Name, Email (`ErrorProvider` icon gutter), Phone, Notes, dirty-close prompt guard + `Save` / `Cancel` (`Escape`).

### 3.3 Projects (`ProjectsView` — `Ctrl+3` + `ProjectEditorModal`)
```text
projects
01 — active work
--------------------------------------------------------------------------------------------------------
  (ALL) (ACTIVE) (PENDING DELIVERABLES) (LEAD) (IN PROGRESS) (FOR REVIEW) (COMPLETED) (ARCHIVED) [ + new project ]
--------------------------------------------------------------------------------------------------------
  PROJECT                   CLIENT         STATUS       DEADLINE    REVISIONS    RATE
> Roastery Identity         Bayan Co.      FOR REVIEW   2026-07-15  3 / 2        ₱45,000.00  [! LIMIT EXCEEDED]
--------------------------------------------------------------------------------------------------------
  SPLIT DETAIL PANE: Roastery Identity [ FOR REVIEW ]  [edit project]  Status: [ForReview -> InProgress/Completed/Archived]
  02 — deliverables                         03 — revisions
  [ ] Wordmark SVG            [delete]       3 / 2 REVISIONS   [ +1 revision ]   [ ● ! LIMIT EXCEEDED (2px Ink) ]
  [x] Packaging Mockup        [delete]
  [ New deliverable title... ] [ add ]
```

### 3.4 Invoices (`InvoicesView` — `Ctrl+4` + `InvoiceEditorModal` / `RecordPaymentModal` / `VoidInvoiceModal`)
```text
invoices
01 — invoice ledger
--------------------------------------------------------------------------------------------------------
  (ALL) (UNPAID/OPEN) (OVERDUE) (DRAFT) (UNPAID) (PARTIAL) (PAID) (VOID)                 [ + new invoice ]
--------------------------------------------------------------------------------------------------------
  INVOICE NO     CLIENT          ISSUE       DUE         TOTAL       PAID        BALANCE     STATUS
> INV-2026-001   Bayan Co.       2026-07-10  2026-07-13  ₱1,251.00   ₱200.00     ₱1,051.00   PARTIAL [! OVERDUE]
--------------------------------------------------------------------------------------------------------
  DETAIL PANE: INV-2026-001   Remaining: ₱1,051.00   [ edit draft ] [ issue ] [ record payment ] [ export pdf ↗ ] [ void ]
  Line Items: Brand Identity System (2 x ₱500.25) ...
  Payments:   2026-07-11  BankTransfer  BPI-001  ₱200.00
```

### 3.5 Studio Settings (`SettingsView` — `Ctrl+5`, `672px` Editorial Measure)
```text
settings
01 — branding & workspace defaults                            02 — backup & restore (local sqlite)
----------------------------------------------------------    ------------------------------------------
  Studio Name          [ Kamunggay Creative            ]        DB PATH: %LocalAppData%\StudioBench\studio.db
  Owner Name           [ Anastasya Santos              ]        [ backup database... ]  [ restore database... ]
  Email / Phone        [ hello@... / +63...            ]        Status: Backup saved / Restore Healthy
  Currency Symbol      [ ₱ ] (Locked after 1st proj/inv)
  Logo (.png/.jpg)     [ Preview Box ] [ import ] [ clear ]
  Payment Notes        [ GCash / BPI Ref #001245       ]
                                      [ discard ] [ save settings ]
```

---

## 4. Branded Print Blueprint (`InvoicePdfDocument` — Light A4 QuestPDF)

Exported invoices render strictly in Light-theme monochrome (`#ffffff` canvas, `#0a0a0a` primary ink, `#6e6e6e` metadata labels) from the **immutable `IssuedPresentationJson` snapshot** (`schemaVersion = 1` + `logoBytesBase64`) paired with live database payment balances:

```text
+-------------------------------------------------------------------------+
| [Studio Logo / Wordmark]                          INVOICE INV-2026-001  |
| KAMUNGGAY CREATIVE                                STATUS: OVERDUE       |
| Anastasya Santos · hello@kamunggay.ph             ISSUE:  2026-07-10    |
|                                                   DUE:    2026-07-13    |
| ----------------------------------------------------------------------- |
| BILL TO                                 PROJECT                         |
| Mateo V. Villanueva · Bayan Roasters    Roastery Identity System        |
| ----------------------------------------------------------------------- |
| DESCRIPTION                              QTY    UNIT PRICE   LINE TOTAL |
| Brand Identity System                      2       ₱500.25    ₱1,000.50 |
| Packaging Guidelines                       1       ₱250.50      ₱250.50 |
| ----------------------------------------------------------------------- |
|                                          TOTAL BILLED         ₱1,251.00 |
|                                          AMOUNT PAID            ₱200.00 |
|                                          BALANCE DUE          ₱1,051.00 |
| ----------------------------------------------------------------------- |
| PAYMENT INSTRUCTIONS: GCash / BPI Ref #001245                           |
| [ · · · · halftone rule strip · · · · · · · · · · · · · · · · · · · · ] |
+-------------------------------------------------------------------------+
```

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Design System Spec:** [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Companion Docs:** [[Docs/01-SRS/SRS|SRS]] · [[Docs/02-Persona-and-Problem/Persona_and_Problem_Statement|Persona & Problem Statement]] · [[Docs/03-Diagrams/Architecture_and_State_Diagrams|Architecture & State Diagrams]] · [[Docs/testing-and-qa-stage-2|Stage 2 Testing & QA Report]]
