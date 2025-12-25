// <copyright file="TestCommandForDefaultValues.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using System.ComponentModel;

/// <summary>
/// Test command to test defaults on properties set in OptionsBase.
/// </summary>
[Description("Test command to test defaults on properties set in OptionsBase.")]
[SupportSpaceAsOptionValueSeparator]
public class TestCommandForDefaultValues : OptionsBase
{
    /// <summary>
    /// This is the method that gets called once arguments are fully parsed.
    /// </summary>
    /// <returns>The exit code for the command - zero is success.</returns>
    protected override int Run()
    {
        Initialize(nameof(TestCommandForDefaultValues));
        return ExitCode_Success;
    }

    /// <summary>
    /// Initialize command, parse args and assert command properties/options values.
    /// </summary>
    /// <param name="args">Arguments to the command</param>
    /// <returns>Result of command execution</returns>
    internal static int Test(string[] args)
    {
        using var tc = new TestCommandForDefaultValues();
        int result = tc.Run(args);

        // EsrpClientPolicyFile default should be null.
        // Value for this is either set from build config via response file OR
        // the policy file to be used is calculated in EsrpSigner.
        Assert.IsNull(tc.EsrpClientPolicyFile);

        // SigningPrssEsrpClientAuthJson default should be null.
        // Value for this is either set from build config via response file OR
        // the auth json to be used is calculated in EsrpSigner based on signing level.
        Assert.IsNull(tc.SigningPrssEsrpClientAuthJson);

        Assert.IsTrue(tc.IndirectCoseSigning);
        Assert.IsFalse(tc.IndirectCoseSigningHashEnvelopeFormat);

        return result;
    }
}
