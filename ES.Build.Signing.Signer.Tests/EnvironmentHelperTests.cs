// <copyright file="EnvironmentHelperTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

/// <summary>
/// Tests for EnvironmentHelper.
/// </summary>
[TestClass]
public sealed class EnvironmentHelperTests
{
    private const string CacheFriendlyUserDomainEnvVarValue = "CacheFriendlyUserDomain";
    private const string CacheFriendlyUserNameEnvVarValue = "CacheFriendlyUserName";

    /// <summary>
    /// Per test method cleanup.
    /// </summary>
    [TestCleanup]
    public void TestCleanup()
    {
        Environment.SetEnvironmentVariable(EnvironmentConstants.CacheFriendlyUserDomainNameEnvVar, null);
        Environment.SetEnvironmentVariable(EnvironmentConstants.CacheFriendlyUserNameEnvVar, null);
    }

    /// <summary>
    /// Environment.UserDomainName should not be read when buildxl cache friendly env var is available.
    /// </summary>
    [TestMethod]
    public void ReadCacheFriendlyUserDomain_WhenAvailable()
    {
        Environment.SetEnvironmentVariable(EnvironmentConstants.CacheFriendlyUserDomainNameEnvVar, CacheFriendlyUserDomainEnvVarValue);
        string userDomain = EnvironmentHelper.GetUserDomainName();
        Assert.AreEqual(CacheFriendlyUserDomainEnvVarValue, userDomain);
    }

    /// <summary>
    /// Read Environment.UserDomainName when buildxl cache friendly env var is not available.
    /// </summary>
    [TestMethod]
    [DataRow(null, DisplayName = $"{nameof(ReadEnvironmentUserDomain_WhenCacheFriendlyValueNotAvailable)}_WithNull")]
    [DataRow("", DisplayName = $"{nameof(ReadEnvironmentUserDomain_WhenCacheFriendlyValueNotAvailable)}_WithEmptyString")]
    [DataRow(" ", DisplayName = $"{nameof(ReadEnvironmentUserDomain_WhenCacheFriendlyValueNotAvailable)}_WithWhiteSpace")]
    public void ReadEnvironmentUserDomain_WhenCacheFriendlyValueNotAvailable(string? value)
    {
        Environment.SetEnvironmentVariable(EnvironmentConstants.CacheFriendlyUserDomainNameEnvVar, value);
        string userDomain = EnvironmentHelper.GetUserDomainName();
        Assert.AreNotEqual(CacheFriendlyUserDomainEnvVarValue, userDomain);
        Assert.AreEqual(Environment.UserDomainName, userDomain);
    }

    /// <summary>
    /// Environment.UserName should not be read when buildxl cache friendly env var is available.
    /// </summary>
    [TestMethod]
    public void ReadCacheFriendlyUserName_WhenAvailable()
    {
        Environment.SetEnvironmentVariable(EnvironmentConstants.CacheFriendlyUserNameEnvVar, CacheFriendlyUserNameEnvVarValue);
        string userName = EnvironmentHelper.GetUserName();
        Assert.AreEqual(CacheFriendlyUserNameEnvVarValue, userName);
    }

    /// <summary>
    /// Read Environment.UserName when buildxl cache friendly env var is not available.
    /// </summary>
    [TestMethod]
    [DataRow(null, DisplayName = $"{nameof(ReadEnvironmentUserName_WhenCacheFriendlyValueNotAvailable)}_WithNull")]
    [DataRow("", DisplayName = $"{nameof(ReadEnvironmentUserName_WhenCacheFriendlyValueNotAvailable)}_WithEmptyString")]
    [DataRow(" ", DisplayName = $"{nameof(ReadEnvironmentUserName_WhenCacheFriendlyValueNotAvailable)}_WithWhiteSpace")]
    public void ReadEnvironmentUserName_WhenCacheFriendlyValueNotAvailable(string? value)
    {
        Environment.SetEnvironmentVariable(EnvironmentConstants.CacheFriendlyUserNameEnvVar, value);
        string userName = EnvironmentHelper.GetUserName();
        Assert.AreNotEqual(CacheFriendlyUserNameEnvVarValue, userName);
        Assert.AreEqual(Environment.UserName, userName);
    }
}