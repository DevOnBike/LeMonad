# LeMonad

[![Tests](https://github.com/DevOnBike/LeMonad/actions/workflows/build.yml/badge.svg)](https://github.com/DevOnBike/LeMonad/actions/workflows/build.yml)
[![NuGet](https://img.shields.io/nuget/v/DevOnBike.LeMonad.svg)](https://www.nuget.org/packages/DevOnBike.LeMonad)

Functional C# extensions: a lightweight, allocation-friendly `Result<TValue, TError>` monad for .NET, with async pipeline support.

The package multi-targets **.NET 10** (`net10.0`) and **.NET 11** (`net11.0`) — the core API is identical on both; the .NET 11 build additionally ships the C# 15 discriminated-union bridge described below.

- **Zero dependencies** — one small assembly.
- **`readonly record struct`** — no heap allocation for the result itself, value equality for free.
- **Explicit error handling** — no exceptions for control flow; `Match` forces you to handle both paths.
- **Async-first pipelines** — extensions over `Task<Result<...>>` with `CancellationToken` propagated through the whole chain.
- **LINQ query syntax** — `from x in result ...` just works.
- **C# 15 discriminated unions** — on .NET 11+, `AsUnion()` gives you an exhaustively-matched union view.

## Installation

```shell
dotnet add package DevOnBike.LeMonad
```

## Quick start

```csharp
using DevOnBike.LeMonad;

Result<User, string> FindUser(int id) =>
    id > 0
        ? new User(id)              // implicit conversion -> Success
        : "Invalid id";             // implicit conversion -> Failure

var message = FindUser(42).Match(
    onSuccess: user => $"Hello, user {user.Id}!",
    onFailure: error => $"Oops: {error}");
```

## What it shortens — before & after

### The null/guard pyramid

A typical endpoint: every step can come back empty or invalid, and each gets its own `if`:

```csharp
// before
var user = await _users.FindAsync(id, ct);
if (user is null)
    return NotFound("User not found");

var subscription = user.Subscription;
if (subscription is null)
    return NotFound("No subscription");

if (!subscription.IsActive)
    return Conflict("Subscription inactive");

return Ok(subscription.PlanName);
```

```csharp
// after — one pipeline; the first failure short-circuits, happy path reads top-down
return (await _users.FindAsync(id, ct))
    .ToResult("User not found")
    .Bind(u => u.Subscription.ToResult("No subscription"))
    .Ensure(s => s.IsActive, "Subscription inactive")
    .Map(s => s.PlanName)
    .Match<IActionResult>(plan => Ok(plan), error => UnprocessableEntity(error));
```

### Validation that reports ALL problems

Exceptions (and early returns) stop at the first problem, so the user fixes errors one at a time:

```csharp
// before — manual error list bookkeeping
var errors = new List<string>();
if (string.IsNullOrWhiteSpace(dto.Name)) errors.Add("Name is required");
if (dto.Age < 18) errors.Add("Must be an adult");
if (!dto.Email.Contains('@')) errors.Add("Invalid email");
if (errors.Count > 0)
    return BadRequest(errors);

var user = new User(dto.Name, dto.Age, dto.Email);
```

```csharp
// after — Combine collects every error, no bookkeeping
var user = new[]
    {
        dto.Name.Ensure(s => !string.IsNullOrWhiteSpace(s), "Name is required").ToUnit(),
        dto.Age.Ensure(a => a >= 18, "Must be an adult").ToUnit(),
        dto.Email.Ensure(e => e.Contains('@'), "Invalid email").ToUnit(),
    }
    .Combine()                                        // Failure carries ALL errors at once
    .Map(_ => new User(dto.Name, dto.Age, dto.Email));
```

### Fallback chains without nested try/catch

```csharp
// before — the fallback logic is buried in catch blocks
Config config;
try
{
    config = await LoadFromServerAsync(ct);
}
catch (HttpRequestException)
{
    try
    {
        config = await LoadFromCacheAsync(ct);
    }
    catch (Exception)
    {
        config = Config.Default;
    }
}
```

```csharp
// after — the fallback order IS the code
var config = (await Result.TryAsync(ct => LoadFromServerAsync(ct), token)
    .CompensateAsync((_, ct) => Result.TryAsync(c => LoadFromCacheAsync(c), ct), token)
    .OrElseAsync(Config.Default, token))
    .Value;   // OrElse guarantees success, so Value is safe here
```

### Transforming and chaining

```csharp
Result<int, string> parsed = input.Ensure(s => s.Length > 0, "Input is empty")
    .Bind(s => int.TryParse(s, out var n)
        ? Result<int, string>.Success(n)
        : Result<int, string>.Failure("Not a number"))
    .Map(n => n * 2)                          // transform the value
    .MapError(e => $"Validation failed: {e}") // translate the error
    .Tap(n => Console.WriteLine($"Got {n}")); // side effect, success only
```

### Exceptions bridge

Wrap exception-throwing code at the edge of your pipeline:

```csharp
Result<Config, Exception> config = Result.Try(() => JsonSerializer.Deserialize<Config>(json)!);

Result<string, Exception> body = await Result.TryAsync(
    (ct) => httpClient.GetStringAsync(url, ct), token);
// Cancellation requested through YOUR token propagates (and a pre-canceled token
// prevents invocation). An OperationCanceledException thrown while your token is
// NOT canceled (e.g. an HttpClient timeout) is captured as a Failure.

// Operations with no return value produce Result<Unit, Exception>:
Result<Unit, Exception> deleted = Result.Try(() => File.Delete(path));
Result<Unit, Exception> flushed = await Result.TryAsync(ct => stream.FlushAsync(ct), token);
```

Leaving the `Result` world at an exception boundary:

```csharp
var value = result.ThrowIfFailure(); // returns the value, or rethrows the stored
                                     // exception with its original stack trace
```

### Combining results (validation)

```csharp
var combined = new[] { ValidateName(dto), ValidateAge(dto), ValidateEmail(dto) }
    .Combine();   // Success with all values, or Failure with ALL errors (no short-circuit)

// fold all errors into one to continue in a single-error pipeline:
var single = new[] { ValidateName(dto), ValidateAge(dto) }
    .Combine(errors => string.Join("; ", errors));
```

### Lifting plain values

```csharp
User? found = repository.Find(id);
Result<User, string> result = found.ToResult("User not found");   // null -> Failure

int? parsed = TryParse(input);
Result<int, string> number = parsed.ToResult(() => $"'{input}' is not a number");

Result<int, string> positive = value.Ensure(v => v > 0, "Must be positive");
```

### Recovering from failures

`Compensate` handles the error with full control (recover, or re-fail with a different error type);
`OrElse` is the simple fallback-value case:

```csharp
var user = await LoadFromPrimaryAsync(id)
    .CompensateAsync((err, ct) => LoadFromReplicaAsync(id, ct), token) // retry elsewhere
    .OrElseAsync(User.Guest, token);                                   // last resort: a default

Result<Config, StartupError> config = LoadConfig()
    .Compensate(ioError => Result<Config, StartupError>.Failure(StartupError.From(ioError)));
```

### Default (uninitialized) results

`Result` is a struct, so `default(Result<T, E>)` exists — a failure that carries no error.
It is safe to inspect (`TryGetValue`, `TryGetError`, `GetValueOrDefault`, `ToString`), but
composition (`Ensure`, `Tap`, `TapAsync`, ...) rejects it with `InvalidOperationException`.
Normalize it first:

```csharp
Result<Order, OrderError> result = default;          // e.g. from an uninitialized field

var safe = result.WithDefaultError(() => OrderError.Unknown); // -> explicit Failure
Console.WriteLine(result.ToString());                // "Default (uninitialized)" — never throws
```

### Async pipelines

Every async extension takes an explicit `CancellationToken` and flows it through the chain.
Waiting for the **source** task is always cancellable; **callback** tasks are awaited to
completion by default — pass `allowCancelWaitCallback: true` to stop waiting for them on
cancellation too (the underlying work is not forcibly stopped):

```csharp
var result = await LoadOrderAsync(orderId)                    // Task<Order>
    .ToResultAsync(order => Validate(order), token)           // start the pipeline
    .BindAsync((order, ct) => ReserveStockAsync(order, ct), token)
    .MapAsync(reservation => reservation.Id, token)
    .TapErrorAsync(error => _logger.LogWarning(error), token);

await ProcessAsync(token)                                      // Task<Result<Unit, Error>>
    .HandleFailureAsync(error => Alert(error), token);
```

### LINQ query syntax

```csharp
Result<int, string> total =
    from price in GetPrice(productId)
    from discount in GetDiscount(customerId)
    select price - discount;    // short-circuits on the first failure
```

### Discriminated unions (.NET 11+)

On .NET 11 the package additionally exposes a C# 15 `union` view of the result, so the
compiler enforces exhaustive matching (CS8509 when a case is missing):

```csharp
var message = FindUser(42).AsUnion() switch
{
    Success<User> s => $"Hello, {s.Value.Id}!",
    Failure<string> f => $"Oops: {f.Error}",
};

// Task<Result<...>> pipelines: await ...AsUnionAsync(token), then switch.
// Back to the struct world: union.ToResult()
```

Notes: converting to the union allocates the case object (`Success<T>` / `Failure<E>` are records) —
stay with `Match` on the struct where allocations matter. The union view also sidesteps the
implicit-conversion ambiguity of `Result<T, T>`.

### Unit

Use `Unit` when an operation has no meaningful return value but you still want a `Result`:

```csharp
Result<Unit, Error> Save(Order order)
{
    // ...
    return Unit.Value;
}
```

## API overview

| Member | Purpose |
|---|---|
| `Result<T, E>.Success / Failure` | Factory methods (implicit conversions also available) |
| `IsSuccess`, `Value`, `Error` | State access; `Value`/`Error` throw when accessed on the wrong side |
| `Match`, `Switch` | Exhaustive handling of both paths (with / without return value) |
| `TryGetValue`, `TryGetError`, `GetValueOrDefault` | Exception-free access for imperative code |
| `Map`, `MapError`, `Bind` | Transform value, transform error, chain fallible operations |
| `Select`, `SelectMany` | LINQ query syntax support |
| `Tap`, `TapError` | Side effects without breaking the chain |
| `Ensure` | Validate a value or an existing result against a predicate |
| `ToResult` | Lift a nullable reference or `Nullable<T>` into a Result (`null` -> Failure) |
| `WithDefaultError` | Normalize a `default` (uninitialized) result into an explicit Failure |
| `ThrowIfFailure` | Exception boundary: return the value or rethrow the stored exception (original stack trace preserved) |
| `Compensate`, `OrElse` | Recover from a failure: replacement result (possibly new error type) or fallback value |
| `Result.Success<E>()` | Shorthand for a successful `Result<Unit, E>` |
| `Result.Try`, `Result.TryAsync` | Capture thrown exceptions as `Result<T, Exception>` (cancellation via your token propagates) |
| `AsUnion`, `AsUnionAsync`, `ToResult` | .NET 11+ only: convert to/from the C# 15 union view (`ResultUnion<T, E>`) |
| `Combine` | Aggregate many results into one; collects **all** errors |
| `ToUnit` | Discard the value, keep only success/failure (`Result<Unit, E>`) |
| `*Async` extensions | `MapAsync`, `MapErrorAsync`, `BindAsync`, `TapAsync`, `TapErrorAsync`, `EnsureAsync`, `MatchAsync`, `SwitchAsync`, `ToResultAsync`, `ToUnitAsync`, `CompensateAsync`, `OrElseAsync`, `WithDefaultErrorAsync`, `HandleFailureAsync` over `Task<Result<...>>`, each with sync and async (cancellation-aware) variants and an optional `allowCancelWaitCallback` overload; `MapAsync`/`BindAsync` can also start an async pipeline from a plain `Result` |

> Note: when `TValue` and `TError` are the same type (e.g. `Result<string, string>`), the implicit conversions are ambiguous — use the explicit `Success` / `Failure` factories.

> Note: `Result` is not a DTO. Serializing it (e.g. with `System.Text.Json`) throws on a failure,
> because the serializer invokes the `Value` getter. Map to a dedicated DTO at your API boundary
> (`Match` is the natural place to do it).

## Building

```shell
dotnet build
dotnet test
```

## Benchmarks

The zero-allocation claim is backed by a BenchmarkDotNet project (`MemoryDiagnoser` shows 0 B
allocated for the Result pipelines vs the exception-based baseline):

```shell
dotnet run -c Release --project Benchmarks
```

## License

[MIT](LICENSE)
