---
paths:
  - "Sources/Main/**"
---

# The library

- `Result<TValue, TError>` is a `readonly record struct`. The success path of the struct and of every
  extension allocates nothing on the heap, unless the XML doc says so (`Combine` builds lists, the union
  bridge allocates its case records). `Benchmarks/` backs the claim.
- The private fields are `TValue? _value`, `TError? _error`, `bool _initialized`; access them through the
  guarded members, with `!` only at points the guards cover.
- **The uninitialized default:** `default(Result<,>)` is a failure that carries no error. Inspection
  (`TryGetValue`, `TryGetError`, `GetValueOrDefault`, `ToString`) is safe; composition throws
  `InvalidOperationException` (`ThrowIfUninitialized`, or the `Error` getter). A new member decides which
  group it joins and says so in its XML doc. Normalization is `WithDefaultError`.
- **Async pattern, copy it exactly:**
  1. `CancellationToken token` is the last parameter and is REQUIRED — never `= default`
     (owner's explicit decision).
  2. `token.ThrowIfCancellationRequested()` before and after awaiting the source task.
  3. Await through the internal `TaskExtensions.WaitAsync(token, allowCancelWaitCallback)`:
     source tasks with `true`, callback tasks with the method's `allowCancelWaitCallback` parameter.
  4. The convenience overload without `allowCancelWaitCallback` delegates to the full one with `false`.
  5. The callback gets the token; a pre-canceled token prevents its invocation.
- Generic names: the struct uses `TValue`/`TError`; extensions use `T`, `U`, `F`, `R`. Keep both as they are.
- Every public member has an XML doc comment (`///`) that states failure, cancellation and default-result
  behaviour. Prose instead of generic syntax in summaries — `Task<T>` inside a summary is malformed XML
  and CS1570 fails the build.
- `ResultUnion.cs` is entirely inside `#if NET11_0_OR_GREATER`. Any new file that uses C# 15 syntax needs
  the same guard, or the `net10.0` target breaks. The union is a compiler wrapper type: pattern matching
  only, no reflection.
- The library has zero package references. Do not add one.
- `README.md` is packed into the nupkg: a change of the public surface corrects the Quick start, the
  examples and the API table in the same change.
