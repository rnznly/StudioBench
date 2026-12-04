# StudioBench Documentation Index

> **Project Name:** StudioBench (Offline Freelancer & Creative Studio Workspace)  
> **Repository:** [`rnznly/StudioBench`](https://github.com/rnznly/StudioBench) (unified repository: `Docs/`, `Contracts/`, `src/StudioBench/`, `tests/StudioBench.Tests/`, `installer/`)  
> **Design System:** [[Docs/CodeAnastasyaMinimal|CodeAnastasya Minimal]] (adapted from [`bryllim/bryl-minimal-design`](https://github.com/bryllim/bryl-minimal-design))  
> **Team Roster (3 Members):** **Reenznly** ([`@rnznly`](https://github.com/rnznly) — Project Lead, Frontend & Backend) · **Sam Hambunan** ([`@SamHambunan`](https://github.com/SamHambunan) — Backend) · **Efren Pongase** ([`@tuboa2`](https://github.com/tuboa2) — Backend, QA & Documentation)

---

## Vault Graph Architecture

- **Repository Entry & CI Hub:** [[README|README.md]] · [ci.yml](.github/workflows/ci.yml) · [validate-contracts.cjs](tests/validate-contracts.cjs) · [validate_reference_schema.py](tests/validate_reference_schema.py) · [benchmark.sql](tests/fixtures/benchmark.sql)
- **Vision & Requirements Hub:** [[offline_freelancer_workspace_proposal|Project Proposal]] → [[Docs/prd|PRD]] ↔ [[Docs/trd|TRD]] ↔ [[Docs/app_flow|Application Flow]] ↔ [[Docs/backend_architecture|Backend Architecture]] ↔ [[Docs/database_schema|Database Schema]]
- **Design System Hub:** [[Docs/CodeAnastasyaMinimal|CodeAnastasya Minimal]] ↔ all `Docs/*` and `Contracts/Stage 1..4/*`
- **Delivery & Scope Governance:** [[Docs/mvp_delivery_scope|MVP Delivery Scope]] ↔ [[Docs/mvp_implementation_plan|MVP Implementation Plan]] ↔ [[Docs/implementation_plan|Master Implementation Plan]] ↔ [[Docs/delivery_integration_contracts|Delivery & Integration Contracts]]
- **Cumulative Stage Contract Chain:** [[Contracts/Stage 1/contracts_stage_1|Stage 1]] → [[Contracts/Stage 2/contracts_stage_2|Stage 2]] → [[Contracts/Stage 3/contracts_stage_3|Stage 3]] → [[Contracts/Stage 4/contracts_stage_4|Stage 4]] (including [[Contracts/Stage 4/boundary_tests_stage_4|33 Boundary Tests (29 Core + 4 Variants)]])
- **Pre-Reconciliation Archive (`39` Notes):** Every reconciled active note links back to its verbatim snapshot under `Original/`, and each `Original/` note carries an `Updated StudioBench Version` link forward.

---

## Design System
- [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal]] — Monochrome editorial UI & QuestPDF A4 design tokens, typography (`Geist`, `Geist Mono`, `Geist Pixel`, `Source Serif 4`), spacing, and `.NET 8` WinForms mapping.

---

## Proposal & Core Architecture Docs (Updated ↔ Original Archive)

| Document | Updated Canonical Note | Archived Original Note |
| :--- | :--- | :--- |
| Proposal | [[offline_freelancer_workspace_proposal\|offline_freelancer_workspace_proposal]] | [[Original/offline_freelancer_workspace_proposal\|Original]] |
| PRD | [[Docs/prd\|prd]] | [[Original/Docs/prd\|Original]] |
| TRD | [[Docs/trd\|trd]] | [[Original/Docs/trd\|Original]] |
| Application Flow | [[Docs/app_flow\|app_flow]] | [[Original/Docs/app_flow\|Original]] |
| Backend Architecture | [[Docs/backend_architecture\|backend_architecture]] | [[Original/Docs/backend_architecture\|Original]] |
| Database Schema | [[Docs/database_schema\|database_schema]] | [[Original/Docs/database_schema\|Original]] |
| Delivery Integration Contracts | [[Docs/delivery_integration_contracts\|delivery_integration_contracts]] | [[Original/Docs/delivery_integration_contracts\|Original]] |
| Master Implementation Plan | [[Docs/implementation_plan\|implementation_plan]] | [[Original/Docs/implementation_plan\|Original]] |
| MVP Delivery Scope | [[Docs/mvp_delivery_scope\|mvp_delivery_scope]] | [[Original/Docs/mvp_delivery_scope\|Original]] |
| MVP Implementation Plan | [[Docs/mvp_implementation_plan\|mvp_implementation_plan]] | [[Original/Docs/mvp_implementation_plan\|Original]] |

---

## Stage 1–4 Contract Packs (Updated ↔ Original Archive)

### Stage 1 (`1.0.3-stage1` — 18 Paths / 24 Ops · 21 Events · 8 Error Codes)
| File | Updated Canonical Note | Archived Original Note |
| :--- | :--- | :--- |
| Overview | [[Contracts/Stage 1/contracts_stage_1\|contracts_stage_1]] | [[Original/Contracts/Stage 1/contracts_stage_1\|Original]] |
| OpenAPI Spec | [[Contracts/Stage 1/openapi\|openapi]] (`openapi.yaml` synced 1-to-1) | [[Original/Contracts/Stage 1/openapi\|Original]] |
| Events Catalog | [[Contracts/Stage 1/events\|events]] | [[Original/Contracts/Stage 1/events\|Original]] |
| Events Schema | [[Contracts/Stage 1/events_schema\|events_schema]] | [[Original/Contracts/Stage 1/events_schema\|Original]] |
| Validation Requirements | [[Contracts/Stage 1/validation_requirements\|validation_requirements]] | [[Original/Contracts/Stage 1/validation_requirements\|Original]] |
| Examples | [[Contracts/Stage 1/examples\|examples]] | [[Original/Contracts/Stage 1/examples\|Original]] |
| Handoff Protocol | [[Contracts/Stage 1/handoff\|handoff]] | [[Original/Contracts/Stage 1/handoff\|Original]] |

### Stage 2 (`1.0.3-stage2` — 22 Paths / 32 Ops · 25 Events · 10 Error Codes)
| File | Updated Canonical Note | Archived Original Note |
| :--- | :--- | :--- |
| Overview | [[Contracts/Stage 2/contracts_stage_2\|contracts_stage_2]] | [[Original/Contracts/Stage 2/contracts_stage_2\|Original]] |
| OpenAPI Spec | [[Contracts/Stage 2/openapi_stage_2\|openapi_stage_2]] | [[Original/Contracts/Stage 2/openapi_stage_2\|Original]] |
| Events Catalog | [[Contracts/Stage 2/events_stage_2\|events_stage_2]] | [[Original/Contracts/Stage 2/events_stage_2\|Original]] |
| Events Schema | [[Contracts/Stage 2/events_schema_stage_2\|events_schema_stage_2]] | [[Original/Contracts/Stage 2/events_schema_stage_2\|Original]] |
| Validation Requirements | [[Contracts/Stage 2/validation_requirements_stage_2\|validation_requirements_stage_2]] | [[Original/Contracts/Stage 2/validation_requirements_stage_2\|Original]] |
| Examples | [[Contracts/Stage 2/examples_stage_2\|examples_stage_2]] | [[Original/Contracts/Stage 2/examples_stage_2\|Original]] |
| Handoff Protocol | [[Contracts/Stage 2/handoff_stage_2\|handoff_stage_2]] | [[Original/Contracts/Stage 2/handoff_stage_2\|Original]] |

### Stage 3 (`1.0.3-stage3` — 26 Paths / 36 Ops · 28 Events · 12 Error Codes)
| File | Updated Canonical Note | Archived Original Note |
| :--- | :--- | :--- |
| Overview | [[Contracts/Stage 3/contracts_stage_3\|contracts_stage_3]] | [[Original/Contracts/Stage 3/contracts_stage_3\|Original]] |
| OpenAPI Spec | [[Contracts/Stage 3/openapi_stage_3\|openapi_stage_3]] | [[Original/Contracts/Stage 3/openapi_stage_3\|Original]] |
| Events Catalog | [[Contracts/Stage 3/events_stage_3\|events_stage_3]] | [[Original/Contracts/Stage 3/events_stage_3\|Original]] |
| Events Schema | [[Contracts/Stage 3/events_schema_stage_3\|events_schema_stage_3]] | [[Original/Contracts/Stage 3/events_schema_stage_3\|Original]] |
| Validation Requirements | [[Contracts/Stage 3/validation_requirements_stage_3\|validation_requirements_stage_3]] | [[Original/Contracts/Stage 3/validation_requirements_stage_3\|Original]] |
| Examples | [[Contracts/Stage 3/examples_stage_3\|examples_stage_3]] | [[Original/Contracts/Stage 3/examples_stage_3\|Original]] |
| Handoff Protocol | [[Contracts/Stage 3/handoff_stage_3\|handoff_stage_3]] | [[Original/Contracts/Stage 3/handoff_stage_3\|Original]] |

### Stage 4 (`1.0.3-stage4` — 31 Paths / 41 Ops · 32 Events · 14 Error Codes · 33 Boundary Tests [29 Core + 4 Variants])
| File | Updated Canonical Note | Archived Original Note |
| :--- | :--- | :--- |
| Overview | [[Contracts/Stage 4/contracts_stage_4\|contracts_stage_4]] | [[Original/Contracts/Stage 4/contracts_stage_4\|Original]] |
| OpenAPI Spec | [[Contracts/Stage 4/openapi_stage_4\|openapi_stage_4]] | [[Original/Contracts/Stage 4/openapi_stage_4\|Original]] |
| Events Catalog | [[Contracts/Stage 4/events_stage_4\|events_stage_4]] | [[Original/Contracts/Stage 4/events_stage_4\|Original]] |
| Events Schema | [[Contracts/Stage 4/events_schema_stage_4\|events_schema_stage_4]] | [[Original/Contracts/Stage 4/events_schema_stage_4\|Original]] |
| Validation Requirements | [[Contracts/Stage 4/validation_requirements_stage_4\|validation_requirements_stage_4]] | [[Original/Contracts/Stage 4/validation_requirements_stage_4\|Original]] |
| Boundary Tests | [[Contracts/Stage 4/boundary_tests_stage_4\|boundary_tests_stage_4]] | [[Original/Contracts/Stage 4/boundary_tests_stage_4\|Original]] |
| Examples | [[Contracts/Stage 4/examples_stage_4\|examples_stage_4]] | [[Original/Contracts/Stage 4/examples_stage_4\|Original]] |
| Handoff Protocol | [[Contracts/Stage 4/handoff_stage_4\|handoff_stage_4]] | [[Original/Contracts/Stage 4/handoff_stage_4\|Original]] |

---

## Phase 2 Execution Slice Contracts (P2A–P2D)

Execution packs breaking Phase 2 into agent-ready, non-overlapping coding slices (`p2a_openapi.yaml` and `p2b_openapi.yaml` stay synced 1-to-1 with their `.md` specs). With `P2A` and `P2B` merged to `main`, `P2C` (WinForms UI Shell — CodeAnastasya Minimal) and `P2D` (Phase 2 QA & Contract Verification — strictly Phase 2 QA; Stage 4 `33`-test suite [`29` core + `4` variants] and `setup.iss` belong to Phase 4) are specified and ready for execution.

| Slice / File | Purpose | Status |
| :--- | :--- | :--- |
| [[Contracts/Phase 2/phase_2_overview\|phase_2_overview]] | Phase 2 roadmap, dependency DAG, branch/PR policy (`@rnznly`, `@SamHambunan`, `@tuboa2`), strict slice boundaries, and multi-agent issue protocol | `Active (P2A–P2C Merged — P2D Gate B Complete)` |
| [[Contracts/Phase 2/P2A/p2a_openapi\|p2a_openapi]] | P2A frozen contracts & solution scaffold (`1.0.3-p2a`, `3` paths / `3` ops, `21` schemas, `21` events; `p2a_openapi.yaml` synced 1-to-1) | `Merged & Reconciled (PR #3 / 3b5c87e + PR #4/#5)` |
| [[Contracts/Phase 2/P2A/p2a_github_issue\|p2a_github_issue]] | GitHub issue (`feat/p2a-solution-scaffold`) for Reenznly (`@rnznly`) | `Merged & Reconciled (PR #3 / 3b5c87e)` |
| [[Contracts/Phase 2/P2B/p2b_openapi\|p2b_openapi]] | P2B SQLite data layer & Stage 1 core backend spec (`1.0.3-p2b`, `8` paths / `10` ops incl. `unarchiveClient`, `13` schemas incl. `UpdateStudioProfileRequest` & `ExportResult`, `7` active events; `p2b_openapi.yaml` synced 1-to-1) | `Merged (PR #6 & PR #7 / f8df0c5)` |
| [[Contracts/Phase 2/P2B/p2b_github_issue\|p2b_github_issue]] | GitHub issue (`feat/p2b-core-backend`, Issue `#1`, Track B1 Sam Hambunan `@SamHambunan` [incl. `SolutionScaffoldSmokeTests.cs`] + Track B2 Reenznly `@rnznly`, QA Efren Pongase `@tuboa2`) | `Merged (PR #7 / f8df0c5)` |
| [[Contracts/Phase 2/P2C/p2c_github_issue\|p2c_github_issue]] | GitHub issue (`feat/p2c-ui-shell`, Issue `#9`) for WinForms shell, theme engine, bundled `.ttf` fonts, `DashboardView`, `ClientsView`, `SettingsView`, and `Program.cs` UI wiring (`@rnznly`) | `Merged (PR #11 / 80aff92)` |
| [[Contracts/Phase 2/P2D/p2d_github_issue\|p2d_github_issue]] | GitHub issue (`feat/p2d-phase2-qa`, Issue `#10`) for Phase 2 Gate B QA, clean `%LocalAppData%\StudioBench\studio.db` checks, `1.0.3-p2b` parity, and `CodeAnastasyaMinimal` accessibility audit (`@tuboa2`) | `Active Gate B QA (Issue #10)` |
