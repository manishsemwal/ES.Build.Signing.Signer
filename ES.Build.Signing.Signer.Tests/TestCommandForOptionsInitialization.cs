// <copyright file="TestCommandForOptionsInitialization.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using System.ComponentModel;

/// <summary>
/// Test command to test options initialization.
/// </summary>
[Description("Test command to test options initialization.")]
[SupportSpaceAsOptionValueSeparator]
public class TestCommandForOptionsInitialization : OptionsBase
{
}