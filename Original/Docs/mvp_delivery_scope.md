# MVP Delivery Scope — Offline Freelancer & Creative Studio Workspace

## 1. MoSCoW Feature Prioritization

### Must Have (Required for v1.0.0 Defense)
- Zero-manual-setup embedded SQLite database auto-created in `%LocalAppData%\[ProjectName]\studio.db`
- `MainShellForm` sidebar navigation across all 5 modules
- **Studio Settings:** Save freelancer/studio branding, logo path, currency symbol, and payment instructions
- **Client Directory:** Add, edit, live-search, and soft-archive clients
- **Projects Module:** Create/edit projects linked to clients, status tracking, deliverable checklist, and revision counter with visual warning when `RevisionsUsed > MaxRevisions`
- **Invoices & Payments:** Auto-numbered invoices (`INV-YYYY-NNN`), dynamic line items, automatic total/status calculation (`Draft`, `Unpaid`, `Partial`, `Paid`, `Overdue`), partial/full payment logging, and overpayment prevention
- **Branded PDF Export:** One-click A4 invoice export using QuestPDF
- **Dashboard:** 4 live KPI cards (Active Projects, Pending Deliverables, Total Unpaid Balance, Overdue Invoices) plus Upcoming Deadlines and Overdue lists
- **Single-Click Installer:** Self-contained Inno Setup `Setup.exe` published on GitHub Releases

### Should Have (Include if Schedule Permits)
- One-click SQLite database backup & restore in Studio Settings
- Client detail drawer showing historical projects and total billed vs. paid

### Out of Scope for v1.0.0 (Explicitly Deferred)
- Cloud sync, multi-user login/authentication, or remote database servers
- Automated email sending (SMTP) or online payment gateway integration
- Built-in time tracker/stopwatch or Gantt chart calendar views
- Multi-currency exchange rate conversion or tax-filing exports

## 2. Final Project Rubric Traceability Matrix

| Course Requirement | How `[ProjectName]` Satisfies It |
| :--- | :--- |
| Windows Forms (.NET C#) | Built on .NET 8 Windows Forms with responsive anchored/docked controls |
| Track B (Startup / Innovation) | Defined Target User Persona and Core Problem Statement in `prd.md` |
| 3-Member Team Structure | Clear split: Project Lead/Backend, Frontend/UI, QA/Documentation |
| Two Separate GitHub Repos | `[ProjectName]-Docs` and `[ProjectName]-App` |
| Integrated Database + Zero Manual Setup | Embedded SQLite auto-initialized on first launch via `DatabaseInitializer` |
| Single-Click Installer on GitHub Releases | Inno Setup `Setup.exe` bundling self-contained binaries uploaded to Releases |


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Docs/mvp_delivery_scope|Updated Version]].