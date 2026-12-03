# StudioBench — Offline Freelancer & Creative Studio Workspace

**StudioBench** is a 100% offline Windows desktop workspace built with **.NET 8 Windows Forms (C# 12)**, **embedded SQLite (`Microsoft.Data.Sqlite`)**, and **QuestPDF**. It unifies client management, project and deliverable tracking, revision limit enforcement, payment logging, and monochrome studio-branded A4 PDF invoicing in a zero-configuration desktop application.

---

## Key Features

- **Dashboard Overview:** Active projects (`InProgress` / `ForReview`), pending deliverables, total unpaid balance (excluding `Void`), overdue invoice alerts, and 7-day upcoming deadlines.
- **Client Directory (Mini-CRM):** Add, edit, live-search, soft-archive/unarchive (`IsArchived`), and inspect per-client project and billing summaries.
- **Projects, Deliverables & Revision Tracker:** Track project milestones, deliverable checklists, agreed fees, and `RevisionsUsed` vs. `MaxRevisions` with an inverted monochrome `! LIMIT EXCEEDED` alert when limits are crossed.
- **Invoicing, Payments & Branded PDF Export:** Sequential `INV-YYYY-NNN` numbering, dynamic line items, full/partial payment logging with overpayment protection, invoice voiding, OWASP-safe CSV revenue export, and one-click Light-theme A4 monochrome PDF export via QuestPDF.
- **Zero-Setup Embedded SQLite + Backup:** Automatic initialization in `%LocalAppData%\StudioBench\studio.db`, online SQLite backup/restore with integrity checks, diagnostics bundle export, and schema migrations (`PRAGMA user_version;`).

---

## Tech Stack & Visual Design

| Layer | Technology |
| :--- | :--- |
| **UI Framework** | .NET 8 (`net8.0-windows`) Windows Forms (C# 12) |
| **Visual Design System** | **CodeAnastasya Minimal** ([`Docs/CodeAnastasyaMinimal.md`](Docs/CodeAnastasyaMinimal.md), adapted from [`bryllim/bryl-minimal-design`](https://github.com/bryllim/bryl-minimal-design)) |
| **Database** | Embedded SQLite via `Microsoft.Data.Sqlite` + `Data/schema.sql` + `PRAGMA user_version;` |
| **PDF Generation** | QuestPDF (Community License) |
| **Installer & Releases** | Inno Setup 6.x (`StudioBench-Setup-v1.0.0.exe` via GitHub Releases) |

---

## Team Roster (3 Members)

| Role | Member | Core Responsibilities |
| :--- | :--- | :--- |
| **Project Lead, Frontend & Backend** | [Reenznly (`@rnznly`)](https://github.com/rnznly) | Solution architecture (`StudioBench.*`), WinForms navigation shell (`MainShellForm`), `CodeAnastasya Minimal` dual-theme & typography, validation, and `IEventBus` UI subscriptions |
| **Backend** | [Sam Hambunan (`@SamHambunan`)](https://github.com/SamHambunan) | SQLite `DatabaseInitializer`, `Data/schema.sql`, `SchemaMigrations`, parameterized repositories & services, QuestPDF invoice exporter, Inno Setup packaging, and GitHub Releases |
| **Backend, QA & Documentation** | [Efren Pongase (`@tuboa2`)](https://github.com/tuboa2) | Backend support, QA test execution, boundary-value testing, PRD/TRD/SRS/ERD/wireframes/User Manual, and documentation maintenance |

---

## Repository Structure

```text
StudioBench/
├── README.md
├── LICENSE                                  # MIT License
├── THIRD_PARTY_NOTICES.md                   # Open-source & font attributions
├── offline_freelancer_workspace_proposal.md # Master project proposal
├── StudioBench Index.md                     # Obsidian vault & documentation hub
├── Docs/                                    # PRD, TRD, App Flow, Architecture, Schema, Design System & Plans
├── Contracts/                               # Cumulative Stage 1–4 OpenAPI, Event, Validation & Handoff Contracts
├── Original/                                # Archived pre-reconciliation snapshots (39 notes)
├── src/StudioBench/                         # (Planned) .NET 8 WinForms solution & C# implementation
├── tests/StudioBench.Tests/                 # (Planned) Unit, integration, contract & boundary test suites
└── installer/                               # (Planned) Inno Setup packaging script & assets
```

### Key Starting Points
- **Vault & Docs Hub:** [`StudioBench Index.md`](StudioBench%20Index.md)
- **Master Proposal:** [`offline_freelancer_workspace_proposal.md`](offline_freelancer_workspace_proposal.md)
- **PRD & TRD:** [`Docs/prd.md`](Docs/prd.md) · [`Docs/trd.md`](Docs/trd.md)
- **Design System:** [`Docs/CodeAnastasyaMinimal.md`](Docs/CodeAnastasyaMinimal.md)
- **Database Schema & Architecture:** [`Docs/database_schema.md`](Docs/database_schema.md) · [`Docs/backend_architecture.md`](Docs/backend_architecture.md)
- **Stage 1–4 Contracts:** [`Contracts/Stage 1`](Contracts/Stage%201/contracts_stage_1.md) · [`Stage 2`](Contracts/Stage%202/contracts_stage_2.md) · [`Stage 3`](Contracts/Stage%203/contracts_stage_3.md) · [`Stage 4`](Contracts/Stage%204/contracts_stage_4.md)
- **Phase 2 Slice Contracts (`P2A` & `P2B`):** [`Phase 2 Overview`](Contracts/Phase%202/phase_2_overview.md) · [`P2A Issue`](Contracts/Phase%202/P2A/p2a_github_issue.md) ([`p2a_openapi.yaml`](Contracts/Phase%202/P2A/p2a_openapi.yaml)) · [`P2B Issue`](Contracts/Phase%202/P2B/p2b_github_issue.md) ([`p2b_openapi.yaml`](Contracts/Phase%202/P2B/p2b_openapi.yaml))

---

## License & Attributions

This project is licensed under the **MIT License** — see [`LICENSE`](LICENSE).  
Third-party libraries, design system inspirations, and font attributions are documented in [`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md).
