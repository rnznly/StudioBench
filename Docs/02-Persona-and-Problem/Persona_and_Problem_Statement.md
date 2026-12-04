# Target User Persona & Problem Statement — StudioBench

> **Product:** StudioBench (Track B — Startup / Original Innovation)  
> **Companion Document:** [[Docs/01-SRS/SRS|Software Requirements Specification (SRS)]]  
> **Primary Proposal Reference:** [[offline_freelancer_workspace_proposal|Project Proposal]] · [[Docs/prd|PRD]]

---

## 1. Problem Statement

Independent creative freelancers—including graphic designers, brand identity designers, illustrators, video editors, photographers, and solo developers—frequently run their client business across fragmented tools: messaging apps for feedback, local folders for deliverables, spreadsheets for due dates, and manual Canva or Word templates for invoices.

That fragmentation creates four recurring operational breakdowns:
1. **Missed Deadlines & Unfinished Deliverables:** Work requirements stay buried in chat threads instead of project checklists surfaced on launch.
2. **Untracked Revision Creep:** Freelancers forget how many complimentary revisions a client has used, leading to unpaid extra rounds with no audit trail or clear boundary warning.
3. **Inconsistent & Fragile Invoicing:** Editing duplicate document templates manually invites arithmetic mistakes, inconsistent invoice numbering, accidental currency mismatches, and retrospective branding drift when updating old files.
4. **Cloud Lock-Out & SaaS Friction:** Cloud project/invoicing tools require monthly recurring subscriptions and stable internet access—an unnecessary tax on solo creatives working locally on Windows laptops across varied connectivity environments.

**StudioBench** resolves this by consolidating client CRM, project & deliverable checklists, revision limit tracking, sequential invoicing/payment ledgers, offline database backup/restore, and monochrome A4 QuestPDF invoicing into one fast, zero-configuration Windows desktop workspace backed by local SQLite.

---

## 2. Primary User Persona

| Attribute | Persona Profile |
| :--- | :--- |
| **Role** | Independent Creative Freelancer / Solo Studio Owner |
| **Typical Disciplines** | Graphic design, brand identity, UI/UX, video editing, illustration, freelance web dev |
| **Client Load** | 3–15 active or recurring clients managed simultaneously on one Windows PC/laptop |
| **Technical Comfort** | Comfortable with creative tools and file managers; does **not** want to configure SQL servers or scripts |
| **Environment Constraints** | Offline-capable travel/commute/studio sessions; high-DPI Windows laptops (`100%`–`150%`); dark/light room lighting |

### Key Goals & Frustration Mapping

| User Pain Point | StudioBench Resolution (Implemented in Stages 1–2) |
| :--- | :--- |
| *"I lose track of unpaid balances and deadlines until a client is late."* | `DashboardView` opens directly to `01 — overview` KPI cards (`Active Projects`, `Pending Deliverables`, `Total Unpaid Balance`, `Overdue Invoices`), 7-day Upcoming Deadlines, and Overdue queues (`Ctrl+1`). |
| *"Clients ask for endless free edits because I didn't log earlier rounds."* | `ProjectsView` tracks `RevisionsUsed / MaxRevisions` with `+1 revision` allowed even past `MaxRevisions`, displaying a `2px` high-contrast `! LIMIT EXCEEDED` alert badge instead of silent failure. |
| *"My exported Word/Canva invoices look messy and lose old studio details if I re-brand."* | `InvoiceService.IssueInvoice` captures an immutable `IssuedPresentationJson` snapshot (including `logoBytesBase64` + client details), rendered cleanly to Light-theme A4 PDFs via QuestPDF regardless of later profile changes. |
| *"Excel roundoff errors and manual invoice numbering cause awkward billing disputes."* | Server-style repository layer uses C# `decimal` (`MidpointRounding.AwayFromZero`) + `INTEGER` minor-unit cents in SQLite, gap-free `INV-YYYY-NNN` numbers under `BEGIN IMMEDIATE`, and workspace currency lock (`₱` default). |
| *"I'm afraid of losing my local business records on my laptop."* | `SettingsView` provides one-click `.db`/`.sqlite` online backup (`SqliteConnection.BackupDatabase`) plus integrity-verified staged restore (`PRAGMA integrity_check`, schema check, `File.Replace` rollback safety). |

---

## 3. Core Offline Value Proposition

1. **Zero Manual Database Setup:** Embedded SQLite inside `%LocalAppData%\StudioBench\studio.db` initializes automatically on launch—zero SQL Server/MySQL/XAMPP services required and zero UAC conflicts inside `Program Files`.
2. **Restrained Monochrome Clarity:** Following [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]], typography (`Geist`, `Geist Mono`, `Geist Pixel`, `Source Serif 4`) and strict monochrome contrast ensure financial totals, overdue alerts, and deadlines read effortlessly in both Light and Dark themes (plus Windows High Contrast).
3. **Hard Separation of Concerns & Explicit Boundaries:** StudioBench intentionally excludes team multi-user login, cloud syncing, SMTP auto-emailing, payment gateways, Gantt charts, and multi-currency FX conversion so the solo workflow stays instant (`< 500 ms` warm queries) and distraction-free.

---

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream Problem & Scope Docs:** [[offline_freelancer_workspace_proposal|Project Proposal]] · [[Docs/prd|PRD]] · [[Docs/mvp_delivery_scope|MVP Delivery Scope]]
- **Companion Phase 3 Docs:** [[Docs/01-SRS/SRS|SRS]] · [[Docs/03-Diagrams/Architecture_and_State_Diagrams|Architecture & State Diagrams]] · [[Docs/04-Wireframes/UI_and_Print_Wireframes|UI & Print Wireframes]] · [[Docs/testing-and-qa-stage-2|Stage 2 Testing & QA Report]]
