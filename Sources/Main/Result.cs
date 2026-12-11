using System.Diagnostics.CodeAnalysis;

namespace DevOnBike.LeMonad
{
    /// <summary>
    /// Represents the result of an operation: Success (Value) or Failure (Error).
    /// Optimized for .NET 8+ (Zero-Allocation on the heap for the structure itself).
    /// </summary>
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
        public TError Error => !IsSuccess
                ? _initialized
                    ? _error!
                    : throw new InvalidOperationException("Result is in a 'default' state (error not initialized). Use Result.Failure(...)")
                : throw new InvalidOperationException($"Cannot access the Error of a Success result. Value: {_value}");

        // Private constructor ensures state consistency
        private Result(TValue? value, TError? error, bool isSuccess)
        {
            _value = value;
            _error = error;
            _initialized = true;

            IsSuccess = isSuccess;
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
            return IsSuccess ? onSuccess(_value!) : onFailure(_error!);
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

            onFailure(_error!);
        }

        /// <summary>
        /// Map (Select): Transforms the Value (T -> U) if success. The Error propagates unchanged.
        /// </summary>
        public Result<U, TError> Map<U>(Func<TValue, U> mapper)
        {
            if (!IsSuccess)
            {
                return Result<U, TError>.Failure(_error!);
            }

            return Result<U, TError>.Success(mapper(_value!));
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

            return Result<TValue, F>.Failure(errorMapper(_error!));
        }

        /// <summary>
        /// Bind (FlatMap): Chains operations that can return an error.
        /// </summary>
        public Result<U, TError> Bind<U>(Func<TValue, Result<U, TError>> binder)
        {
            if (!IsSuccess)
            {
                return Result<U, TError>.Failure(_error!);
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
                return Result<R, TError>.Failure(_error!);
            }

            // 1. Execute the binder (intermediate operation)
            var bound = binder(_value!);

            // 2. If the intermediate operation failed -> return its error
            if (!bound.IsSuccess)
            {
                return Result<R, TError>.Failure(bound.Error);
            }

            // 3. If both succeeded -> execute the projection (combine results)
            return Result<R, TError>.Success(projector(_value!, bound.Value));
        }
    }

    /// <summary>
    /// Non-generic entry points for creating results.
    /// </summary>
    public static class Result
    {
        /// <summary>
        /// Executes the function and captures any thrown exception as a Failure.
        /// </summary>
        public static Result<T, Exception> Try<T>(Func<T> func)
        {
            try
            {
                return Result<T, Exception>.Success(func());
            }
            catch (Exception ex)
            {
                return Result<T, Exception>.Failure(ex);
            }
        }

        /// <summary>
        /// Executes the asynchronous function and captures any thrown exception as a Failure.
        /// Cancellation (OperationCanceledException) is NOT captured and propagates to the caller.
        /// </summary>
        public static async Task<Result<T, Exception>> TryAsync<T>(
            Func<CancellationToken, Task<T>> func,
            CancellationToken token)
        {
            try
            {
                return Result<T, Exception>.Success(await func(token).ConfigureAwait(false));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return Result<T, Exception>.Failure(ex);
            }
        }
    }
}