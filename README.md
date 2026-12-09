# StudioBench — Offline Freelancer & Creative Studio Workspace

**StudioBench** is a 100% offline Windows desktop workspace built with **.NET 8 Windows Forms (C# 12)**, **embedded SQLite (`Microsoft.Data.Sqlite`)**, and **QuestPDF**. It unifies client management, project and deliverable tracking, revision limit enforcement, payment logging, and monochrome studio-branded A4 PDF invoicing in a zero-configuration desktop application.

## Install on Windows

StudioBench v1.0.0 is packaged for Windows x64 as a self-contained installer.

1. From the [v1.0.0 release](https://github.com/rnznly/StudioBench/releases/tag/v1.0.0), download `StudioBench-Setup-v1.0.0.exe` and `StudioBench-Setup-v1.0.0.exe.sha256`. Keep both files in the same folder with their original names.
2. Open PowerShell in that folder and run:

   ```powershell
   Get-FileHash -LiteralPath '.\StudioBench-Setup-v1.0.0.exe' -Algorithm SHA256
   ```

   Compare the result with the first value in the `.sha256` file. If they differ, download the pair again before running Setup.
3. Run the EXE from that folder. At the end, select **Launch StudioBench** or open **StudioBench** from the Start menu. First launch creates `%LocalAppData%\StudioBench\studio.db` automatically.

If Setup asks for the matching checksum file, confirm both downloads are in the same folder and the sidecar ends in `.exe.sha256`. In File Explorer, turn on **View → Show → File name extensions** to check the full names.

To reinstall, save your work and back up the database from **settings → local database → backup database**. Run Setup under the same Windows account. If Setup detects StudioBench running, allow it to close the app. Reopen StudioBench after installation and confirm your records are present.

See the [user manual](Docs/05-User-Manual/user-manual.md) for workflow, backup, restore, and demo mode instructions.

---

## Features

- **Dashboard:** See active projects, pending deliverables, unpaid balances, overdue invoices, and deadlines in the next seven days.
- **Clients:** Add, edit, search, archive, and unarchive clients. View each client's project counts and billing summary.
- **Projects and revisions:** Track deliverables, deadlines, agreed rates, and revisions. StudioBench flags projects that exceed their revision limit.
- **Invoicing and payments:** Create, edit, and issue invoices, record partial or full payments, and void eligible invoices. Export studio-branded A4 PDFs and date-filtered revenue CSVs.
- **Local data and maintenance:** Back up and restore the SQLite database, export diagnostics, and use a separate demo workspace to try the workflow.

---

## Tech Stack & Visual Design

| Layer | Technology |
| :--- | :--- |
| **UI Framework** | .NET 8 (`net8.0-windows`) Windows Forms (C# 12) |
| **Visual Design System** | **CodeAnastasya Minimal** ([`Docs/CodeAnastasyaMinimal.md`](Docs/CodeAnastasyaMinimal.md), adapted from [`bryllim/bryl-minimal-design`](https://github.com/bryllim/bryl-minimal-design)) |
| **Database** | Embedded SQLite via `Microsoft.Data.Sqlite` + `Data/schema.sql` + `PRAGMA user_version;` |
| **PDF Generation** | QuestPDF (`2024.10.4`, Community License) |
| **CI & Testing** | GitHub Actions ([`.github/workflows/ci.yml`](https://github.com/rnznly/StudioBench/blob/main/.github/workflows/ci.yml)) + xUnit (`tests/StudioBench.Tests/`) |
| **Installer & Releases** | Inno Setup 6.3 or later for packaging ([GitHub Releases](https://github.com/rnznly/StudioBench/releases)) |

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
│   └── Phase 2/                             # Phase 2 slice contracts and GitHub issue briefs
├── Original/                                # Archived pre-reconciliation snapshots (39 notes)
├── StudioBench.sln                          # Classic .NET 8 solution file
├── src/StudioBench/                         # WinForms app, SQLite services, and domain contracts
├── tests/
│   ├── validate-contracts.cjs               # Node CI OpenAPI, YAML mirror & event JSON Schema validator
│   ├── validate_reference_schema.py         # Python SQLite DDL, index, trigger, cents & fixture verifier
│   ├── fixtures/benchmark.sql               # Deterministic 1,000-row TRD benchmark dataset
│   └── StudioBench.Tests/                   # xUnit tests for application behavior and contract boundaries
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

## Release documentation

- [Packaging and installation](Docs/packaging-and-installer-stage-3.md)
- [Release and deployment](Docs/release-and-deployment-stage-3.md)
- [Stage 3 RC app walkthrough](Docs/user-manual-stage-3.md)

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
