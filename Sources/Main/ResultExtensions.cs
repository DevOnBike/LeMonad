using System.Runtime.ExceptionServices;

namespace DevOnBike.LeMonad
{
    /// <summary>
    /// Extension methods for composing Result pipelines, including asynchronous bridges
    /// over Task-wrapped results. Every async method requires an explicit CancellationToken,
    /// which is propagated through the whole chain. Pre-canceled calls skip callbacks;
    /// cancellation stops waiting for source tasks and optionally callback tasks, without forcibly stopping underlying work.
    /// Composition rejects default (uninitialized) results; the methods grouped under "default results"
    /// normalize them to a failure with an explicit, typed error factory.
    /// </summary>
    /// <remarks>
    /// Methods are grouped by purpose: transforming, validation, default results, side effects,
    /// consuming a result, creating results, aggregation and recovery.
    /// </remarks>
    public static class ResultExtensions
    {
        // =======================================================================
        // 1. TRANSFORMING (Map, MapError, Bind, ToUnit)
        // =======================================================================

        /// <summary>
        /// Asynchronous Map: awaits the task, then transforms the value with a synchronous mapper.
        /// </summary>
        public static async Task<Result<U, TError>> MapAsync<T, U, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, U> mapper,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);
            token.ThrowIfCancellationRequested();

