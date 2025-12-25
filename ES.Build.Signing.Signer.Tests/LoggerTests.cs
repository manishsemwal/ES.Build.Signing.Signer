// <copyright file="LoggerTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests.Logger;

using ES.Build.Signing.Library.Telmetry;

/// <summary>
/// Logger tests
/// </summary>
[TestClass]
public sealed class LoggerTests : TestBase
{
    /// <summary>
    /// Tests using the Log.Info method
    /// </summary>
    [TestMethod]
    public void LogInfo()
    {
        // Create something unique for our log message
        string somethingToLog = Guid.NewGuid().ToString();

        // Log a message to the library
        Log.Info(somethingToLog);

        // Verify our logging callback received the message
        Assert.IsNotNull(LogInfoMessages);
        string? actualLogMessage = LogInfoMessages.FirstOrDefault(m => m.Contains(somethingToLog));
        Assert.IsNotNull(actualLogMessage, $"unable to find expected log message that contains {somethingToLog}");
    }

    /// <summary>
    /// Test for <see cref="Log.InfoCommandOutput(string, IEnumerable{KVP}?, IEnumerable{MVP}?)"/>.
    /// </summary>
    [TestMethod]
    public void LogInfoCommandOutput()
    {
        Variables.LogVerboseInfoToStdOut = false;

        // Create something unique for our log message
        string somethingToLog = Guid.NewGuid().ToString();

        Log.InfoCommandOutput(somethingToLog);

        Assert.IsNotNull(LogInfoMessages);
        Assert.IsNotNull(CommandOutputMessages);
        Assert.IsTrue(LogInfoMessages.Count == 0);
        Assert.IsTrue(CommandOutputMessages.Count > 0);
        Assert.AreEqual(somethingToLog, CommandOutputMessages[0]);
    }

    /// <summary>
    /// Tests using the Log.Info with many messages
    /// </summary>
    [TestMethod]
    public void LogInfoLoop()
    {
        const int execptedMessageCount = 10000;
        for (int i = 0; i < execptedMessageCount; ++i)
        {
            Log.Info(i.ToString());
        }

        Assert.IsNotNull(LogInfoMessages);
        Assert.IsTrue(LogInfoMessages.Count >= execptedMessageCount);
    }

    /// <summary>
    /// Tests using the Log.Error method
    /// </summary>
    [TestMethod]
    public void LogError()
    {
        // Create something unique for our log message
        string somethingToLog = Guid.NewGuid().ToString();

        // Log a message to the library
        Log.Error(ErrorCodes.None, somethingToLog);

        // Verify our logging callback received the message
        Assert.IsNotNull(LogErrorMessages);
        string? actualLogMessage = LogErrorMessages.FirstOrDefault(m => m.Contains(somethingToLog));
        Assert.IsNotNull(actualLogMessage, $"unable to find expected log message that contains {somethingToLog}");

        // Verify we have a build tools parse able error format
        Assert.IsTrue(actualLogMessage.StartsWith($"{Log.SigningErrorPrefix}SGNR0:"));
    }

    /// <summary>
    /// Test error logging with message containing newlines and when additional key value pairs are provided.
    /// Each line should be prefixed with proper error format for build error parsing.
    /// </summary>
    [TestMethod]
    public void TestLogErrorMessageWithNewLinesAndKeyValuePairs()
    {
        string somethingToLog = $"FirstError{Environment.NewLine}SecondError{Environment.NewLine}ThirdError";

        Log.Error(ErrorCodes.None, somethingToLog, [new("key1", "value1"), new("key2", "value2")]);

        Assert.IsNotNull(LogErrorMessages);
        Assert.IsTrue(LogErrorMessages.Count == 5);
        foreach (string errorMessage in LogErrorMessages)
        {
            // Verify we have a build tools parse able error format
            Assert.IsTrue(errorMessage.StartsWith(Log.SigningErrorPrefix));
        }
    }

