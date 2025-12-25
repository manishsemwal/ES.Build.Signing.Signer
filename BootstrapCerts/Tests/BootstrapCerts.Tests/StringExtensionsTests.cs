// ---------------------------------------------------------------------------
// <copyright file="StringExtensionsTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Build.Signing.CertInstallation.Tests;

[TestClass()]
public class StringExtensionsTests
{
    [TestMethod()]
    public void ToListStringReturnsSingleIfPassedSingle()
    {
        Equals("meow", new string[] { "meow" }.ToListString());
    }

    [TestMethod]
    public void ToListStringHandlesTwoItems()
    {
        Equals("meow and woof", new string[] { "meow", "woof" }.ToListString());
    }

    [TestMethod]
    public void ToListStringHandlesThreePlus()
    {
        Equals("meow, woof and oink", new string[] { "meow", "woof", "oink" }.ToListString());
    }

    [TestMethod]
    public void EqualsIshMatchesDifferentCasing()
    {
        string s = "camelCase";
        Assert.IsTrue(s.EqualsIgnoreCase("caMelcase"));
    }

    [TestMethod]
    public void EqualsIshNoMatchWithSpacing()
    {
        string s = "camelCase";
        Assert.IsFalse(s.EqualsIgnoreCase("camel Case"));
    }

    [TestMethod]
    public void EqualsIshNoMatchWithPunctuation()
    {
        string s = "camelCase";
        Assert.IsFalse(s.EqualsIgnoreCase("camel.Case"));
    }
}
