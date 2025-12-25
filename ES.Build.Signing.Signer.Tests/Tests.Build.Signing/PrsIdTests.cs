// <copyright file="PrsIdTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

[TestClass]
public sealed class PrsIdTests : TestBase
{
    [TestMethod]
    public void EqualsReturnsCorrectly()
    {
        PrsId prsId1 = new() { Id = "500", Policy = "Preproduction" };
        PrsId prsId2 = new() { Id = "500", Policy = "Preproduction" };

        Assert.AreEqual(prsId1, prsId2, "Equals does not return correctly.");
    }
}