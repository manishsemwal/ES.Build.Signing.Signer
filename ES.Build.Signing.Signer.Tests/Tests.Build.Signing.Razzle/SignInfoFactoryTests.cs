// <copyright file="SignInfoFactoryTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using Moq;
using FileInfo = LongFileInfo;

[TestClass()]
[DeploymentItem("TestData\\TestEkuValues.xml")]
public class SignInfoFactoryTests : TestBase
{
    private static string TestFileName;
    private const string TestEkuValuesFileName = "TestEkuValues.xml";

    private static string TestSignInfoFileName;
    private const string TestEkuValuesSignInfoFileName = "TestEkuValues.xml.signinfo";
    private const string TestRelativeFileName = @"mockeddir1\mockeddir2\Windows.dll";
    private static string NtTreeTempFolder;
    private static string SdxRootTempFolder;

    /// <summary>
    /// Returns mocked path.
    /// </summary>
    private static IRelativePathProvider MockedPathProvider;

    #region Init & Cleanup

    [ClassInitialize]
    public static void ClassInitialize(TestContext context)
    {
        NtTreeTempFolder = Path.GetFullPath(Path.Combine(context.TestRunDirectory, TestConstantsRazzle.NtTreeEnv));
        Directory.CreateDirectory(NtTreeTempFolder);

        SdxRootTempFolder = Path.GetFullPath(Path.Combine(context.TestRunDirectory, TestConstantsRazzle.SdxRootEnv));
        Directory.CreateDirectory(SdxRootTempFolder);

        TestFileName = Path.Combine(NtTreeTempFolder, TestEkuValuesFileName);
        File.Copy(TestEkuValuesFileName, TestFileName, true);

        TestSignInfoFileName = Path.Combine(NtTreeTempFolder, TestEkuValuesSignInfoFileName);
        File.Copy(TestEkuValuesSignInfoFileName, TestSignInfoFileName, true);

        using AutoMock mock = DefaultAutoMock();
        MockedPathProvider = mock.Create<IRelativePathProvider>();
    }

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

    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();

        Variables._BuildArch = "x86";
        Variables.SignInfoRelativePublishPath = Path.Combine("evidence", "signinfo");
        Variables.SignInfoHashEnabled = false;

        // Point _NTTREE at the test temp folder so that SignInfo creation doesn't fail
        Variables._NTTREE = NtTreeTempFolder;
        Variables.SDXROOT = SdxRootTempFolder;

        List<string?> signInfoPublishRoots = [Variables._NTTREE_BAK, Variables._NTTREE];
        Variables.SignInfoPublishRoots = signInfoPublishRoots
            .Where(r => r is not null)
            .ToArray();

