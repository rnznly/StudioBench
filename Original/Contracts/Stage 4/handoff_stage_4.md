# Stage 4 Final Defense & Maintenance Handoff Protocol (Finalized)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE4-HANDOFF` |
| **Contract Version** | `1.0.2-stage4` |
| **Extends** | `STAGE3-HANDOFF` (`1.0.2-stage3`) |
| **Status** | Finalized |

## Finalized Stage 4 Contract Markdown Pack (8 Files)
- `contracts-stage-4.md` — Master Stage 4 overview, delta summary, and C# service mapping
- `events-schema-stage-4.md` — `DomainEventEnvelope` JSON Schema (Draft 2020-12) with 27-event enum
- `events-stage-4.md` — Catalog of all 27 Stage 4 domain, operational, release & maintenance events
- `examples-stage-4.md` — 6 concrete Stage 4 JSON request, response, error, and event examples
- `openapi-stage-4.md` — Canonical Stage 4 OpenAPI 3.0.3 service contract (`38` operations)
- `validation-requirements-stage-4.md` — Stage 1–4 validation rules, migration/seeding invariants, and all 14 error codes
- `boundary-tests-stage-4.md` — 24 boundary-value & edge-case tests across all Stage 1–4 contracts
- `handoff-stage-4.md` — This final defense & post-release maintenance sign-off protocol

## Role-by-Role Final Defense Ownership

| Role | Stage 4 Final Responsibility | Defense Presentation Ownership |
| :--- | :--- | :--- |
| **Project Lead / Backend** | Verify `v1.0.0` GitHub Release, SHA-256 checksum, clean-PC zero-setup install, and `MigrationService` rollback safety | Architecture, SQLite zero-setup demo, Inno Setup installer & GitHub Releases walkthrough |
| **Frontend / UI Developer** | Final UI polish, responsive `1280x720`–`1920x1080` scaling check, demo data seeding test | Live UI walkthrough (Studio Settings, Clients, Projects/Revisions, Invoices/PDF, Dashboard) |
| **QA / Documentation Specialist** | Execute all 24 boundary tests (`boundary-tests-stage-4.md`), merge Stage 1–4 contract packs, PRD, TRD, ERD, wireframes, and User Manual in `[ProjectName]-Docs` | Track B Target Persona, Problem Statement, QA/boundary test results & documentation tour |

## Final Defense Exit Gate Checklist
- [ ] All 38 operations in `openapi-stage-4.md` (`1.0.2-stage4`) verified with zero broken `$ref` links
- [ ] All 27 events in `events-stage-4.md` match `events-schema-stage-4.md` (`schemaVersion: "4.0"`)
- [ ] All 14 error codes in `validation-requirements-stage-4.md` verified (including `ERR_MIGRATION_FAILED` and `ERR_WORKSPACE_NOT_EMPTY`)
- [ ] All 24 boundary tests in `boundary-tests-stage-4.md` executed and marked PASS
- [ ] Clean-PC installer test passed and `v1.0.0` `Setup.exe` published under GitHub Releases in `[ProjectName]-App`
- [ ] Both `[ProjectName]-Docs` and `[ProjectName]-App` repositories verified accessible with updated `README.md` links
- [ ] Final Team Sign-Off:
  - Project Lead / Backend: `[Member 1 Name]`
  - Frontend / UI Developer: `[Member 2 Name]`
  - QA / Documentation Specialist: `[Member 3 Name]`


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 4/handoff_stage_4|Updated Version]].