# Product Requirements Document (PRD) — Offline Freelancer & Creative Studio Workspace

## 1. Product Vision & Problem Statement
Independent creative freelancers (graphic designers, video editors, web developers, and student creatives) manage clients, revisions, deliverables, and invoices across scattered chat apps, folders, and spreadsheets. This causes missed deadlines, untracked revision creep, and delayed payments—while cloud SaaS alternatives require monthly subscriptions and constant internet access.

`[ProjectName]` is a fast, 100% offline Windows desktop workspace that unifies client management, project/revision tracking, and branded PDF invoicing in a zero-configuration desktop app.

## 2. Target User Persona (Track B)
- **Role:** Independent Creative Freelancer / Solo Studio Owner
- **Environment:** Windows 10/11 laptop or desktop; frequently works offline or on unstable Wi-Fi
- **Workload:** 3–15 active or recurring clients
- **Top Pain Points:** Subscription fatigue, untracked free revisions, repetitive manual invoice formatting, and forgotten unpaid balances

## 3. Functional Requirements

| ID | Module | Requirement | Acceptance Criteria |
| :--- | :--- | :--- | :--- |
| `FR-01` | System | Automatic first-launch database setup | Opening the app on a fresh PC creates `%LocalAppData%\[ProjectName]\studio.db` with zero user prompts |
| `FR-02` | Studio | Configure studio branding & payment footer | User can save Studio Name, Owner, Contact Info, Currency Symbol, Logo Path, and Payment Instructions |
| `FR-03` | Studio | Local database backup | User can export a valid SQLite `.db` copy to a chosen folder |
| `FR-04` | Clients | Create, edit, and live-search clients | Searching filters grid by name, company, or email in real time |
| `FR-05` | Clients | Soft-archive clients | Archiving hides client from new selectors while keeping historical projects/invoices intact |
| `FR-06` | Projects | Create and track projects by status | Supports `Lead`, `InProgress`, `ForReview`, `Completed`, `Archived` |
| `FR-07` | Projects | Manage deliverable checklists | User can add deliverables and toggle completion state |
| `FR-08` | Projects | Track revisions against agreed limits | Clicking `+1 Revision` increments count and visually warns when `RevisionsUsed > MaxRevisions` |
| `FR-09` | Invoices | Create auto-numbered invoices with line items | Auto-generates `INV-YYYY-NNN` and computes `TotalAmount` from `Quantity * UnitPrice` |
| `FR-10` | Invoices | Record partial or full payments | Automatically recalculates remaining balance and transitions status (`Partial` / `Paid`); blocks overpayments |
| `FR-11` | Invoices | Detect overdue invoices | Automatically flags unpaid/partial invoices past `DueDate` as `Overdue` |
| `FR-12` | Invoices | Export branded PDF invoice | Generates a clean A4 PDF displaying studio branding, line items, totals, and payment footer |
| `FR-13` | Dashboard | Display real-time KPIs and action queues | Shows Active Projects, Pending Deliverables, Total Unpaid Balance, Overdue count, and Upcoming Deadlines |

## 4. Non-Functional Requirements
- **Offline Reliability:** 100% of core features work with Wi-Fi disabled.
- **Performance:** Startup and local queries complete in under 500 ms for up to 1,000 records.
- **Usability:** Clear inline validation (`ErrorProvider`) and zero raw technical stack traces shown to users.
- **Deployability:** Single-click installation via Inno Setup (`Setup.exe`) requiring no admin database setup.


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Docs/prd|Updated Version]].