#if NET11_0_OR_GREATER
namespace DevOnBike.LeMonad
{
    /// <summary>
    /// Union case carrying the value of a successful result.
    /// </summary>
    public sealed record Success<TValue>(TValue Value);

    /// <summary>
    /// Union case carrying the error of a failed result.
    /// </summary>
    public sealed record Failure<TError>(TError Error);

    /// <summary>
    /// C# 15 discriminated-union view of a Result: exactly Success or Failure.
    /// Enables exhaustive switch expressions (the compiler warns about missing cases)
    /// and avoids the implicit-conversion ambiguity when TValue and TError are the same type.
    /// Note: converting to the union allocates the case object - use Match on the struct
    /// when staying allocation-free matters.
    /// </summary>
    public union ResultUnion<TValue, TError>(Success<TValue>, Failure<TError>);

    /// <summary>
    /// Conversions between the allocation-free Result struct and its union view (.NET 11+).
    /// </summary>
    public static class ResultUnionExtensions
    {
        /// <summary>
        /// Converts the result into its union view for exhaustive pattern matching.
        /// Throws for a 'default' (uninitialized) Result.
        /// </summary>
        public static ResultUnion<TValue, TError> AsUnion<TValue, TError>(
            this Result<TValue, TError> result)
        {
            if (result.IsSuccess)
            {
                return new Success<TValue>(result.Value);
            }

            return new Failure<TError>(result.Error);
        }

        /// <summary>
        /// Converts a union view back into the allocation-free Result struct.
        /// </summary>
        public static Result<TValue, TError> ToResult<TValue, TError>(
            this ResultUnion<TValue, TError> union)
        {
            return union switch
            {
                Success<TValue> success => Result<TValue, TError>.Success(success.Value),
                Failure<TError> failure => Result<TValue, TError>.Failure(failure.Error),
            };
        }

        /// <summary>
        /// Asynchronous AsUnion: awaits the task, then converts the result into its union view.
        /// </summary>
        public static async Task<ResultUnion<TValue, TError>> AsUnionAsync<TValue, TError>(
            this Task<Result<TValue, TError>> resultTask,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var result = await resultTask.WaitAsync(token, true);

            return result.AsUnion();
        }
    }
}
#endif
