// <copyright file="TestBase.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Rsa Dsa algo

namespace ES.Build.Signing.Signer.Tests;

using System.Security.Cryptography;
using System.Text.RegularExpressions;
using ES.Build.Signing.Library.Telmetry;

/// <summary>
/// The test base class used for common to all tests functionality
/// </summary>
public abstract class TestBase
{
    /// <summary>
    /// Gets or sets the log error messages
    /// </summary>
    public List<string> LogErrorMessages { get; set; } = null!;

    /// <summary>
    /// Gets or sets the log error messages
    /// </summary>
    public List<string> LogInfoMessages { get; set; } = null!;

    /// <summary>
    /// Gets or sets the log warning messages
    /// </summary>
    public List<string> LogWarningMessages { get; set; } = null!;

    /// <summary>
    /// Gets or sets primary messages of a command written to STDOUT.
    /// </summary>
    public List<string> CommandOutputMessages { get; set; } = null!;

    /// <summary>
    /// Gets or sets the test context.
    /// </summary>
    public TestContext? TestContext { get; set; }

    /// <summary>
    /// Deletes directories that should be deleted after each test.
    /// </summary>
    public static List<string> DirectoriesToDelete = new();

    /// <summary>
    /// The test friendly suffix for CertificateRequester tests
    /// </summary>
    public static string TestFriendlySuffix = "test-can-delete";

    /// <summary>
    /// The certificate info file extension
    /// </summary>
    public static string CertInfoExtension = ".xml";

    /// <summary>
    /// Common test initialize for all test cases using this base class
    /// </summary>
    [TestInitialize()]
    public virtual void TestInitialize()
    {
        // STATIC VARIABLES
        // Clean up static variables. All test cases share the same instance.
        // Usually you want to prefer not using static, but in the case you need static, make sure the variables are initialized properly.
        Log.LoggedError = false;
        // Set retry time low so we do not make negative RetryFileHelper tests wait a long time
        RetryFileHelper.RetryDelayMilliseconds = 100;
        RetryFileHelper.RetryCount = 3;
        Variables.Clear();

        // Set to test process
        Variables.SyntheticSource = "UnitTest";
        Variables.IsTest = true;

        // Clear the InstrumentationKey so we do not actually log to our production AppInsights instance
        TelemetryContext.InstrumentationKey = string.Empty;

        // Clears the Telemetry Summary collections
        TelemetrySummary.ClearCollections();

        // Set common variables
        Environment.SetEnvironmentVariable("tf_build", "false");

        // Add the logger callback so we can get insight into what the library is doing.
        // Save the errors to be used for failure message tests
        LogErrorMessages = [];
        LogInfoMessages = [];
        LogWarningMessages = [];
        CommandOutputMessages = [];
        Variables.LogVerboseInfoToStdOut = true;

        // Register logging callback so we can consume the logs in the tests
        Log.Callback = (traceLevel, message) =>
        {
            if (traceLevel == SigningLogLevel.Info)
            {
                LogInfoMessages.Add(message);
            }
            else if (traceLevel == SigningLogLevel.Error)
            {
                LogErrorMessages.Add(message);
            }
            else if (traceLevel == SigningLogLevel.Warning)
            {
                LogWarningMessages.Add(message);
            }
            else if (traceLevel == SigningLogLevel.CommandOutput)
            {
                CommandOutputMessages.Add(message);
            }
        };
    }

    /// <summary>
    /// Per test cleanup.
    /// </summary>
    [TestCleanup]
    public virtual void TestCleanup()
    {
        Variables.Clear();

        foreach (string directory in DirectoriesToDelete)
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    /// <summary>
    /// Does a character by character difference of two files.
    /// </summary>
    /// <param name="expected">The expected file content.</param>
    /// <param name="actual">The actual file content.</param>
    /// <param name="ignoreCase">Optional: if set to <c>true</c> [ignore case].</param>
    /// <param name="replacePatterns">Optional: Will replace the text found in the pattern with sanitized.</param>
    /// <returns>true if equal, otherwise false</returns>
    protected static bool CompareFileCharacters(string expected, string actual, bool ignoreCase = false, List<string>? replacePatterns = null)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(actual);

        string[] expectedFileContent = expected.Split(Environment.NewLine);
        string[] actualFileContent = actual.Split(Environment.NewLine);

        for (int line = 0; line < actualFileContent.Length; ++line)
        {
            string expectedLine = expectedFileContent[line];
            string actualLine = actualFileContent[line];

            if (expectedLine.Length != actualLine.Length)
            {
                Log.Info($"[CompareFileCharactersFailed!] length validation on line {line + 1}");
                Log.Info($"  [E]: {expectedLine} ({expectedLine.Length})");
                Log.Info($"  [A]: {actualLine} ({actualLine.Length})");

                return false;
            }

            // There is content that needs to be sanitized for the compare to work.
            foreach (string replacePattern in replacePatterns ?? Enumerable.Empty<string>())
            {
                expectedLine = Regex.Replace(expectedLine, replacePattern, "sanitized");
                actualLine = Regex.Replace(actualLine, replacePattern, "sanitized");
            }

            // Check every character on that line
            for (int c = 0; c < expectedLine.Length; ++c)
            {
                char actualCharacter = char.MinValue;
                if (c < actualLine.Length)
                {
                    actualCharacter = actualLine[c];
                }

                bool match = ignoreCase ?
                    expectedLine[c].ToString().EqualsIgnoreCase(actualCharacter.ToString()) :
                    expectedLine[c].Equals(actualCharacter);

                if (!match)
                {
                    Log.Info($"[CompareFileCharactersFailed!] on line {line + 1}");
                    Log.Info($"Unexpected character at: Ln:{line + 1}, Ch:{c + 1}, Expected:'{expectedLine[c]}' Actual:'{actualCharacter}'");
                    Log.Info($"  [E]: {expectedLine}");
                    Log.Info($"  [A]: {actualLine}");

                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>
    /// Removes test certificates from the specified stores.
    /// </summary>
    /// <param name="storeNames"></param>
    public static void RemoveTestCertificates(string[] storeNames)
    {
        SignCertificateFileAndStoreWrapper storeWrapper = new();
        X509Certificate2Collection certs;
        foreach (string storeString in storeNames)
        {
            certs = new(storeWrapper.GetCertificateCollectionFromStore(storeString, StoreLocation.CurrentUser).Where(cert => cert.FriendlyName.Contains(TestFriendlySuffix)).ToArray());
            storeWrapper.RemoveAllCertificates(certs, storeString, StoreLocation.CurrentUser);
        }
    }

    /// <summary>
    /// Verifies the file exists.
    /// </summary>
    /// <param name="filePath">The file path.</param>
    protected static void VerifyFileExists(string filePath, string? appendMessage = null)
    {
        Assert.IsNotNull(filePath, "file path is null");
        bool exists = File.Exists(filePath);
        if (!exists)
        {
            Assert.IsTrue(exists, $"File does not exist! {filePath}{appendMessage ?? string.Empty}");
        }
    }
}