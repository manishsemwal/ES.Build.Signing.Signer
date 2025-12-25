// <copyright file="SignInfoTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using ES.Build.Signing.Data;
using ES.Build.Signing.Library;
using FileInfo = LongFileInfo;
//Adding this using statement as SignInfoV2 is renamed as SignInfo
using SignInfoV2 = SignInfo;

/// <summary>
/// Tests for SignInfo implementation.
/// </summary>
[TestClass]
[DeploymentItem("TestData\\TestEkuValues.xml")]
[DeploymentItem("TestData\\TestEkuValues.xml.signinfo")]
public class SignInfoTests : TestBase
{
    private static string TestFileName;
    private const string TestEkuValuesFileName = "TestEkuValues.xml";

    private static string TestSignInfoFileName;
    private const string TestEkuValuesSignInfoFileName = "TestEkuValues.xml.signinfo";
    private static string NtTreeTempFolder;
    private static string SdxRootTempFolder;

    #region Init & Cleanup

    [ClassInitialize]
    public static void ClassInitialize(TestContext context)
    {
        NtTreeTempFolder = Path.GetFullPath(Path.Combine(context.TestRunDirectory, TestConstantsRazzle.NtTreeEnv));
        Directory.CreateDirectory(NtTreeTempFolder);

        SdxRootTempFolder = Path.GetFullPath(Path.Combine(context.TestRunDirectory,TestConstantsRazzle.SdxRootEnv));
        Directory.CreateDirectory(SdxRootTempFolder);

        TestFileName = Path.Combine(NtTreeTempFolder, TestEkuValuesFileName);
        File.Copy(TestEkuValuesFileName, TestFileName, true);

        TestSignInfoFileName = Path.Combine(NtTreeTempFolder, TestEkuValuesSignInfoFileName);
        File.Copy(TestEkuValuesSignInfoFileName, TestSignInfoFileName, true);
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
        Variables.SignInfoRelativePublishPath = "evidence";

        // Point _NTTREE at the test temp folder so that SignInfo creation doesn't fail
        Variables._NTTREE = NtTreeTempFolder;
        Variables.SDXROOT = SdxRootTempFolder;

        List<string?> signInfoPublishRoots = [Variables._NTTREE_BAK, Variables._NTTREE];
        Variables.SignInfoPublishRoots = signInfoPublishRoots
            .Where(r => r is not null)
            .ToArray();
    }

    #endregion

    /// <summary>
    /// When signedfilepath is null Then constructor should throw ArgumentNullException
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void SignInfo_NullSignedFilePath()
    {
        _ = new SignInfo(signedFilePath: null);
    }

    [TestMethod]
    public void SignInfo_Serialize()
    {
        // Arrange
        SignInfoV2 signInfo = new(@"D:\os\src\Windows.dll")
        {
            BinaryId = "13265565",
            BinaryHash = "oZg/4jO78p3oa3/jR1jd04hKPAyIbfhkHsfcF5xDbDY=",
            CodeAuthorization = "codeauth",
            DetachedSignature = true,
            SigningCommand = "AuthenticodeSign",
            SigningType = SigningType.FlightSignAlways,
            SigningScenario = "MicrosoftCorporation",
            SignInfoFilePath = @"D:\evidence\Windows.dll.signinfo"
        };

        var expectedJsonFormatted = @"{
  ""BinaryId"": ""13265565"",
  ""BinaryHash"": ""oZg/4jO78p3oa3/jR1jd04hKPAyIbfhkHsfcF5xDbDY="",
  ""CodeAuthorization"": ""codeauth"",
  ""DetachedSignature"": true,
  ""FileMetadata"": {
    ""FileName"": ""D:\\os\\src\\Windows.dll""
  },
  ""SigningCommand"": ""AuthenticodeSign"",
  ""SigningType"": ""FlightSignAlways"",
  ""SigningScenario"": ""MicrosoftCorporation""
}";

        // Act
        string actualJsonFormatted = SignInfoV2.Serialize(signInfo);