    /// <summary>
    /// Test logging exception
    /// </summary>
    [TestMethod]
    public void LogException()
    {
        string expectedExceptionMessage = "What do you call a pirate droid? Arr-2 D2.";
        InvalidOperationException expectedException = new("What do you call a pirate droid? Arr-2 D2.");
        Log.Exception(ErrorCodes.FileAccessError, expectedException);

        Assert.IsTrue(LogErrorMessages?.Any() is true);
        string? expectedErrorMessage = LogErrorMessages.FirstOrDefault(l => l.Contains($"{Log.SigningErrorPrefix}SGNR5: System.InvalidOperationException: {expectedExceptionMessage}"));
        Assert.IsNotNull(expectedErrorMessage);

		// Verify we have a build tools parse able error format
		Assert.IsTrue(expectedErrorMessage.StartsWith($"{Log.SigningErrorPrefix}SGNR5:"));
	}

    /// <summary>
    /// Tests logging summary KVP
    /// </summary>
    [TestMethod]
    public void LogSummaryKVP()
    {
        Assert.IsNotNull(TelemetrySummary.KVPCollection);
        Assert.IsTrue(TelemetrySummary.KVPCollection.Count == 0);

        KVP expectedKVP = new("ZergNagging01", "Spawn More Overlords");
        Log.UpsertToSummary(expectedKVP);
        Assert.IsTrue(TelemetrySummary.KVPCollection.Count == 1);
        Assert.IsTrue(TelemetrySummary.KVPCollection.ContainsKey(expectedKVP.Key));
        Assert.AreEqual(expectedKVP.Value, TelemetrySummary.KVPCollection[expectedKVP.Key]);

        Log.UpsertToSummary(expectedKVP);
        Assert.IsTrue(TelemetrySummary.KVPCollection.Count == 1);
        Assert.IsTrue(TelemetrySummary.KVPCollection.ContainsKey(expectedKVP.Key));
        Assert.AreEqual(expectedKVP.Value, TelemetrySummary.KVPCollection[expectedKVP.Key]);

        KVP secondKVP = new("ZergNagging02", "Not enough minerals");
        Log.UpsertToSummary(secondKVP);
        Assert.IsTrue(TelemetrySummary.KVPCollection.Count == 2);
        Assert.IsTrue(TelemetrySummary.KVPCollection.ContainsKey(secondKVP.Key));
        Assert.AreEqual(secondKVP.Value, TelemetrySummary.KVPCollection[secondKVP.Key]);
    }

    /// <summary>
    /// Tests logging summary MVP
    /// </summary>
    [TestMethod]
    public void LogSummaryMVP()
    {
        Assert.IsNotNull(TelemetrySummary.KVPCollection);
        Assert.IsTrue(TelemetrySummary.KVPCollection.Count == 0);

        MVP expectedMVP = new("ZergOverlords", 42);
        Log.UpsertToSummary(expectedMVP);
        Assert.IsTrue(TelemetrySummary.MVPCollection.Count == 1);
        Assert.IsTrue(TelemetrySummary.MVPCollection.ContainsKey(expectedMVP.Key));
        Assert.AreEqual(expectedMVP.Value, TelemetrySummary.MVPCollection[expectedMVP.Key]);

        Log.UpsertToSummary(expectedMVP);
        Assert.IsTrue(TelemetrySummary.MVPCollection.Count == 1);
        Assert.IsTrue(TelemetrySummary.MVPCollection.ContainsKey(expectedMVP.Key));
        Assert.AreEqual(expectedMVP.Value, TelemetrySummary.MVPCollection[expectedMVP.Key]);

        MVP secondMVP = new("ProtossPylons", 42);
        Log.UpsertToSummary(secondMVP);
        Assert.IsTrue(TelemetrySummary.MVPCollection.Count == 2);
        Assert.IsTrue(TelemetrySummary.MVPCollection.ContainsKey(secondMVP.Key));
        Assert.AreEqual(secondMVP.Value, TelemetrySummary.MVPCollection[secondMVP.Key]);
    }
}