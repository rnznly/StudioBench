# Stage 3 Release Packaging & RC Sign-Off Protocol (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE3-HANDOFF` |
| **Contract Version** | `1.0.3-stage3` |
| **Extends** | `STAGE2-HANDOFF` (`1.0.3-stage2`) |
| **Working Project** | `StudioBench` |
| **Repository** | `StudioBench` (`https://github.com/rnznly/StudioBench`) |
| **UI & PDF Design Spec** | [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

> **Scope Split vs. Stage 4:** Stage 3 governs **Release Candidate Packaging (`v1.0.0-rc`), Diagnostics, and CSV Export Readiness**. Final production **`v1.0.0` GA GitHub Release** (including `SchemaMigrations`, `DemoSeedService`, `ReleaseManifest`, and the `33`-test [`29` core + `4` variant] boundary defense matrix) lives strictly in Stage 4 ([[Contracts/Stage 4/handoff_stage_4|Stage 4 Handoff Protocol]]).

## Stage 3 Contract Markdown Pack (7 Files)
- [[Contracts/Stage 3/contracts_stage_3|contracts_stage_3.md]] — Master Stage 3 overview, delta summary, and `StudioBench.*` C# mapping
- [[Contracts/Stage 3/events_schema_stage_3|events_schema_stage_3.md]] — `DomainEventEnvelope` JSON Schema (Draft 2020-12) with 28-event enum
- [[Contracts/Stage 3/events_stage_3|events_stage_3.md]] — Catalog and explicit payload schemas of all 28 Stage 3 domain, operational & release events plus `IEventBus` (`InMemoryEventBus`) semantics
- [[Contracts/Stage 3/examples_stage_3|examples_stage_3.md]] — 8 concrete Stage 3 JSON request, response, error, and event examples
- [[Contracts/Stage 3/openapi_stage_3|openapi_stage_3.md]] — Canonical Stage 3 OpenAPI 3.0.3 service contract (`26` paths, `36` operations, `23` schemas)
- [[Contracts/Stage 3/validation_requirements_stage_3|validation_requirements_stage_3.md]] — Stage 1 + Stage 2 + Stage 3 validation rules, CSV export spec, invariants, and all 12 error codes
- [[Contracts/Stage 3/handoff_stage_3|handoff_stage_3.md]] — This Stage 3 RC packaging rubric check, role deliverables, Gate A / Gate B split, and 3-member sign-off gate

*(Note: `packaging-and-installer-stage-3.md`, `release-and-deployment-stage-3.md`, and `user-manual-stage-3.md` are **planned `Docs/` companion deliverables** authored by `Efren Pongase` `@tuboa2` in Phase 3–4 of `StudioBench` — they do NOT block Gate A Phase 1 Contract Freeze.)*

## Role-by-Role Stage 3 Deliverables (3-Member Team)

| Role & Member | Stage 3 Output (Must Complete Before Gate B RC Exit) | Hands Off To |
| :--- | :--- | :--- |
| **Project Lead, Frontend & Backend (`Reenznly` `@rnznly` · `https://github.com/rnznly`)** | Verify all 5 WinForms views (`DashboardView`, `ClientsView`, `ProjectsView`, `InvoicesView`, `SettingsView`) at `1280×720` / high-DPI, wire Diagnostics Export & Revenue CSV Export dialogs, and coordinate `v1.0.0-rc` RC build via feature-branch PRs against protected `main` | `Efren Pongase` (`@tuboa2`) for RC QA & non-author PR review (`Sam Hambunan` `@SamHambunan`, `Efren Pongase` `@tuboa2`) |
| **Backend (`Sam Hambunan` `@SamHambunan` · `https://github.com/SamHambunan`)** | Implement `IAppDiagnosticsService`, `IDatabaseHealthService.VerifyFirstLaunchSetup()`, `IReportExportService` (OWASP formula-neutralized CSV + C# `decimal` `AwayFromZero` totals), diagnostics user-path redaction, QuestPDF A4 polish, and `installer/setup.iss` compiling `StudioBench-Setup-v1.0.0-rc.exe` (`CloseApplications=yes`) | `Reenznly` (`@rnznly`) for release coordination & `Efren Pongase` (`@tuboa2`) for clean-PC RC test |
| **Backend, QA & Documentation (`Efren Pongase` `@tuboa2` · `https://github.com/tuboa2`)** | Execute Stage 3 RC verification (first-launch 8-table check, CSV OWASP injection tests, redacted diagnostics bundle check, reinstall-over-populated-data check), author planned `Docs/` companion runbooks (`packaging-and-installer-stage-3.md`, `release-and-deployment-stage-3.md`, `user-manual-stage-3.md`) in Phase 3–4, and maintain [[Docs/implementation_plan\|implementation_plan.md]] sync | All 3 Members (`Reenznly` `@rnznly`, `Sam Hambunan` `@SamHambunan`, `Efren Pongase` `@tuboa2`) — Stage 4 GA Readiness |

## Stage 3 Project Guidelines Compliance Check

| Requirement | Verification Evidence | Status |
| :--- | :--- | :--- |
| **Track B (Startup / Innovation)** | Target User Persona & Core Problem Statement documented in [[Docs/prd\|prd.md]] | `[ ]` |
| **3-Member Team Structure & PR Policy** | `Reenznly` (`@rnznly`), `Sam Hambunan` (`@SamHambunan`), and `Efren Pongase` (`@tuboa2`) assigned via feature branches and non-author peer-reviewed PRs against protected `main` | `[ ]` |
| **Unified GitHub Repository** | Unified `StudioBench` repository (`https://github.com/rnznly/StudioBench`) hosting `Docs/`, `Contracts/`, `src/StudioBench/StudioBench.csproj`, `tests/StudioBench.Tests/`, `installer/`, and `.github/workflows/ci.yml` | `[ ]` |
| **Integrated Embedded Database** | Raw `Microsoft.Data.Sqlite` + `Data/schema.sql` (`8` tables = `7` core + `SchemaMigrations` `'001_InitialSchema'`, `PRAGMA foreign_keys = ON`, `PRAGMA user_version`) bundled in app (no EF Core) | `[ ]` |
| **Zero-Manual-Setup Critical Rule** | Verified on clean Windows PC (`POST /system/first-launch/verify` returns `200` with `passed: true`, `tableCount: 8`, and DB at `%LocalAppData%\StudioBench\studio.db`) | `[ ]` |
| **Monochrome UI & PDF Design Compliance** | WinForms views and QuestPDF A4 invoice template conform to [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] | `[ ]` |
| **RC Installer Artifact Readiness** | `StudioBench-Setup-v1.0.0-rc.exe` compiled with Inno Setup (`installer/setup.iss`) and smoke-tested on clean Windows VM (preceding Stage 4 `v1.0.0` GA GitHub Release) | `[ ]` |

## Gate A — Phase 1 Contract Freeze Sign-Off (Specification Parity)
*(Complete before `P2B`/Phase 3 implementation; does NOT require runtime builds or Phase 3–4 companion runbooks.)*
- [ ] Stage 3 OpenAPI (`26` paths / `36` ops / `23` schemas), Events (`28` events), Validation rules (`12` error codes), and Examples (`8` redacted examples) frozen at `1.0.3-stage3`
- [ ] Gate A Sign-Off `(Pending)`: `Reenznly` (`@rnznly`) · `Sam Hambunan` (`@SamHambunan`) · `Efren Pongase` (`@tuboa2`)

## Gate B — Stage 3 Release Packaging & RC Exit Gate (`v1.0.0-rc`)
- [ ] All 36 operations in [[Contracts/Stage 3/openapi_stage_3|openapi_stage_3.md]] (`1.0.3-stage3`) verified with zero broken `$ref` links and implemented via feature-branch PRs
- [ ] All 28 events in [[Contracts/Stage 3/events_stage_3|events_stage_3.md]] conform to [[Contracts/Stage 3/events_schema_stage_3|events_schema_stage_3.md]] and `IEventBus` (`InMemoryEventBus`) rules
- [ ] All 12 error codes in [[Contracts/Stage 3/validation_requirements_stage_3|validation_requirements_stage_3.md]] handled gracefully without raw exceptions
- [ ] Clean-PC installer RC test (`StudioBench-Setup-v1.0.0-rc.exe` + `CloseApplications=yes` reinstall-over-data check) in Phase 3–4 `Docs/` deliverable `packaging-and-installer-stage-3.md` passed with zero manual DB steps (verified against `release-and-deployment-stage-3.md`)
- [ ] Phase 3–4 `Docs/` deliverable [[Docs/user-manual-stage-3|RC app walkthrough]] and [[Docs/05-User-Manual/user-manual|user manual with the installed dashboard screenshot]] verified and committed under `Docs/` in `StudioBench` (`Efren Pongase` `@tuboa2`), passing Stage 3 RC readiness into Stage 4 GA (`v1.0.0`)
- [ ] Gate B RC Sign-Off `(Pending)`:
  - Project Lead, Frontend & Backend `(Pending)`: `Reenznly` (`@rnznly`)
  - Backend `(Pending)`: `Sam Hambunan` (`@SamHambunan`)
  - Backend, QA & Documentation `(Pending)`: `Efren Pongase` (`@tuboa2`)

## Related Documents
- [[Docs/05-User-Manual/user-manual|User manual]] and [[Docs/user-manual-stage-3|App usage and RC walkthrough]]
- [[Docs/packaging-and-installer-stage-3|Packaging and installation]] and [[Docs/release-and-deployment-stage-3|Release and deployment]]
- [v1.0.0-rc release destination](https://github.com/rnznly/StudioBench/releases/tag/v1.0.0-rc)
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Upstream Stage 2:** [[Contracts/Stage 2/handoff_stage_2|Stage 2 Handoff Protocol]]
- **Peer Stage 3:** [[Contracts/Stage 3/contracts_stage_3|contracts_stage_3.md]], [[Contracts/Stage 3/openapi_stage_3|openapi_stage_3.md]], [[Contracts/Stage 3/events_stage_3|events_stage_3.md]], [[Contracts/Stage 3/events_schema_stage_3|events_schema_stage_3.md]], [[Contracts/Stage 3/validation_requirements_stage_3|validation_requirements_stage_3.md]], [[Contracts/Stage 3/examples_stage_3|examples_stage_3.md]]
- **Downstream Stage 4:** [[Contracts/Stage 4/handoff_stage_4|Stage 4 Handoff Protocol]]
- **Product, Packaging & Design:** [[Docs/prd|prd.md]], [[Docs/trd|trd.md]], [[Docs/implementation_plan|implementation_plan.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Original Archive:** [[Original/Contracts/Stage 3/handoff_stage_3|Original Pre-Reconciliation Snapshot]]
