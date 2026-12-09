# StudioBench — Offline Freelancer & Creative Studio Workspace

**StudioBench** is a 100% offline Windows desktop workspace built with **.NET 8 Windows Forms (C# 12)**, **embedded SQLite (`Microsoft.Data.Sqlite`)**, and **QuestPDF**. It unifies client management, project and deliverable tracking, revision limit enforcement, payment logging, and monochrome studio-branded A4 PDF invoicing in a zero-configuration desktop application.

> **Current Repository Status (`main`):** **Phase 2 Slice A (`P2A`)** solution scaffold, reconciled `1.0.3` contracts, CI contract/schema validation gates, and `20` xUnit smoke tests are **landed** (`PR #3`, `PR #4`, and `PR #5` at `1177d0c`). **Phase 2 Slice B (`P2B` — SQLite & core backend, Issue `#1`)**, **P2C (WinForms UI)**, and **Phase 3–4 (Projects, Invoicing, QuestPDF, Ops & Installer)** are in active staged delivery per [`Contracts/Phase 2/phase_2_overview.md`](Contracts/Phase%202/phase_2_overview.md).

---

## Planned & Target Capabilities (`v1.0.0` Spec)

- **Dashboard Overview:** Active projects (`InProgress` / `ForReview`), pending deliverables, total unpaid balance (`Unpaid`, `Partial`, `Overdue` — excluding `Draft`, `Paid`, `Void`), overdue invoice alerts, and 7-day upcoming deadlines.
- **Client Directory (Mini-CRM):** Add, edit, live-search, soft-archive/unarchive (`IsArchived`), and inspect per-client active project counts (`ActiveProjectsCount`) and billing summaries.
- **Projects, Deliverables & Revision Tracker:** Track project milestones, deliverable checklists, agreed fees, and `RevisionsUsed` vs. `MaxRevisions` with a `2px` `Ink`-bordered `! LIMIT EXCEEDED` badge and pulsing dot when limits are crossed.
- **Invoicing, Payments & Branded PDF Export:** Gap-free `INV-YYYY-NNN` numbering, Draft editing (`PUT /invoices/{id}`), dynamic line items (`decimal` `MidpointRounding.AwayFromZero`), full/partial payment logging (`Partial` retains status with `isOverdue = true` when past due), invoice voiding, OWASP-safe CSV revenue export (`IReportExportService`), and one-click Light-theme A4 monochrome PDF export (`ExportResult`) via QuestPDF.
- **Zero-Setup Embedded SQLite + Backup:** Automatic initialization in `%LocalAppData%\StudioBench\studio.db`, online SQLite backup/restore with staged `PRAGMA integrity_check` & `PRAGMA foreign_key_check;` validation, diagnostics bundle export, schema migrations (`PRAGMA user_version;`), and defense demo seed/clear.

---

## Tech Stack & Visual Design

| Layer | Technology |
| :--- | :--- |
| **UI Framework** | .NET 8 (`net8.0-windows`) Windows Forms (C# 12) |
| **Visual Design System** | **CodeAnastasya Minimal** ([`Docs/CodeAnastasyaMinimal.md`](Docs/CodeAnastasyaMinimal.md), adapted from [`bryllim/bryl-minimal-design`](https://github.com/bryllim/bryl-minimal-design)) |
| **Database** | Embedded SQLite via `Microsoft.Data.Sqlite` + `Data/schema.sql` + `PRAGMA user_version;` |
| **PDF Generation** | QuestPDF (`2024.10.4`, Community License) |
| **CI & Testing** | GitHub Actions ([`.github/workflows/ci.yml`](https://github.com/rnznly/StudioBench/blob/main/.github/workflows/ci.yml)) + xUnit (`tests/StudioBench.Tests/`) |
| **Installer & Releases** | Inno Setup 6.x (`StudioBench-Setup-v1.0.0.exe` via [GitHub Releases](https://github.com/rnznly/StudioBench/releases)) |

---

## Team Roster (3 Members)

| Role | Member | Core Responsibilities |
| :--- | :--- | :--- |
| **Project Lead, Frontend & Backend** | [Reenznly (`@rnznly`)](https://github.com/rnznly) | Solution architecture (`StudioBench.*`), WinForms navigation shell (`MainShellForm`), `CodeAnastasya Minimal` dual-theme & typography, validation, and `IEventBus` UI subscriptions |
| **Backend** | [Sam Hambunan (`@SamHambunan`)](https://github.com/SamHambunan) | SQLite `DatabaseInitializer`, `Data/schema.sql`, `SchemaMigrations`, parameterized repositories & services, `ReportExportService`, QuestPDF invoice exporter, Inno Setup packaging, and GitHub Releases |
| **Backend, QA & Documentation** | [Efren Pongase (`@tuboa2`)](https://github.com/tuboa2) | Backend support, QA test execution, `33`-case (`29` core + `4` variant) boundary-value testing (`tests/StudioBench.Tests/`), PRD/TRD/SRS/ERD/wireframes/User Manual, and documentation maintenance |

---

## Repository Structure

```text
StudioBench/
├── README.md
├── LICENSE                                  # MIT License
├── THIRD_PARTY_NOTICES.md                   # Open-source, test & font attributions
├── .github/workflows/ci.yml                 # Windows CI contract, schema, build & xUnit workflow
├── offline_freelancer_workspace_proposal.md # Master project proposal
├── StudioBench Index.md                     # Obsidian vault & documentation hub
├── Docs/                                    # PRD, TRD, App Flow, Architecture, Schema, Design System & Plans
├── Contracts/
│   ├── Stage 1..4/                          # Cumulative Stage 1–4 OpenAPI (1.0.3), Event, Validation & Handoff Specs
│   └── Phase 2/                             # Active P2A (Merged) & P2B slice contracts + GitHub issue briefs
├── Original/                                # Archived pre-reconciliation snapshots (39 notes)
├── StudioBench.sln                          # Classic .NET 8 solution file
├── src/StudioBench/                         # P2A scaffold & frozen Models/Contracts (WinForms + SQLite target)
├── tests/
│   ├── validate-contracts.cjs               # Node CI OpenAPI, YAML mirror & event JSON Schema validator
│   ├── validate_reference_schema.py         # Python SQLite DDL, index, trigger, cents & fixture verifier
│   ├── fixtures/benchmark.sql               # Deterministic 1,000-row TRD benchmark dataset
│   └── StudioBench.Tests/                   # xUnit scaffold smoke tests & upcoming backend/boundary suites
└── installer/                               # Inno Setup packaging script & assets
```

---

## Build, Test & Run

```powershell
# Contract & reference SQLite DDL checks (CI prerequisites)
# (requires js-yaml@4.3.2, ajv@8.20.0, ajv-formats@3.0.1 on NODE_PATH)
node tests/validate-contracts.cjs
python tests/validate_reference_schema.py

# .NET 8 build, tests & desktop launch
dotnet restore StudioBench.sln
dotnet build StudioBench.sln -c Release --no-restore
dotnet test StudioBench.sln -c Release --no-build --verbosity normal
dotnet run --project src/StudioBench/StudioBench.csproj
```

## Windows installer and release documentation

- [GitHub Releases](https://github.com/rnznly/StudioBench/releases)
- Release destinations once published: [Stage 3 RC](https://github.com/rnznly/StudioBench/releases/tag/v1.0.0-rc) and [Stage 4 GA](https://github.com/rnznly/StudioBench/releases/tag/v1.0.0)
- [User manual](Docs/05-User-Manual/user-manual.md) and [Stage 3 RC app walkthrough](Docs/user-manual-stage-3.md)
- [Packaging and installation](Docs/packaging-and-installer-stage-3.md) and [release and deployment](Docs/release-and-deployment-stage-3.md)

---

### Key Starting Points
- **Vault & Docs Hub:** [`StudioBench Index.md`](StudioBench%20Index.md)
- **Master Proposal:** [`offline_freelancer_workspace_proposal.md`](offline_freelancer_workspace_proposal.md)
- **PRD & TRD:** [`Docs/prd.md`](Docs/prd.md) · [`Docs/trd.md`](Docs/trd.md)
- **Design System:** [`Docs/CodeAnastasyaMinimal.md`](Docs/CodeAnastasyaMinimal.md)
- **Database Schema & Architecture:** [`Docs/database_schema.md`](Docs/database_schema.md) · [`Docs/backend_architecture.md`](Docs/backend_architecture.md)
- **Stage 1–4 Contracts (`1.0.3`):** [`Contracts/Stage 1`](Contracts/Stage%201/contracts_stage_1.md) · [`Stage 2`](Contracts/Stage%202/contracts_stage_2.md) · [`Stage 3`](Contracts/Stage%203/contracts_stage_3.md) · [`Stage 4`](Contracts/Stage%204/contracts_stage_4.md)
- **Phase 2 Slice Contracts (`P2A` & `P2B`):** [`Phase 2 Overview`](Contracts/Phase%202/phase_2_overview.md) · [`P2A Issue`](Contracts/Phase%202/P2A/p2a_github_issue.md) ([`p2a_openapi.yaml`](Contracts/Phase%202/P2A/p2a_openapi.yaml)) · [`P2B Issue`](Contracts/Phase%202/P2B/p2b_github_issue.md) ([`p2b_openapi.yaml`](Contracts/Phase%202/P2B/p2b_openapi.yaml))

---

## License & Attributions

This project is licensed under the **MIT License** — see [`LICENSE`](https://github.com/rnznly/StudioBench/blob/main/LICENSE).  
Third-party libraries, design system inspirations, and font attributions are documented in [`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md).
