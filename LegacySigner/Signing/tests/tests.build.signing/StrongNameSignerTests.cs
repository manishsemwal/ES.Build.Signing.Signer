// ----------------------------------------------------------------------------------------
// <copyright file="StrongNameSignerTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Tests
{
    using System;
    using System.Collections.Generic;
    //using System.IO; Use Long versions of Path, Directory, and File
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Build.Signing;
    using VisualStudio.TestTools.UnitTesting;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using Autofac.Extras.Moq;
    using Moq;

    [TestClass]
    public sealed class StrongNameSignerTests
    {
        private const int FilesCount = 10; // Random number to ensure threading works.

        private const string Key = "windows";

        private const string UrtVersion = "4.5";

        private static readonly List<string> TestFiles = new List<string>();

        private static string NtTreeTempFolder { get; set; }
        private static string SdxRootTempFolder { get; set; }
        private PrsId TestPrsID => new PrsId { Id = 72, Policy = "Preproduction" };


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

            // Create temp files for signing.
            for (int i = 0; i <= FilesCount; i++)
            {
                string tempFile = LongPath.Combine(SdxRootTempFolder, LongPath.GetTempFileName());
                LongFile.WriteAllText("StrongNameSignerTests file.", tempFile);
                TestFiles.Add(tempFile);
            }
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
        }

        private static AutoMock DefaultAutoMock;

        [TestInitialize]
        public void TestInitialize()
        {
            DefaultAutoMock = GetDefaultAutoMock();
        }

        public AutoMock GetDefaultAutoMock()
        {
            AutoMock mock = AutoMock.GetLoose();
            mock.Mock<IStrongNameTestSign>().
                    Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<IEnumerable<SignInfo>>())).
                    Returns(true);
            mock.Mock<IStrongNameReleaseSign>().
                    Setup(x => x.StrongNameSign(It.IsAny<long>(), It.IsAny<IEnumerable<SignInfo>>())).
                    Returns(true);
            mock.Mock<IPrsIdProvider>().
                    Setup(x => x.GetPrsId(It.IsAny<string>(), It.IsAny<SigningType>())).
                    Returns(TestPrsID);
            mock.Mock<ISignInfoFactory>().
                    Setup(x => x.CreateStrongNameSignInfo(It.IsAny<string>())).
                    Returns((string y) => new SignInfo(y));
            return mock;
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void StrongNameSignThrowsWhenKeyPathNull()
        {
            StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
            signer.Sign(SigningType.TestSignOnly, null, UrtVersion, TestFiles);
        }

        [TestMethod]
        public void StrongNameSignDoesNotThrowWhenUrtVersionNull()
        {
            StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
            signer.Sign(SigningType.TestSignOnly, Key, null, TestFiles);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void StrongNameSignThrowsWhenFilesNull()
        {
            StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
            signer.Sign(SigningType.TestSignOnly, Key, UrtVersion, null);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void StrongNameSignThrowsWhenFilesEmpty()
        {
            StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
            signer.Sign(SigningType.TestSignOnly, Key, UrtVersion, new List<string>());
        }

        [TestMethod]
        public void StrongNameSignThrowsWhenFilesNotFound()
        {
            StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
            Assert.IsFalse(signer.Sign(SigningType.TestSignOnly, Key, UrtVersion, new List<string> { "foo" }));
        }

        [TestMethod]
        public void StrongNameSignReturnsTrueWhenTestSignOnlySucceeds()
        {
            // Release sign should not be called, and if it is, this should configure Sign to fail.
            DefaultAutoMock.Mock<IStrongNameReleaseSign>().
                Setup(x => x.StrongNameSign(It.IsAny<long>(), It.IsAny<IEnumerable<SignInfo>>())).
                Returns(false);

            StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
            Assert.IsTrue(signer.Sign(SigningType.TestSignOnly, Key, UrtVersion, TestFiles), "Sign did not return true on TestSignOnly succeeding.");
        }

        [TestMethod]
        public void StrongNameSignReturnsFalseWhenTestSignOnlyFails()
        {
            DefaultAutoMock.Mock<IStrongNameTestSign>().
                    Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<IEnumerable<SignInfo>>())).
                    Returns(false);

            StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
            Assert.IsFalse(signer.Sign(SigningType.TestSignOnly, Key, UrtVersion, TestFiles), "Sign did not return false on TestSignOnly failing.");
        }

        [TestMethod]
        public void StrongNameSignReturnsTrueWhenPrsSignSucceeds()
        {
            DefaultAutoMock.Mock<IStrongNameReleaseSign>().
                    Setup(x => x.StrongNameSign(It.IsAny<long>(), It.IsAny<IEnumerable<SignInfo>>())).
                    Returns(true).
                    Verifiable("StrongNameReleaseSign was not called as expected");
            StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
            Assert.IsTrue(signer.Sign(SigningType.ReleaseSignAlways, Key, UrtVersion, TestFiles), "Sign did not return true on PrsSign succeeding.");
        }

        [TestMethod]
        public void StrongNameSignFiltersWhenDeferredSignIsEnabled()
        {
            DefaultAutoMock.Mock<IDeferredSign>().
                    Setup(x => x.FilterSignInfos(It.IsAny<IEnumerable<SignInfo>>())).
                    Returns(new List<SignInfo>());
            DefaultAutoMock.Mock<IDeferredSign>().
                Setup(x => x.IsEnabled()).
                Returns(true);
            DefaultAutoMock.Mock<IStrongNameReleaseSign>().
                Setup(x => x.StrongNameSign(It.IsAny<long>(), It.IsAny<IEnumerable<SignInfo>>())).
                Callback(delegate () { Assert.Fail(); });
            StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
            Assert.IsTrue(signer.Sign(SigningType.ReleaseSignAlways, Key, UrtVersion, TestFiles), "Sign did not return true on PrsSign succeeding.");
        }

        [TestMethod]
        public void StrongNameSignDoesNotFilterWhenDeferredSignIsNotEnabled()
        {
            DefaultAutoMock.Mock<IDeferredSign>().
                    Setup(x => x.FilterSignInfos(It.IsAny<IEnumerable<SignInfo>>())).
                    Returns(new List<SignInfo>());
            DefaultAutoMock.Mock<IStrongNameReleaseSign>().
                Setup(x => x.StrongNameSign(It.IsAny<long>(), It.IsAny<IEnumerable<SignInfo>>())).
                Returns(true).
                Verifiable();
            StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
            Assert.IsTrue(signer.Sign(SigningType.ReleaseSignAlways, Key, UrtVersion, TestFiles), "Sign did not return true on PrsSign succeeding.");
        }

        [TestMethod]
        public void StrongNameSignReturnsFalseWhenPrsSignFails()
        {
            DefaultAutoMock.Mock<IStrongNameReleaseSign>().
                    Setup(x => x.StrongNameSign(It.IsAny<long>(), It.IsAny<IEnumerable<SignInfo>>())).
                    Returns(false);
            StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
            Assert.IsFalse(signer.Sign(SigningType.ReleaseSignAlways, Key, UrtVersion, TestFiles), "Sign did not return false on PrsSign failing.");
        }

        [TestMethod]
        public void StrongNameSignReturnsFalseWhenPrsSignButTestSignFails()
        {
            DefaultAutoMock.Mock<IStrongNameTestSign>().
                    Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<IEnumerable<SignInfo>>())).
                    Returns(false);

            // Make sure this was not called
            DefaultAutoMock.Mock<IStrongNameReleaseSign>().
                Setup(x => x.StrongNameSign(It.IsAny<long>(), It.IsAny<IEnumerable<SignInfo>>())).
                Throws(new Exception("Release signing was attempted when it should not"));

            StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
            Assert.IsFalse(signer.Sign(SigningType.ReleaseSignAlways, Key, UrtVersion, TestFiles), "Sign did not return false on PrsSign with TestSign failing.");
        }

        [TestMethod]
        public void StrongNameSignReturnsTrueForNoSigningWhenTestSigningFails()
        {
            DefaultAutoMock.Mock<IStrongNameTestSign>().
                    Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<IEnumerable<SignInfo>>())).
                    Returns(false);
            StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
            Assert.IsTrue(signer.Sign(SigningType.NoSigning, Key, UrtVersion, TestFiles), "Sign did not return true on NoSigning with TestSign failing.");
        }

        [TestMethod]
        public void StrongNameSignReturnsTrueWhenSigningTypeIsReleaseSignBuildConfigured()
        {
            StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
            DefaultAutoMock.Mock<IStrongNameReleaseSign>().
                Setup(x => x.StrongNameSign(It.IsAny<long>(), It.IsAny<IEnumerable<SignInfo>>())).
                Returns(true).
                Verifiable();
            Assert.IsTrue(signer.Sign(SigningType.ReleaseSignBuildConfigured, Key, UrtVersion, TestFiles), "Sign did not return true on PrsSignBuildConfigured when build is configured.");
        }


        [TestMethod]
        public void StrongNameSignReturnsTrueWhenSigningTypeNullPolicyTest()
        {
            DefaultAutoMock.Mock<IPrsIdProvider>().
                    Setup(x => x.GetSigningTypeByPolicy()).
                    Returns(SigningType.TestSignOnly);
            DefaultAutoMock.Mock<IAuthenticodeFlightSign>().
                Setup(x => x.IsEnvironmentFlightSignConfigured()).
                Returns(false);
            DefaultAutoMock.Mock<IAuthenticodeReleaseSign>().
                Setup(x => x.IsEnvironmentReleaseSignConfigured()).
                Returns(false);
            DefaultAutoMock.Mock<IStrongNameReleaseSign>().
                Setup(x => x.StrongNameSign(It.IsAny<long>(), It.IsAny<IEnumerable<SignInfo>>())).
                Throws(new Exception("This was not supposed to be called"));

            StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
            Assert.IsTrue(signer.Sign(null, Key, UrtVersion, TestFiles), "Sign did not return true on PrsSignBuildConfigured when build is configured.");
        }

        [TestMethod]
        public void StrongNameSignReturnsTrueWhenSigningTypeNullPolicyFlightSignAlways()
        {
            DefaultAutoMock.Mock<IPrsIdProvider>().
                    Setup(x => x.GetSigningTypeByPolicy()).
                    Returns(SigningType.FlightSignAlways);
            DefaultAutoMock.Mock<IAuthenticodeFlightSign>().
                Setup(x => x.IsEnvironmentFlightSignConfigured()).
                Returns(true);
            DefaultAutoMock.Mock<IAuthenticodeReleaseSign>().
                Setup(x => x.IsEnvironmentReleaseSignConfigured()).
                Returns(false);
            DefaultAutoMock.Mock<IStrongNameReleaseSign>().
                Setup(x => x.StrongNameSign(It.IsAny<long>(), It.IsAny<IEnumerable<SignInfo>>())).
                Throws(new Exception("This was not supposed to be called"));

            StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
            Assert.IsTrue(signer.Sign(null, Key, UrtVersion, TestFiles), "Sign did not return true on PrsSignBuildConfigured when build is configured.");
        }

        [TestMethod]
        public void StrongNameSignReturnsTrueWhenSigningTypeNullPolicyReleaseSignAlways()
        {
            DefaultAutoMock.Mock<IPrsIdProvider>().
                Setup(x => x.GetSigningTypeByPolicy()).
                Returns(SigningType.ReleaseSignAlways);
            DefaultAutoMock.Mock<IAuthenticodeFlightSign>().
                Setup(x => x.IsEnvironmentFlightSignConfigured()).
                Returns(false);
            DefaultAutoMock.Mock<IAuthenticodeReleaseSign>().
                Setup(x => x.IsEnvironmentReleaseSignConfigured()).
                Returns(true);
            DefaultAutoMock.Mock<IStrongNameReleaseSign>().
                Setup(x => x.StrongNameSign(It.IsAny<long>(), It.IsAny<IEnumerable<SignInfo>>())).
                Returns(true).
                Verifiable("StrongName Release Signing was not performed");

            StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
            Assert.IsTrue(signer.Sign(null, Key, UrtVersion, TestFiles), "Sign did not return true on PrsSignBuildConfigured when build is configured.");
        }

        [TestMethod]
        public void StrongNameSignSkipsSigningAndReturnsTrueWhenKeyNotWindows()
        {
            // These should not be called, and if it is, this should configure Sign to fail.
            DefaultAutoMock.Mock<IStrongNameTestSign>().
                Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<IEnumerable<SignInfo>>())).
                Returns(false);
            DefaultAutoMock.Mock<IStrongNameReleaseSign>().
                Setup(x => x.StrongNameSign(It.IsAny<long>(), It.IsAny<IEnumerable<SignInfo>>())).
                Returns(false);

            StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
            Assert.IsTrue(signer.Sign(SigningType.ReleaseSignBuildConfigured, "test", UrtVersion, TestFiles), "Sign did not return true when key was not windows.");
        }
    }
}
