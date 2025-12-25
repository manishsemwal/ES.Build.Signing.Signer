// ----------------------------------------------------------------------------------------
// <copyright file="LoadedCertificateInfoProviderTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Build.Signing;
    using VisualStudio.TestTools.UnitTesting;
    using LoadedCertificateInfoProvider = Microsoft.Build.Signing.Razzle.LoadedCertificateInfoProvider;
    using System.Collections.Generic;
    using Build.Utilities;
    using Newtonsoft.Json;
    using System.Security.Cryptography.X509Certificates;
    using Autofac.Extras.Moq;

    [TestClass]
    public sealed class LoadedCertificateInfoProviderTests
    {
        private AutoMock BaseAutoMock { get; set; }

        [TestInitialize]
        public void TestInitialize()
        {
            BaseAutoMock = AutoMock.GetLoose();
        }

        public List<LoadedCertificateInfo> LoadedCertificateInfoList()
        {
            return new List<LoadedCertificateInfo>
            {
                new LoadedCertificateInfo
                {
                    CertificatePath = "%SomeEnvironmentVariable%\\TestCert1.pfx",
                    Thumbprint = "abc123",
                    StoreName = StoreName.My,
                    StoreLocation = StoreLocation.CurrentUser
                },
                new LoadedCertificateInfo
                {
                    CertificatePath = "%SomeEnvironmentVariable%\\TestCert2.pfx",
                    Thumbprint = "123abc",
                    StoreName = StoreName.Root,
                    StoreLocation = StoreLocation.LocalMachine
                }
            };
        }

        [TestMethod]
        [ExpectedException(typeof(System.IO.FileNotFoundException))]
        public void GetLoadedCertificateInfosImplementationThrowsFNFExceptionWhenJsonFileCannotBeFound()
        {
            BaseAutoMock.Create<LoadedCertificateInfoProvider>().GetLoadedCertificateInfos("IDoNotExist.json");
        }

        [TestMethod]
        public void GetLoadedCertificateInfosCorrectlyDeserializes()
        {
            // To test the deserializer, we "round-trip" the test list both into and out of the deserializer, then check equivalence

            // First, serialize the file
            string serializedFileName = LongPath.Combine(LongDirectory.GetCurrentDirectory(), LongPath.GetRandomFileName());
            using (System.IO.StreamWriter file = LongFile.CreateText(serializedFileName))
            {
                JsonSerializer serializer = new JsonSerializer();
                serializer.Converters.Add(new Newtonsoft.Json.Converters.StringEnumConverter());
                serializer.Serialize(file, LoadedCertificateInfoList());
            }

            // Next deserialize it again
            LoadedCertificateInfoProvider providerUnderTest = BaseAutoMock.Create<LoadedCertificateInfoProvider>();
            List<LoadedCertificateInfo> serializedThenDeserializedList = providerUnderTest.GetLoadedCertificateInfos(serializedFileName);

            // Now check for equivalence

            Assert.AreEqual(LoadedCertificateInfoList().Count, serializedThenDeserializedList.Count);
            for(int i = 0; i < serializedThenDeserializedList.Count; i++)
            {
                Assert.AreEqual(LoadedCertificateInfoList()[i], serializedThenDeserializedList[i]);
            }
        }
    }
}