# Stage 3 RC and Stage 4 GA release

| Gate | GitHub destination | Upload together |
| --- | --- | --- |
| Stage 3 RC | [v1.0.0-rc prerelease](https://github.com/rnznly/StudioBench/releases/tag/v1.0.0-rc) | `StudioBench-Setup-v1.0.0-rc.exe` and `StudioBench-Setup-v1.0.0-rc.exe.sha256` |
| Stage 4 GA | [v1.0.0 release](https://github.com/rnznly/StudioBench/releases/tag/v1.0.0) | `StudioBench-Setup-v1.0.0.exe` and `StudioBench-Setup-v1.0.0.exe.sha256` |

The tag pages become available when their releases are published. Use the [repository's Releases page](https://github.com/rnznly/StudioBench/releases) to find available builds.

1. Run the repository's [CI checks](../.github/workflows/ci.yml) on the exact release candidate commit. Pass `node tests/validate-contracts.cjs` with the CI dependencies, `python tests/validate_reference_schema.py`, `dotnet build StudioBench.sln -c Release` with zero warnings, and `dotnet test StudioBench.sln -c Release --no-build`. For GA, include all 33 Stage 4 boundary cases and run the [TRD benchmark](trd.md#4-performance-benchmarks-packaging--distribution-requirements) on the 1,000-record fixture. Record cold self-contained startup through first dashboard paint (under 1,500 ms) and warm query p95 (under 500 ms).
2. Build and verify the candidate with the [packaging runbook](packaging-and-installer-stage-3.md). Run the [app usage checklist](user-manual-stage-3.md) on that build. For GA, include Stage 4 migration and isolated demo verification.
3. Record evidence and obtain sign-offs from `@rnznly`, `@SamHambunan`, and `@tuboa2` in the applicable [Stage 3](../Contracts/Stage%203/handoff_stage_3.md) or [Stage 4](../Contracts/Stage%204/handoff_stage_4.md) handoff before publishing.
4. On GitHub, draft a release targeting the verified commit, select or create its tag, and attach the tested pair. Include changes, Windows x64 requirements, and a full GitHub URL to the [user manual](05-User-Manual/user-manual.md) at the release tag in the release notes. Mark the RC as a prerelease. Publish GA as the stable release after Stage 4 approval.
5. Download the published assets, check their hash and filenames, and verify the installed manifest from that pair. Open the README links and confirm the intended release page and assets are available.

If the candidate fails before publication, fix it and repeat validation on the new commit and artifact pair. If a published build has a regression, document it on the release and verify the fix under a new version. Back up existing workspaces before changing app versions and verify database compatibility before any downgrade.
