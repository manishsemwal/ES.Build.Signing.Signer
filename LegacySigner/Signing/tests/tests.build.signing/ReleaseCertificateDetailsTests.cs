// ----------------------------------------------------------------------------------------
// <copyright file="ReleaseCertificateDetailsTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Tests
{
    using System;
    using Microsoft.Build.Signing;
    using VisualStudio.TestTools.UnitTesting;

    [TestClass]
    public sealed class ReleaseCertificateDetailsTests
    {
        [TestMethod]
        public void EqualsReturnsCorrectly()
        {
            ReleaseCertificateDetails releaseCertificate1 = new ReleaseCertificateDetails
            {
                Root = "product"
            };

            ReleaseCertificateDetails releaseCertificate2 = new ReleaseCertificateDetails
            {
                Root = "product"
            };

            Assert.AreEqual(releaseCertificate1, releaseCertificate2, "Equals does not return correctly.");
        }

        [TestMethod]
        public void DefaultValuesAreCorrect()
        {
            const string DisplayNameDefault = "Microsoft Windows";
            Uri urlDefault = new Uri("http://www.microsoft.com/windows");
            ReleaseCertificateDetails releaseCertificate = new ReleaseCertificateDetails();

            Assert.AreEqual(DisplayNameDefault, releaseCertificate.DisplayName, "Display name default is not '{0}'.", DisplayNameDefault);
            Assert.AreEqual(urlDefault, releaseCertificate.Url, "URL default is not '{0}'.", urlDefault);
        }
    }
}
