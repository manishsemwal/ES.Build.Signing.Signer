// ----------------------------------------------------------------------------------------
// <copyright file="CertificateUpdaterTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Tests
{
    using System;
    using System.Globalization;
    using System.IO;
    using Microsoft.Build.Signing;
    using Microsoft.Build.Signing.Razzle;
    using VisualStudio.TestTools.UnitTesting;

    [TestClass]
    public class CertificateUpdaterTests
    {
        // PLACEHOLDER -- NOT YET IMPLEMENTED
        [TestMethod]
        public void UpdatedCertificateInfoReadableByGetCertificateInfo()
        {
            //string certInfoFolder = GetRandomTempFolder() + "\\certinfo";
            //string updatedCertInfoFolder = GetRandomTempFolder() + "\\updatedcertinfo";
            //string testCertsFolder = GetRandomTempFolder() + "\\testcerts";
            //string ekuPath = ""; // Need an EKU mapping file

            //var ekuProvider = new EkuValueProvider(ekuPath);
            //var provider = new CertificateInfoProvider(ekuProvider, certInfoFolder, testCertsFolder, updatedCertInfoFolder);
            //var updater = new CertificateUpdater(null, null, provider, null);
            //var certInfo = new CertificateInfo();
            //{

            //}

        }

        public string GetRandomTempFolder()
        {
            string dirName = Guid.NewGuid().ToString();
            string basePath = Environment.ExpandEnvironmentVariables("TEMP");
            return Path.Combine(basePath, dirName);
        }
    }
}
