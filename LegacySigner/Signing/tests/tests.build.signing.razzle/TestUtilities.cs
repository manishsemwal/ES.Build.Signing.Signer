// ----------------------------------------------------------------------------------------
// <copyright file="TestUtilities.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using System.Linq;
    using System.Runtime.Serialization;
    using Microsoft.Build.Signing;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using VisualStudio.TestTools.UnitTesting;

    public static class TestUtilities
    {
        public static void CompareCertificateInfo(CertificateInfo certInfo1, CertificateInfo certInfo2)
        {
            Assert.AreEqual(certInfo1.AlgorithmType, certInfo2.AlgorithmType, "AlgorithmType not equal.");
            Assert.AreEqual(certInfo1.Architecture, certInfo2.Architecture, ignoreCase: true, message: "Architecture not equal.");
            Assert.AreEqual(certInfo1.Description, certInfo2.Description, ignoreCase: true, message: "Description not equal.");
            Assert.AreEqual(certInfo1.EkuType, certInfo2.EkuType, ignoreCase: true, message: "EkuType not equal.");
            Assert.AreEqual(certInfo1.HashAlgorithm, certInfo2.HashAlgorithm, "HashAlgorithm not equal.");
            Assert.AreEqual(certInfo1.TemplateName, certInfo2.TemplateName, ignoreCase: true, message: "TemplateName not equal.");

            // ReleaseCertificateDetails comparison - These may both be null, as they are not assigned in the XML, but by ScenarioHandleFactory.
            Assert.AreEqual(certInfo1.ReleaseCertificateDetails, certInfo2.ReleaseCertificateDetails, "ReleaseCertificateDetails.PrsId not equal.");

            // TestCertificateDetails comparison.
            Assert.AreEqual(certInfo1.TestCertificateDetails.Thumbprint, certInfo2.TestCertificateDetails.Thumbprint, ignoreCase: true, message: "TestCertificateDetails.Thumbprint not equal.");

            // Subject comparison.
            Assert.AreEqual(certInfo1.Subject.CommonName, certInfo2.Subject.CommonName, ignoreCase: true, message: "Subject.CommonName not equal.");
            Assert.AreEqual(certInfo1.Subject.Country, certInfo2.Subject.Country, ignoreCase: true, message: "Subject.Country not equal.");
            Assert.AreEqual(certInfo1.Subject.Location, certInfo2.Subject.Location, ignoreCase: true, message: "Subject.Location not equal.");
            Assert.AreEqual(certInfo1.Subject.Origin, certInfo2.Subject.Origin, ignoreCase: true, message: "Subject.Origin not equal.");
            Assert.AreEqual(certInfo1.Subject.State, certInfo2.Subject.State, ignoreCase: true, message: "Subject.State not equal.");

            // EKUs comparison.
            CollectionAssert.AreEquivalent(certInfo1.Ekus.ToArray(), certInfo2.Ekus.ToArray(), "EKUs are not equivalent.");
        }

        public static CertificateInfo DeserializeCertificateInfoXml(string path)
        {
            using (System.IO.FileStream fileStream = LongFile.OpenRead(path))
            {
                DataContractSerializer serializer = new DataContractSerializer(typeof(CertificateInfo));
                CertificateInfo certificateInfo = (CertificateInfo)serializer.ReadObject(fileStream);

                return certificateInfo;
            }
        }
    }
}
