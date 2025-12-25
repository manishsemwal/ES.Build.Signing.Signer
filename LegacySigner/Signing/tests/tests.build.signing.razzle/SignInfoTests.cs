// ----------------------------------------------------------------------------------------
// <copyright file="SignInfoTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Build.Signing;
    using VisualStudio.TestTools.UnitTesting;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using Autofac.Extras.Moq;
    using Moq;

    [TestClass]
    [DeploymentItem("TestData\\TestEkuValues.xml")]

    public class SignInfoTests
    {
        static string TestFileName;

        private const string TestEkuValuesFileName = "TestEkuValues.xml";

        private static string NtTreeTempFolder { get; set; }
        private static string SdxRootTempFolder { get; set; }

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            // Make a temp folders
            NtTreeTempFolder = LongPath.GetFullPath(LongPath.Combine(context.TestRunDirectory, TestConstants.NtTreeEnv));
            LongDirectory.CreateDirectory(NtTreeTempFolder);

            SdxRootTempFolder = LongPath.GetFullPath(LongPath.Combine(context.TestRunDirectory, TestConstants.SdxRootEnv));
            LongDirectory.CreateDirectory(SdxRootTempFolder);

            // Point _NTTREE at the test temp folder so that SignInfo creation doesn't fail
            Environment.SetEnvironmentVariable(TestConstants.NtTreeEnv, NtTreeTempFolder);
            Environment.SetEnvironmentVariable(TestConstants.SdxRootEnv, SdxRootTempFolder);

            TestFileName = LongPath.Combine(NtTreeTempFolder, TestEkuValuesFileName);
            LongFile.Copy(TestEkuValuesFileName, TestFileName, true);
        }

        [ClassCleanup]
        public static void ClassCleanup()
        {
            if (LongDirectory.Exists(NtTreeTempFolder))
            {
                LongDirectory.Delete(NtTreeTempFolder, true);
            }
            if (LongDirectory.Exists(SdxRootTempFolder))
            {
                LongDirectory.Delete(SdxRootTempFolder, true);
            }

            Environment.SetEnvironmentVariable(TestConstants.NtTreeEnv, string.Empty);
            Environment.SetEnvironmentVariable(TestConstants.SdxRootEnv, string.Empty);
        }

        [TestInitialize]
        public void TestInitialize()
        {
            // Clear env variables that tests might configure/change
            Environment.SetEnvironmentVariable(TestConstants.OfficialBuildMachineEnv, null);
            Environment.SetEnvironmentVariable(TestConstants.BuildingInDattEnv, null);

            // Set the env vars that must always be defined
            Environment.SetEnvironmentVariable(TestConstants.BuildArchEnv, "x86");
        }

        private void VerifyBinaryId(string binaryId, string filePath)
        {
            Assert.AreEqual(binaryId, (Environment.GetEnvironmentVariable("_BuildArch") + filePath).ToLower());
        }

        private string TestRelativePath(string fileName, bool a)
        {
            string returnValue = fileName;
            if (fileName.StartsWith(NtTreeTempFolder, StringComparison.OrdinalIgnoreCase))
            {
                returnValue = fileName.Substring(NtTreeTempFolder.Length).TrimStart(LongPath.DirectorySeparatorChar);
            }
            return returnValue;
        }

        /// <remarks>
        /// The default behavior of the RelativePathProvider mock was to just return the string it was given.
        /// This mimics that behavior, and should be the constructor used to make the automocks
        /// </remarks>
        private AutoMock DefaultAutoMock()
        {
            AutoMock mock = AutoMock.GetLoose();
            mock.Mock<IRelativePathProvider>().
                    Setup(x => x.RelativePath(It.IsAny<string>(), It.IsAny<bool>())).
                    Returns(delegate (string y, bool z) { return y; });
            return mock;
        }

        [TestMethod]
        public void SignInfo_NoThrowOnNullCodeAuthorization()
        {
            using (AutoMock mock = DefaultAutoMock())
            {
                IRelativePathProvider pathProvider = mock.Create<IRelativePathProvider>();
                SignInfo signInfo = new SignInfo(TestFileName, true, string.Empty, string.Empty, string.Empty, SigningType.TestSignOnly, pathProvider);
            }
        }

        
        [TestMethod]
        public void SignInfo_RelativePath()
        {
            using (AutoMock mock = DefaultAutoMock())
            {
                mock.Mock<IRelativePathProvider>().
                    Setup(x => x.RelativePath(It.IsAny<string>(), It.IsAny<bool>())).
                    Returns(delegate (string y, bool z) { return TestRelativePath(y, z); });

                var relativeFileName = TestEkuValuesFileName.ToLower();
                var abosluteFileName = LongPath.Combine(NtTreeTempFolder, relativeFileName);
                LongFile.Copy(TestEkuValuesFileName, abosluteFileName, true);
                IRelativePathProvider pathProvider = mock.Create<IRelativePathProvider>();
                SignInfo signInfo = new SignInfo(abosluteFileName, true, string.Empty, null, string.Empty, SigningType.TestSignOnly, pathProvider);
                Assert.AreEqual(LongPath.Combine(NtTreeTempFolder, "SignInfo", relativeFileName) + ".signinfo", signInfo.SignInfoFileName);
            }
        }

        [TestMethod]
        public void SignInfo_UnderRelativePath()
        {
            using (AutoMock mock = DefaultAutoMock())
            {
                mock.Mock<IRelativePathProvider>().
                    Setup(x => x.RelativePath(It.IsAny<string>(), It.IsAny<bool>())).
                    Returns(delegate (string y, bool z) { return TestRelativePath(y, z); });

                var relativeFileName = LongPath.Combine(@"some\relative\path", TestEkuValuesFileName).ToLower();
                var abosluteFileName = LongPath.Combine(NtTreeTempFolder, relativeFileName);
                LongDirectory.CreateDirectory(LongPath.GetDirectoryName(abosluteFileName));
                LongFile.Copy(TestEkuValuesFileName, abosluteFileName, true);
                IRelativePathProvider pathProvider = mock.Create<IRelativePathProvider>();
                SignInfo signInfo = new SignInfo(abosluteFileName, true, string.Empty, null, string.Empty, SigningType.TestSignOnly, pathProvider);
                Assert.AreEqual(LongPath.Combine(NtTreeTempFolder, "SignInfo", relativeFileName) + ".signinfo", signInfo.SignInfoFileName);
            }
        }

        [TestMethod]
        public void SignInfo_WritesFile()
        {
            using (AutoMock mock = DefaultAutoMock())
            {
                IRelativePathProvider pathProvider = mock.Create<IRelativePathProvider>();
                SignInfo signInfo = new SignInfo(TestFileName, true, null, null, string.Empty, SigningType.TestSignOnly, pathProvider);
                signInfo.Write();
                Assert.IsTrue(LongFile.Exists(signInfo.SignInfoFileName));
                LongFile.Delete(signInfo.SignInfoFileName);
            }
            
        }

        [TestMethod]
        public void SignInfo_WritesFileOnBinaryId()
        {
            using (AutoMock mock = DefaultAutoMock())
            {
                IRelativePathProvider pathProvider = mock.Create<IRelativePathProvider>();
                SignInfo signInfo = new SignInfo(TestFileName, true, "foo", null, string.Empty, SigningType.TestSignOnly, pathProvider);
                signInfo.Write();
                Assert.IsTrue(LongFile.Exists(signInfo.SignInfoFileName));
                LongFile.Delete(signInfo.SignInfoFileName);
            }
        }

        [TestMethod]
        public void SignInfo_WritesFileOnCodeAuthorization()
        {
            using (AutoMock mock = DefaultAutoMock())
            {
                IRelativePathProvider pathProvider = mock.Create<IRelativePathProvider>();
                SignInfo signInfo = new SignInfo(TestFileName, true, null, "codeauth", string.Empty, SigningType.TestSignOnly, pathProvider);
                signInfo.Write();
                Assert.IsTrue(LongFile.Exists(signInfo.SignInfoFileName));
                LongFile.Delete(signInfo.SignInfoFileName);
            }
        }

        [TestMethod]
        public void SignInfo_EmbedBinaryIdFalse_EmptyBinaryId()
        {
            using (AutoMock mock = DefaultAutoMock())
            {
                IRelativePathProvider pathProvider = mock.Create<IRelativePathProvider>();
                SignInfo signInfo = new SignInfo(TestFileName, false, null, null, string.Empty, SigningType.TestSignOnly, pathProvider);
                Assert.AreEqual(signInfo.BinaryId, string.Empty);
            }
        }

        [TestMethod]
        public void SignInfo_EmbedBinaryIdFalse_EmptyBinaryIdHash()
        {
            using (AutoMock mock = DefaultAutoMock())
            {
                IRelativePathProvider pathProvider = mock.Create<IRelativePathProvider>();
                SignInfo signInfo = new SignInfo(TestFileName, false, null, null, string.Empty, SigningType.TestSignOnly, pathProvider);
                Assert.AreEqual(signInfo.BinaryIdHash, string.Empty);
            }
        }

        [TestMethod]
        public void SignInfo_EmbedBinaryIdFalse_EmptyCodeAuthorization()
        {
            using (AutoMock mock = DefaultAutoMock())
            {
                IRelativePathProvider pathProvider = mock.Create<IRelativePathProvider>();
                SignInfo signInfo = new SignInfo(TestFileName, false, null, null, string.Empty, SigningType.TestSignOnly, pathProvider);
                Assert.AreEqual(signInfo.CodeAuthorization, string.Empty);
            }
        }
        
        [TestMethod]
        public void SignInfo_BinaryIdOnNonOfficalBuild()
        {
            using (AutoMock mock = DefaultAutoMock())
            {
                IRelativePathProvider pathProvider = mock.Create<IRelativePathProvider>();
                SignInfo signInfo = new SignInfo(TestFileName, true, null, null, string.Empty, SigningType.TestSignOnly, pathProvider);
                Assert.AreEqual(signInfo.BinaryId, "DebugFileId");
            }
        }

        [TestMethod]
        public void SignInfo_BinaryIdOnOfficalBuild()
        {
            try
            {
                using (AutoMock mock = DefaultAutoMock())
                {
                    Environment.SetEnvironmentVariable(TestConstants.OfficialBuildMachineEnv, "1");
                    IRelativePathProvider pathProvider = mock.Create<IRelativePathProvider>();
                    SignInfo signInfo = new SignInfo(TestEkuValuesFileName, true, null, null, string.Empty, SigningType.TestSignOnly, pathProvider);
                    VerifyBinaryId(signInfo.BinaryId, TestEkuValuesFileName);
                }
            }
            finally
            {
                Environment.SetEnvironmentVariable(TestConstants.OfficialBuildMachineEnv, string.Empty);
            }
        }

        [TestMethod]
        public void SignInfo_BinaryIdOnBuildXLBuild()
        {
            try
            {
                using (AutoMock mock = DefaultAutoMock())
                {
                    Environment.SetEnvironmentVariable(TestConstants.BuildingInDattEnv, "1");
                    IRelativePathProvider pathProvider = mock.Create<IRelativePathProvider>();
                    SignInfo signInfo = new SignInfo(TestEkuValuesFileName, true, null, null, string.Empty, SigningType.TestSignOnly, pathProvider);
                    VerifyBinaryId(signInfo.BinaryId, TestEkuValuesFileName);
                }
            }
            finally
            {
                Environment.SetEnvironmentVariable(TestConstants.BuildingInDattEnv, string.Empty);
            }
        }

        [TestMethod]
        public void SignInfo_NormalizesBinaryIdForFile()
        {
            try
            {
                using (AutoMock mock = DefaultAutoMock())
                {
                    Environment.SetEnvironmentVariable(TestConstants.BuildingInDattEnv, "1");
                    string someStringWithCase = @"Some\stRinG\THAT\has\case";
                    IRelativePathProvider pathProvider = mock.Create<IRelativePathProvider>();
                    SignInfo signInfo = new SignInfo(someStringWithCase, true, null, null, string.Empty, SigningType.TestSignOnly, pathProvider);
                    VerifyBinaryId(signInfo.BinaryId, someStringWithCase);
                }
            }
            finally
            {
                Environment.SetEnvironmentVariable(TestConstants.BuildingInDattEnv, string.Empty);
            }            
        }

        [TestMethod]
        public void SignInfo_BinaryIdOnExcludedFileExtension()
        {
            using (AutoMock mock = DefaultAutoMock())
            {
                string localFileName = LongPath.ChangeExtension(TestFileName, "txt");
                try
                {
                    LongFile.Copy(TestFileName, localFileName, true);
                    string exptectedHash = string.Empty;
                    // Use static file name is it has direct on BinaryId generation
                    IRelativePathProvider pathProvider = mock.Create<IRelativePathProvider>();
                    SignInfo signInfo = new SignInfo(localFileName, true, null, null, string.Empty, SigningType.TestSignOnly, pathProvider);
                    Assert.AreEqual(exptectedHash, signInfo.BinaryId);
                }
                finally
                {
                    LongFile.Delete(localFileName);
                }
            }
        }

        [TestMethod]
        public void SignInfo_BinaryIdHashOnNonOfficalBuild()
        {
            using (AutoMock mock = DefaultAutoMock())
            {
                IRelativePathProvider pathProvider = mock.Create<IRelativePathProvider>();
                // Generated time file should have no impact as we should be ignoring it
                SignInfo signInfo = new SignInfo(TestFileName, true, null, null, string.Empty, SigningType.TestSignOnly, pathProvider);

                //Just make sure the value can be decoded from base64 which proves we had some data
                // properly encoded
                var binaryIdCharArray = signInfo.BinaryIdHash.ToCharArray();
                Convert.FromBase64CharArray(binaryIdCharArray, 0, binaryIdCharArray.Length);
            }
        }

        [TestMethod]
        public void SignInfo_BinaryIdHashOnOfficalBuild()
        {
            using (AutoMock mock = DefaultAutoMock())
            {
                try
                {
                    Environment.SetEnvironmentVariable(TestConstants.OfficialBuildMachineEnv, "1");
                    IRelativePathProvider pathProvider = mock.Create<IRelativePathProvider>();
                    SignInfo signInfo = new SignInfo(TestFileName, true, null, null, string.Empty, SigningType.TestSignOnly, pathProvider);

                    //Just make sure the value can be decoded from base64 which proves we had some data
                    // properly encoded
                    var binaryIdHashCharArray = signInfo.BinaryIdHash.ToCharArray();
                    Convert.FromBase64CharArray(binaryIdHashCharArray, 0, binaryIdHashCharArray.Length);
                }
                finally
                {
                    Environment.SetEnvironmentVariable(TestConstants.OfficialBuildMachineEnv, string.Empty);
                }
            }

            
        }

        [TestMethod]
        public void SignInfo_BinaryIdHashOnBuildXLBuild()
        {
            using (AutoMock mock = DefaultAutoMock())
            {
                try
                {
                    Environment.SetEnvironmentVariable(TestConstants.BuildingInDattEnv, "1");
                    IRelativePathProvider pathProvider = mock.Create<IRelativePathProvider>();
                    SignInfo signInfo = new SignInfo(TestFileName, true, null, null, string.Empty, SigningType.TestSignOnly, pathProvider);

                    //Just make sure the value can be decoded from base64 which proves we had some data
                    // properly encoded
                    var binaryIdHashCharArray = signInfo.BinaryIdHash.ToCharArray();
                    Convert.FromBase64CharArray(binaryIdHashCharArray, 0, binaryIdHashCharArray.Length);
                }
                finally
                {
                    Environment.SetEnvironmentVariable(TestConstants.BuildingInDattEnv, string.Empty);
                }
            }
        }

        [TestMethod]
        public void ISignInfo_Distinct()
        {
            List<SignInfo> signInfos = new List<SignInfo> { (SignInfo)new SignInfo(TestFileName), (SignInfo)new SignInfo(TestFileName) };
            IEnumerable<SignInfo> distinctSignInfos = signInfos.Distinct();
            Assert.AreEqual(1, distinctSignInfos.Count());
        }

        [TestMethod]
        public void ISignInfo_NotDistinct_BinaryId()
        {
            using (AutoMock mock = DefaultAutoMock())
            {
                try
                {
                    Environment.SetEnvironmentVariable(TestConstants.OfficialBuildMachineEnv, "1");
                    IRelativePathProvider pathProvider = mock.Create<IRelativePathProvider>();
                    List<SignInfo> signInfos = new List<SignInfo> {
                        (SignInfo)new SignInfo(TestFileName, true, "binaryIdOverride", "codeAuthorization", string.Empty, SigningType.TestSignOnly, pathProvider),
                        (SignInfo)new SignInfo(TestFileName, true, "overrideBinaryid", "codeAuthorization", string.Empty, SigningType.TestSignOnly, pathProvider)
                    };
                    IEnumerable<SignInfo> distinctSignInfos = signInfos.Distinct();
                    Assert.AreEqual(2, distinctSignInfos.Count());
                }
                finally
                {
                    Environment.SetEnvironmentVariable(TestConstants.OfficialBuildMachineEnv, string.Empty);
                }
            }
        }

        [TestMethod]
        public void ISignInfo_NotDistinct_CodeAuthorization()
        {
            using (AutoMock mock = DefaultAutoMock())
            {
                try
                {
                    Environment.SetEnvironmentVariable(TestConstants.OfficialBuildMachineEnv, "1");
                    IRelativePathProvider pathProvider = mock.Create<IRelativePathProvider>();
                    List<SignInfo> signInfos = new List<SignInfo> {
                        (SignInfo)new SignInfo(TestFileName, true, "binaryIdOverride", "codeAuthorization", string.Empty, SigningType.TestSignOnly, pathProvider),
                        (SignInfo)new SignInfo(TestFileName, true, "binaryIdOverride", "authorizationCode", string.Empty, SigningType.TestSignOnly, pathProvider)
                    };
                    IEnumerable<SignInfo> distinctSignInfos = signInfos.Distinct();
                    Assert.AreEqual(2, distinctSignInfos.Count());
                }
                finally
                {
                    Environment.SetEnvironmentVariable(TestConstants.OfficialBuildMachineEnv, string.Empty);
                }
            }
        }

        [TestMethod]
        public void ISignInfo_Distinct_Full()
        {
            using (AutoMock mock = DefaultAutoMock())
            {
                try
                {
                    Environment.SetEnvironmentVariable(TestConstants.OfficialBuildMachineEnv, "1");
                    IRelativePathProvider pathProvider = mock.Create<IRelativePathProvider>();
                    List<SignInfo> signInfos = new List<SignInfo> {
                        (SignInfo)new SignInfo(TestFileName, false, "binaryIdOverride", "codeAuthorization", string.Empty, SigningType.TestSignOnly, pathProvider),
                        (SignInfo)new SignInfo(TestFileName, false, "binaryIdOverride", "codeAuthorization", string.Empty, SigningType.TestSignOnly, pathProvider)
                    };
                    IEnumerable<SignInfo> distinctSignInfos = signInfos.Distinct();
                    Assert.AreEqual(1, distinctSignInfos.Count());
                }
                finally
                {
                    Environment.SetEnvironmentVariable(TestConstants.OfficialBuildMachineEnv, string.Empty);
                }
            }
        }
    }
}
