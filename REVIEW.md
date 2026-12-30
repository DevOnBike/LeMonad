# Review instructions

LeMonad is a published NuGet package. A defect here reaches every application that composes a pipeline
with it, and a wrong cancellation or error path hides inside code that looks functional and tidy. Read a
change of `Sources/Main` with more care than a change of tests or documentation.

`CLAUDE.md` holds the conventions. This file says what a review reports, and at what severity.

## What Important means here

Report as Important only a finding that has one of these effects:

- a pipeline loses an error or a value: a failure comes out as a success, an error is replaced or
  swallowed, a `Combine` drops one of the errors;
- a callback runs when it must not: on a failure path, on a pre-canceled token, or on an
  uninitialized default result;
- cancellation is wrong: an `OperationCanceledException` of the caller's token is captured as a
  Failure, or a cancellation that must propagate does not;
- a public signature, a generic constraint or an observable behaviour changes without the change
  saying so (every consumer of the package is affected);
- the success path of the struct or of an extension allocates where the documentation says it does not;
- the package builds or behaves differently on `net10.0` and `net11.0` where the README says the API
  is identical;
- a test asserts the opposite of the documented behaviour, so the suite defends a defect.

Style, naming, structure and refactoring ideas are Nit at most.

## Evidence

- A claim about behaviour needs a `file:line` in the source, not a guess from a name.
- Give the input or the state that starts the failure, and the wrong result.
- Before you report a missing check, read the method it delegates to: the guard is often in the
  `Error` getter, in `ThrowIfUninitialized` or in the overload with more parameters.
- If you could not verify a finding, say so in the finding.

## Nits

Report at most five Nits in one review.

## Do not report

- What the build already stops: nullable warnings, CS1570 (malformed XML docs), analyzer output —
  `TreatWarningsAsErrors` is on.
- Decisions of the owner:
  - every async method takes a required `CancellationToken`; there is no `= default` overload;
  - there is no `IsFailure` property (use `!result.IsSuccess`);
  - the implicit conversions are ambiguous for `Result<T, T>` — documented, not corrected;
  - converting to the union allocates — documented;
  - callback tasks are awaited to completion by default; `allowCancelWaitCallback: true` is the opt-in;
  - extensions use short generic names (`T`, `U`, `F`, `R`) while the struct uses `TValue`/`TError`.
- A missing API that nobody asked for. Propose it outside the review.

## Always check: the contract of a pipeline method

- The failure path copies the error unchanged; the success path copies the value unchanged.
- The callback gets the token, and a pre-canceled token prevents its invocation.
- `token.ThrowIfCancellationRequested()` runs before and after awaiting the source task.
- The source task is awaited cancellably; the callback task honours `allowCancelWaitCallback`.
- The uninitialized default either throws `InvalidOperationException` or is explicitly safe
  (`TryGet*`, `GetValueOrDefault`, `ToString`, `WithDefaultError`): the XML doc says which.
- An overload with fewer parameters delegates to the full one; the behaviour cannot drift apart.

## Always check: the published surface

- A new public member has an XML doc comment that states the failure, cancellation and default-result
  behaviour, not only the happy path.
- A new overload does not steal calls from an existing one (overload resolution for lambdas: check a
  `Task<T>`-returning lambda still binds to the generic variant).
- `README.md` (packed into the nupkg) and `CLAUDE.md` describe the surface after the change.
- The change says which version bump it needs.

## Always check: tests

- A corrected defect has a test that fails without the correction.
- A new method has tests for success, failure, cancellation (pre-canceled and mid-flight) and, where
  the method composes, the uninitialized default.
- Union tests inspect with pattern matching, never with reflection.
- A test touches no file system path outside a temporary directory, no network and no real clock
  dependency that can make it flaky.

A missing test is a Nit, except for cancellation semantics and error-path correctness. There it is
Important.