        // Assert
        Assert.AreEqual(expectedJsonFormatted, actualJsonFormatted);
    }

    [TestMethod]
    public void SignInfo_SerializeWithMinimalInfo()
    {
        // Arrange
        SignInfoV2? signInfo = new(@"D:\os\src\Windows.dll");
        SignInfoV2? signInfoFromConstructor2 = new(@"D:\os\src\Windows.dll");
        var expectedJsonFormatted = @"{
  ""FileMetadata"": {
    ""FileName"": ""D:\\os\\src\\Windows.dll""
  },
  ""SigningType"": ""TestSignOnly""
}";

        // Act
        string actualJsonFormatted = SignInfoV2.Serialize(signInfo);
        string actualJsonFormattedFromConstructor2 = SignInfoV2.Serialize(signInfoFromConstructor2);

        // Assert
        Assert.AreEqual(expectedJsonFormatted, actualJsonFormatted);
        Assert.AreEqual(expectedJsonFormatted, actualJsonFormattedFromConstructor2);
    }

    [TestMethod]
    public void SignInfo_SerializeToFile()
    {
        // Arrange
        FileInfo signInfoFile = new(Path.Combine(NtTreeTempFolder, "Windows.dll.signinfo")); 
        List<HashInfo> fileHashList =
        [
            new HashInfo("sha-512", "2A6A53AB9A831DF852EDD2E59C8E0E54215E708EB002CB89AD12E3C736299B36334FA42A2FCE889A0C2CF9A1D7EE9EBA0EC124F541CFA0165DE96E4E529BD055"),
            new HashInfo("sha-512", "C91EF1F845A8827F35E0C0A2D715648D961F041DF6CDD23D57E54C4A2FCD7E89F76076C349317B9D4F78B5A388B35616DB47D059E5A5BC61122C7EB0171AC92D"),
            new HashInfo("sha-512", "01AB1F61B03C8AC6C3033A1E1F276A173F6D0E80021E2E6F8A3B818E7D0559A87A68A0BB5204E09B9032E0502A5032006EFECE8C5A58F50AC6DF1E2D017602A1")
        ];

        List<string> serialNumber = ["1234567889", "888"];

        SignInfoV2? signInfo = new(signInfoFile.FullName)
        {
            BinaryId = "22",
            BinaryHash = "oZg/4jO78p3oa3/jR1jd04hKPAyIbfhkHsfcF5xDbDY=",
            CodeAuthorization = "codeauth",
            DetachedSignature = true,
            Hash = fileHashList,
            SerialNumber = serialNumber,
            SigningCommand = "AuthenticodeSign",
            SigningType = SigningType.FlightSignAlways,
            SigningScenario = "MicrosoftCorporation",
            SignInfoFilePath = @"D:\evidence\Windows.dll.signinfo"
        };

        // Act
        SignInfoV2.Serialize(signInfo, signInfoFile);

        // Assert
        Assert.IsTrue(signInfoFile.Exists);

        // Cleanup
        signInfoFile.Delete();
    }

    /// <summary>
    /// Given a file path When the file is locked, Serialize should throw an exception and SerializeWithRetry should succeed.
    /// </summary>
    [TestMethod]
    public void SignInfo_SerializeWithRetry()
    {
        // Arrange
        FileInfo signInfoFile = new(Path.Combine(NtTreeTempFolder, "Windows.dll.signinfo"));
        List<HashInfo> fileHashList =
        [
            new HashInfo("sha-512", "2A6A53AB9A831DF852EDD2E59C8E0E54215E708EB002CB89AD12E3C736299B36334FA42A2FCE889A0C2CF9A1D7EE9EBA0EC124F541CFA0165DE96E4E529BD055"),
            new HashInfo("sha-512", "C91EF1F845A8827F35E0C0A2D715648D961F041DF6CDD23D57E54C4A2FCD7E89F76076C349317B9D4F78B5A388B35616DB47D059E5A5BC61122C7EB0171AC92D"),
            new HashInfo("sha-512", "01AB1F61B03C8AC6C3033A1E1F276A173F6D0E80021E2E6F8A3B818E7D0559A87A68A0BB5204E09B9032E0502A5032006EFECE8C5A58F50AC6DF1E2D017602A1")
        ];

        List<string> serialNumber = ["1234567889", "888"];

        SignInfoV2? signInfo = new(signInfoFile.FullName)
        {
            BinaryId = "22",
            BinaryHash = "oZg/4jO78p3oa3/jR1jd04hKPAyIbfhkHsfcF5xDbDY=",
            CodeAuthorization = "codeauth",
            DetachedSignature = true,
            Hash = fileHashList,
            SerialNumber = serialNumber,
            SigningCommand = "AuthenticodeSign",
            SigningType = SigningType.FlightSignAlways,
            SigningScenario = "MicrosoftCorporation",
            SignInfoFilePath = @"D:\evidence\Windows.dll.signinfo"
        };

        //lock the file
        using FileStream fs = new(signInfo.FileName, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        fs.Lock(0, fs.Length);

        // Act,Assert
        Assert.ThrowsException<IOException>(() => SignInfoV2.Serialize(signInfo, signInfoFile));
        SignInfoV2.SerializeWithRetry(signInfo, signInfoFile);

        //Cleanup
        fs.Close();
        signInfoFile.Delete();
    }

    [TestMethod]
    public void SignInfo_SerializeToFileCreateDirectory()
    {
        // Arrange
        FileInfo signInfoFile = new(Path.Combine(NtTreeTempFolder,"newdir", "Windows.dll.signinfo"));
        List<HashInfo> fileHashList =
        [
            new HashInfo("sha-512", "2A6A53AB9A831DF852EDD2E59C8E0E54215E708EB002CB89AD12E3C736299B36334FA42A2FCE889A0C2CF9A1D7EE9EBA0EC124F541CFA0165DE96E4E529BD055"),
            new HashInfo("sha-512", "C91EF1F845A8827F35E0C0A2D715648D961F041DF6CDD23D57E54C4A2FCD7E89F76076C349317B9D4F78B5A388B35616DB47D059E5A5BC61122C7EB0171AC92D"),
            new HashInfo("sha-512", "01AB1F61B03C8AC6C3033A1E1F276A173F6D0E80021E2E6F8A3B818E7D0559A87A68A0BB5204E09B9032E0502A5032006EFECE8C5A58F50AC6DF1E2D017602A1")
        ];

        List<string> serialNumber = ["1234567889", "888"];

        SignInfoV2? signInfo = new(signInfoFile.FullName)
        {
            BinaryId = "22",
            BinaryHash = "oZg/4jO78p3oa3/jR1jd04hKPAyIbfhkHsfcF5xDbDY=",
            CodeAuthorization = "codeauth",
            DetachedSignature = true,
            Hash = fileHashList,
            SerialNumber = serialNumber,
            SigningCommand = "AuthenticodeSign",
            SigningType = SigningType.FlightSignAlways,
            SigningScenario = "MicrosoftCorporation",
            SignInfoFilePath = @"D:\evidence\Windows.dll.signinfo"
        };

        // Act
        SignInfoV2.Serialize(signInfo, signInfoFile);

        // Assert
        Assert.IsTrue(signInfoFile.Exists);

        // Cleanup
        signInfoFile.Delete();
    }

    [TestMethod]
    public void SignInfo_Deserialize()
    {
        // Arrange
        List<HashInfo> fileHashList =
        [
            new HashInfo("sha-512", "2A6A53AB9A831DF852EDD2E59C8E0E54215E708EB002CB89AD12E3C736299B36334FA42A2FCE889A0C2CF9A1D7EE9EBA0EC124F541CFA0165DE96E4E529BD055"),
            new HashInfo("sha-512", "C91EF1F845A8827F35E0C0A2D715648D961F041DF6CDD23D57E54C4A2FCD7E89F76076C349317B9D4F78B5A388B35616DB47D059E5A5BC61122C7EB0171AC92D"),
            new HashInfo("sha-512", "01AB1F61B03C8AC6C3033A1E1F276A173F6D0E80021E2E6F8A3B818E7D0559A87A68A0BB5204E09B9032E0502A5032006EFECE8C5A58F50AC6DF1E2D017602A1")
        ];

        List<string> serialNumber = ["1234567889", "888"];

        SignInfoV2? expectedSignInfo = new(@"D:\os\src\Windows.dll")
        {
            BinaryId = "22",
            BinaryHash = "oZg/4jO78p3oa3/jR1jd04hKPAyIbfhkHsfcF5xDbDY=",
            CodeAuthorization = "codeauth",
            DetachedSignature = true,
            Hash = fileHashList,
            SerialNumber = serialNumber,
            SigningCommand = "AuthenticodeSign",
            SigningType = SigningType.FlightSignAlways,
            SigningScenario = "MicrosoftCorporation",
            SignInfoFilePath = @"D:\evidence\Windows.dll.signinfo"
        };

        var jsonFormatted = @"{
    ""SigningScenario"": ""MicrosoftCorporation"",
    ""SigningCommand"": ""AuthenticodeSign"",
    ""SerialNumber"": [""1234567889"",""888""],
    ""DetachedSignature"": true,
  ""FileMetadata"": {
    ""FileName"": ""D:\\os\\src\\Windows.dll""
  },
    ""Hash"": [
        {
            ""HashType"": ""sha-512"",
            ""HashValue"": ""2A6A53AB9A831DF852EDD2E59C8E0E54215E708EB002CB89AD12E3C736299B36334FA42A2FCE889A0C2CF9A1D7EE9EBA0EC124F541CFA0165DE96E4E529BD055""
        },
        {
            ""HashType"": ""sha-512"",
            ""HashValue"": ""C91EF1F845A8827F35E0C0A2D715648D961F041DF6CDD23D57E54C4A2FCD7E89F76076C349317B9D4F78B5A388B35616DB47D059E5A5BC61122C7EB0171AC92D""
        },
        {
            ""HashType"": ""sha-512"",
            ""HashValue"": ""01AB1F61B03C8AC6C3033A1E1F276A173F6D0E80021E2E6F8A3B818E7D0559A87A68A0BB5204E09B9032E0502A5032006EFECE8C5A58F50AC6DF1E2D017602A1""
        }
    ],
    ""BinaryId"": ""22"",
    ""BinaryHash"": ""oZg/4jO78p3oa3/jR1jd04hKPAyIbfhkHsfcF5xDbDY="",
    ""CodeAuthorization"": ""codeauth"",
    ""SigningType"": ""FlightSignAlways""
}";

        // Act
        SignInfoV2? actualSignInfo = SignInfoV2.Deserialize(jsonFormatted);
        
        // Assert
        Assert.IsTrue(expectedSignInfo.Equals(actualSignInfo));
    }

    [TestMethod]
    public void SignInfo_DeserializePartialInfo()
    {
        // Arrange
        List<string> serialNumber = ["1234567889", "888"];

        SignInfoV2? expectedSignInfo = new(@"D:\os\src\Windows.dll")
        {
            BinaryId = "22",
            BinaryHash = "oZg/4jO78p3oa3/jR1jd04hKPAyIbfhkHsfcF5xDbDY=",
            CodeAuthorization = "codeauth",
            DetachedSignature = true,
            SerialNumber = serialNumber,
            SigningCommand = "AuthenticodeSign",
            SigningType = SigningType.FlightSignAlways,
            SigningScenario = "MicrosoftCorporation",
        };

        var jsonFormatted = @"{
    ""FileMetadata"": {
        ""FileName"": ""D:\\os\\src\\Windows.dll""
    },
    ""SigningScenario"": ""MicrosoftCorporation"",
    ""SigningCommand"": ""AuthenticodeSign"",
    ""SerialNumber"": [""1234567889"",""888""],
    ""DetachedSignature"": true,
    ""BinaryId"": ""22"",
    ""BinaryHash"": ""oZg/4jO78p3oa3/jR1jd04hKPAyIbfhkHsfcF5xDbDY="",
    ""CodeAuthorization"": ""codeauth"",
    ""SigningType"": ""FlightSignAlways""
}";

        // Act
        SignInfoV2? actualSignInfo = SignInfoV2.Deserialize(jsonFormatted);

        // Assert
        Assert.IsTrue(expectedSignInfo.Equals(actualSignInfo));
    }

    [TestMethod]
    public void SignInfo_DeserializeFromFile()
    {
        // Arrange
        FileInfo signInfoFile = new(TestSignInfoFileName);
        List<HashInfo> fileHashList =
        [
            new HashInfo("sha-512", "2A6A53AB9A831DF852EDD2E59C8E0E54215E708EB002CB89AD12E3C736299B36334FA42A2FCE889A0C2CF9A1D7EE9EBA0EC124F541CFA0165DE96E4E529BD055"),
            new HashInfo("sha-512", "C91EF1F845A8827F35E0C0A2D715648D961F041DF6CDD23D57E54C4A2FCD7E89F76076C349317B9D4F78B5A388B35616DB47D059E5A5BC61122C7EB0171AC92D"),
            new HashInfo("sha-512", "01AB1F61B03C8AC6C3033A1E1F276A173F6D0E80021E2E6F8A3B818E7D0559A87A68A0BB5204E09B9032E0502A5032006EFECE8C5A58F50AC6DF1E2D017602A1")
        ];

        List<string> serialNumber = ["1234567889", "888"];

        SignInfoV2? expectedSignInfo = new(@"D:\os\src\TestEkuValues.xml")
        {
            BinaryId = "22",
            BinaryHash = "oZg/4jO78p3oa3/jR1jd04hKPAyIbfhkHsfcF5xDbDY=",
            CodeAuthorization = "codeauth",
            DetachedSignature = true,
            Hash = fileHashList,
            SerialNumber = serialNumber,
            SigningCommand = "AuthenticodeSign",
            SigningType = SigningType.FlightSignAlways,
            SigningScenario = "MicrosoftCorporation",
            SignInfoFilePath = @"D:\evidence\Windows.dll.signinfo"
        };

        // Act
        SignInfoV2? actualSignInfo = SignInfoV2.Deserialize(signInfoFile);

        // Assert
        Assert.IsTrue(expectedSignInfo.Equals(actualSignInfo));
    }

    /// <summary>
    /// Test method to compare signinfo objects with same values
    /// </summary>
    [TestMethod]
    public void SignInfo_Equals()
    {
        //Arrange
        List<string> serialNumber = ["1234567889", "888"];

        SignInfoV2? signInfo1 = new(@"D:\os\src\TestEkuValues.xml")
        {
            BinaryId = "22",
            BinaryHash = "oZg/4jO78p3oa3/jR1jd04hKPAyIbfhkHsfcF5xDbDY=",
            CodeAuthorization = "codeauth",
            DetachedSignature = true,
            SerialNumber = serialNumber,
            SigningCommand = "AuthenticodeSign",
            SigningType = SigningType.FlightSignAlways,
            SigningScenario = "MicrosoftCorporation",
        };

        SignInfoV2? signInfo2 = new(@"D:\os\src\TestEkuValues.xml")
        {
            BinaryId = "22",
            BinaryHash = "oZg/4jO78p3oa3/jR1jd04hKPAyIbfhkHsfcF5xDbDY=",
            CodeAuthorization = "codeauth",
            DetachedSignature = true,
            SerialNumber = serialNumber,
            SigningCommand = "AuthenticodeSign",
            SigningType = SigningType.FlightSignAlways,
            SigningScenario = "MicrosoftCorporation",
        };

        //Assert
        Assert.IsTrue(signInfo1.Equals(signInfo2));
    }

    /// <summary>
    /// Test method to compare signinfo objects with different values
    /// </summary>
    [TestMethod]
    public void SignInfo_NotEquals()
    {
        //Arrange
        List<string> serialNumber = ["1234567889", "888"];

        SignInfoV2? signInfo1 = new(@"D:\os\src\TestEkuValues.xml")
        {
            BinaryId = "22",
            BinaryHash = "oZg/4jO78p3oa3/jR1jd04hKPAyIbfhkHsfcF5xDbDY=",
            CodeAuthorization = "codeauth",
            DetachedSignature = true,
            SerialNumber = serialNumber,
            SigningCommand = "AuthenticodeSign",
            SigningType = SigningType.FlightSignAlways,
            SigningScenario = "MicrosoftCorporation",
        };

        SignInfoV2? signInfo2 = new(@"D:\os\src\TestEkuValues.xml")
        {
            BinaryId = "22",
            BinaryHash = "oZg/4jO78p3oa3/jR1jd04hKPAyIbfhkHsfcF5xDbDY=",
            CodeAuthorization = "codeauth",
            DetachedSignature = true,
            SerialNumber = serialNumber,
            SigningCommand = "AuthenticodeSign",
            SigningType = SigningType.TestSignOnly,
            SigningScenario = "MicrosoftCorporation",
        };
        //Assert
        Assert.IsFalse(signInfo1.Equals(signInfo2));
    }

    /// <summary>
    /// Test SignInfo instances equality with same FileName.
    /// </summary>
    [TestMethod]
    public void SignInfo_Distinct()
    {
        List<SignInfoV2> signInfos = [new SignInfoV2(TestFileName), new SignInfoV2(TestFileName)];
        IEnumerable<SignInfoV2> distinctSignInfos = signInfos.Distinct();
        Assert.AreEqual(1, distinctSignInfos.Count());
    }

    [TestMethod]
    public void SignInfo_SerializeWithFileMetadata()
    {
        // Arrange
       
        FileMetadata fileMetadata = new(
                                        fileName: @"D:\os\src\Windows.dll",
                                        internalName: "Windows",
                                        fileVersion: "10.0.19041.1",
                                        fileDescription: "The file is a windows dll",
                                        product: "Microsoft Windows Operating System",
                                        productVersion: "10.0.19041.1",
                                        originalFilename: "Windows.dll",
                                        publishTime: "2020-06-06 00:00:00Z",
                                        language: "English (United States)",
                                        author: "Microsoft Corporation",
                                        emailAddress: "info@microsoft.com",
                                        sourceUrl: "https://www.microsoft.com/en-us/software-download/windows10ISO",
                                        authenticatedAttributesFile: "AttributesFile"
                                    );

        SignInfoV2? signInfo = new(fileMetadata.FileName)
        {
            BinaryId = "13265565",
            BinaryHash = "oZg/4jO78p3oa3/jR1jd04hKPAyIbfhkHsfcF5xDbDY=",
            CodeAuthorization = "codeauth",
            DetachedSignature = true,
            FileMetadata = fileMetadata,
            SigningCommand = "AuthenticodeSign",
            SigningType = SigningType.FlightSignAlways,
            SigningScenario = "MicrosoftCorporation",
        };

        var expectedJsonFormatted = @"{
  ""BinaryId"": ""13265565"",
  ""BinaryHash"": ""oZg/4jO78p3oa3/jR1jd04hKPAyIbfhkHsfcF5xDbDY="",
  ""CodeAuthorization"": ""codeauth"",
  ""DetachedSignature"": true,
  ""FileMetadata"": {
    ""AuthenticatedAttributesFile"": ""AttributesFile"",
    ""Author"": ""Microsoft Corporation"",
    ""EmailAddress"": ""info@microsoft.com"",
    ""FileDescription"": ""The file is a windows dll"",
    ""FileName"": ""D:\\os\\src\\Windows.dll"",
    ""FileVersion"": ""10.0.19041.1"",
    ""InternalName"": ""Windows"",
    ""Language"": ""English (United States)"",
    ""OriginalFilename"": ""Windows.dll"",
    ""Product"": ""Microsoft Windows Operating System"",
    ""ProductVersion"": ""10.0.19041.1"",
    ""PublishTime"": ""2020-06-06 00:00:00Z"",
    ""SourceUrl"": ""https://www.microsoft.com/en-us/software-download/windows10ISO""
  },
  ""SigningCommand"": ""AuthenticodeSign"",
  ""SigningType"": ""FlightSignAlways"",
  ""SigningScenario"": ""MicrosoftCorporation""
}";

        // Act
        string actualJsonFormatted = SignInfoV2.Serialize(signInfo);

        // Assert
        Assert.AreEqual(expectedJsonFormatted, actualJsonFormatted);
    }


    /// <summary>
    /// Test sign info write to an existing .signinfo file by changing any signinfo object property.
    /// Helps us test .signinfo file contents for stale data after call to File.OpenWrite on the same file again.
    /// </summary>
    [TestMethod]
    public void SignInfo_SerializeDeserialize_FileOverwrite()
    {
        // Arrange
        FileInfo signInfoFile = new(Path.Combine(NtTreeTempFolder, "Windows.dll.signinfo"));
        List<HashInfo> fileHashList =
        [
            new HashInfo("sha-512", "2A6A53AB9A831DF852EDD2E59C8E0E54215E708EB002CB89AD12E3C736299B36334FA42A2FCE889A0C2CF9A1D7EE9EBA0EC124F541CFA0165DE96E4E529BD055"),
            new HashInfo("sha-512", "C91EF1F845A8827F35E0C0A2D715648D961F041DF6CDD23D57E54C4A2FCD7E89F76076C349317B9D4F78B5A388B35616DB47D059E5A5BC61122C7EB0171AC92D"),
            new HashInfo("sha-512", "01AB1F61B03C8AC6C3033A1E1F276A173F6D0E80021E2E6F8A3B818E7D0559A87A68A0BB5204E09B9032E0502A5032006EFECE8C5A58F50AC6DF1E2D017602A1")
        ];

        List<string> serialNumber = ["1234567889", "888"];

        SignInfoV2? signInfo1 = new(signInfoFile.FullName)
        {
            BinaryId = "22",
            BinaryHash = "oZg/4jO78p3oa3/jR1jd04hKPAyIbfhkHsfcF5xDbDY=",
            CodeAuthorization = "codeauth",
            DetachedSignature = true,
            Hash = fileHashList,
            SerialNumber = serialNumber,
            SigningCommand = "AuthenticodeSign",
            SigningType = SigningType.FlightSignAlways,
            SigningScenario = "MicrosoftCorporation",
            SignInfoFilePath = @"D:\evidence\Windows.dll.signinfo"
        };

        SignInfoV2? signInfo2 = new(signInfoFile.FullName)
        {
            BinaryId = "66",
            CodeAuthorization = "auth",
            DetachedSignature = false,
            SerialNumber = serialNumber,
            SigningCommand = "StrongSign",
            SigningType = SigningType.TestSignOnly,
            SigningScenario = "MicrosoftCorporation",
            SignInfoFilePath = @"D:\evidence\Windows.dll.signinfo"
        };

        try
        {
            // Act. Serialize 1st time
            SignInfoV2.Serialize(signInfo1, signInfoFile);

            // Assert
            Assert.IsTrue(signInfoFile.Exists);
            SignInfoV2? actualSignInfo = SignInfoV2.Deserialize(signInfoFile);
            Assert.IsTrue(signInfo1.Equals(actualSignInfo));

            // Act. Serialize 2nd time to the same file
            SignInfoV2.Serialize(signInfo2, signInfoFile);

            // Assert. Verify that the file contents are overwritten
            Assert.IsTrue(signInfoFile.Exists);
            SignInfoV2? actualSignInfo2 = SignInfoV2.Deserialize(signInfoFile);
            Assert.IsTrue(signInfo2.Equals(actualSignInfo2));
        }
        finally
        {
            // Cleanup
            signInfoFile.Delete();
        }
    }
}