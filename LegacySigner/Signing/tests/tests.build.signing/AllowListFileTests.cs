// ----------------------------------------------------------------------------------------
// <copyright file="AllowListFileTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Tests
{
    using System;
    using System.Linq;
    using Microsoft.Build.Signing;
    using VisualStudio.TestTools.UnitTesting;

    [TestClass]
    public sealed class AllowListFileTests
    {
        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void ConstructorThrowsWhenFileNull()
        {
            AllowListFile file = new AllowListFile(null);
        }

        [TestMethod]
        public void ObjectsAreEqualWhenFilesAreEqualButDescriptionAndOwnerAreDifferent()
        {
            const string FileName = "foo.exe";
            AllowListFile file1 = new AllowListFile(FileName)
            {
                Description = "foo",
                Owner = "bar"
            };

            AllowListFile file2 = new AllowListFile(FileName)
            {
                Description = "bar",
                Owner = "foo"
            };

            Assert.AreEqual(file1, file2, "Instances are not equal even when both files are '{0}'.", FileName);
        }

        [TestMethod]
        public void ObjectsAreNotEqualWhenFilesAreNotEqualButDescriptionAndOwnerAreSame()
        {
            AllowListFile file1 = new AllowListFile("foo.exe")
            {
                Description = "foo",
                Owner = "bar"
            };

            AllowListFile file2 = new AllowListFile("bar.exe")
            {
                Description = "foo",
                Owner = "bar"
            };

            Assert.AreNotEqual(file1, file2, "Instances are equal, even though files are different.");
        }

        [TestMethod]
        [DeploymentItem("TestData\\TestCertificateInfoAllowList.xml")]
        public void CertificateInfoWithFileAllowListDeserializesCorrectly()
        {
            CertificateInfo certificateInfo = Utilities.DeserializeCertificateInfoXml("TestCertificateInfoAllowList.xml");
            Assert.AreEqual(new AllowListFile("foo.exe"), certificateInfo.FileAllowList.Single(), "Certificate info did not deserialize allow list file correctly.");
        }
    }
}
