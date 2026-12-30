# CLAUDE.md

Guidance for Claude Code when working in this repository.

How an agent works here (the same rules for each tool): @AGENTS.md
`.claude/rules/` has the details for each part of the code; `REVIEW.md` says what a review reports.

## What this is

LeMonad (`DevOnBike.LeMonad` on NuGet) is a small, dependency-free C# library providing a
`Result<TValue, TError>` monad for functional-style error handling. It multi-targets
`net10.0;net11.0`: the net11.0 build additionally ships a C# 15 discriminated-union bridge.
The core design goal is zero heap allocation for the result itself (`readonly record struct`).

## Layout

- `Sources/Main/` — the library (project `Main.csproj`, assembly/package `DevOnBike.LeMonad`, root namespace `DevOnBike.LeMonad`)
  - `Result.cs` — the `Result<TValue, TError>` struct (factories, implicit operators, `Match`/`Switch`, `Map`/`MapError`/`Bind`, LINQ `Select`/`SelectMany`, `TryGetValue`/`TryGetError`/`GetValueOrDefault`, a safe `ToString`, internal `ThrowIfUninitialized`) plus the non-generic static `Result` class (`Success<TError>()`, `Try`, `TryAsync`)
  - `ResultExtensions.cs` — extension methods: async bridges over `Task<Result<...>>` (`MapAsync`, `BindAsync`, `TapAsync`, `EnsureAsync`, `MatchAsync`, `ToResultAsync`, ...), async pipeline starters on plain `Result`, null lifting (`ToResult`), default-result normalization (`WithDefaultError`), exception boundary (`ThrowIfFailure`), recovery (`Compensate`, `OrElse`), and `Combine` (with an optional error-aggregation overload)
  - `TaskExtensions.cs` — internal `WaitAsync(token, allowCancelWaitCallback)` helper that selects cancellable waiting and applies `ConfigureAwait(false)`
  - `Unit.cs` — `Unit` type for operations with no meaningful value
  - `ResultUnion.cs` — .NET 11+ only (`#if NET11_0_OR_GREATER`): `Success<T>`/`Failure<E>` case
    records, the C# 15 `union ResultUnion<TValue, TError>`, and `AsUnion`/`AsUnionAsync`/`ToResult`
    conversions. The union is a compiler-generated wrapper type: inspect it with pattern matching,
    not reflection (`Assert.IsType` sees `ResultUnion<,>`). Converting to the union allocates.
- `Tests/` — xUnit tests (`DevOnBike.LeMonad.Tests`), one test class per source file
- `Benchmarks/` — BenchmarkDotNet project backing the zero-allocation claim
  (`dotnet run -c Release --project Benchmarks`); not packed, not run in CI

## Commands

```powershell
dotnet build LeMonad.sln          # build
dotnet test LeMonad.sln           # run all tests (xUnit)
dotnet pack Sources/Main/Main.csproj -c Release   # build the NuGet package
```

## Conventions

- Every public API change needs matching tests in `Tests/`; keep the existing naming style
  (`Method_Scenario_Expectation`) and section banners.
- All async extension methods take a REQUIRED `CancellationToken` parameter (never `= default` —
  owner's explicit decision: callers must consciously pass a token). Await through the internal
  `TaskExtensions.WaitAsync(token, allowCancelWaitCallback)` helper: source tasks are waited
  cancellably (`true`), callback tasks honor the method's `allowCancelWaitCallback` parameter
  (default `false` = awaited to completion). Check `token.ThrowIfCancellationRequested()` before
  and after awaiting the source; a pre-canceled token must prevent callback invocation.
- A `default` (uninitialized) `Result` is rejected by composition (`ThrowIfUninitialized`);
  normalize it first with `WithDefaultError` or a `Tap`/`TapAsync` overload taking an error factory.
- `<Nullable>enable</Nullable>` is on in both projects — keep annotations accurate; the struct's
  private fields are `TValue?`/`TError?` with `!` at guarded access points.
- NuGet versions are managed centrally in `Directory.Packages.props` (Central Package Management);
  `PackageReference` entries in csproj files must not carry a `Version` attribute.
- Public members get XML doc comments (`GenerateDocumentationFile` is on; CS1591 is suppressed,
  but malformed XML still produces CS1570 warnings — keep the build warning-free).
- Generic parameter naming in the struct is `TValue`/`TError`; extensions currently use short
  names (`T`, `U`, `F`, `R`).
- `README.md` is packed into the NuGet package — keep it accurate when the API changes.

## CI / Release

- Workflows install both .NET SDKs (10.0.x and 11.0.x) — required by the multi-targeting.
- `.github/workflows/build.yml` — build + test on Linux/Windows/macOS for pushes and PRs to `main`;
  Linux job also uploads a coverage report.
- `.github/workflows/publish-nuget.yml` — manual (`workflow_dispatch`) publish to NuGet.org;
  version comes from the input or from `<Version>` in `Main.csproj`. Uses NuGet Trusted Publishing:
  `NuGet/login@v1` exchanges the job's GitHub OIDC token (`id-token: write`) for a short-lived API
  key — no long-lived key in secrets; only the `NUGET_USER` secret (nuget.org username) plus a
  Trusted Publishing policy configured on nuget.org for this repo/workflow.
- `SourceRevisionId` is injected by CI (`-p:SourceRevisionId=<sha>`); the `N/A` in the csproj is
  just the local fallback.