        Variables.MakeDirRelativeToBaseDir = "mockeddir1\\mockeddir2";
    }

    #endregion

    /// <summary>
    /// When filename is null Then CreateSignInfo should throw ArgumentNullException
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void CreateSignInfoTest_NullSignedFilePath()
    {
        // Arrange
        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        // Act
        _ = signInfoFactory.CreateSignInfo(fileName: null, "13265565", "codeauth", "AuthenticodeSign", SigningType.TestSignOnly);
    }

    /// <summary>
    /// Given basic information When SignInfo creation called for StrongName signing Then the sign info should be created for strong name with given information.
    /// </summary>
    [TestMethod]
    public void CreateSignInfoTest_StrongNameSignInfo()
    {
        // Arrange
        var signInfoFilePathExpected = Path.Combine(NtTreeTempFolder, Variables.SignInfoRelativePublishPath, @"mockeddir1_mockeddir2-Windows.dll.strongname.signinfo");

        SignInfo signInfoExpected = new(@"D:\os\src\mockeddir1\mockeddir2\Windows.dll")
        {
            SigningCommand = "strongname",
            SigningScenario = "strongname",
            SignInfoFilePath = signInfoFilePathExpected,
            SigningType = SigningType.ReleaseSignAlways,
        };

        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        //Act
        SignInfo signInfoActual = signInfoFactory.CreateStrongNameSignInfo(signInfoExpected.FileName, SigningType.ReleaseSignAlways);

        //Assert
        Assert.IsTrue(signInfoExpected.Equals(signInfoActual));
    }

    /// <summary>
    /// For CreateStrongNameSignInfo binaryid, binaryidHash codeauth, should be null
    /// </summary>
    [TestMethod]
    public void CreateSignInfoTest_StrongNameSignInfo_BinaryIdHashCodeAuthNull()
    {
        // Arrange
        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        //Act
        SignInfo signInfoActual = signInfoFactory.CreateStrongNameSignInfo(TestFileName, SigningType.TestSignOnly);

        //Assert
        Assert.IsNull(signInfoActual.BinaryId);
        Assert.IsNull(signInfoActual.BinaryHash);
        Assert.IsNull(signInfoActual.CodeAuthorization);
    }

    /// <summary>
    /// Given binaryId and codeAuth When SignInfo creation called for authenticode signing Then the sign info should be created for authenticode with given information.
    /// </summary>
    [TestMethod]
    public void CreateSignInfoTest_WithBinaryIdOverrideAndCodeAuth()
    {
        // Arrange
        var signInfoFilePathExpected = Path.Combine(NtTreeTempFolder, Variables.SignInfoRelativePublishPath, @"mockeddir1_mockeddir2-Windows.dll.authenticode.signinfo");

        SignInfo signInfoExpected = new(@"D:\os\src\mockeddir1\mockeddir2\Windows.dll")
        {
            BinaryId = "13265565",
            CodeAuthorization = "codeauth",
            SigningCommand = "authenticode",
            SigningScenario = "AuthenticodeSign",
            SigningType = SigningType.TestSignOnly,
            SignInfoFilePath = signInfoFilePathExpected
        };

        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        //Act
        SignInfo signInfoActual = signInfoFactory.CreateSignInfo(signInfoExpected.FileName,
                                                                   "13265565",
                                                                   "codeauth",
                                                                   "AuthenticodeSign",
                                                                   SigningType.TestSignOnly);

        //Assert
        Assert.IsTrue(signInfoExpected.Equals(signInfoActual));
    }

    /// <summary>
    /// Given file extension as .txt Then the sign info should be created with proper info.
    /// </summary>
    [TestMethod]
    public void CreateSignInfoTest_ForTxtFiles()
    {
        // Arrange
        var signInfoFilePathExpected = Path.Combine(NtTreeTempFolder, Variables.SignInfoRelativePublishPath, @"mockeddir1_mockeddir2-TestFile.txt.authenticode.signinfo");
        SignInfo signInfoExpected = new(@"D:\os\src\mockeddir1\mockeddir2\TestFile.txt")
        {
            BinaryId = "13265565",
            CodeAuthorization = "codeauth",
            SigningCommand = "authenticode",
            SigningScenario = "AuthenticodeSign",
            SigningType = SigningType.TestSignOnly,
            SignInfoFilePath = signInfoFilePathExpected
        };
        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        SignInfo signInfoActual = signInfoFactory.CreateSignInfo(signInfoExpected.FileName,
                                                                    "13265565",
                                                                    "codeauth",
                                                                    "AuthenticodeSign",
                                                                    SigningType.TestSignOnly);

        //Assert
        Assert.IsTrue(signInfoExpected.Equals(signInfoActual));
    }

    /// <summary>
    /// Basic test to ensure that the sign info file is generated
    /// Given SignInfo list When WriteUniqueSignInfos is called Then the list should be serialized to the file system
    /// </summary>
    [TestMethod]
    public void WriteUniqueSignInfosTest()
    {
        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        //generate sign info enumerable sample
        List<SignInfo> signInfos =
        [
            new(@"D:\os\src\mockeddir1\mockeddir2\Windows.dll"){SignInfoFilePath=Path.Combine(NtTreeTempFolder,"Windows.dll.signinfo")},
            new(@"D:\os\src\mockeddir1\mockeddir2\Office.dll"){SignInfoFilePath=Path.Combine(NtTreeTempFolder,"Office.dll.signinfo")},
            new(@"D:\os\src\mockeddir1\mockeddir2\TestFile.txt"){SignInfoFilePath=Path.Combine(NtTreeTempFolder,"TestFile.txt.signinfo")}
        ];

        //Act
        signInfoFactory.WriteUniqueSignInfos(signInfos);

        // Assert
        foreach (SignInfo signInfo in signInfos)
        {
            Assert.IsTrue(File.Exists(signInfo.SignInfoFilePath));
            File.Delete(signInfo.SignInfoFilePath);
        }
    }

    /// <summary>
    /// Given SignInfo object When hash is enabled Then serialized .signinfo file should contain hash info
    /// </summary>
    [TestMethod]
    public void WriteUniqueSignInfosTest_HashEnabled()
    {
        // Arrange
        Variables.SignInfoHashEnabled = true;
        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        List<SignInfo> signInfos =
        [
            new(TestFileName){SignInfoFilePath=Path.Combine(NtTreeTempFolder,"TestFileWithHash.signinfo")},
        ];

        //string expectedFileHash = @"X/yz6AQsR0yY24PVqj1OCuWxQRjB5eDH1pg/9DIWGLs=";

        //Act
        signInfoFactory.WriteUniqueSignInfos(signInfos);

        // Assert
        SignInfo signInfoActual = SignInfo.Deserialize(new FileInfo(signInfos[0].SignInfoFilePath));
        Assert.IsTrue(signInfoActual.Hash.Count == 1);
        //Assert.IsTrue(signInfoActual.Hash[0].Equals(expectedFileHash));
    }

    /// <summary>
    /// Given signed file path and publish path set When SignInfo object created Then .signinfo file path should be under <SignInfoPublishRoot>\evidence
    /// SignInfoPublishRoot is absolute path ex D:\os\bin.
    /// SignInfoRelativePublishPath is directory name. Default is set to "evidence"
    /// .signinfo file will be under Ex D:\os\bin\evidence\. Full path will look like D:\os\bin\evidence\*.signinfo
    /// </summary>
    [TestMethod]
    public void CreateSignInfoTest_SignInfoFileParentDir()
    {
        // Arrange
        var expectedSignInfoFileParentDir = Path.Combine(NtTreeTempFolder, Variables.SignInfoRelativePublishPath);
        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        // Act
        SignInfo actualSignInfoStrongName = signInfoFactory.CreateStrongNameSignInfo(TestRelativeFileName, SigningType.TestSignOnly);
        SignInfo actualSignInfoAuthenticode = signInfoFactory.CreateSignInfo(TestRelativeFileName, "13265565", "codeauth", "AuthenticodeSign", SigningType.TestSignOnly);

        // Assert
        Assert.AreEqual(expectedSignInfoFileParentDir, Path.GetDirectoryName(actualSignInfoStrongName.SignInfoFilePath), true);
        Assert.AreEqual(expectedSignInfoFileParentDir, Path.GetDirectoryName(actualSignInfoAuthenticode.SignInfoFilePath), true);
    }

    //Test SignInfo instances equality with different BinaryId values.
    [TestMethod]
    public void CreateSignInfoTest_SignInfoEquality()
    {
        // Arrange

        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        // Act
        List<SignInfo> signInfos =
        [
            signInfoFactory.CreateSignInfo(TestRelativeFileName, "2222", "codeauth", "AuthenticodeSign", SigningType.TestSignOnly),
            signInfoFactory.CreateSignInfo(TestRelativeFileName, "3333", "codeauth", "AuthenticodeSign", SigningType.TestSignOnly)
        ];

        // Assert
        IEnumerable<SignInfo> distinctSignInfos = signInfos.Distinct();
        Assert.AreEqual(2, distinctSignInfos.Count());
    }

    /// <summary>
    /// Given absolute signed file path Then SignInfo created with below filename format
    /// <makedir>-<relativePathToRootPrefixHash>-<signedfilename><dot><signcommand><dot>signinfo
    /// </summary>
    [TestMethod]
    public void CreateSignInfoTest_SignInfoFileNameFormat()
    {
        // Arrange
        Variables.MakeDirRelativeToBaseDir = @"mockeddir1\mockeddir2\mockeddir3";
        var relativeFileName = @"mockeddir1\mockeddir2\Windows.dll";

        string relativeBuildDirHash = Library.Utilities.ComputeSha256HashHex(@"mockeddir1\mockeddir2").Substring(0, 7).ToLowerInvariant();
        var expectedSignInfoFileNameStrongName = $"mockeddir1_mockeddir2_mockeddir3-{relativeBuildDirHash}-windows.dll.strongname.signinfo";
        var expectedSignInfoFileNameAuthenticode = $"mockeddir1_mockeddir2_mockeddir3-{relativeBuildDirHash}-windows.dll.authenticode.signinfo";
        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        // Act
        SignInfo actualSignInfoStrongName = signInfoFactory.CreateStrongNameSignInfo(relativeFileName, SigningType.TestSignOnly);
        SignInfo actualSignInfoAuthenticode = signInfoFactory.CreateSignInfo(relativeFileName, "13265565", "codeauth", "AuthenticodeSign", SigningType.TestSignOnly);

        // Assert
        Assert.AreEqual(expectedSignInfoFileNameStrongName, Path.GetFileName(actualSignInfoStrongName.SignInfoFilePath), true);
        Assert.AreEqual(expectedSignInfoFileNameAuthenticode, Path.GetFileName(actualSignInfoAuthenticode.SignInfoFilePath), true);
    }

    [TestMethod]
    public void TestSignInfoFileNameFormat_With_MakeDir_And_SubDirUnderRootPrefix()
    {
        // Arrange
        Variables.MakeDirRelativeToBaseDir = null;
        Variables.MakeDir = @$"{Variables.SDXROOT}\mergedcomponents";
        var signedFilePath = @$"{Variables._NTTREE}\dir1\Windows.dll";
        string relativePathUnderRootPrefixHash = Library.Utilities.ComputeSha256HashHex("dir1").Substring(0, 7).ToLowerInvariant();
        var expectedSignInfoFileNameStrongName = $"mergedcomponents-{relativePathUnderRootPrefixHash}-windows.dll.strongname.signinfo";
        var expectedSignInfoFileNameAuthenticode = $"mergedcomponents-{relativePathUnderRootPrefixHash}-windows.dll.authenticode.signinfo";
        SignInfoFactory signInfoFactory = new(new RelativePathProvider([Variables._NTTREE!], []));

        // Act
        SignInfo actualSignInfoStrongName = signInfoFactory.CreateStrongNameSignInfo(signedFilePath, SigningType.TestSignOnly);
        SignInfo actualSignInfoAuthenticode = signInfoFactory.CreateSignInfo(signedFilePath, "13265565", "codeauth", "AuthenticodeSign", SigningType.TestSignOnly);

        // Assert
        Assert.AreEqual(expectedSignInfoFileNameStrongName, Path.GetFileName(actualSignInfoStrongName.SignInfoFilePath), true);
        Assert.AreEqual(expectedSignInfoFileNameAuthenticode, Path.GetFileName(actualSignInfoAuthenticode.SignInfoFilePath), true);
    }

    [TestMethod]
    public void TestSignInfoFileNameFormat_With_IncorrectMakeDir_And_SubDirUnderRootPrefix()
    {
        // Arrange
        Variables.MakeDirRelativeToBaseDir = null;

        // MakeDir value doesn't fall under os src.
        Variables.MakeDir = @$"d:\wd\mergedcomponents";
        var signedFilePath = @$"{Variables._NTTREE}\dir1\dir2\Windows.dll";
        var expectedSignInfoFileNameStrongName = "dir1_dir2-windows.dll.strongname.signinfo";
        var expectedSignInfoFileNameAuthenticode = "dir1_dir2-windows.dll.authenticode.signinfo";
        SignInfoFactory signInfoFactory = new(new RelativePathProvider([Variables._NTTREE!], []));

        // Act
        SignInfo actualSignInfoStrongName = signInfoFactory.CreateStrongNameSignInfo(signedFilePath, SigningType.TestSignOnly);
        SignInfo actualSignInfoAuthenticode = signInfoFactory.CreateSignInfo(signedFilePath, "13265565", "codeauth", "AuthenticodeSign", SigningType.TestSignOnly);

        // Assert
        Assert.AreEqual(expectedSignInfoFileNameStrongName, Path.GetFileName(actualSignInfoStrongName.SignInfoFilePath), true);
        Assert.AreEqual(expectedSignInfoFileNameAuthenticode, Path.GetFileName(actualSignInfoAuthenticode.SignInfoFilePath), true);
    }

    [TestMethod]
    public void TestSignInfoFileNameFormat_With_NoMakeDir_And_With_RootPrefix()
    {
        // Arrange
        Variables.MakeDirRelativeToBaseDir = null;
        Variables.MakeDir = null;
        var signedFilePath = @$"{Variables._NTTREE}\Windows.dll";
        var expectedSignInfoFileNameStrongName = "windows.dll.strongname.signinfo";
        var expectedSignInfoFileNameAuthenticode = "windows.dll.authenticode.signinfo";
        SignInfoFactory signInfoFactory = new(new RelativePathProvider([Variables._NTTREE!], []));

        // Act
        SignInfo actualSignInfoStrongName = signInfoFactory.CreateStrongNameSignInfo(signedFilePath, SigningType.TestSignOnly);
        SignInfo actualSignInfoAuthenticode = signInfoFactory.CreateSignInfo(signedFilePath, "13265565", "codeauth", "AuthenticodeSign", SigningType.TestSignOnly);

        // Assert
        Assert.AreEqual(expectedSignInfoFileNameStrongName, Path.GetFileName(actualSignInfoStrongName.SignInfoFilePath), true);
        Assert.AreEqual(expectedSignInfoFileNameAuthenticode, Path.GetFileName(actualSignInfoAuthenticode.SignInfoFilePath), true);
    }

    [TestMethod]
    public void TestSignInfoFileNameFormat_With_NoMakeDir_And_InvalidRootPrefix()
    {
        // Arrange
        Variables.MakeDirRelativeToBaseDir = null;
        Variables.MakeDir = null;

        // The file path doesn't fall under any of the root prefixes like d:\os\bin\amd64fre.
        var signedFilePath = @"d:\os\test\Windows.dll";
        var expectedSignInfoFileNameStrongName = "d_os_test-windows.dll.strongname.signinfo";
        var expectedSignInfoFileNameAuthenticode = "d_os_test-windows.dll.authenticode.signinfo";
        SignInfoFactory signInfoFactory = new(new RelativePathProvider([Variables._NTTREE!], []));

        // Act
        SignInfo actualSignInfoStrongName = signInfoFactory.CreateStrongNameSignInfo(signedFilePath, SigningType.TestSignOnly);
        SignInfo actualSignInfoAuthenticode = signInfoFactory.CreateSignInfo(signedFilePath, "13265565", "codeauth", "AuthenticodeSign", SigningType.TestSignOnly);

        // Assert
        Assert.AreEqual(expectedSignInfoFileNameStrongName, Path.GetFileName(actualSignInfoStrongName.SignInfoFilePath), true);
        Assert.AreEqual(expectedSignInfoFileNameAuthenticode, Path.GetFileName(actualSignInfoAuthenticode.SignInfoFilePath), true);
    }

    [TestMethod]
    public void TestSignInfoFileNameFormat_With_MakeDir_And_NoSubDirUnderRootPrefix()
    {
        // Arrange
        Variables.MakeDirRelativeToBaseDir = null;
        Variables.MakeDir = @$"{Variables.SDXROOT}\mergedcomponents";
        var relativeFileName = @$"{Variables._NTTREE}\Windows.dll";
        var expectedSignInfoFileNameStrongName = "mergedcomponents-windows.dll.strongname.signinfo";
        var expectedSignInfoFileNameAuthenticode = "mergedcomponents-windows.dll.authenticode.signinfo";
        SignInfoFactory signInfoFactory = new(new RelativePathProvider([Variables._NTTREE!], []));

        // Act
        SignInfo actualSignInfoStrongName = signInfoFactory.CreateStrongNameSignInfo(relativeFileName, SigningType.TestSignOnly);
        SignInfo actualSignInfoAuthenticode = signInfoFactory.CreateSignInfo(relativeFileName, "13265565", "codeauth", "AuthenticodeSign", SigningType.TestSignOnly);

        // Assert
        Assert.AreEqual(expectedSignInfoFileNameStrongName, Path.GetFileName(actualSignInfoStrongName.SignInfoFilePath), true);
        Assert.AreEqual(expectedSignInfoFileNameAuthenticode, Path.GetFileName(actualSignInfoAuthenticode.SignInfoFilePath), true);
    }

    /// <summary>
    /// BUG 50164161
    /// Given absolute signed file path (not in proper root subfolder) When MakeDirRelativeToBaseDir=null Then SignInfo.SignInfoFilePath follows below filepath format
    ///
    /// Ex signed filepath: C:\mockeddir1\mockeddir2\Windows.dll and publish dir is say D:\os.1\bin\amd64fre\evidence\signinfo and MakeDirRelativeToBaseDir=null Then
    ///
    /// filepath format:
    /// <publishdir>\<signinfofilename>
    /// Ex: D:\temp\evidence\c_mockeddir1_mockeddir2-Windows.dll.strongname.signinfo
    /// </summary>
    [TestMethod]
    public void CreateSignInfoTest_SignInfoFilepathPublishDirTest()
    {
        // Arrange
        Variables.MakeDirRelativeToBaseDir = null;
        var signInfoPublishPath = Path.Combine(Variables.SignInfoPublishRoots.Last(), Variables.SignInfoRelativePublishPath);

        var absoluteFilePath = @"C:\mockeddir1\mockeddir2\mockeddir3\Windows.dll";
        var expectedSignInfoFilePathStrongName = Path.Combine(signInfoPublishPath, "c_mockeddir1_mockeddir2_mockeddir3-Windows.dll.strongname.signinfo");
        var expectedSignInfoFilePathAuthenticode = Path.Combine(signInfoPublishPath, "c_mockeddir1_mockeddir2_mockeddir3-Windows.dll.authenticode.signinfo");

        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        // Act
        SignInfo actualSignInfoStrongName = signInfoFactory.CreateStrongNameSignInfo(absoluteFilePath, SigningType.TestSignOnly);
        SignInfo actualSignInfoAuthenticode = signInfoFactory.CreateSignInfo(absoluteFilePath, "13265565", "codeauth", "AuthenticodeSign", SigningType.TestSignOnly);

        // Assert
        Assert.AreEqual(expectedSignInfoFilePathStrongName, actualSignInfoStrongName.SignInfoFilePath, true);
        Assert.AreEqual(expectedSignInfoFilePathAuthenticode, actualSignInfoAuthenticode.SignInfoFilePath, true);
    }

    /// <summary>
    /// Given long relative path Then SignInfoFileName should be created using the sha256 hash of the relative path.
    /// When length of final computed signinfofilename using format1 exceeds 255 chars then format2 to be used.
    /// // TODO Update comments
    /// format1: <makedir>-<relativePathToRootPrefixHash>-<signedfilename><dot><signcommand><dot>signinfo
    /// format2: <Hash(makedir + relativePathToRootPrefixHash)><hypthen><signedfilename><dot><signcommand><dot>signinfo
    /// </summary>
    [TestMethod]
    public void CreateSignInfoTest_FilePathMoreThanMaxPath()
    {
        // Arrange
        Variables.MakeDirRelativeToBaseDir = @"UUP\DeltaForge\Desktop\Build\Neutral\DELTAFORGE_DESKTOP_NEUTRAL_BUILD\26031.1000.rs_es_signing.240115-2220\Forward\Diffs";
        Variables.SignInfoHashEnabled = true; // set back to default

        var relativeFileName = @"UUP\DeltaForge\Desktop\Build\Neutral\DELTAFORGE_DESKTOP_NEUTRAL_BUILD\26031.1000.rs_es_signing.240115-2220\Forward\Diffs\Microsoft-Windows-HyperV-OptionalFeature-VirtualMachinePlatform-Client-Disabled-FOD-Package~31bf3856ad364e35~amd64~~.psf";
        var expectedSignInfoFileNameStrongName = "bf6284c7dde7cd12f361fd02ca24ff3b1986bfbddebea4a7992eff57ca1a5e55-microsoft-windows-hyperv-optionalfeature-virtualmachineplatform-client-disabled-fod-package~31bf3856ad364e35~amd64~~.psf.strongname.signinfo";
        var expectedSignInfoFileNameAuthenticode = "bf6284c7dde7cd12f361fd02ca24ff3b1986bfbddebea4a7992eff57ca1a5e55-microsoft-windows-hyperv-optionalfeature-virtualmachineplatform-client-disabled-fod-package~31bf3856ad364e35~amd64~~.psf.authenticode.signinfo";
        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        // Act        
        SignInfo actualSignInfoStrongName = signInfoFactory.CreateStrongNameSignInfo(relativeFileName, SigningType.ReleaseSignAlways);
        SignInfo actualSignInfoAuthenticode = signInfoFactory.CreateSignInfo(relativeFileName, "13265565", "codeauth", "AuthenticodeSign", SigningType.ReleaseSignAlways);

        // Assert
        Assert.AreEqual(expectedSignInfoFileNameStrongName, Path.GetFileName(actualSignInfoStrongName.SignInfoFilePath), true);
        Assert.AreEqual(expectedSignInfoFileNameAuthenticode, Path.GetFileName(actualSignInfoAuthenticode.SignInfoFilePath), true);
    }

    [DataRow(SigningType.ReleaseSignAlways, true, true)]
    [DataRow(SigningType.ReleaseSignAlways, false, false)]
    [DataRow(SigningType.FlightSignAlways, true, false)]
    [DataRow(SigningType.FlightSignAlways, false, false)]
    [DataRow(SigningType.TestSignOnly, true, false)]
    [DataRow(SigningType.TestSignOnly, false, false)]
    [DeploymentItem("TestData\\TestEkuValues.xml")]
    [TestMethod]
    public void CreateSignInfoTest_SetsHash_Correctly(SigningType signingType, bool singInfoHashEnabled, bool isSet)
    {
        // Arrange
        Variables.SignInfoHashEnabled = singInfoHashEnabled;

        string fileName = @"TestEkuValues.xml";
        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        // Act        
        SignInfo actualSignInfoStrongName = signInfoFactory.CreateStrongNameSignInfo(fileName, signingType);
        SignInfo actualSignInfoAuthenticode = signInfoFactory.CreateSignInfo(fileName, "13265565", "codeauth", "AuthenticodeSign", signingType);

        // Assert
        Assert.AreEqual(isSet, actualSignInfoStrongName.BinaryHash is not null);
        Assert.AreEqual(isSet, actualSignInfoAuthenticode.BinaryHash is not null);
    }

    [TestMethod]
    public void CreateSignInfoTest_SetsHash_HandlesLargeFiles()
    {
        // Arrange
        Variables.SignInfoHashEnabled = true;
        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        string fileName = "VeryLargeFile.bin";
        try
        {
            long size = 0;
            int page = 1024 * 1024;
            byte[] buffer = new byte[page];
            for (int i = 0; i < page; ++i)
            {
                buffer[i] = (byte)(i % 256); // populate buffer with trash
            }
            using (FileStream stream = new(fileName, FileMode.OpenOrCreate))
            {
                // write to the file until it is big enough to trip internal logic
                while (size <= Array.MaxLength)
                {
                    stream.Write(buffer, 0, buffer.Length);
                    size += page;
                }
            }

            // Act        
            SignInfo actualSignInfoStrongName = signInfoFactory.CreateStrongNameSignInfo(fileName, SigningType.ReleaseSignAlways);
            SignInfo actualSignInfoAuthenticode = signInfoFactory.CreateSignInfo(fileName, "13265565", "codeauth", "AuthenticodeSign", SigningType.ReleaseSignAlways);

            // Assert
            Assert.IsNotNull(actualSignInfoStrongName.BinaryHash is not null);
            Assert.IsNotNull(actualSignInfoAuthenticode.BinaryHash is not null);
        }
        finally
        {
            if (File.Exists(fileName))
            {
                File.Delete(fileName);
            }
        }
    }

    /// <summary>
    /// Given just signed file name Then SignInfo created with below filename format
    /// <signedfilename><dot><signcommand><dot>signinfo
    /// Ex: Windows.dll.strongname.signinfo
    /// </summary>
    [TestMethod]
    public void CreateSignInfoTest_PathHavingOnlyFileName()
    {
        // Arrange
        Variables.MakeDirRelativeToBaseDir = string.Empty;

        var relativeFileName = @"Windows.dll";
        var expectedSignInfoFileNameStrongName = @"Windows.dll.strongname.signinfo";
        var expectedSignInfoFileNameAuthenticode = @"Windows.dll.authenticode.signinfo";
        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        // Act
        SignInfo actualSignInfoStrongName = signInfoFactory.CreateStrongNameSignInfo(relativeFileName, SigningType.TestSignOnly);
        SignInfo actualSignInfoAuthenticode = signInfoFactory.CreateSignInfo(relativeFileName, "13265565", "codeauth", "AuthenticodeSign", SigningType.TestSignOnly);


        // Assert
        Assert.AreEqual(expectedSignInfoFileNameStrongName, Path.GetFileName(actualSignInfoStrongName.SignInfoFilePath), true);
        Assert.AreEqual(expectedSignInfoFileNameAuthenticode, Path.GetFileName(actualSignInfoAuthenticode.SignInfoFilePath), true);
    }

    /// <summary>
    /// Given MakeDirRelativeToBaseDir is set Then signinfo file name uses it
    /// </summary>
    [TestMethod]
    public void CreateSignInfoTest_UseMakeDirRelativeToBaseDir()
    {
        // Arrange
        Variables.MakeDirRelativeToBaseDir = "mockeddir1\\mockeddir2\\mockeddir3";
        var fileName = @"Windows.dll";
        var expectedSignInfoFileNameStrongName = @"mockeddir1_mockeddir2_mockeddir3-Windows.dll.strongname.signinfo";
        var expectedSignInfoFileNameAuthenticode = @"mockeddir1_mockeddir2_mockeddir3-Windows.dll.authenticode.signinfo";
        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        // Act
        SignInfo actualSignInfoStrongName = signInfoFactory.CreateStrongNameSignInfo(fileName, SigningType.TestSignOnly);
        SignInfo actualSignInfoAuthenticode = signInfoFactory.CreateSignInfo(fileName, "13265565", "codeauth", "AuthenticodeSign", SigningType.TestSignOnly);

        // Assert
        Assert.AreEqual(expectedSignInfoFileNameStrongName, Path.GetFileName(actualSignInfoStrongName.SignInfoFilePath), true);
        Assert.AreEqual(expectedSignInfoFileNameAuthenticode, Path.GetFileName(actualSignInfoAuthenticode.SignInfoFilePath), true);
    }

    /// <summary>
    /// Given MakeDirRelativeToBaseDir is not set Then RelativePathProvider is used to get the base dir and generate signinfo file name.
    /// </summary>
    [TestMethod]
    public void CreateSignInfoTest_FallbackToRelativePathProvider()
    {
        // Arrange
        Variables.MakeDirRelativeToBaseDir = null;
        var fileName = @"mockeddir1\mockeddir2\mockeddir3\Windows.dll";
        var expectedSignInfoFileNameStrongName = @"mockeddir1_mockeddir2_mockeddir3-Windows.dll.strongname.signinfo";
        var expectedSignInfoFileNameAuthenticode = @"mockeddir1_mockeddir2_mockeddir3-Windows.dll.authenticode.signinfo";
        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        // Act
        SignInfo actualSignInfoStrongName = signInfoFactory.CreateStrongNameSignInfo(fileName, SigningType.TestSignOnly);
        SignInfo actualSignInfoAuthenticode = signInfoFactory.CreateSignInfo(fileName, "13265565", "codeauth", "AuthenticodeSign", SigningType.TestSignOnly);

        // Assert
        Assert.AreEqual(expectedSignInfoFileNameStrongName, Path.GetFileName(actualSignInfoStrongName.SignInfoFilePath), true);
        Assert.AreEqual(expectedSignInfoFileNameAuthenticode, Path.GetFileName(actualSignInfoAuthenticode.SignInfoFilePath), true);
    }

    /// <summary>
    /// Signinfo file name should be created with lowercase.
    /// </summary>
    [TestMethod]
    public void CreateSignInfoTest_SignFileInfoFileNameIsLowercase()
    {
        // Arrange
        Variables.MakeDirRelativeToBaseDir = @"Mockeddir1\Mockeddir2\Mockeddir3\";
        var fileName = @"Windows.dll";
        var expectedSignInfoFileNameStrongName = @"mockeddir1_mockeddir2_mockeddir3-windows.dll.strongname.signinfo";
        var expectedSignInfoFileNameAuthenticode = @"mockeddir1_mockeddir2_mockeddir3-windows.dll.authenticode.signinfo";
        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        // Act
        SignInfo actualSignInfoStrongName = signInfoFactory.CreateStrongNameSignInfo(fileName, SigningType.TestSignOnly);
        SignInfo actualSignInfoAuthenticode = signInfoFactory.CreateSignInfo(fileName, "13265565", "codeauth", "AuthenticodeSign", SigningType.TestSignOnly);

        // Assert
        Assert.AreEqual(expectedSignInfoFileNameStrongName, Path.GetFileName(actualSignInfoStrongName.SignInfoFilePath), false);
        Assert.AreEqual(expectedSignInfoFileNameAuthenticode, Path.GetFileName(actualSignInfoAuthenticode.SignInfoFilePath), false);
    }

    /// <summary>
    /// Given non-official build and binaryId is null/empty When SignInfo is created Then binaryId should be set to "DebugFileId"
    /// </summary>
    [TestMethod]
    public void CreateSignInfoTest_BinaryIdOnNonOfficialBuild()
    {
        // Arrange
        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        // Act
        SignInfo signInfo = signInfoFactory.CreateSignInfo(TestFileName, null, "codeauth", "AuthenticodeSign", SigningType.TestSignOnly);

        // Assert
        Assert.AreEqual(signInfo.BinaryId, "DebugFileId");
    }

    [TestMethod]
    public void CreateSignInfoTest_BinaryIdOnOfficialBuild()
    {
        // Arrange
        Variables.OfficialBuildMachine = "1";
        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        // Act
        SignInfo signInfo = signInfoFactory.CreateSignInfo(TestRelativeFileName, null, "codeauth", "AuthenticodeSign", SigningType.TestSignOnly);

        // Assert
        VerifyBinaryId(TestRelativeFileName, signInfo.BinaryId);
    }

    [TestMethod]
    public void CreateSignInfoTest_NormalizesBinaryIdForFile()
    {
        // Arrange
        Variables.BuildingInDatt = "1";
        string someStringWithCase = @"Some\stRinG\THAT\has\case";

        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        // Act
        SignInfo signInfo = signInfoFactory.CreateSignInfo(someStringWithCase, null, "codeauth", "AuthenticodeSign", SigningType.TestSignOnly);

        // Assert
        VerifyBinaryId(someStringWithCase, signInfo.BinaryId);
    }

    [TestMethod]
    public void CreateSignInfoTest_BinaryIdOnBuildXLBuild()
    {
        // Arrange
        Variables.BuildingInDatt = "1";
        SignInfoFactory signInfoFactory = new(MockedPathProvider);

        // Act
        SignInfo signInfo = signInfoFactory.CreateSignInfo(TestRelativeFileName, null, "codeauth", "AuthenticodeSign", SigningType.TestSignOnly);

        // Assert
        VerifyBinaryId(TestRelativeFileName, signInfo.BinaryId);
    }

    /// <remarks>
    /// Mocks the relative path provider to return a mocked path with the given filename.
    /// Here returning the same filepath as in the input.
    /// </remarks>
    private static AutoMock DefaultAutoMock()
    {
        AutoMock mock = AutoMock.GetLoose();
        mock.Mock<IRelativePathProvider>().
               Setup(x => x.RelativePath(It.IsAny<string>(), It.IsAny<bool>())).
               Returns(delegate (string y, bool z)
               {
                   return y;
               });
        return mock;
    }

    private static void VerifyBinaryId(string relativeFilePath, string? actualBinaryId)
    {
        var expectedBinaryId = (Variables._BuildArch + relativeFilePath).ToLower();
        Assert.AreEqual(expectedBinaryId, actualBinaryId);
    }
}