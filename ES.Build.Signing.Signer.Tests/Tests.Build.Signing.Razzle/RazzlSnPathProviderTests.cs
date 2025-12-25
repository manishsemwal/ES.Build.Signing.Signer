// <copyright file="RazzlSnPathProviderTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

[TestClass]
[DeploymentItem("TestData\\TestVersions.xml")]
public sealed class RazzleSnPathProviderTests : TestBase
{
    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();
    }

    [TestMethod]
    public void ValidValuesPass32()
    {
        Variables.SnToolPath = "SN32!!";
        RazzleSnPathProvider provider = new();
        Assert.AreEqual(Variables.SnToolPath, provider.SnToolPath()); 
    }

    [TestMethod]
    public void ValidValuesPass64()
    {
        Variables.Sn64ToolPath = "SN64!!";
        RazzleSnPathProvider provider = new();
        Assert.AreEqual(Variables.Sn64ToolPath, provider.Sn64ToolPath()); 
    }
}