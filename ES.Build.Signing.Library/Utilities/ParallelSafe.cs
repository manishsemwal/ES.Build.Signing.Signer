// <copyright file="ParallelSafe.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

/// <summary>
/// A class to handle Parallel.ForEach in a safe manner.
/// </summary>
public static class ParallelSafe
{
    /// <summary>
    /// Safely calls Parallel.ForEach
    /// </summary>
    /// <typeparam name="T">The type of the enumerable</typeparam>
    /// <param name="collection">The collection of items to multi-thread</param>
    /// <param name="tries">The number of tries in event of a timeout (minimum 1)</param>
    /// <param name="tryTimeout">The maximum timeout duration (minimum 1 second)</param>
    /// <param name="action">The action to run on each element of the collection</param>
    /// <returns>The result of the loop.</returns>
    public static ParallelLoopResult ForEach<T>(
        IEnumerable<T> collection,
        int tries,
        TimeSpan tryTimeout,
        Action<T, ParallelLoopState> action)
    {
        // minimum tries 1
        if (tries <= 0)
        {
            tries = 1;
        }

        // minimum timeout 1 second
        if (tryTimeout.TotalSeconds <= 1.0)
        {
            tryTimeout = TimeSpan.FromSeconds(1);
        }

        // max parallelism is 1/2 cpu count
        int parallelism = Environment.ProcessorCount >> 1;
        if (parallelism <= 0)
        {
            parallelism = 1;
        }

        // Parallel.Foreach can hang when action encounters a deadlock, ignoring the cancellation token
        // Wrapping in a task with its own cancellation token can allow us to fail gracefully when Parallel.Foreach hangs
        using CancellationTokenSource taskCts = new();
        TimeSpan taskTimeout = (tryTimeout * tries) + TimeSpan.FromSeconds(5);
        taskCts.CancelAfter(taskTimeout);
        Task<ParallelLoopResult> tryParallel = Task.Run(() =>
        {
            for (int t = 0; t < tries; t++)
            {
                // create a cancellation token based on timeout
                using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(taskCts.Token);
                cts.CancelAfter(tryTimeout);

                // build parallel options
                ParallelOptions options = new()
                {
                    MaxDegreeOfParallelism = parallelism,
                    // setting the task scheduler to default should remove deadlock possibilities
                    TaskScheduler = TaskScheduler.Default,
                    CancellationToken = cts.Token
                };
                try
                {
                    // timeouts will trigger an operation canceled exception from here
                    ParallelLoopResult pResult = Parallel.ForEach(collection, options, action);

                    return pResult;
                }
                catch (Exception e)
                {
                    // if we run out of tries, just rethrow the exception
                    if (t + 1 >= tries)
                    {
                        if (e is OperationCanceledException)
                        {
                            throw new SignerException(FormattableString.Invariant($"Parallel loop failed after {t} tries. Iterations exceeded timeout of {tryTimeout}"), e);
                        }

                        throw;
                    }

                    Log.Warning($"Exception occurred in {nameof(ParallelSafe)}.{nameof(ForEach)}. Reattempting operation.",
                        [
                            new ("Exception Type", e.GetType().ToString()),
                            new ("Exception Message", e.Message),
                            new ("Stack Trace", e.StackTrace ?? ""),
                            new ("Timeout", tryTimeout.ToString()),
                            new ("Current Retry", (t + 1).ToString() + $" of {tries}"),
                        ], null);
                }
            }

            throw new SignerException($"Unreachable Exception: Ran out of retries {tries}");
        }, taskCts.Token);

        // Wait for parallel ForEach to finish by tryTimeout, or throw OperationCanceledException 
        try
        {
            tryParallel.Wait(taskCts.Token);
        }
        catch (OperationCanceledException e)
        {
            Log.Error(ErrorCodes.ParallelOperationError, $"Exception occurred in {nameof(ParallelSafe)}.{nameof(ForEach)}. Parallel loop has exceeded timeout of {taskTimeout} and has likely hung in an unrecoverable state",
                [
                    new ("Exception Type", e.GetType().ToString()),
                    new ("Exception Message", e.Message),
                    new ("Stack Trace", e.StackTrace ?? ""),
                    new ("Timeout", taskTimeout.ToString()),
                ], null);
            throw new SignerException(FormattableString.Invariant($"Parallel loop has exceeded timeout of {taskTimeout} and has likely hung in an unrecoverable state"), e);
        }

        return tryParallel.Result;
    }

    /// <summary>
    /// Uses channels to concurrently process data in a List<T>
    /// </summary>
    /// <typeparam name="T">The type of the enumerable</typeparam>
    /// <param name="collection">The collection of items to multi-thread</param>
    /// <param name="tries">The number of tries in event of a timeout (minimum 1)</param>
    /// <param name="tryTimeout">The maximum timeout duration (minimum 1 second)</param>
    /// <param name="action">The action to run on each element of the collection</param>
    /// <returns>The result of the loop.</returns>
    public static ParallelLoopResult ForEach<T>(
        IEnumerable<T> collection,
        int tries,
        TimeSpan tryTimeout,
        Action<T> action)
    {
        return ForEach(collection, tries, tryTimeout, (T t, ParallelLoopState ls) => action(t));
    }

    /// <summary>
    /// Wraps Parallel.ForEach within a task with timeout.
    /// </summary>
    /// <typeparam name="T">The type of the enumerable</typeparam>
    /// <param name="collection">The collection of items to multi-thread</param>
    /// <param name="action">The action to run on each element of the collection</param>
    /// <param name="cancellationToken">Cancellation token for the task wrapping parallel loop.</param>
    /// <returns>The result of parallel loop execution</returns>
    /// <exception cref="OperationCanceledException">Throws on encountering cancellation.</exception>
    public static ParallelLoopResult ForEachWithCancellation<T>(
        IEnumerable<T> collection,
        Action<T, ParallelLoopState> action,
        CancellationToken cancellationToken)
    {
        // Parallel.Foreach can hang when action encounters a deadlock,
        // wrapping in a task with its own cancellation token can allow us to fail gracefully when Parallel.Foreach hangs.
        Task<ParallelLoopResult> tryParallel = Task.Run(() =>
        {
            // max parallelism is 1/2 cpu count
            int parallelism = Environment.ProcessorCount >> 1;
            if (parallelism <= 0)
            {
                parallelism = 1;
            }

            ParallelOptions options = new() { MaxDegreeOfParallelism = parallelism };

            ParallelLoopResult pResult = Parallel.ForEach(collection, options, action);
            return pResult;
        }, cancellationToken);

        try
        {
            tryParallel.Wait(cancellationToken);
        }
        catch (OperationCanceledException e)
        {
            Log.Error(ErrorCodes.ParallelOperationError, "Task running parallel loop has been cancelled.",
                [
                    new ("Exception Type", e.GetType().ToString()),
                    new ("Exception Message", e.Message),
                    new ("Stack Trace", e.StackTrace ?? string.Empty)
                ], null);
            throw;
        }

        return tryParallel.Result;
    }
}