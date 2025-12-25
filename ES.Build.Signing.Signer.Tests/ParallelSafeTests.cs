// <copyright file="ParallelSafeTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

/// <summary>
/// Tests for ParallelSafe implementation.
/// </summary>
[TestClass]
public class ParallelSafeTests : TestBase
{
    [TestInitialize()]
    public override void TestInitialize()
    {
        base.TestInitialize();
    }

    [TestMethod]
    public void ForEach_RunsCorrectly()
    {
        int[] values = Enumerable.Range(0, 10000).ToArray();
        int hits = 0;

        var result = ParallelSafe.ForEach(values, 1, TimeSpan.FromSeconds(10), (v) => Interlocked.Increment(ref hits));

        Assert.AreEqual(values.Length, hits);
        Assert.IsTrue(result.IsCompleted);
    }

    [TestMethod]
    public void ForEach_HandlesDefaults()
    {
        int[] values = Enumerable.Range(0, 10000).ToArray();
        int hits = 0;

        var result = ParallelSafe.ForEach(values, -1, TimeSpan.FromSeconds(-1), (v) => Interlocked.Increment(ref hits));

        Assert.AreEqual(values.Length, hits);
        Assert.IsTrue(result.IsCompleted);
    }

    [TestMethod]
    [ExpectedException(typeof(AggregateException))]
    public void ForEach_TimesOutCorrectly()
    {
        int[] values = Enumerable.Range(0, 10000).ToArray();
        int retries = 2;
        try
        {
            var result = ParallelSafe.ForEach(values, retries, TimeSpan.FromSeconds(retries), (v) => Thread.Sleep(1000));
        }
        catch (AggregateException ex)
        {
            var exceptions = ex.InnerExceptions;
            Assert.AreEqual(1, exceptions.Count);
            Assert.IsTrue(exceptions[0] is SignerException);
            Assert.IsTrue(exceptions[0].Message.Contains($"Parallel loop failed after {retries - 1} tries. Iterations exceeded timeout of"));
            Assert.IsTrue(LogWarningMessages.Count == 6);
            throw;
        }
    }

    [TestMethod]
    [ExpectedException(typeof(SignerException))]
    public void ForEach_HandlesDeadlock()
    {
        int[] values = Enumerable.Range(0, 10000).ToArray();
        try
        {
            var result = ParallelSafe.ForEach(values, 1, TimeSpan.FromSeconds(1), (v) => Deadlock());
        }
        catch (SignerException ex)
        {
            Assert.IsTrue(ex.Message.Contains("Parallel loop has exceeded timeout"));
            Assert.IsTrue(LogErrorMessages.Count == 12);
            throw;
        }
    }

    [TestMethod]
    [ExpectedException(typeof(AggregateException))]
    public void ForEach_HandlesExceptions()
    {
        int[] values = Enumerable.Range(0, 10000).ToArray();
        try
        {
            var result = ParallelSafe.ForEach(values, 1, TimeSpan.FromSeconds(1), (v) => throw new FileNotFoundException());
        }
        catch (AggregateException ex)
        {
            var exceptions = ex.InnerExceptions;
            Assert.AreEqual(1, exceptions.Count);
            Assert.IsTrue(exceptions[0].InnerException is FileNotFoundException);
            throw;
        }
    }

    [TestMethod]
    public void ForEach_HandlesLoopStateBreak()
    {
        int[] values = Enumerable.Range(0, 10000).ToArray();

        // This will respect the timeout 
        var result = ParallelSafe.ForEach(values, 1, TimeSpan.FromSeconds(1), (v, loopState) => loopState.Break());

        Assert.IsFalse(result.IsCompleted);
    }

    [TestMethod]
    public void ForEachWithCancellation_RunsCorrectly()
    {
        int[] values = Enumerable.Range(0, 100).ToArray();
        int hits = 0;

        using CancellationTokenSource cts = new();
        cts.CancelAfter(TimeSpan.FromSeconds(10));
        ParallelLoopResult result = ParallelSafe.ForEachWithCancellation(values, (v, loopState) => Interlocked.Increment(ref hits), cts.Token);

        Assert.AreEqual(values.Length, hits);
        Assert.IsTrue(result.IsCompleted);
    }

    [TestMethod]
    public void ForEachWithCancellation_CancelsCorrectlyOnTimeOut()
    {
        int[] values = Enumerable.Range(0, 100).ToArray();
        using CancellationTokenSource cts = new();
        cts.CancelAfter(TimeSpan.FromMilliseconds(10));
        Assert.ThrowsException<OperationCanceledException>(() => ParallelSafe.ForEachWithCancellation(values, (v, loopState) => Thread.Sleep(1000), cts.Token));
    }

    [TestMethod]
    public void ForEachWithCancellation_CancelsCorrectlyOnCancellation()
    {
        int[] values = Enumerable.Range(0, 100).ToArray();
        using CancellationTokenSource cts = new();
        cts.Cancel();
        Assert.ThrowsException<OperationCanceledException>(() => ParallelSafe.ForEachWithCancellation(values, (v, loopState) => Thread.Sleep(1000), cts.Token));
    }

    [TestMethod]
    [ExpectedException(typeof(AggregateException))]
    public void ForEachWithCancellation_ThrowsOnExceptions()
    {
        int[] values = Enumerable.Range(0, 100).ToArray();
        using CancellationTokenSource cts = new();
        cts.CancelAfter(TimeSpan.FromMinutes(5));
        try
        {
            ParallelLoopResult result = ParallelSafe.ForEachWithCancellation(values, (v, loopState) => throw new FileNotFoundException(), cts.Token);
        }
        catch (AggregateException ex)
        {
            var exceptions = ex.InnerExceptions;
            Assert.AreEqual(1, exceptions.Count);
            Assert.IsTrue(exceptions[0].InnerException is FileNotFoundException);
            throw;
        }
    }

    private void Deadlock()
    {
        Task[] tasks =
        [
            Task.Run(() =>
            {
                lock (typeof(int))
                {
                    Thread.Sleep(1000);
                    lock (typeof(float))
                    {
                        Console.WriteLine("Thread 1 got both locks");
                    }

                }
            }),
            Task.Run(() =>
            {
                lock (typeof(float))
                {
                    Thread.Sleep(1000);
                    lock (typeof(int))
                    {
                        Console.WriteLine("Thread 2 got both locks");
                    }
                }
            }),
        ];
        Task.WaitAll(tasks);
    }
}