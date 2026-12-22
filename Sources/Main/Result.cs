using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace DevOnBike.LeMonad
{
    /// <summary>
    /// Represents the result of an operation: Success (Value) or Failure (Error).
    /// Optimized for .NET 10+ (Zero-Allocation on the heap for the structure itself).
    /// A default (uninitialized) result must be normalized with WithDefaultError before composition,
    /// or handled by a Tap overload with an error factory. Prefer creating results with Success or Failure.
    /// Inspection with TryGetValue, TryGetError, GetValueOrDefault and ToString remains safe.
    /// </summary>
    [DebuggerDisplay("{ToString(),nq}")]
    public readonly record struct Result<TValue, TError>
    {
        private readonly TValue? _value;
        private readonly TError? _error;
        private readonly bool _initialized;

        /// <summary>
        /// Indicates whether the operation was successful.
        /// </summary>
        public bool IsSuccess { get; }

        /// <summary>
        /// Gets the value. Throws an exception if the result is a failure.
        /// </summary>
        public TValue Value => IsSuccess
            ? _value!
            : throw new InvalidOperationException($"Cannot access the Value of a Failure result. Error: {_error}");

        /// <summary>
        /// Gets the error. Throws an exception if the result is a success.
        /// </summary>
        public TError Error
        {
            get
            {
                if (IsSuccess)
                {
                    throw new InvalidOperationException($"Cannot access the Error of a Success result. Value: {_value}");
                }

                if (!_initialized)
                {
                    throw new InvalidOperationException(UninitializedMessage);
                }

                return _error!;
            }
        }

        private const string UninitializedMessage =
            "Result is in a 'default' state (error not initialized). Use Result.Failure(...)";

        /// <summary>
        /// Throws when the result is in the default (uninitialized) state.
        /// Does nothing for a success or an explicitly created failure.
        /// </summary>
        internal void ThrowIfUninitialized()
        {
            if (!IsSuccess && !_initialized)
            {
                throw new InvalidOperationException(UninitializedMessage);
            }
        }

        // Private constructor ensures state consistency
        private Result(TValue? value, TError? error, bool isSuccess)
        {
            _value = value;
            _error = error;
            _initialized = true;

            IsSuccess = isSuccess;
        }

        // --- Text Representation ---

        /// <summary>
        /// Describes the result without touching the throwing <see cref="Value"/> / <see cref="Error"/> accessors,
        /// so it is safe to log, to print in assertion messages and to show in a debugger.
        /// Examples: <c>Success(42)</c>, <c>Failure(boom)</c>, <c>Default (uninitialized)</c>.
        /// </summary>
        public override string ToString()
        {
            if (IsSuccess)
            {
                return $"Success({_value})";
            }

            return _initialized ? $"Failure({_error})" : "Default (uninitialized)";
        }

        // --- Factory Methods ---

        /// <summary>
        /// Creates a successful result carrying the given value.
        /// </summary>
        public static Result<TValue, TError> Success(TValue value)
        {
            return new(value, default, true);
        }

        /// <summary>
        /// Creates a failed result carrying the given error.
        /// </summary>
        public static Result<TValue, TError> Failure(TError error)
        {
            return new(default, error, false);
        }

        // --- Implicit Operators (Syntactic Sugar) ---

        /// <summary>
        /// Converts a value into a Success result. Allows writing: return value;
        /// Note: unavailable when TValue and TError are the same type (ambiguous) - use the factories instead.
        /// </summary>
        public static implicit operator Result<TValue, TError>(TValue value)
        {
            return Success(value);
        }

        /// <summary>
        /// Converts an error into a Failure result. Allows writing: return error;
        /// Note: unavailable when TValue and TError are the same type (ambiguous) - use the factories instead.
        /// </summary>
        public static implicit operator Result<TValue, TError>(TError error)
        {
            return Failure(error);
        }

        // --- Exception-free Access ---

        /// <summary>
        /// Attempts to get the value without throwing. Returns true (with the value) on success.
        /// </summary>
        public bool TryGetValue([MaybeNullWhen(false)] out TValue value)
        {
            value = _value;
            return IsSuccess;
        }

        /// <summary>
        /// Attempts to get the error without throwing. Returns true (with the error) on failure.
        /// Returns false for a 'default' (uninitialized) Result, which carries no error.
        /// </summary>
        public bool TryGetError([MaybeNullWhen(false)] out TError error)
        {
            error = _error;
            return !IsSuccess && _initialized;
        }

        /// <summary>
        /// Gets the value on success, or default(TValue) on failure.
        /// </summary>
        public TValue? GetValueOrDefault()
        {
            return IsSuccess ? _value : default;
        }

        /// <summary>
        /// Gets the value on success, or the given fallback on failure.
        /// </summary>
        public TValue GetValueOrDefault(TValue fallback)
        {
            return IsSuccess ? _value! : fallback;
        }

        // --- Functional Core Methods ---

        /// <summary>
        /// Unwraps the result, forcing handling of both paths.
        /// </summary>
        public R Match<R>(Func<TValue, R> onSuccess, Func<TError, R> onFailure)
        {
            return IsSuccess ? onSuccess(_value!) : onFailure(Error);
        }

        /// <summary>
        /// Executes a side effect action for both paths (e.g., logging).
        /// </summary>
        public void Switch(Action<TValue> onSuccess, Action<TError> onFailure)
        {
            if (IsSuccess)
            {
                onSuccess(_value!);
                return;
            }

            onFailure(Error);
        }

        /// <summary>
        /// Map (Select): Transforms the Value (T -> U) if success. The Error propagates unchanged.
        /// </summary>
        public Result<U, TError> Map<U>(Func<TValue, U> mapper)
        {
            if (!IsSuccess)
            {
                return Result<U, TError>.Failure(Error);
            }

            var mapped = mapper(_value!);

            return Result<U, TError>.Success(mapped);
        }

        /// <summary>
        /// MapError: Transforms the Error (E -> F) if failure. The Value propagates unchanged.
        /// Useful for mapping errors from a lower layer to a higher layer.
        /// </summary>
        public Result<TValue, F> MapError<F>(Func<TError, F> errorMapper)
        {
            if (IsSuccess)
            {
                return Result<TValue, F>.Success(_value!);
            }

            var mappedError = errorMapper(Error);

            return Result<TValue, F>.Failure(mappedError);
        }

        /// <summary>
        /// Bind (FlatMap): Chains operations that can return an error.
        /// </summary>
        public Result<U, TError> Bind<U>(Func<TValue, Result<U, TError>> binder)
        {
            if (!IsSuccess)
            {
                return Result<U, TError>.Failure(Error);
            }

            return binder(_value!);
        }

        // --- LINQ Support (Query Syntax) ---

        /// <summary>
        /// LINQ alias for Map. Enables query syntax: from x in result select ...
        /// </summary>
        public Result<U, TError> Select<U>(Func<TValue, U> selector)
        {
            return Map(selector);
        }

        /// <summary>
        /// LINQ monadic bind with projection. Enables query syntax with multiple from clauses;
        /// short-circuits on the first failure.
        /// </summary>
        public Result<R, TError> SelectMany<U, R>(
            Func<TValue, Result<U, TError>> binder,
            Func<TValue, U, R> projector)
        {
            if (!IsSuccess)
            {
                return Result<R, TError>.Failure(Error);
            }

            // 1. Execute the binder (intermediate operation)
            var bound = binder(_value!);

            // 2. If the intermediate operation failed -> return its error
            if (!bound.IsSuccess)
            {
                return Result<R, TError>.Failure(bound.Error);
            }

            // 3. If both succeeded -> execute the projection (combine results)
            var projected = projector(_value!, bound.Value);

            return Result<R, TError>.Success(projected);
        }
    }

    /// <summary>
    /// Non-generic entry points for creating results.
    /// </summary>
    public static class Result
    {
        /// <summary>
        /// Creates a successful Result of <see cref="Unit"/> for operations that return nothing.
        /// Shorthand for <c>Result&lt;Unit, TError&gt;.Success(Unit.Value)</c>.
        /// </summary>
        public static Result<Unit, TError> Success<TError>()
        {
            return Result<Unit, TError>.Success(Unit.Value);
        }

        /// <summary>
        /// Executes the function and captures any thrown exception as a Failure,
        /// including an OperationCanceledException (there is no token to tell its origin).
        /// </summary>
        public static Result<T, Exception> Try<T>(Func<T> func)
        {
            T value;

            try
            {
                value = func();
            }
            catch (Exception ex)
            {
                return Result<T, Exception>.Failure(ex);
            }

            return Result<T, Exception>.Success(value);
        }

        /// <summary>
        /// Executes the action and captures any thrown exception as a Failure,
        /// including an OperationCanceledException (there is no token to tell its origin).
        /// Returns a successful Result of <see cref="Unit"/> when the action completes.
        /// </summary>
        public static Result<Unit, Exception> Try(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                return Result<Unit, Exception>.Failure(ex);
            }

            return Result<Unit, Exception>.Success(Unit.Value);
        }

        /// <summary>
        /// Executes the asynchronous function and captures any thrown exception as a Failure.
        /// Cancellation requested through <paramref name="token"/> is NOT captured and propagates to the caller.
        /// A pre-canceled token prevents invocation. The token is passed to the function.
        /// </summary>
        /// <remarks>
        /// Cancellation does not stop waiting for the function's task. An OperationCanceledException that the
        /// function throws while the token is not canceled (for example an HttpClient timeout) becomes a Failure.
        /// </remarks>
        public static Task<Result<T, Exception>> TryAsync<T>(
            Func<CancellationToken, Task<T>> func,
            CancellationToken token)
        {
            return TryAsync(func, allowCancelWaitCallback: false, token: token);
        }

        /// <summary>
        /// Executes the asynchronous function and captures any thrown exception as a Failure.
        /// Cancellation requested through <paramref name="token"/> is NOT captured and propagates to the caller.
        /// A pre-canceled token prevents invocation. The token is passed to the function.
        /// </summary>
        /// <remarks>
        /// An OperationCanceledException that the function throws while the token is not canceled
        /// (for example an HttpClient timeout) becomes a Failure.
        /// When <paramref name="allowCancelWaitCallback"/> is true, cancellation stops waiting for the function's task,
        /// without forcibly stopping underlying work. When false, the task is awaited to completion.
        /// </remarks>
        public static async Task<Result<T, Exception>> TryAsync<T>(
            Func<CancellationToken, Task<T>> func,
            bool allowCancelWaitCallback,
            CancellationToken token)
        {
            T value;

            try
            {
                token.ThrowIfCancellationRequested();

                value = await func(token).WaitAsync(token, allowCancelWaitCallback);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                return Result<T, Exception>.Failure(ex);
            }

            return Result<T, Exception>.Success(value);
        }

        /// <summary>
        /// Executes the asynchronous, value-less function and captures any thrown exception as a Failure.
        /// Cancellation requested through <paramref name="token"/> is NOT captured and propagates to the caller.
        /// A pre-canceled token prevents invocation. The token is passed to the function.
        /// Returns a successful Result of <see cref="Unit"/> when the function completes.
        /// </summary>
        /// <remarks>
        /// Cancellation does not stop waiting for the function's task. An OperationCanceledException that the
        /// function throws while the token is not canceled (for example an HttpClient timeout) becomes a Failure.
        /// </remarks>
        public static Task<Result<Unit, Exception>> TryAsync(
            Func<CancellationToken, Task> func,
            CancellationToken token)
        {
            return TryAsync(func, allowCancelWaitCallback: false, token: token);
        }

        /// <summary>
        /// Executes the asynchronous, value-less function and captures any thrown exception as a Failure.
        /// Cancellation requested through <paramref name="token"/> is NOT captured and propagates to the caller.
        /// A pre-canceled token prevents invocation. The token is passed to the function.
        /// Returns a successful Result of <see cref="Unit"/> when the function completes.
        /// </summary>
        /// <remarks>
        /// An OperationCanceledException that the function throws while the token is not canceled
        /// (for example an HttpClient timeout) becomes a Failure.
        /// When <paramref name="allowCancelWaitCallback"/> is true, cancellation stops waiting for the function's task,
        /// without forcibly stopping underlying work. When false, the task is awaited to completion.
        /// </remarks>
        public static async Task<Result<Unit, Exception>> TryAsync(
            Func<CancellationToken, Task> func,
            bool allowCancelWaitCallback,
            CancellationToken token)
        {
            try
            {
                token.ThrowIfCancellationRequested();

                await func(token).WaitAsync(token, allowCancelWaitCallback);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                return Result<Unit, Exception>.Failure(ex);
            }

            return Result<Unit, Exception>.Success(Unit.Value);
        }
    }
}