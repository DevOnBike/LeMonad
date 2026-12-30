# Changelog

All notable changes to `DevOnBike.LeMonad`. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).
Version numbers track the .NET release line the package targets.

## [11.2.1] - unreleased

### Changed

- README: a "What it shortens — before & after" section with three worked examples
  (null/guard pyramid, validation that collects all errors, fallback chains without nested try/catch).
- Repository: agent working rules (`AGENTS.md`, `REVIEW.md`, `.claude/`), no library changes.

## [11.2.0] - 2026-12-30

Not published to NuGet.org on its own; ships with 11.2.1. Versioning jumps from 8.x to 11.x to track the
.NET release line.

### Changed

- **Target frameworks: `net10.0;net11.0`** (was `net8.0;net11.0`). .NET 8 is past end of support.
- **Cancellation semantics, uniform across the API.** Waiting for the source task is always cancellable;
  callback tasks are awaited to completion by default, with a new `allowCancelWaitCallback: true` overload
  on every async method to stop waiting on cancellation. A pre-canceled token prevents callback invocation.
- **`Result.TryAsync` captures an `OperationCanceledException` that does not come from the caller's token**
  (for example an `HttpClient` timeout) as a Failure. Cancellation through the caller's token still
  propagates. Previously every `OperationCanceledException` propagated.
- **Composition rejects the uninitialized `default(Result<,>)`**: `Ensure`, `Tap`, `TapAsync` and related
  methods throw `InvalidOperationException` instead of silently passing it through. Inspection
  (`TryGetValue`, `TryGetError`, `GetValueOrDefault`, `ToString`) stays safe.

### Added

- `WithDefaultError` / `WithDefaultErrorAsync` — normalize an uninitialized result into an explicit Failure;
  `Tap`/`TapAsync` overloads with an error factory.
- `ThrowIfFailure` — exception boundary that rethrows the stored exception with its original stack trace.
- `ToResult` on nullable references and `Nullable<T>` — lift a possibly missing value into a Result.
- `Ensure` on a plain value — lift and validate in one step.
- `Combine` overload with an error aggregation function.
- `Result.Success<TError>()` — shorthand for a successful `Result<Unit, TError>`.
- `Result.Try(Action)` and `Result.TryAsync(Func<CancellationToken, Task>)` — wrap value-less operations
  as `Result<Unit, Exception>`.
- Safe `ToString` (`Success(42)` / `Failure(boom)` / `Default (uninitialized)`) and a debugger display.

## [8.1.0] - 2026-12-11

### Added

- **.NET 11 discriminated-union bridge** (`net11.0` target): `ResultUnion<TValue, TError>` with
  `Success<T>`/`Failure<E>` case records, `AsUnion`/`AsUnionAsync`/`ToResult`, exhaustive switch support.
- Recovery API: `Compensate`/`CompensateAsync`, `OrElse`/`OrElseAsync`.
- `Combine` — aggregate many results, collecting all errors.
- `Result.Try`/`Result.TryAsync` — capture thrown exceptions as `Result<T, Exception>`.
- Exception-free access: `TryGetValue`, `TryGetError`, `GetValueOrDefault`.
- Async bridges over `Task<Result<...>>`: `MapAsync`, `MapErrorAsync`, `BindAsync`, `TapAsync`,
  `TapErrorAsync`, `EnsureAsync`, `MatchAsync`, `SwitchAsync`, `ToResultAsync`, `ToUnitAsync`,
  `HandleFailureAsync` — every one with a required `CancellationToken`.
- XML doc comments across the public surface; SourceLink; trimming/AOT annotations.

### Fixed

- `Error` no longer returns a silent `default(TError)` for a value-type error on an uninitialized result.

## [8.0.0]

Initial release: the `Result<TValue, TError>` readonly record struct (factories, implicit operators,
`Match`/`Switch`, `Map`/`MapError`/`Bind`, LINQ `Select`/`SelectMany`), `Unit`, zero heap allocation on
the success path, `net8.0`.
