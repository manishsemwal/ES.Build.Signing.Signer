// ----------------------------------------------------------------------------------------
// <copyright file="StrongNameTestSignerTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using Autofac.Extras.Moq;
    using Build.Utilities;
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Build.Signing;
    using Microsoft.Build.Signing.Razzle;
    using Moq;
    using VisualStudio.TestTools.UnitTesting;
    using StrongNameTestSigner = Microsoft.Build.Signing.Razzle.StrongNameTestSigner;

    [TestClass]
    [DeploymentItem("TestData\\LongPathExample.txt")]
    [DeploymentItem("SignerErrors.resx")]
    public sealed class StrongNameTestSignerTests
    {
        private const int FilesCount = 10; // Random number to ensure threading works.

        private static string TestKey { get; set; }

        private static readonly List<SignInfo> TestSignInfos = new List<SignInfo>();

        private static readonly List<SignInfo> LongPathTestSignInfos = new List<SignInfo>();

        private AutoMock BaseAutoMock { get; set; }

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

            TestKey = LongPath.Combine(context.TestRunDirectory, "SnTestsKey.snk");

            // Point _NTTREE at the test temp folder so that SignInfo creation doesn't fail
            Environment.SetEnvironmentVariable(TestConstants.NtTreeEnv, NtTreeTempFolder);
            Environment.SetEnvironmentVariable(TestConstants.SdxRootEnv, SdxRootTempFolder);

            // Create temp files for signing.
            for (var i = 0; i <= FilesCount; i++)
            {
                string tempFile = LongPath.Combine(SdxRootTempFolder, LongPath.GetTempFileName());
                LongFile.WriteAllText(tempFile, "SnTests file.");
                TestSignInfos.Add(new SignInfo(tempFile));
            }

            // Create temp files on longpaths for signing
            var longDirectoryPath = LongFile.ReadAllLines(@"LongPathExample.txt")[0];
            longDirectoryPath = LongPath.Combine(NtTreeTempFolder, longDirectoryPath);
            for (var i = 0; i <= FilesCount; i++)
            {
                var tempFile = LongPath.Combine(longDirectoryPath, LongPath.GetTempFileName());
                LongFile.WriteAllText(tempFile, "SignToolTests file.");
                LongPathTestSignInfos.Add(new SignInfo(tempFile));
            }

            LongFile.WriteAllText(TestKey, "SnTests Key File.");

        }

        [ClassCleanup]
        public static void ClassCleanup()
        {
            LongFile.Delete(TestKey);

            if (LongDirectory.Exists(NtTreeTempFolder))
            {
                LongDirectory.Delete(NtTreeTempFolder, true);
            }
            if (LongDirectory.Exists(SdxRootTempFolder))
            {
                LongDirectory.Delete(SdxRootTempFolder, true);
            }
        }

        [TestInitialize]
        public void TestInitialize()
        {
            BaseAutoMock = AutoMock.GetLoose();
        }
        
        [TestMethod]
        public void DefaultUrtVersionCorrectWhenNotSet()
        {
            var testProcess = BaseAutoMock.Create<StrongNameTestSigner>();
            Assert.AreEqual("4.5", testProcess.UrtVersion);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void SignThrowsWhenKeyNull()
        {
            var testProcess = BaseAutoMock.Create<StrongNameTestSigner>();
            testProcess.StrongNameSign(null, TestSignInfos);
        }

        [TestMethod]
        [ExpectedException(typeof(FileNotFoundException))]
        public void SignThrowsWhenKeyNotExists()
        {
            var testProcess = BaseAutoMock.Create<StrongNameTestSigner>();
            testProcess.StrongNameSign("foo", TestSignInfos);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void SignThrowsWhenFilesIsNull()
        {
            BaseAutoMock.Mock<IKeyPathProvider>()
                .Setup(x => x.GetKeyPath(It.IsAny<string>()))
                .Returns(TestKey);
            var testProcess = BaseAutoMock.Create<StrongNameTestSigner>();
            testProcess.StrongNameSign(TestKey, null);
        }

        [TestMethod]
        public void SignFailsWhenFilesIsEmpty()
        {
            BaseAutoMock.Mock<IKeyPathProvider>()
                .Setup(x => x.GetKeyPath(It.IsAny<string>()))
                .Returns(TestKey);
            var testProcess = BaseAutoMock.Create<StrongNameTestSigner>();
            Assert.IsFalse(testProcess.StrongNameSign(TestKey, new List<SignInfo>()));
        }

        [TestMethod]
        public void SignFailsWhenFileNotFound()
        {
            BaseAutoMock.Mock<IKeyPathProvider>()
                .Setup(x => x.GetKeyPath(It.IsAny<string>()))
                .Returns(TestKey);
            var testProcess = BaseAutoMock.Create<StrongNameTestSigner>();
            Assert.IsFalse(testProcess.StrongNameSign(TestKey, new List<SignInfo> { new SignInfo("foo") }));
        }

        [TestMethod]
        public void SignReturnsTrueWhenFileVerified()
        {
            BaseAutoMock.Mock<IKeyPathProvider>()
                .Setup(x => x.GetKeyPath(It.IsAny<string>()))
                .Returns(TestKey);
            BaseAutoMock.Mock<IProcessExecutor>()
                .Setup(x => x.Execute(It.IsAny<Action<string>>(), It.IsAny<string>(), It.IsAny<string>()))
                .Returns(new ProcessResult(null, null, 0, null));
            var testProcess = BaseAutoMock.Create<StrongNameTestSigner>();
            Assert.IsTrue(testProcess.StrongNameSign(TestKey, TestSignInfos), "Sign did not return true on verification succeeding.");
        }

        [TestMethod]
        public void SignReturnsTrueWhenFileWithLongPathVerified()
        {
            BaseAutoMock.Mock<IKeyPathProvider>()
                .Setup(x => x.GetKeyPath(It.IsAny<string>()))
                .Returns(TestKey);
            BaseAutoMock.Mock<IStrongNameTestVerifier>()
                .Setup(x => x.VerifyFileSigned(It.IsAny<string>(), It.IsAny<string>()))
                .Returns(true);
            var testProcess = BaseAutoMock.Create<StrongNameTestSigner>();
            Assert.IsTrue(testProcess.StrongNameSign(TestKey, LongPathTestSignInfos), "Sign did not return true on verification succeeding with file on long path.");
        }

        [TestMethod]
        public void SignReturnsTrueWhenFileNotVerifiedAndSigningSucceeds()
        {
            BaseAutoMock.Mock<IKeyPathProvider>()
                .Setup(x => x.GetKeyPath(It.IsAny<string>()))
                .Returns(TestKey);
            BaseAutoMock.Mock<IProcessExecutor>()
                .Setup(x => x.Execute(It.IsAny<Action<string>>(), It.IsAny<string>(), It.IsAny<string>()))
                .Returns(new ProcessResult(null, null, 0, null));
            var testProcess = BaseAutoMock.Create<StrongNameTestSigner>();
            Assert.IsTrue(testProcess.StrongNameSign(TestKey, TestSignInfos), "Sign did not return true on SN succeeding.");
        }

        [TestMethod]
        public void SignReturnsFalseWhenFileNotVerifiedAndSigningFails()
        {
            BaseAutoMock.Mock<IKeyPathProvider>()
                .Setup(x => x.GetKeyPath(It.IsAny<string>()))
                .Returns(TestKey);
            BaseAutoMock.Mock<IProcessExecutor>()
                .Setup(x => x.Execute(It.IsAny<Action<string>>(), It.IsAny<string>(), It.IsAny<string>()))
                .Returns(new ProcessResult("command", "arguments", -1, new ProcessOutput()));
            var testProcess = BaseAutoMock.Create<StrongNameTestSigner>();
            Assert.IsFalse(testProcess.StrongNameSign(TestKey, TestSignInfos), "Sign did not return false on SN failing.");
        }
    }
}
