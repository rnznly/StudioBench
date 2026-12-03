# Master Implementation Plan — Offline Freelancer & Creative Studio Workspace

## 1. End-to-End Delivery Phases

| Phase | Focus | Primary Deliverables | Exit Gate |
| :--- | :--- | :--- | :--- |
| **Phase 1: Foundation & Contracts** | Lock Track B scope, docs, and interfaces | Both GitHub repos, PRD, TRD, Stage 1 Contracts, ERD, wireframes | All 3 members sign off on `handoff.md` |
| **Phase 2: Core Shell & Data Layer** | Auto-init SQLite + Navigation + Clients/Settings | `DatabaseInitializer`, `schema.sql`, `MainShellForm`, `ClientsView`, `SettingsView` | Clean launch creates `%LocalAppData%` DB; Client CRUD works |
| **Phase 3: Projects, Invoicing & PDF** | Core value workflow | `ProjectsView` (deliverables + revision counter), `InvoicesView` (line items + payments), QuestPDF export | End-to-end Client → Project → Invoice → Payment → PDF works |
| **Phase 4: Dashboard, QA & Release** | Polish, packaging, and defense prep | Live Dashboard KPIs, full QA matrix pass, Inno Setup `Setup.exe`, GitHub Release `v1.0.0`, User Manual | Clean-PC install passes with zero manual DB setup |

## 2. Git Workflow & Branching Policy
- **Protected `main` branch:** Always builds cleanly; no direct commits to `main` during active feature work.
- **Feature branches:** `feat/db-init`, `feat/clients-module`, `feat/projects-revisions`, `feat/invoices-pdf`, `feat/dashboard-kpis`, `chore/inno-setup`.
- **Pull Request Rule:** At least one teammate reviews every PR before merging into `main`.

## 3. Key Risks & Mitigations

| Risk | Impact | Mitigation |
| :--- | :--- | :--- |
| `schema.sql` missing from published `.exe` folder | App crashes on first launch after install | Set `Copy to Output Directory = Copy if newer` and verify on a clean PC |
| Writing `.db` inside `C:\Program Files` | Windows UAC blocks writes and crashes CRUD | Always store `studio.db` inside `%LocalAppData%\[ProjectName]\` |
| Missing .NET 8 Desktop Runtime on panelist PC | Installer succeeds but `.exe` fails to open | Publish as `--self-contained true -r win-x64` |
| Scope creep in invoice/PDF layout | Delays packaging and QA testing | Lock MVP features strictly to `mvp-delivery-scope.md` |


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Docs/implementation_plan|Updated Version]].