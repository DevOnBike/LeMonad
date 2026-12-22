using System.Runtime.CompilerServices;

namespace DevOnBike.LeMonad
{
    /// <summary>
    /// Selects cancellable waiting and configures the caller's await without context capture.
    /// </summary>
    internal static class TaskExtensions
    {
        internal static ConfiguredTaskAwaitable WaitAsync(
            this Task task,
            CancellationToken token,
            bool allowCancelWaitCallback)
        {
            var taskToAwait = allowCancelWaitCallback ? task.WaitAsync(token) : task;
            return taskToAwait.ConfigureAwait(false);
        }

        internal static ConfiguredTaskAwaitable<T> WaitAsync<T>(
            this Task<T> task,
            CancellationToken token,
            bool allowCancelWaitCallback)
        {
            var taskToAwait = allowCancelWaitCallback ? task.WaitAsync(token) : task;
            return taskToAwait.ConfigureAwait(false);
        }
    }
}
