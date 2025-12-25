// <copyright file="StrongNameSignerTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

/// <summary>
/// Tests for StrongNameSigner implementation.
/// </summary>
[TestClass]
public sealed class StrongNameSignerTests : TestBase
{
    private const int FilesCount = 10; // Random number to ensure threading works.
    private const string Key = "windows";
    private static readonly List<string> TestFiles = [];
    private static string NtTreeTempFolder;
    private static string SdxRootTempFolder;
    private PrsId TestPrsID => new() { Id = "72", Policy = "Preproduction" };
    private static AutoMock DefaultAutoMock;

    /// <summary>
    /// Per test class initialization.
    /// </summary>
    /// <param name="context">Used to store information that is provided to unit tests.</param>
    [ClassInitialize]
    public static void ClassInitialize(TestContext context)
    {
        // Make a temp folders
        NtTreeTempFolder = Path.GetFullPath(Path.Combine(context.TestRunDirectory, TestConstants.NtTreeEnv));
        Directory.CreateDirectory(NtTreeTempFolder);

        SdxRootTempFolder = Path.GetFullPath(Path.Combine(context.TestRunDirectory, TestConstants.SdxRootEnv));
        Directory.CreateDirectory(SdxRootTempFolder);

        // Create temp files for signing.
        for (int i = 0; i <= FilesCount; i++)
        {
            string tempFile = Path.Combine(SdxRootTempFolder, Path.GetRandomFileName());
            File.WriteAllText(tempFile, "StrongNameSignerTests file.");
            TestFiles.Add(tempFile);
        }
    }

    /// <summary>
    /// Per test class cleanup.
    /// </summary>
    [ClassCleanup]
    public static void ClassCleanup()
    {
        if (Directory.Exists(NtTreeTempFolder))
        {
            Directory.Delete(NtTreeTempFolder, true);
        }
        if (Directory.Exists(SdxRootTempFolder))
        {
            Directory.Delete(SdxRootTempFolder, true);
        }
    }

    /// <summary>
    /// Per test method initialization.
    /// </summary>
    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();

        // Point _NTTREE at the test temp folder so that SignInfo creation doesn't fail
        Variables._NTTREE = NtTreeTempFolder;
        Variables.SDXROOT = SdxRootTempFolder;

        DefaultAutoMock = GetDefaultAutoMock();
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void StrongNameSignThrowsWhenKeyPathNull()
    {
        StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
        signer.Sign(SigningType.TestSignOnly, null, TestFiles);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void StrongNameSignThrowsWhenFilesNull()
    {
        StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
        signer.Sign(SigningType.TestSignOnly, Key, null);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void StrongNameSignThrowsWhenFilesEmpty()
    {
        StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
        signer.Sign(SigningType.TestSignOnly, Key, []);
    }

    [TestMethod]
    public void StrongNameSignThrowsWhenFilesNotFound()
    {
        StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
        Assert.IsFalse(signer.Sign(SigningType.TestSignOnly, Key, ["foo"]));
    }

    [TestMethod]
    public void StrongNameSignReturnsTrueWhenTestSignOnlySucceeds()
    {
        // Release sign should not be called, and if it is, this should configure Sign to fail.
        DefaultAutoMock.Mock<IStrongNameReleaseSign>().
            Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<List<SignInfo>>(), It.IsAny<SigningType>())).
            Returns(false);

        StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
        Assert.IsTrue(signer.Sign(SigningType.TestSignOnly, Key, TestFiles), "Sign did not return true on TestSignOnly succeeding.");
    }