            return result.Map(mapper);
        }

        /// <summary>
        /// Asynchronous Map: awaits the task, then transforms the value with an asynchronous,
        /// cancellation-aware mapper. Skipped on failure.
        /// </summary>
        /// <remarks>
        /// The token is passed to the callback, but cancellation does not stop waiting for its task.
        /// A pre-canceled token prevents callback invocation.
        /// </remarks>
        public static Task<Result<U, TError>> MapAsync<T, U, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, CancellationToken, Task<U>> mapper,
            CancellationToken token)
        {
            return MapAsync<T, U, TError>(resultTask, mapper, allowCancelWaitCallback: false, token: token);
        }

        /// <summary>
        /// Asynchronous Map: awaits the task, then transforms the value with an asynchronous,
        /// cancellation-aware mapper. Skipped on failure.
        /// </summary>
        /// <remarks>
        /// When <paramref name="allowCancelWaitCallback"/> is true, cancellation stops waiting for callback tasks,
        /// without forcibly stopping underlying work. When false, callback tasks are awaited to completion.
        /// The token is passed to callbacks in either case; a pre-canceled token prevents invocation.
        /// </remarks>
        public static async Task<Result<U, TError>> MapAsync<T, U, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, CancellationToken, Task<U>> mapper,
            bool allowCancelWaitCallback,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);
            token.ThrowIfCancellationRequested();

            if (!result.IsSuccess)
            {
                return Result<U, TError>.Failure(result.Error);
            }

            var newValue = await mapper(result.Value, token).WaitAsync(token, allowCancelWaitCallback);

            return Result<U, TError>.Success(newValue);
        }

        /// <summary>
        /// PIPELINE START (Async Mapper): starts an asynchronous pipeline from a synchronous Result.
        /// The mapper runs only on success.
        /// </summary>
        /// <remarks>
        /// The token is passed to the callback, but cancellation does not stop waiting for its task.
        /// A pre-canceled token prevents callback invocation.
        /// </remarks>
        public static Task<Result<U, TError>> MapAsync<T, U, TError>(
            this Result<T, TError> result,
            Func<T, CancellationToken, Task<U>> mapper,
            CancellationToken token)
        {
            return MapAsync<T, U, TError>(result, mapper, allowCancelWaitCallback: false, token: token);
        }

        /// <summary>
        /// PIPELINE START (Async Mapper): starts an asynchronous pipeline from a synchronous Result.
        /// The mapper runs only on success.
        /// </summary>
        /// <remarks>
        /// When <paramref name="allowCancelWaitCallback"/> is true, cancellation stops waiting for callback tasks,
        /// without forcibly stopping underlying work. When false, callback tasks are awaited to completion.
        /// The token is passed to callbacks in either case; a pre-canceled token prevents invocation.
        /// </remarks>
        public static async Task<Result<U, TError>> MapAsync<T, U, TError>(
            this Result<T, TError> result,
            Func<T, CancellationToken, Task<U>> mapper,
            bool allowCancelWaitCallback,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            if (!result.IsSuccess)
            {
                return Result<U, TError>.Failure(result.Error);
            }

            var newValue = await mapper(result.Value, token).WaitAsync(token, allowCancelWaitCallback);

            return Result<U, TError>.Success(newValue);
        }

        /// <summary>
        /// Asynchronous MapError: awaits the task, then transforms the error with a synchronous mapper.
        /// </summary>
        public static async Task<Result<T, F>> MapErrorAsync<T, TError, F>(
            this Task<Result<T, TError>> resultTask,
            Func<TError, F> errorMapper,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);
            token.ThrowIfCancellationRequested();

            return result.MapError(errorMapper);
        }

        /// <summary>
        /// Asynchronous MapError: awaits the task, then transforms the error with an asynchronous,
        /// cancellation-aware mapper. Skipped on success.
        /// </summary>
        /// <remarks>
        /// The token is passed to the callback, but cancellation does not stop waiting for its task.
        /// A pre-canceled token prevents callback invocation.
        /// </remarks>
        public static Task<Result<T, F>> MapErrorAsync<T, TError, F>(
            this Task<Result<T, TError>> resultTask,
            Func<TError, CancellationToken, Task<F>> errorMapper,
            CancellationToken token)
        {
            return MapErrorAsync<T, TError, F>(resultTask, errorMapper, allowCancelWaitCallback: false, token: token);
        }

        /// <summary>
        /// Asynchronous MapError: awaits the task, then transforms the error with an asynchronous,
        /// cancellation-aware mapper. Skipped on success.
        /// </summary>
        /// <remarks>
        /// When <paramref name="allowCancelWaitCallback"/> is true, cancellation stops waiting for callback tasks,
        /// without forcibly stopping underlying work. When false, callback tasks are awaited to completion.
        /// The token is passed to callbacks in either case; a pre-canceled token prevents invocation.
        /// </remarks>
        public static async Task<Result<T, F>> MapErrorAsync<T, TError, F>(
            this Task<Result<T, TError>> resultTask,
            Func<TError, CancellationToken, Task<F>> errorMapper,
            bool allowCancelWaitCallback,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);
            token.ThrowIfCancellationRequested();

            if (result.IsSuccess)
            {
                return Result<T, F>.Success(result.Value);
            }

            var newError = await errorMapper(result.Error, token).WaitAsync(token, allowCancelWaitCallback);

            return Result<T, F>.Failure(newError);
        }

        /// <summary>
        /// Asynchronous Bind: awaits the task, then chains an asynchronous, cancellation-aware
        /// operation that can itself fail. Short-circuits on failure.
        /// </summary>
        /// <remarks>
        /// The token is passed to the callback, but cancellation does not stop waiting for its task.
        /// A pre-canceled token prevents callback invocation.
        /// </remarks>
        public static Task<Result<U, TError>> BindAsync<T, U, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, CancellationToken, Task<Result<U, TError>>> binder,
            CancellationToken token)
        {
            return BindAsync<T, U, TError>(resultTask, binder, allowCancelWaitCallback: false, token: token);
        }

        /// <summary>
        /// Asynchronous Bind: awaits the task, then chains an asynchronous, cancellation-aware
        /// operation that can itself fail. Short-circuits on failure.
        /// </summary>
        /// <remarks>
        /// When <paramref name="allowCancelWaitCallback"/> is true, cancellation stops waiting for callback tasks,
        /// without forcibly stopping underlying work. When false, callback tasks are awaited to completion.
        /// The token is passed to callbacks in either case; a pre-canceled token prevents invocation.
        /// </remarks>
        public static async Task<Result<U, TError>> BindAsync<T, U, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, CancellationToken, Task<Result<U, TError>>> binder,
            bool allowCancelWaitCallback,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);
            token.ThrowIfCancellationRequested();

            if (!result.IsSuccess)
            {
                return Result<U, TError>.Failure(result.Error);
            }

            return await binder(result.Value, token).WaitAsync(token, allowCancelWaitCallback);
        }

        /// <summary>
        /// Asynchronous Bind: awaits the task, then chains a synchronous operation that can fail.
        /// </summary>
        public static async Task<Result<U, TError>> BindAsync<T, U, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, Result<U, TError>> binder,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);
            token.ThrowIfCancellationRequested();

            return result.Bind(binder);
        }

        /// <summary>
        /// PIPELINE START (Async Binder): starts an asynchronous pipeline from a synchronous Result.
        /// The binder runs only on success.
        /// </summary>
        /// <remarks>
        /// The token is passed to the callback, but cancellation does not stop waiting for its task.
        /// A pre-canceled token prevents callback invocation.
        /// </remarks>
        public static Task<Result<U, TError>> BindAsync<T, U, TError>(
            this Result<T, TError> result,
            Func<T, CancellationToken, Task<Result<U, TError>>> binder,
            CancellationToken token)
        {
            return BindAsync<T, U, TError>(result, binder, allowCancelWaitCallback: false, token: token);
        }

        /// <summary>
        /// PIPELINE START (Async Binder): starts an asynchronous pipeline from a synchronous Result.
        /// The binder runs only on success.
        /// </summary>
        /// <remarks>
        /// When <paramref name="allowCancelWaitCallback"/> is true, cancellation stops waiting for callback tasks,
        /// without forcibly stopping underlying work. When false, callback tasks are awaited to completion.
        /// The token is passed to callbacks in either case; a pre-canceled token prevents invocation.
        /// </remarks>
        public static async Task<Result<U, TError>> BindAsync<T, U, TError>(
            this Result<T, TError> result,
            Func<T, CancellationToken, Task<Result<U, TError>>> binder,
            bool allowCancelWaitCallback,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            if (!result.IsSuccess)
            {
                return Result<U, TError>.Failure(result.Error);
            }

            return await binder(result.Value, token).WaitAsync(token, allowCancelWaitCallback);
        }

        /// <summary>
        /// Discards the value, turning the result into Result of Unit. The error propagates unchanged.
        /// Useful before HandleFailureAsync when only the failure matters.
        /// </summary>
        public static Result<Unit, TError> ToUnit<T, TError>(
            this Result<T, TError> result)
        {
            return result.Map(_ => Unit.Value);
        }

        /// <summary>
        /// Asynchronous ToUnit: awaits the task, then discards the value.
        /// </summary>
        public static async Task<Result<Unit, TError>> ToUnitAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);

            token.ThrowIfCancellationRequested();

            return result.ToUnit();
        }

        // =======================================================================
        // 2. VALIDATION (Ensure)
        // =======================================================================

        /// <summary>
        /// Lifts a plain value into a Result, validating it against the predicate.
        /// </summary>
        public static Result<T, TError> Ensure<T, TError>(
            this T value,
            Func<T, bool> predicate,
            TError error)
        {
            if (predicate(value))
            {
                return Result<T, TError>.Success(value);
            }

            return Result<T, TError>.Failure(error);
        }

        /// <summary>
        /// Validates the value of a successful result against the predicate.
        /// An existing failure short-circuits and keeps its original error.
        /// </summary>
        public static Result<T, TError> Ensure<T, TError>(
            this Result<T, TError> result,
            Func<T, bool> predicate,
            TError error)
        {
            result.ThrowIfUninitialized();

            if (!result.IsSuccess)
            {
                return result;
            }

            if (!predicate(result.Value))
            {
                return Result<T, TError>.Failure(error);
            }

            return result;
        }

        /// <summary>
        /// Validates the value of a successful result against the predicate; the error is built lazily from the
        /// value, only when the predicate fails. An existing failure short-circuits and keeps its original error.
        /// </summary>
        public static Result<T, TError> Ensure<T, TError>(
            this Result<T, TError> result,
            Func<T, bool> predicate,
            Func<T, TError> errorFactory)
        {
            result.ThrowIfUninitialized();

            if (!result.IsSuccess)
            {
                return result;
            }

            if (!predicate(result.Value))
            {
                var error = errorFactory(result.Value);

                return Result<T, TError>.Failure(error);
            }

            return result;
        }

        /// <summary>
        /// Asynchronous Ensure: awaits the task, then validates the value with a synchronous predicate.
        /// </summary>
        public static async Task<Result<T, TError>> EnsureAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, bool> predicate,
            TError error,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);

            token.ThrowIfCancellationRequested();

            return result.Ensure(predicate, error);
        }

        /// <summary>
        /// Asynchronous Ensure: awaits the task, then validates the value with an asynchronous,
        /// cancellation-aware predicate.
        /// </summary>
        /// <remarks>
        /// The token is passed to the callback, but cancellation does not stop waiting for its task.
        /// A pre-canceled token prevents callback invocation.
        /// </remarks>
        public static Task<Result<T, TError>> EnsureAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, CancellationToken, Task<bool>> predicate,
            TError error,
            CancellationToken token)
        {
            return EnsureAsync<T, TError>(resultTask, predicate, error, allowCancelWaitCallback: false, token: token);
        }

        /// <summary>
        /// Asynchronous Ensure: awaits the task, then validates the value with an asynchronous,
        /// cancellation-aware predicate.
        /// </summary>
        /// <remarks>
        /// When <paramref name="allowCancelWaitCallback"/> is true, cancellation stops waiting for callback tasks,
        /// without forcibly stopping underlying work. When false, callback tasks are awaited to completion.
        /// The token is passed to callbacks in either case; a pre-canceled token prevents invocation.
        /// </remarks>
        public static async Task<Result<T, TError>> EnsureAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, CancellationToken, Task<bool>> predicate,
            TError error,
            bool allowCancelWaitCallback,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);
            token.ThrowIfCancellationRequested();
            result.ThrowIfUninitialized();

            if (!result.IsSuccess)
            {
                return result;
            }

            if (!await predicate(result.Value, token).WaitAsync(token, allowCancelWaitCallback))
            {
                return Result<T, TError>.Failure(error);
            }

            return result;
        }

        // =======================================================================
        // 3. DEFAULT (UNINITIALIZED) RESULTS (WithDefaultError, Tap with an error factory)
        // =======================================================================

        /// <summary>
        /// Preserves initialized successes and failures; replaces an uninitialized result with a failure.
        /// </summary>
        /// <remarks>
        /// The factory is invoked once, only when the result has no initialized outcome.
        /// Explicit failures with null or default-valued errors are preserved. Factory exceptions propagate.
        /// </remarks>
        public static Result<T, TError> WithDefaultError<T, TError>(
            this Result<T, TError> result,
            Func<TError> createDefaultError)
        {
            if (result.IsSuccess || result.TryGetError(out _))
            {
                return result;
            }

            ArgumentNullException.ThrowIfNull(createDefaultError);
            
            var defaultError = createDefaultError();

            return Result<T, TError>.Failure(defaultError);
        }

        /// <summary>
        /// Awaits the source and replaces an uninitialized result with a failure from the factory.
        /// </summary>
        /// <remarks>
        /// Source exceptions and cancellation propagate. The factory runs only for an uninitialized result.
        /// </remarks>
        public static async Task<Result<T, TError>> WithDefaultErrorAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<TError> createDefaultError,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var result = await resultTask.WaitAsync(token, true);
            token.ThrowIfCancellationRequested();

            return result.WithDefaultError(createDefaultError);
        }

        // =======================================================================
        // 4. SIDE EFFECTS (Tap, TapError, HandleFailure)
        // =======================================================================

        /// <summary>
        /// Consumes a result: executes the synchronous handler only when the result is a failure. The value is discarded.
        /// </summary>
        public static async Task HandleFailureAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Action<TError> onFailure,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);
            
            token.ThrowIfCancellationRequested();

            if (!result.IsSuccess)
            {
                onFailure(result.Error);
            }
        }

        /// <summary>
        /// Consumes a result: executes the asynchronous, cancellation-aware handler
        /// only when the result is a failure.
        /// </summary>
        /// <remarks>
        /// The token is passed to the callback, but cancellation does not stop waiting for its task.
        /// A pre-canceled token prevents callback invocation.
        /// </remarks>
        public static Task HandleFailureAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<TError, CancellationToken, Task> onFailure,
            CancellationToken token)
        {
            return HandleFailureAsync<T, TError>(resultTask, onFailure, allowCancelWaitCallback: false, token: token);
        }

        /// <summary>
        /// Consumes a result: executes the asynchronous, cancellation-aware handler
        /// only when the result is a failure.
        /// </summary>
        /// <remarks>
        /// When <paramref name="allowCancelWaitCallback"/> is true, cancellation stops waiting for callback tasks,
        /// without forcibly stopping underlying work. When false, callback tasks are awaited to completion.
        /// The token is passed to callbacks in either case; a pre-canceled token prevents invocation.
        /// </remarks>
        public static async Task HandleFailureAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<TError, CancellationToken, Task> onFailure,
            bool allowCancelWaitCallback,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);
            
            token.ThrowIfCancellationRequested();

            if (!result.IsSuccess)
            {
                await onFailure(result.Error, token).WaitAsync(token, allowCancelWaitCallback);
            }
        }

        /// <summary>
        /// Executes a side effect on the value when the result is a success. Returns the original result.
        /// </summary>
        public static Result<T, TError> Tap<T, TError>(
            this Result<T, TError> result,
            Action<T> action)
        {
            result.ThrowIfUninitialized();

            if (result.IsSuccess)
            {
                action(result.Value);
            }

            return result;
        }

        /// <summary>
        /// Normalizes an uninitialized result, then executes the action only on success.
        /// </summary>
        /// <remarks>
        /// Initialized failures retain their original error. Factory and action exceptions propagate.
        /// </remarks>
        public static Result<T, TError> Tap<T, TError>(
            this Result<T, TError> result,
            Action<T> action,
            Func<TError> createDefaultError)
        {
            return result.WithDefaultError(createDefaultError).Tap(action);
        }

        /// <summary>
        /// Executes a side effect on the error when the result is a failure. Returns the original result.
        /// </summary>
        public static Result<T, TError> TapError<T, TError>(
            this Result<T, TError> result,
            Action<TError> action)
        {
            if (!result.IsSuccess)
            {
                action(result.Error);
            }

            return result;
        }

        /// <summary>
        /// Asynchronous Tap: executes a synchronous side effect on the value when the result is a success.
        /// </summary>
        public static async Task<Result<T, TError>> TapAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Action<T> action,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);

            token.ThrowIfCancellationRequested();
            result.ThrowIfUninitialized();

            if (result.IsSuccess)
            {
                action(result.Value);
            }

            return result;
        }

        /// <summary>
        /// Asynchronous Tap: executes an asynchronous, cancellation-aware side effect on the value
        /// when the result is a success (e.g. logging to a database).
        /// </summary>
        /// <remarks>
        /// The token is passed to the callback, but cancellation does not stop waiting for its task.
        /// A pre-canceled token prevents callback invocation.
        /// </remarks>
        public static Task<Result<T, TError>> TapAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, CancellationToken, Task> action,
            CancellationToken token)
        {
            return TapAsync<T, TError>(resultTask, action, allowCancelWaitCallback: false, token: token);
        }

        /// <summary>
        /// Asynchronous Tap: executes an asynchronous, cancellation-aware side effect on the value
        /// when the result is a success (e.g. logging to a database).
        /// </summary>
        /// <remarks>
        /// When <paramref name="allowCancelWaitCallback"/> is true, cancellation stops waiting for callback tasks,
        /// without forcibly stopping underlying work. When false, callback tasks are awaited to completion.
        /// The token is passed to callbacks in either case; a pre-canceled token prevents invocation.
        /// </remarks>
        public static async Task<Result<T, TError>> TapAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, CancellationToken, Task> action,
            bool allowCancelWaitCallback,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);
            
            token.ThrowIfCancellationRequested();
            result.ThrowIfUninitialized();

            if (result.IsSuccess)
            {
                await action(result.Value, token).WaitAsync(token, allowCancelWaitCallback);
            }

            return result;
        }

        /// <summary>
        /// Awaits and normalizes the result, then executes a synchronous action only on success.
        /// </summary>
        public static async Task<Result<T, TError>> TapAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Action<T> action,
            Func<TError> createDefaultError,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var result = await resultTask.WaitAsync(token, true);
            token.ThrowIfCancellationRequested();

            return result.WithDefaultError(createDefaultError).Tap(action);
        }

        /// <summary>
        /// Normalizes the result, then awaits an asynchronous action to completion only on success.
        /// </summary>
        public static Task<Result<T, TError>> TapAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, CancellationToken, Task> action,
            Func<TError> createDefaultError,
            CancellationToken token)
        {
            return TapAsync(resultTask, action, createDefaultError, allowCancelWaitCallback: false, token: token);
        }

        /// <summary>
        /// Normalizes the result, then executes an asynchronous action only on success.
        /// </summary>
        /// <remarks>
        /// True permits cancellation of callback waiting, not its underlying work; false awaits completion.
        /// Source cancellation and unexpected factory or callback exceptions propagate.
        /// </remarks>
        public static async Task<Result<T, TError>> TapAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, CancellationToken, Task> action,
            Func<TError> createDefaultError,
            bool allowCancelWaitCallback,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var result = await resultTask.WaitAsync(token, true);
            token.ThrowIfCancellationRequested();
            result = result.WithDefaultError(createDefaultError);

            if (result.IsSuccess)
            {
                await action(result.Value, token).WaitAsync(token, allowCancelWaitCallback);
            }

            return result;
        }

        /// <summary>
        /// Asynchronous TapError: executes a synchronous side effect on the error when the result is a failure.
        /// </summary>
        public static async Task<Result<T, TError>> TapErrorAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Action<TError> action,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);
            token.ThrowIfCancellationRequested();

            if (!result.IsSuccess)
            {
                action(result.Error);
            }

            return result;
        }

        /// <summary>
        /// Asynchronous TapError: executes an asynchronous, cancellation-aware side effect on the error
        /// when the result is a failure.
        /// </summary>
        /// <remarks>
        /// The token is passed to the callback, but cancellation does not stop waiting for its task.
        /// A pre-canceled token prevents callback invocation.
        /// </remarks>
        public static Task<Result<T, TError>> TapErrorAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<TError, CancellationToken, Task> action,
            CancellationToken token)
        {
            return TapErrorAsync<T, TError>(resultTask, action, allowCancelWaitCallback: false, token: token);
        }

        /// <summary>
        /// Asynchronous TapError: executes an asynchronous, cancellation-aware side effect on the error
        /// when the result is a failure.
        /// </summary>
        /// <remarks>
        /// When <paramref name="allowCancelWaitCallback"/> is true, cancellation stops waiting for callback tasks,
        /// without forcibly stopping underlying work. When false, callback tasks are awaited to completion.
        /// The token is passed to callbacks in either case; a pre-canceled token prevents invocation.
        /// </remarks>
        public static async Task<Result<T, TError>> TapErrorAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<TError, CancellationToken, Task> action,
            bool allowCancelWaitCallback,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);
            token.ThrowIfCancellationRequested();

            if (!result.IsSuccess)
            {
                await action(result.Error, token).WaitAsync(token, allowCancelWaitCallback);
            }

            return result;
        }

        // =======================================================================
        // 5. CONSUMING A RESULT (Match, Switch, ThrowIfFailure)
        // =======================================================================

        /// <summary>
        /// Leaves the Result world at an exception boundary: returns the value of a success and throws
        /// the stored exception of a failure. The original stack trace of an exception that was thrown
        /// before is preserved. A default (uninitialized) result throws InvalidOperationException.
        /// </summary>
        public static T ThrowIfFailure<T, TError>(
            this Result<T, TError> result)
            where TError : Exception
        {
            result.ThrowIfUninitialized();

            if (result.TryGetError(out var error))
            {
                ExceptionDispatchInfo.Capture(error).Throw();
            }

            return result.Value;
        }

        /// <summary>
        /// Asynchronous Match: awaits the task, then unwraps the result with synchronous handlers.
        /// </summary>
        public static async Task<R> MatchAsync<T, TError, R>(
            this Task<Result<T, TError>> resultTask,
            Func<T, R> onSuccess,
            Func<TError, R> onFailure,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);
            token.ThrowIfCancellationRequested();

            return result.Match(onSuccess, onFailure);
        }

        /// <summary>
        /// Asynchronous Match: awaits the task, then unwraps the result with asynchronous,
        /// cancellation-aware handlers.
        /// </summary>
        /// <remarks>
        /// The token is passed to the callback, but cancellation does not stop waiting for its task.
        /// A pre-canceled token prevents callback invocation.
        /// </remarks>
        public static Task<R> MatchAsync<T, TError, R>(
            this Task<Result<T, TError>> resultTask,
            Func<T, CancellationToken, Task<R>> onSuccess,
            Func<TError, CancellationToken, Task<R>> onFailure,
            CancellationToken token)
        {
            return MatchAsync<T, TError, R>(resultTask, onSuccess, onFailure, allowCancelWaitCallback: false, token: token);
        }

        /// <summary>
        /// Asynchronous Match: awaits the task, then unwraps the result with asynchronous,
        /// cancellation-aware handlers.
        /// </summary>
        /// <remarks>
        /// When <paramref name="allowCancelWaitCallback"/> is true, cancellation stops waiting for callback tasks,
        /// without forcibly stopping underlying work. When false, callback tasks are awaited to completion.
        /// The token is passed to callbacks in either case; a pre-canceled token prevents invocation.
        /// </remarks>
        public static async Task<R> MatchAsync<T, TError, R>(
            this Task<Result<T, TError>> resultTask,
            Func<T, CancellationToken, Task<R>> onSuccess,
            Func<TError, CancellationToken, Task<R>> onFailure,
            bool allowCancelWaitCallback,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);
            token.ThrowIfCancellationRequested();

            if (result.IsSuccess)
            {
                return await onSuccess(result.Value, token).WaitAsync(token, allowCancelWaitCallback);
            }

            return await onFailure(result.Error, token).WaitAsync(token, allowCancelWaitCallback);
        }

        /// <summary>
        /// Asynchronous Switch: awaits the task, then executes a synchronous side effect
        /// for the path taken (e.g. logging).
        /// </summary>
        public static async Task SwitchAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Action<T> onSuccess,
            Action<TError> onFailure,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);
            token.ThrowIfCancellationRequested();

            result.Switch(onSuccess, onFailure);
        }

        /// <summary>
        /// Asynchronous Switch: awaits the task, then executes an asynchronous,
        /// cancellation-aware side effect for the path taken.
        /// </summary>
        /// <remarks>
        /// The token is passed to the callback, but cancellation does not stop waiting for its task.
        /// A pre-canceled token prevents callback invocation.
        /// </remarks>
        public static Task SwitchAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, CancellationToken, Task> onSuccess,
            Func<TError, CancellationToken, Task> onFailure,
            CancellationToken token)
        {
            return SwitchAsync<T, TError>(resultTask, onSuccess, onFailure, allowCancelWaitCallback: false, token: token);
        }

        /// <summary>
        /// Asynchronous Switch: awaits the task, then executes an asynchronous,
        /// cancellation-aware side effect for the path taken.
        /// </summary>
        /// <remarks>
        /// When <paramref name="allowCancelWaitCallback"/> is true, cancellation stops waiting for callback tasks,
        /// without forcibly stopping underlying work. When false, callback tasks are awaited to completion.
        /// The token is passed to callbacks in either case; a pre-canceled token prevents invocation.
        /// </remarks>
        public static async Task SwitchAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, CancellationToken, Task> onSuccess,
            Func<TError, CancellationToken, Task> onFailure,
            bool allowCancelWaitCallback,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);
            token.ThrowIfCancellationRequested();

            if (result.IsSuccess)
            {
                await onSuccess(result.Value, token).WaitAsync(token, allowCancelWaitCallback);
                return;
            }

            await onFailure(result.Error, token).WaitAsync(token, allowCancelWaitCallback);
        }

        // =======================================================================
        // 6. CREATING RESULTS (ToResult, ToResultAsync)
        // =======================================================================

        /// <summary>
        /// Turns a possibly missing reference into a Result: Success for a value, Failure with the error for null.
        /// Typical use is a lookup that may not find the record ("not found").
        /// </summary>
        public static Result<T, TError> ToResult<T, TError>(
            this T? value,
            TError error)
            where T : class
        {
            return value is null
                ? Result<T, TError>.Failure(error)
                : Result<T, TError>.Success(value);
        }

        /// <summary>
        /// Turns a possibly missing reference into a Result; the error is built only when the value is null.
        /// </summary>
        public static Result<T, TError> ToResult<T, TError>(
            this T? value,
            Func<TError> errorFactory)
            where T : class
        {
            if (value is null)
            {
                var error = errorFactory();

                return Result<T, TError>.Failure(error);
            }

            return Result<T, TError>.Success(value);
        }

        /// <summary>
        /// Turns a nullable value type into a Result: Success with the unwrapped value, Failure with the error for null.
        /// </summary>
        public static Result<T, TError> ToResult<T, TError>(
            this T? value,
            TError error)
            where T : struct
        {
            return value.HasValue
                ? Result<T, TError>.Success(value.Value)
                : Result<T, TError>.Failure(error);
        }

        /// <summary>
        /// Turns a nullable value type into a Result; the error is built only when the value is null.
        /// </summary>
        public static Result<T, TError> ToResult<T, TError>(
            this T? value,
            Func<TError> errorFactory)
            where T : struct
        {
            if (!value.HasValue)
            {
                var error = errorFactory();

                return Result<T, TError>.Failure(error);
            }

            return Result<T, TError>.Success(value.Value);
        }

        /// <summary>
        /// PIPELINE START (Sync Mapper): converts a plain task (Task of T) into a Result pipeline.
        /// </summary>
        public static async Task<Result<U, TError>> ToResultAsync<T, U, TError>(
            this Task<T> task,
            Func<T, Result<U, TError>> mapper,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var input = await task.WaitAsync(token, true);

            token.ThrowIfCancellationRequested();

            return mapper(input);
        }

        /// <summary>
        /// PIPELINE START (Async Mapper): converts a plain task (Task of T) into a Result pipeline
        /// using an asynchronous, cancellation-aware mapper.
        /// </summary>
        /// <remarks>
        /// The token is passed to the callback, but cancellation does not stop waiting for its task.
        /// A pre-canceled token prevents callback invocation.
        /// </remarks>
        public static Task<Result<U, TError>> ToResultAsync<T, U, TError>(
            this Task<T> task,
            Func<T, CancellationToken, Task<Result<U, TError>>> mapper,
            CancellationToken token)
        {
            return ToResultAsync<T, U, TError>(task, mapper, allowCancelWaitCallback: false, token: token);
        }

        /// <summary>
        /// PIPELINE START (Async Mapper): converts a plain task (Task of T) into a Result pipeline
        /// using an asynchronous, cancellation-aware mapper.
        /// </summary>
        /// <remarks>
        /// When <paramref name="allowCancelWaitCallback"/> is true, cancellation stops waiting for callback tasks,
        /// without forcibly stopping underlying work. When false, callback tasks are awaited to completion.
        /// The token is passed to callbacks in either case; a pre-canceled token prevents invocation.
        /// </remarks>
        public static async Task<Result<U, TError>> ToResultAsync<T, U, TError>(
            this Task<T> task,
            Func<T, CancellationToken, Task<Result<U, TError>>> mapper,
            bool allowCancelWaitCallback,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var input = await task.WaitAsync(token, true);

            token.ThrowIfCancellationRequested();

            return await mapper(input, token).WaitAsync(token, allowCancelWaitCallback);
        }

        // =======================================================================
        // 7. AGGREGATION (Combine)
        // =======================================================================

        /// <summary>
        /// Combines many results into one: Success with all values when every result succeeded,
        /// otherwise Failure with ALL collected errors (does not short-circuit - useful for validation).
        /// Enumerates once, creates lists lazily and switches to collecting only errors after the first failure.
        /// Uses a bounded value-list capacity hint when the count is available without enumeration.
        /// Empty input returns a shared empty array. Uninitialized results are rejected.
        /// </summary>
        public static Result<IReadOnlyList<T>, IReadOnlyList<TError>> Combine<T, TError>(
            this IEnumerable<Result<T, TError>> results)
        {
            using var iterator = results.GetEnumerator();
            if (!iterator.MoveNext())
            {
                return Result<IReadOnlyList<T>, IReadOnlyList<TError>>.Success(Array.Empty<T>());
            }

            var first = iterator.Current;
            if (!first.IsSuccess)
            {
                return CombineErrors(iterator, first.Error);
            }

            // Use a bounded, non-enumerating hint only when values are actually needed.
            // Do not reserve error capacity: a single failure should stay inexpensive.
            int capacity = results.TryGetNonEnumeratedCount(out int count) ? Math.Min(count, 64) : 0;
            var values = new List<T>(capacity) { first.Value };

            while (iterator.MoveNext())
            {
                var result = iterator.Current;
                if (!result.IsSuccess)
                {
                    return CombineErrors(iterator, result.Error);
                }

                values.Add(result.Value);
            }

            return Result<IReadOnlyList<T>, IReadOnlyList<TError>>.Success(values);
        }

        /// <summary>
        /// Combines many results like <see cref="Combine{T, TError}(IEnumerable{Result{T, TError}})"/>, but folds all
        /// collected errors into a single error with <paramref name="aggregate"/> so that the outcome can continue
        /// in a pipeline that uses one error type. The function is called only when at least one result failed.
        /// </summary>
        public static Result<IReadOnlyList<T>, TError> Combine<T, TError>(
            this IEnumerable<Result<T, TError>> results,
            Func<IReadOnlyList<TError>, TError> aggregate)
        {
            return results.Combine().MapError(aggregate);
        }

        private static Result<IReadOnlyList<T>, IReadOnlyList<TError>> CombineErrors<T, TError>(
            IEnumerator<Result<T, TError>> iterator,
            TError firstError)
        {
            var errors = new List<TError> { firstError };
            while (iterator.MoveNext())
            {
                var result = iterator.Current;
                if (!result.IsSuccess)
                {
                    // Keep validating later failures. A default (uninitialized) result throws here, as documented.
                    errors.Add(result.Error);
                }
            }

            return Result<IReadOnlyList<T>, IReadOnlyList<TError>>.Failure(errors);
        }

        // =======================================================================
        // 8. RECOVERY / COMPENSATION (Compensate, OrElse)
        // =======================================================================

        /// <summary>
        /// Compensate: handles the error by producing a replacement result - recover to Success
        /// or re-fail with a (possibly different) error type. A success passes through unchanged.
        /// </summary>
        public static Result<T, F> Compensate<T, TError, F>(
            this Result<T, TError> result,
            Func<TError, Result<T, F>> compensator)
        {
            if (result.IsSuccess)
            {
                return Result<T, F>.Success(result.Value);
            }

            return compensator(result.Error);
        }

        /// <summary>
        /// Asynchronous Compensate: awaits the task, then handles the error with a synchronous compensator.
        /// </summary>
        public static async Task<Result<T, F>> CompensateAsync<T, TError, F>(
            this Task<Result<T, TError>> resultTask,
            Func<TError, Result<T, F>> compensator,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);
            token.ThrowIfCancellationRequested();

            return result.Compensate(compensator);
        }

        /// <summary>
        /// Asynchronous Compensate: awaits the task, then handles the error with an asynchronous,
        /// cancellation-aware compensator (e.g. retry against a secondary source).
        /// </summary>
        /// <remarks>
        /// The token is passed to the callback, but cancellation does not stop waiting for its task.
        /// A pre-canceled token prevents callback invocation.
        /// </remarks>
        public static Task<Result<T, F>> CompensateAsync<T, TError, F>(
            this Task<Result<T, TError>> resultTask,
            Func<TError, CancellationToken, Task<Result<T, F>>> compensator,
            CancellationToken token)
        {
            return CompensateAsync<T, TError, F>(resultTask, compensator, allowCancelWaitCallback: false, token: token);
        }

        /// <summary>
        /// Asynchronous Compensate: awaits the task, then handles the error with an asynchronous,
        /// cancellation-aware compensator (e.g. retry against a secondary source).
        /// </summary>
        /// <remarks>
        /// When <paramref name="allowCancelWaitCallback"/> is true, cancellation stops waiting for callback tasks,
        /// without forcibly stopping underlying work. When false, callback tasks are awaited to completion.
        /// The token is passed to callbacks in either case; a pre-canceled token prevents invocation.
        /// </remarks>
        public static async Task<Result<T, F>> CompensateAsync<T, TError, F>(
            this Task<Result<T, TError>> resultTask,
            Func<TError, CancellationToken, Task<Result<T, F>>> compensator,
            bool allowCancelWaitCallback,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);
            token.ThrowIfCancellationRequested();

            if (result.IsSuccess)
            {
                return Result<T, F>.Success(result.Value);
            }

            return await compensator(result.Error, token).WaitAsync(token, allowCancelWaitCallback);
        }

        /// <summary>
        /// OrElse: replaces a failure with a fallback value, staying in the Result world.
        /// </summary>
        public static Result<T, TError> OrElse<T, TError>(
            this Result<T, TError> result,
            T fallbackValue)
        {
            result.ThrowIfUninitialized();

            if (result.IsSuccess)
            {
                return result;
            }

            return Result<T, TError>.Success(fallbackValue);
        }

        /// <summary>
        /// OrElse: replaces a failure with a fallback value produced lazily from the error.
        /// </summary>
        public static Result<T, TError> OrElse<T, TError>(
            this Result<T, TError> result,
            Func<TError, T> fallbackFactory)
        {
            if (result.IsSuccess)
            {
                return result;
            }

            var fallback = fallbackFactory(result.Error);

            return Result<T, TError>.Success(fallback);
        }

        /// <summary>
        /// Asynchronous OrElse: awaits the task, then replaces a failure with a fallback value.
        /// </summary>
        public static async Task<Result<T, TError>> OrElseAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            T fallbackValue,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);
            token.ThrowIfCancellationRequested();

            return result.OrElse(fallbackValue);
        }
    }
}
