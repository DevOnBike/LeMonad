namespace DevOnBike.LeMonad
{
    /// <summary>
    /// Extension methods for composing Result pipelines, including asynchronous bridges
    /// over Task-wrapped results. Every async method requires an explicit CancellationToken,
    /// which is propagated through the whole chain.
    /// </summary>
    public static class ResultExtensions
    {
        // =======================================================================
        // 1. ASYNC BRIDGES (Bridges for Task<Result>)
        // =======================================================================

        /// <summary>
        /// Asynchronous Map: awaits the task, then transforms the value with a synchronous mapper.
        /// </summary>
        public static async Task<Result<U, TError>> MapAsync<T, U, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, U> mapper,
            CancellationToken token)
        {
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

            return result.Map(mapper);
        }

        /// <summary>
        /// Asynchronous Map: awaits the task, then transforms the value with an asynchronous,
        /// cancellation-aware mapper. Skipped on failure.
        /// </summary>
        public static async Task<Result<U, TError>> MapAsync<T, U, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, CancellationToken, Task<U>> mapper,
            CancellationToken token)
        {
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

            if (!result.IsSuccess)
            {
                return Result<U, TError>.Failure(result.Error);
            }

            var newValue = await mapper(result.Value, token).ConfigureAwait(false);

            return Result<U, TError>.Success(newValue);
        }

        /// <summary>
        /// PIPELINE START (Async Mapper): starts an asynchronous pipeline from a synchronous Result.
        /// The mapper runs only on success.
        /// </summary>
        public static async Task<Result<U, TError>> MapAsync<T, U, TError>(
            this Result<T, TError> result,
            Func<T, CancellationToken, Task<U>> mapper,
            CancellationToken token)
        {
            if (!result.IsSuccess)
            {
                return Result<U, TError>.Failure(result.Error);
            }

            var newValue = await mapper(result.Value, token).ConfigureAwait(false);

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
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

            return result.MapError(errorMapper);
        }

        /// <summary>
        /// Asynchronous MapError: awaits the task, then transforms the error with an asynchronous,
        /// cancellation-aware mapper. Skipped on success.
        /// </summary>
        public static async Task<Result<T, F>> MapErrorAsync<T, TError, F>(
            this Task<Result<T, TError>> resultTask,
            Func<TError, CancellationToken, Task<F>> errorMapper,
            CancellationToken token)
        {
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

            if (result.IsSuccess)
            {
                return Result<T, F>.Success(result.Value);
            }

            var newError = await errorMapper(result.Error, token).ConfigureAwait(false);

            return Result<T, F>.Failure(newError);
        }

        /// <summary>
        /// Asynchronous Bind: awaits the task, then chains an asynchronous, cancellation-aware
        /// operation that can itself fail. Short-circuits on failure.
        /// </summary>
        public static async Task<Result<U, TError>> BindAsync<T, U, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, CancellationToken, Task<Result<U, TError>>> binder,
            CancellationToken token)
        {
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

            if (!result.IsSuccess)
            {
                return Result<U, TError>.Failure(result.Error);
            }

            return await binder(result.Value, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Asynchronous Bind: awaits the task, then chains a synchronous operation that can fail.
        /// </summary>
        public static async Task<Result<U, TError>> BindAsync<T, U, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, Result<U, TError>> binder,
            CancellationToken token)
        {
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

            return result.Bind(binder);
        }

        /// <summary>
        /// PIPELINE START (Async Binder): starts an asynchronous pipeline from a synchronous Result.
        /// The binder runs only on success.
        /// </summary>
        public static async Task<Result<U, TError>> BindAsync<T, U, TError>(
            this Result<T, TError> result,
            Func<T, CancellationToken, Task<Result<U, TError>>> binder,
            CancellationToken token)
        {
            if (!result.IsSuccess)
            {
                return Result<U, TError>.Failure(result.Error);
            }

            return await binder(result.Value, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Consumes a Unit result: executes the synchronous handler only when the result is a failure.
        /// </summary>
        public static async Task HandleFailureAsync<TError>(
            this Task<Result<Unit, TError>> resultTask,
            Action<TError> onFailure,
            CancellationToken token)
        {
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

            if (!result.IsSuccess)
            {
                onFailure(result.Error);
            }
        }

        /// <summary>
        /// Consumes a Unit result: executes the asynchronous, cancellation-aware handler
        /// only when the result is a failure.
        /// </summary>
        public static async Task HandleFailureAsync<TError>(
            this Task<Result<Unit, TError>> resultTask,
            Func<TError, CancellationToken, Task> onFailure,
            CancellationToken token)
        {
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

            if (!result.IsSuccess)
            {
                await onFailure(result.Error, token).ConfigureAwait(false);
            }
        }

        // =======================================================================
        // 2. TAP / SIDE EFFECTS
        // =======================================================================

        /// <summary>
        /// Executes a side effect on the value when the result is a success. Returns the original result.
        /// </summary>
        public static Result<T, TError> Tap<T, TError>(
            this Result<T, TError> result,
            Action<T> action)
        {
            if (result.IsSuccess) action(result.Value);
            return result;
        }

        /// <summary>
        /// Executes a side effect on the error when the result is a failure. Returns the original result.
        /// </summary>
        public static Result<T, TError> TapError<T, TError>(
            this Result<T, TError> result,
            Action<TError> action)
        {
            if (!result.IsSuccess) action(result.Error);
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
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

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
        public static async Task<Result<T, TError>> TapAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, CancellationToken, Task> action,
            CancellationToken token)
        {
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

            if (result.IsSuccess)
            {
                await action(result.Value, token).ConfigureAwait(false);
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
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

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
        public static async Task<Result<T, TError>> TapErrorAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<TError, CancellationToken, Task> action,
            CancellationToken token)
        {
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

            if (!result.IsSuccess)
            {
                await action(result.Error, token).ConfigureAwait(false);
            }

            return result;
        }

        // =======================================================================
        // 3. FACTORIES & CONVERSIONS
        // =======================================================================

        /// <summary>
        /// Lifts a plain value into a Result, validating it against the predicate.
        /// </summary>
        public static Result<T, TError> Ensure<T, TError>(
            this T value,
            Func<T, bool> predicate,
            TError error)
        {
            if (predicate(value)) return Result<T, TError>.Success(value);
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
            if (!result.IsSuccess) return result;
            if (!predicate(result.Value)) return Result<T, TError>.Failure(error);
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
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

            return result.Ensure(predicate, error);
        }

        /// <summary>
        /// Asynchronous Ensure: awaits the task, then validates the value with an asynchronous,
        /// cancellation-aware predicate.
        /// </summary>
        public static async Task<Result<T, TError>> EnsureAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, CancellationToken, Task<bool>> predicate,
            TError error,
            CancellationToken token)
        {
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

            if (!result.IsSuccess)
            {
                return result;
            }

            if (!await predicate(result.Value, token).ConfigureAwait(false))
            {
                return Result<T, TError>.Failure(error);
            }

            return result;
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
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

            return result.Match(onSuccess, onFailure);
        }

        /// <summary>
        /// Asynchronous Match: awaits the task, then unwraps the result with asynchronous,
        /// cancellation-aware handlers.
        /// </summary>
        public static async Task<R> MatchAsync<T, TError, R>(
            this Task<Result<T, TError>> resultTask,
            Func<T, CancellationToken, Task<R>> onSuccess,
            Func<TError, CancellationToken, Task<R>> onFailure,
            CancellationToken token)
        {
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

            if (result.IsSuccess)
            {
                return await onSuccess(result.Value, token).ConfigureAwait(false);
            }

            return await onFailure(result.Error, token).ConfigureAwait(false);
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
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

            result.Switch(onSuccess, onFailure);
        }

        /// <summary>
        /// Asynchronous Switch: awaits the task, then executes an asynchronous,
        /// cancellation-aware side effect for the path taken.
        /// </summary>
        public static async Task SwitchAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            Func<T, CancellationToken, Task> onSuccess,
            Func<TError, CancellationToken, Task> onFailure,
            CancellationToken token)
        {
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

            if (result.IsSuccess)
            {
                await onSuccess(result.Value, token).ConfigureAwait(false);
                return;
            }

            await onFailure(result.Error, token).ConfigureAwait(false);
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
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

            return result.ToUnit();
        }

        /// <summary>
        /// PIPELINE START (Sync Mapper): converts a plain task (Task of T) into a Result pipeline.
        /// </summary>
        public static async Task<Result<U, TError>> ToResultAsync<T, U, TError>(
            this Task<T> task,
            Func<T, Result<U, TError>> mapper,
            CancellationToken token)
        {
            var input = await task.WaitAsync(token).ConfigureAwait(false);

            return mapper(input);
        }

        /// <summary>
        /// PIPELINE START (Async Mapper): converts a plain task (Task of T) into a Result pipeline
        /// using an asynchronous, cancellation-aware mapper.
        /// </summary>
        public static async Task<Result<U, TError>> ToResultAsync<T, U, TError>(
            this Task<T> task,
            Func<T, CancellationToken, Task<Result<U, TError>>> mapper,
            CancellationToken token)
        {
            var input = await task.WaitAsync(token).ConfigureAwait(false);

            return await mapper(input, token).ConfigureAwait(false);
        }

        // =======================================================================
        // 4. AGGREGATION
        // =======================================================================

        /// <summary>
        /// Combines many results into one: Success with all values when every result succeeded,
        /// otherwise Failure with ALL collected errors (does not short-circuit - useful for validation).
        /// </summary>
        public static Result<IReadOnlyList<T>, IReadOnlyList<TError>> Combine<T, TError>(
            this IEnumerable<Result<T, TError>> results)
        {
            var values = new List<T>();
            var errors = new List<TError>();

            foreach (var result in results)
            {
                if (result.IsSuccess)
                {
                    values.Add(result.Value);
                    continue;
                }

                errors.Add(result.Error);
            }

            if (errors.Count > 0)
            {
                return Result<IReadOnlyList<T>, IReadOnlyList<TError>>.Failure(errors);
            }

            return Result<IReadOnlyList<T>, IReadOnlyList<TError>>.Success(values);
        }

        // =======================================================================
        // 5. RECOVERY / COMPENSATION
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
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

            return result.Compensate(compensator);
        }

        /// <summary>
        /// Asynchronous Compensate: awaits the task, then handles the error with an asynchronous,
        /// cancellation-aware compensator (e.g. retry against a secondary source).
        /// </summary>
        public static async Task<Result<T, F>> CompensateAsync<T, TError, F>(
            this Task<Result<T, TError>> resultTask,
            Func<TError, CancellationToken, Task<Result<T, F>>> compensator,
            CancellationToken token)
        {
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

            if (result.IsSuccess)
            {
                return Result<T, F>.Success(result.Value);
            }

            return await compensator(result.Error, token).ConfigureAwait(false);
        }

        /// <summary>
        /// OrElse: replaces a failure with a fallback value, staying in the Result world.
        /// </summary>
        public static Result<T, TError> OrElse<T, TError>(
            this Result<T, TError> result,
            T fallbackValue)
        {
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

            return Result<T, TError>.Success(fallbackFactory(result.Error));
        }

        /// <summary>
        /// Asynchronous OrElse: awaits the task, then replaces a failure with a fallback value.
        /// </summary>
        public static async Task<Result<T, TError>> OrElseAsync<T, TError>(
            this Task<Result<T, TError>> resultTask,
            T fallbackValue,
            CancellationToken token)
        {
            var result = await resultTask.WaitAsync(token).ConfigureAwait(false);

            return result.OrElse(fallbackValue);
        }
    }
}
