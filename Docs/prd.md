# Product Requirements Document (PRD) — StudioBench

## 1. Product Vision & Problem Statement
Independent creative freelancers (graphic designers, video editors, web developers, and student creatives) manage clients, revisions, deliverables, and invoices across scattered chat apps, folders, and spreadsheets. This causes missed deadlines, untracked revision creep, and delayed payments—while cloud SaaS alternatives require monthly subscriptions and constant internet access.

**StudioBench** is a fast, 100% offline Windows desktop workspace built by **Reenznly** (Project Lead, Frontend & Backend), **Sam** (Backend), and **Efren** (Backend, QA & Documentation). It unifies client management, project/revision tracking, and monochrome branded PDF invoicing ([[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]) in a zero-configuration desktop app.

## 2. Target User Persona (Track B)
- **Role:** Independent Creative Freelancer / Solo Studio Owner
- **Environment:** Windows 10/11 laptop or desktop; frequently works offline or on unstable Wi-Fi
- **Workload:** 3–15 active or recurring clients
- **Top Pain Points:** Subscription fatigue, untracked free revisions, repetitive manual invoice formatting, and forgotten unpaid balances

## 3. Functional Requirements

| ID | Module | Requirement | Acceptance Criteria |
| :--- | :--- | :--- | :--- |
| `FR-01` | System | Automatic first-launch database setup | Opening the app on a fresh PC creates `%LocalAppData%\StudioBench\studio.db` via `Data/schema.sql` with zero user prompts, initializes `SchemaMigrations` (`PRAGMA user_version`), and seeds `StudioProfile (Id = 1)` (`CurrencySymbol = "₱"`) |
| `FR-02` | Studio | Configure studio branding, theme & payment footer | User can save Studio Name, Owner, Contact Info, Currency Symbol (default `₱`), Logo Path (valid image with graceful missing-file fallback), Payment Instructions, and theme preference (`System` / `Light` / `Dark` per [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) |
| `FR-03` | Studio | Local database backup & validated restore | User can export a valid online SQLite `.db` copy to a chosen folder and safely restore a `.db`/`.sqlite` backup after verifying `PRAGMA integrity_check`, all 7 required core tables, schema version compatibility, and disposing active connections |
| `FR-04` | Clients | Create, edit, live-search, and inspect client financials | Searching filters grid by name, company, or email in real time; client detail view summarizes historical projects and `totalBilledAmount`, `totalPaidAmount`, and `totalUnpaidBalance` (excluding `Void` invoices) |
| `FR-05` | Clients | Soft-archive and unarchive clients | Archiving (`IsArchived = 1`) hides client by default in `ClientsView` (accessible via a `Show Archived` toggle to inspect or unarchive) and excludes it from new project/invoice selectors while keeping historical projects/invoices intact |
| `FR-06` | Projects | Create and track projects by status | Supports `Category`, `AgreedRate`, `DueDate`, `MaxRevisions` (default `3`), and statuses `Lead`, `InProgress`, `ForReview`, `Completed`, `Archived` |
| `FR-07` | Projects | Manage deliverable checklists | User can add deliverables (`Title`) and toggle completion state (`IsCompleted`) |
| `FR-08` | Projects | Track revisions against agreed limits | Clicking `+1 Revision` remains permitted even when pre-increment `RevisionsUsed >= MaxRevisions`; when post-increment `RevisionsUsed > MaxRevisions`, emits `project.revision.limit_exceeded` and renders an inverted monochrome `! LIMIT EXCEEDED` badge with pulsing status dot ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) |
| `FR-09` | Invoices | Create auto-numbered invoices, line items, and voiding | Auto-generates `INV-YYYY-NNN` and computes `TotalAmount` in `decimal` (`MidpointRounding.AwayFromZero`); supports `Draft`, `Unpaid`, `Partial`, `Paid`, `Overdue`, and `Void` (allows voiding `Draft`, `Unpaid`, or `Overdue` invoices with `AmountPaid == 0.00` and optional `VoidReason` <= 200 chars; `Void` excluded from KPI/financial totals) |
| `FR-10` | Invoices | Record partial or full payments | Automatically recalculates remaining balance and transitions status (`Partial` / `Paid`); blocks overpayments (`ERR_OVERPAYMENT_NOT_ALLOWED`) |
| `FR-11` | Invoices | Detect overdue invoices | Automatically flags `Unpaid`/`Partial` invoices past `DueDate` as `Overdue` at startup, on demand when accessing Dashboard/Invoices, and across local midnight boundaries, deduplicating `invoice.status.overdue_detected` per invoice/day |
| `FR-12` | Invoices | Export monochrome branded PDF invoice | Generates a Light-theme A4 PDF via QuestPDF ([[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]]) displaying studio branding (with graceful missing-logo fallback), line items, totals, and payment footer; blocks `Draft` and `Void` invoices |
| `FR-13` | Dashboard | Display real-time KPIs and action queues | Shows Active Projects (`InProgress` \| `ForReview`), Pending Deliverables, Total Unpaid Balance (excluding `Void`), Overdue Invoices count (excluding `Void`), Upcoming Deadlines (next 7 local days), and Overdue Invoices list |
| `FR-14` | Operations | Revenue CSV export, diagnostics, migrations & release checks | Supports OWASP-neutralized revenue CSV export (`fromDate <= issueDate <= toDate`), first-launch verification (`POST /system/first-launch/verify`), redacted diagnostics bundle export, `SchemaMigrations` upgrades, demo seed, and `ReleaseManifest` check |

## 4. Non-Functional Requirements
- **Offline Reliability:** 100% of core features work with Wi-Fi disabled, including bundled `Geist`, `Geist Mono`, `Geist Pixel`, and `Source Serif 4` fonts ([[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]).
- **Performance:** Startup and local queries complete in under 500 ms for up to 1,000 records.
- **Usability & Visual Discipline:** Follows [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]] (zero arbitrary accent colors, monochrome `ErrorProvider` icon + inline mono messages, `1280 × 720` minimum responsive layout, `System` / `Light` / `Dark` support) with zero raw technical stack traces shown to users.
- **Deployability:** Single-click installation via Inno Setup (`StudioBench-Setup-v1.0.0.exe`) requiring no admin privileges (`PrivilegesRequired=lowest`) and no manual database setup.

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Core Documentation:** [[offline_freelancer_workspace_proposal|Project Proposal]] · [[Docs/trd|TRD]] · [[Docs/app_flow|Application Flow]] · [[Docs/mvp_delivery_scope|MVP Delivery Scope]] · [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Contracts:** [[Contracts/Stage 1/validation_requirements|Stage 1 Validation Requirements]]
- **Original Archive:** [[Original/Docs/prd|Original Pre-Reconciliation Snapshot]]
