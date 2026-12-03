# Stage 1 → Stage 2 Handoff Protocol (Finalized)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE1-HANDOFF` |
| **Contract Version** | `1.0.2-stage1` |
| **Status** | Finalized |

## Finalized Stage 1 Markdown Pack (7 Files)
- `contracts-stage-1.md` — Master overview, architecture note, and C# mapping
- `events-schema.md` — `DomainEventEnvelope` JSON Schema (Draft 2020-12)
- `events.md` — Catalog of all 17 canonical domain events and WinForms threading rules
- `examples.md` — 6 concrete request, response, validation error, and event payload examples
- `openapi.md` — OpenAPI 3.0.3 service contract (22 operations) + C# `IService` mapping
- `validation-requirements.md` — 7 entity field contracts, 5 business logic invariants, and 8 error codes
- `handoff.md` — This handoff protocol, change-control rules, and exit gate checklist

## Role-by-Role Handoff Deliverables

| Role | Stage 1 Output (Must Complete Before Stage 2) | Receives at Handoff |
| :--- | :--- | :--- |
| **Project Lead / Backend** | Finalized SQLite `CREATE TABLE` DDL, C# `Models/` DTOs, `IService` interfaces, `IEventBus` skeleton, and `DatabaseInitializer` | UI data-binding expectations and QA test matrix |
| **Frontend / UI Developer** | Approved wireframes for all 5 modules (Dashboard, Clients, Projects, Invoices, Settings) with field names matching `validation-requirements.md` | Frozen C# `IService` signatures (`openapi.md`) and 17 event types (`events.md`) |
| **QA / Documentation Specialist** | Merged Stage 1 contract pack, SRS, ERD, Target User Persona, and validation test cases in `[ProjectName]-Docs` | Frozen error codes (`validation-requirements.md`) and clean-PC installer test checklist |

## Contract Change-Control Rules
- **No Silent Breaking Changes:** Renaming a DTO property, enum value, SQLite column, or event type after Stage 1 freeze requires updating the contract files in `[ProjectName]-Docs` first and opening a tagged PR in `[ProjectName]-App`.
- **Minor Bumps (`1.1.0`):** Additive changes only (new optional fields or new event types) that do not break existing WinForms bindings.
- **Major Bumps (`2.0.0`):** Breaking changes require sign-off from all 3 team members and a matching SQLite schema migration step in `DatabaseInitializer`.

## Stage 1 Exit Gate Checklist
- [ ] Project name locked and both repositories (`[ProjectName]-Docs` and `[ProjectName]-App`) created
- [ ] All 7 entity schemas, `isOverdue` logic, and 8 error codes in `validation-requirements.md` approved
- [ ] Event envelope (`events-schema.md`) and all 17 domain events (`events.md`) approved for `IEventBus`
- [ ] All 22 operations and schemas in `openapi.md` (`1.0.2-stage1`) validated with zero broken `$ref` links
- [ ] First-launch `%LocalAppData%\[ProjectName]\studio.db` auto-initialization verified as the single source of truth for the installer rule
- [ ] Sign-off completed:
  - Project Lead / Backend: `[Member 1 Name]`
  - Frontend / UI Developer: `[Member 2 Name]`
  - QA / Documentation Specialist: `[Member 3 Name]`


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 1/handoff|Updated Version]].