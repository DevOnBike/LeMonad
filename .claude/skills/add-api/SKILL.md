---
name: add-api
description: Add a new public method to the Result struct or a new extension method, with the full contract the library requires - cancellation semantics, default-result behaviour, XML docs, tests and README. Use when the user asks for a new API, overload or operator.
argument-hint: "<method name and what it does>"
---

# Add a public API

A public member of this package is forever. Walk every step; none is optional.

## Steps

1. **Place it.** Members of the struct go to `Sources/Main/Result.cs` (group: factories, access,
   functional core, LINQ). Extensions go to `Sources/Main/ResultExtensions.cs` into the numbered section
   that matches the purpose (transforming, validation, default results, side effects, consuming,
   creating, aggregation, recovery). .NET 11-only code goes to a file inside `#if NET11_0_OR_GREATER`.

2. **Decide the contract before the body.** Write down:
   - what happens on failure (the error must come through unchanged);
   - what happens on the uninitialized `default(Result<,>)` — throw via `ThrowIfUninitialized`/`Error`,
     or be explicitly safe; composing methods throw;
   - for async: the token is the last parameter, REQUIRED (never `= default`), passed to the callback,
     checked before and after awaiting the source; a pre-canceled token prevents the callback.

3. **For an async method, write the overload pair.** The full overload takes
   `bool allowCancelWaitCallback` before the token; the convenience overload delegates with `false`.
   Await through the internal `TaskExtensions.WaitAsync(token, allowCancelWaitCallback)` — source tasks
   with `true`, callback tasks with the parameter. Copy an existing method of the same shape
   (`MapAsync` is the reference).

4. **Check overload resolution.** A new overload must not steal calls from an existing one. The trap: a
   lambda that returns `Task<T>` must still bind to the generic variant, not a new `Task`-returning one.
   When in doubt, write the test that proves it.

5. **XML docs.** `/// <summary>` states the happy path; failure, cancellation and default-result
   behaviour go in the summary or `<remarks>`. Prose, not generic syntax — `Task<T>` inside a summary is
   CS1570 and fails the build.

6. **Tests in the same change** (`.claude/rules/tests.md`): success, failure, pre-canceled token,
   mid-flight cancellation where observable, uninitialized default for composing methods. Section banner
   and `Method_Scenario_Expectation` names.

7. **README** (packed into the nupkg): add the member to the API table; add or extend an example when the
   member earns one. Update `CLAUDE.md`'s layout line when the member starts a new group.

8. **Verify:** run the `/verify` skill — Release build, zero warnings, both frameworks green.

9. **Say the version bump.** New API is at least a minor bump. State it in your report; do not change
   `<Version>` unless the task says to release.
