---
paths:
  - ".github/workflows/**"
  - "Sources/Main/Main.csproj"
---

# Release and CI

- Every released version has a section in `CHANGELOG.md`, written when the change lands, not at release
  time. `<PackageReleaseNotes>` in the csproj points at that file; keep the link alive.
- The version lives in `<Version>` in `Sources/Main/Main.csproj`. The bump follows behaviour, not size:
  - **patch** — no observable behaviour changes (docs, internals, performance);
  - **minor** — new API, or a behavioural change in an edge case that the change documents;
  - **major** — a consumer must change code. Ask the owner before a major.
- Both workflows install the .NET SDKs **10.0.x and 11.0.x** — the multi-targeting needs both. A change of
  `<TargetFrameworks>` changes the SDK matrix in `build.yml` and `publish-nuget.yml`, the README's framework
  sentence and `CLAUDE.md`, in the same change.
- `build.yml` runs on pushes and PRs to `main` (Linux + Windows), with least-privilege `permissions` and a
  cancel-in-progress `concurrency` group. Keep both when you edit the file.
- `publish-nuget.yml` is manual (`workflow_dispatch`) and uses **NuGet Trusted Publishing**: `NuGet/login@v1`
  exchanges the job's OIDC token (`id-token: write`) for a short-lived API key. The only secret is
  `NUGET_USER` (the nuget.org user name). Never reintroduce a long-lived API key, and never echo the
  exchanged key into the log.
- The release flow: merge to `main` -> run the publish workflow -> verify on
  `https://api.nuget.org/v3-flatcontainer/devonbike.lemonad/index.json` (the web UI indexes later) ->
  tag `vX.Y.Z` on the released commit. The `/publish-release` skill walks these steps.
- `SourceRevisionId` is injected by CI (`-p:SourceRevisionId=<sha>`); the `N/A` in the csproj is only the
  local fallback. `-p:ContinuousIntegrationBuild=true` stays on Release builds in CI (SourceLink).
- A publish, a tag, a deleted secret and a workflow dispatch act outside the repository: only after the
  word of the owner.
