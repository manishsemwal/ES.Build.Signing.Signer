// <copyright file="ReleaseCertificateDetailsTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

[TestClass]
public sealed class ReleaseCertificateDetailsTests : TestBase
{
    [TestMethod]
    public void EqualsReturnsCorrectly()
    {
        ReleaseCertificateDetails releaseCertificate1 = new()
        {
            Root = "product"
        };

        ReleaseCertificateDetails releaseCertificate2 = new()
        {
            Root = "product"
        };

        Assert.AreEqual(releaseCertificate1, releaseCertificate2, "Equals does not return correctly.");
    }

    [TestMethod]
    public void DefaultValuesAreCorrect()
    {
        const string DisplayNameDefault = "Microsoft Windows";
        const string UrlDefault = "http://www.microsoft.com/windows";
        ReleaseCertificateDetails releaseCertificate = new();

        Assert.AreEqual(DisplayNameDefault, releaseCertificate.DisplayName, "Display name default is not '{0}'.", DisplayNameDefault);
        Assert.AreEqual(UrlDefault, releaseCertificate.Url, $"URL default is not '{UrlDefault}'.");
    }
}