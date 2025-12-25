// ----------------------------------------------------------------------------------------
// <copyright file="CertificateSubjectTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Tests
{
    using System.Globalization;
    using Microsoft.Build.Signing;
    using VisualStudio.TestTools.UnitTesting;

    [TestClass]
    public sealed class CertificateSubjectTests
    {
        [TestMethod]
        public void ToStringReturnsCorrectly()
        {
            CertificateSubject subject = new CertificateSubject
            {
                CommonName = "Microsoft",
                Origin = "Microsoft",
                Country = "US",
                Location = "Redmond",
                State = "WA"
            };

            string expectedString = string.Format(CultureInfo.CurrentCulture, "CN={0}, O={1}, L={2}, S={3}, C={4}", subject.CommonName, subject.Origin, subject.Location, subject.State, subject.Country);

            Assert.AreEqual(expectedString, subject.ToString(), "CertificateSubject.ToString does not return '{0}'.", expectedString);
        }
    }
}
