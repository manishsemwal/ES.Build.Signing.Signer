// ----------------------------------------------------------------------------------------
// <copyright file="TestCertificateDetailsTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Tests
{
    using Microsoft.Build.Signing;
    using VisualStudio.TestTools.UnitTesting;

    [TestClass]
    public sealed class TestCertificateDetailsTests
    {
        [TestMethod]
        public void CorrectValuesReturnedForTestCertificateDetailsHardCodes()
        {
            const string ExpectedProviderName = "Microsoft Enhanced Cryptographic Provider v1.0";
            const int ExpectedProviderType = 1;
            TestCertificateDetails testCertificateDetails = new TestCertificateDetails();

            Assert.AreEqual(ExpectedProviderName, testCertificateDetails.ProviderName, "Provider name is not '{0}'.", ExpectedProviderName);
            Assert.AreEqual(ExpectedProviderType, testCertificateDetails.ProviderType, "Provider type is not '{0}'.", ExpectedProviderType);
        }

        [TestMethod]
        public void EqualsReturnsCorrectly()
        {
            TestCertificateDetails testCertificate1 = new TestCertificateDetails
            {
                Thumbprint = "thumb"
            };

            TestCertificateDetails testCertificate2 = new TestCertificateDetails
            {
                Thumbprint = "thumb"
            };

            Assert.AreEqual(testCertificate1, testCertificate2, "Equals does not return correctly.");
        }
    }
}
