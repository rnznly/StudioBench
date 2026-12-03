# StudioBench Documentation Index

> **Project Name:** StudioBench (Offline Freelancer & Creative Studio Workspace)  
> **Repository:** [`rnznly/StudioBench`](https://github.com/rnznly/StudioBench) (unified repository: `Docs/`, `Contracts/`, `src/StudioBench/`, `tests/StudioBench.Tests/`, `installer/`)  
> **Design System:** [[Docs/CodeAnastasyaMinimal|CodeAnastasya Minimal]] (adapted from [`bryllim/bryl-minimal-design`](https://github.com/bryllim/bryl-minimal-design))  
> **Team Roster (3 Members):** **Reenznly** (Project Lead, Frontend & Backend) · **Sam** (Backend) · **Efren** (Backend, QA & Documentation)

---

## Vault Graph Architecture

- **Vision & Requirements Hub:** [[offline_freelancer_workspace_proposal|Project Proposal]] → [[Docs/prd|PRD]] ↔ [[Docs/trd|TRD]] ↔ [[Docs/app_flow|Application Flow]] ↔ [[Docs/backend_architecture|Backend Architecture]] ↔ [[Docs/database_schema|Database Schema]]
- **Design System Hub:** [[Docs/CodeAnastasyaMinimal|CodeAnastasya Minimal]] ↔ all `Docs/*` and `Contracts/Stage 1..4/*`
- **Delivery & Scope Governance:** [[Docs/mvp_delivery_scope|MVP Delivery Scope]] ↔ [[Docs/mvp_implementation_plan|MVP Implementation Plan]] ↔ [[Docs/implementation_plan|Master Implementation Plan]] ↔ [[Docs/delivery_integration_contracts|Delivery & Integration Contracts]]
- **Cumulative Stage Contract Chain:** [[Contracts/Stage 1/contracts_stage_1|Stage 1]] → [[Contracts/Stage 2/contracts_stage_2|Stage 2]] → [[Contracts/Stage 3/contracts_stage_3|Stage 3]] → [[Contracts/Stage 4/contracts_stage_4|Stage 4]] (including [[Contracts/Stage 4/boundary_tests_stage_4|24 Boundary Tests]])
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

### Stage 1 (`1.0.2-stage1` — 16 Paths / 22 Ops · 17 Events · 8 Error Codes)
| File | Updated Canonical Note | Archived Original Note |
| :--- | :--- | :--- |
| Overview | [[Contracts/Stage 1/contracts_stage_1\|contracts_stage_1]] | [[Original/Contracts/Stage 1/contracts_stage_1\|Original]] |
| OpenAPI Spec | [[Contracts/Stage 1/openapi\|openapi]] (`openapi.yaml` synced 1-to-1) | [[Original/Contracts/Stage 1/openapi\|Original]] |
| Events Catalog | [[Contracts/Stage 1/events\|events]] | [[Original/Contracts/Stage 1/events\|Original]] |
| Events Schema | [[Contracts/Stage 1/events_schema\|events_schema]] | [[Original/Contracts/Stage 1/events_schema\|Original]] |
| Validation Requirements | [[Contracts/Stage 1/validation_requirements\|validation_requirements]] | [[Original/Contracts/Stage 1/validation_requirements\|Original]] |
| Examples | [[Contracts/Stage 1/examples\|examples]] | [[Original/Contracts/Stage 1/examples\|Original]] |
| Handoff Protocol | [[Contracts/Stage 1/handoff\|handoff]] | [[Original/Contracts/Stage 1/handoff\|Original]] |

### Stage 2 (`1.0.2-stage2` — 21 Paths / 30 Ops · 21 Events · 10 Error Codes)
| File | Updated Canonical Note | Archived Original Note |
| :--- | :--- | :--- |
| Overview | [[Contracts/Stage 2/contracts_stage_2\|contracts_stage_2]] | [[Original/Contracts/Stage 2/contracts_stage_2\|Original]] |
| OpenAPI Spec | [[Contracts/Stage 2/openapi_stage_2\|openapi_stage_2]] | [[Original/Contracts/Stage 2/openapi_stage_2\|Original]] |
| Events Catalog | [[Contracts/Stage 2/events_stage_2\|events_stage_2]] | [[Original/Contracts/Stage 2/events_stage_2\|Original]] |
| Events Schema | [[Contracts/Stage 2/events_schema_stage_2\|events_schema_stage_2]] | [[Original/Contracts/Stage 2/events_schema_stage_2\|Original]] |
| Validation Requirements | [[Contracts/Stage 2/validation_requirements_stage_2\|validation_requirements_stage_2]] | [[Original/Contracts/Stage 2/validation_requirements_stage_2\|Original]] |
| Examples | [[Contracts/Stage 2/examples_stage_2\|examples_stage_2]] | [[Original/Contracts/Stage 2/examples_stage_2\|Original]] |
| Handoff Protocol | [[Contracts/Stage 2/handoff_stage_2\|handoff_stage_2]] | [[Original/Contracts/Stage 2/handoff_stage_2\|Original]] |

### Stage 3 (`1.0.2-stage3` — 25 Paths / 34 Ops · 24 Events · 12 Error Codes)
| File | Updated Canonical Note | Archived Original Note |
| :--- | :--- | :--- |
| Overview | [[Contracts/Stage 3/contracts_stage_3\|contracts_stage_3]] | [[Original/Contracts/Stage 3/contracts_stage_3\|Original]] |
| OpenAPI Spec | [[Contracts/Stage 3/openapi_stage_3\|openapi_stage_3]] | [[Original/Contracts/Stage 3/openapi_stage_3\|Original]] |
| Events Catalog | [[Contracts/Stage 3/events_stage_3\|events_stage_3]] | [[Original/Contracts/Stage 3/events_stage_3\|Original]] |
| Events Schema | [[Contracts/Stage 3/events_schema_stage_3\|events_schema_stage_3]] | [[Original/Contracts/Stage 3/events_schema_stage_3\|Original]] |
| Validation Requirements | [[Contracts/Stage 3/validation_requirements_stage_3\|validation_requirements_stage_3]] | [[Original/Contracts/Stage 3/validation_requirements_stage_3\|Original]] |
| Examples | [[Contracts/Stage 3/examples_stage_3\|examples_stage_3]] | [[Original/Contracts/Stage 3/examples_stage_3\|Original]] |
| Handoff Protocol | [[Contracts/Stage 3/handoff_stage_3\|handoff_stage_3]] | [[Original/Contracts/Stage 3/handoff_stage_3\|Original]] |

### Stage 4 (`1.0.2-stage4` — 29 Paths / 38 Ops · 27 Events · 14 Error Codes · 24 Boundary Tests)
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
