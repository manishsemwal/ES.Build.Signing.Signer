// <copyright file="CertificateSubjectTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using System.Globalization;

[TestClass]
public sealed class CertificateSubjectTests : TestBase
{
    [TestMethod]
    public void ToStringReturnsCorrectly()
    {
        CertificateSubject subject = new()
        {
            CommonName = "Microsoft",
            Origin = "Microsoft",
            CountryOrRegion = "US",
            Location = "Redmond",
            State = "WA"
        };

        string expectedString = $"CN={subject.CommonName}, O={subject.Origin}, L={subject.Location}, S={subject.State}, C={subject.CountryOrRegion}";

        Assert.AreEqual(expectedString, subject.ToString(), "CertificateSubject.ToString does not return '{0}'.", expectedString);
    }
}