    [TestMethod]
    public void StrongNameSignReturnsFalseWhenTestSignOnlyFails()
    {
        DefaultAutoMock.Mock<IStrongNameTestSign>().
                Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<List<SignInfo>>(), It.IsAny<SigningType>())).
                Returns(false);

        StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
        Assert.IsFalse(signer.Sign(SigningType.TestSignOnly, Key, TestFiles), "Sign did not return false on TestSignOnly failing.");
    }

    [TestMethod]
    public void StrongNameSignReturnsTrueWhenPrsSignSucceeds()
    {
        DefaultAutoMock.Mock<IStrongNameReleaseSign>().
                Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<List<SignInfo>>(), It.IsAny<SigningType>())).
                Returns(true).
                Verifiable("StrongNameReleaseSign was not called as expected");
        StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
        Assert.IsTrue(signer.Sign(SigningType.ReleaseSignAlways, Key, TestFiles), "Sign did not return true on PrsSign succeeding.");
    }

    [TestMethod]
    public void StrongNameSignFiltersWhenDeferredSignIsEnabled()
    {
        DefaultAutoMock.Mock<IDeferredSign>().
                Setup(x => x.FilterSignInfos(It.IsAny<List<SignInfo>>())).
                Returns([]);
        DefaultAutoMock.Mock<IDeferredSign>().
            Setup(x => x.IsEnabled()).
            Returns(true);
        DefaultAutoMock.Mock<IStrongNameReleaseSign>().
            Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<List<SignInfo>>(), It.IsAny<SigningType>())).
            Callback(delegate () { Assert.Fail(); });
        StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
        Assert.IsTrue(signer.Sign(SigningType.ReleaseSignAlways, Key, TestFiles), "Sign did not return true on PrsSign succeeding.");
    }

    [TestMethod]
    public void StrongNameSignDoesNotFilterWhenDeferredSignIsNotEnabled()
    {
        DefaultAutoMock.Mock<IDeferredSign>().
                Setup(x => x.FilterSignInfos(It.IsAny<List<SignInfo>>())).
                Returns([]);
        DefaultAutoMock.Mock<IStrongNameReleaseSign>().
            Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<List<SignInfo>>(), It.IsAny<SigningType>())).
            Returns(true).
            Verifiable();
        StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
        Assert.IsTrue(signer.Sign(SigningType.ReleaseSignAlways, Key, TestFiles), "Sign did not return true on PrsSign succeeding.");
    }

    [TestMethod]
    public void StrongNameSignReturnsFalseWhenPrsSignFails()
    {
        DefaultAutoMock.Mock<IStrongNameReleaseSign>().
                Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<List<SignInfo>>(), It.IsAny<SigningType>())).
                Returns(false);
        StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
        Assert.IsFalse(signer.Sign(SigningType.ReleaseSignAlways, Key, TestFiles), "Sign did not return false on PrsSign failing.");
    }

    [TestMethod]
    public void StrongNameSignReturnsFalseWhenPrsSignButTestSignFails()
    {
        DefaultAutoMock.Mock<IStrongNameTestSign>().
                Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<List<SignInfo>>(), It.IsAny<SigningType>())).
                Returns(false);

        // Make sure this was not called
        DefaultAutoMock.Mock<IStrongNameReleaseSign>().
            Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<List<SignInfo>>(), It.IsAny<SigningType>())).
            Throws(new Exception("Release signing was attempted when it should not"));

        StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
        Assert.IsFalse(signer.Sign(SigningType.ReleaseSignAlways, Key, TestFiles), "Sign did not return false on PrsSign with TestSign failing.");
    }

    [TestMethod]
    public void StrongNameSignReturnsTrueForNoSigningWhenTestSigningFails()
    {
        DefaultAutoMock.Mock<IStrongNameTestSign>().
                Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<List<SignInfo>>(), It.IsAny<SigningType>())).
                Returns(false);
        StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
        Assert.IsTrue(signer.Sign(SigningType.NoSigning, Key, TestFiles), "Sign did not return true on NoSigning with TestSign failing.");
    }

    [TestMethod]
    public void StrongNameSignReturnsTrueWhenSigningTypeIsReleaseSignBuildConfigured()
    {
        StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
        DefaultAutoMock.Mock<IStrongNameReleaseSign>().
            Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<List<SignInfo>>(), It.IsAny<SigningType>())).
            Returns(true).
            Verifiable();
#pragma warning disable CS0618 // Type or member is obsolete
        Assert.IsTrue(signer.Sign(SigningType.ReleaseSignBuildConfigured, Key, TestFiles), "Sign did not return true on PrsSignBuildConfigured when build is configured.");
#pragma warning restore CS0618 // Type or member is obsolete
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
            Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<List<SignInfo>>(), It.IsAny<SigningType>())).
            Throws(new Exception("This was not supposed to be called"));

        StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
        Assert.IsTrue(signer.Sign(null, Key, TestFiles), "Sign did not return true on PrsSignBuildConfigured when build is configured.");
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
            Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<List<SignInfo>>(), It.IsAny<SigningType>())).
            Throws(new Exception("This was not supposed to be called"));

        StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
        Assert.IsTrue(signer.Sign(null, Key, TestFiles), "Sign did not return true on PrsSignBuildConfigured when build is configured.");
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
            Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<List<SignInfo>>(), It.IsAny<SigningType>())).
            Returns(true).
            Verifiable("StrongName Release Signing was not performed");

        StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
        Assert.IsTrue(signer.Sign(null, Key, TestFiles), "Sign did not return true on PrsSignBuildConfigured when build is configured.");
    }

    [TestMethod]
    public void StrongNameSignSkipsSigningAndReturnsTrueWhenKeyNotWindows()
    {
        // These should not be called, and if it is, this should configure Sign to fail.
        DefaultAutoMock.Mock<IStrongNameTestSign>().
            Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<List<SignInfo>>(), It.IsAny<SigningType>())).
            Returns(false);
        DefaultAutoMock.Mock<IStrongNameReleaseSign>().
            Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<List<SignInfo>>(), It.IsAny<SigningType>())).
            Returns(false);

        StrongNameSigner signer = DefaultAutoMock.Create<StrongNameSigner>();
        Assert.IsTrue(signer.Sign(SigningType.ReleaseSignAlways, "test", TestFiles), "Sign did not return true when key was not windows.");
    }

    private AutoMock GetDefaultAutoMock()
    {
        AutoMock mock = AutoMock.GetLoose();
        mock.Mock<IStrongNameTestSign>().
                Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<List<SignInfo>>(), It.IsAny<SigningType>())).
                Returns(true);
        mock.Mock<IStrongNameReleaseSign>().
                Setup(x => x.StrongNameSign(It.IsAny<string>(), It.IsAny<List<SignInfo>>(), It.IsAny<SigningType>() )).
                Returns(true);
        mock.Mock<IPrsIdProvider>().
                Setup(x => x.GetStrongNamePrsId(It.IsAny<SigningType>())).
                Returns(TestPrsID);
        mock.Mock<ISignInfoFactory>().
                Setup(x => x.CreateStrongNameSignInfo(It.IsAny<string>(), It.IsAny<SigningType>())).
                Returns((string y, SigningType st) => new SignInfo(y) { SigningType = st });
        return mock;
    }
}