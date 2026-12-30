---
paths:
  - "Tests/**"
---

# Tests

- Layout: one test class per source file — `ResultTests`, `ResultExtensionsTests`, `ResultUnionTests`
  (the last one inside `#if NET11_0_OR_GREATER`). Namespace `DevOnBike.LeMonad.Tests`.
- xUnit (`[Fact]`, `[Theory]` + `[InlineData]`), plain `Assert`. No mocking library — the code under test
  has no dependencies to mock.
- Method names: `Method_Scenario_Expectation`. Keep the numbered `// ====` section banners; a new API goes
  into the section that matches its group, or a new section at the end.
- Every public API change lands with tests in the same change: success, failure, cancellation
  (pre-canceled token prevents the callback; mid-flight cancellation where the method's contract makes it
  observable) and, for composing methods, the uninitialized `default(Result<,>)`.
- Pass `CancellationToken.None` explicitly where cancellation is not the subject — the API has no optional
  tokens, and the tests must not suggest otherwise.
- For cancellation-timing tests use `TaskCompletionSource` and `CancellationTokenSource`, never `Task.Delay`
  with a guessed duration — the suite stays fast and cannot flake.
- Union tests inspect with a switch expression or `is` pattern. `Assert.IsType` sees the compiler wrapper
  `ResultUnion<,>`, not the case record.
- Results: assert `result.IsSuccess` (there is no `IsFailure`) and the relevant part of `result.Error`.
- Tests run in CI on Linux and Windows with no network, no secrets and no fixed file paths. A file a test
  writes goes to a temporary directory.
- When a test fails, find out whether the test or the code is wrong before changing either, and say which
  one you changed and why. Do not weaken an assertion to make a run green.

Run one class:

```powershell
dotnet test LeMonad.sln -c Release --filter "FullyQualifiedName~ResultExtensionsTests"
```
