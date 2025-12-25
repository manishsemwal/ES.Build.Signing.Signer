// <copyright file="RetryFileHelperTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using System.Text;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Unit test methods for RetryFileHelper class methods
/// </summary>
[TestClass]
public class RetryFileHelperTests : TestBase
{
    [TestInitialize()]
    public override void TestInitialize()
    {
        base.TestInitialize();
        Variables.RetryCount = 2;
        Variables.RetryDelayInSecs = 2;
    }

    /// <summary>
    /// Calls WriteAllText with retry and throws exception which are not in the pre-determined list after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void WriteAllText_ThrowException_NotInList()
    {
        RetryFileHelper.WriteAllText("", "Updated content");
    }

    /// <summary>
    /// Calls WriteAllText which creates file and write given content
    /// </summary>
    [TestMethod]
    public void WriteAllText_Success()
    {
        RetryFileHelper.WriteAllText(Path.Combine(TestContext!.TestRunDirectory, "TestWriteAllText.txt"), "Updated content");
    }

    /// <summary>
    /// Calls ReadAllText with retry and throws exception among the pre-determined list after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(DirectoryNotFoundException))]
    public void ReadAllText_ThrowException_InList()
    {
        string content = RetryFileHelper.ReadAllText(TestContext!.TestRunDirectory + "\\RetryFileHelperFiles\\TestFileRead.txt");
    }

    /// <summary>
    /// Calls ReadAllTExt with retry and throws exception which are not in the pre-determined list after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void ReadAllText_ThrowException_NotInList()
    {
        string content = RetryFileHelper.ReadAllText("");
    }

    /// <summary>
    /// Calls WriteAllText and create a file
    /// ReadAllText is then called to read the previous file and check if its not returning null
    /// </summary>
    [TestMethod]
    public void ReadAllText_Success()
    {
        string fileName = Path.Combine(TestContext!.TestRunDirectory, "TestWriteAllTextForRead.txt");
        RetryFileHelper.WriteAllText(fileName, "ReadAllText_Success");
        string content = RetryFileHelper.ReadAllText(fileName);
        Assert.IsNotNull(content);
    }

    /// <summary>
    /// Checks if file exists in the given path
    /// No retry mechanism added to this logic
    /// As LongFile.Exists has a try catch block which will return false in case of exception
    /// </summary>
    [TestMethod]
    public void Exists_WithWrapper()
    {
        bool isPresent = File.Exists(TestContext!.TestRunDirectory + "\\TestFileExists.txt");
        Assert.IsTrue(isPresent.Equals(false), "Exception is Exists_WithWrapper");
    }

    /// <summary>
    /// Calls WriteAllBytes with retry and throws exception which are not in the pre-determined list after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void WriteAllBytes_ThrowException_NotInList()
    {
        byte[] byteArray = Encoding.ASCII.GetBytes("Testing FileRetryHelper with Bytes array content");
        RetryFileHelper.WriteAllBytes(null, byteArray);
    }

    /// <summary>
    /// Call WriteAllBytes where given file is created and writes with given byte array
    /// </summary>
    [TestMethod]
    public void WriteAllBytes_Success()
    {
        byte[] byteArray = Encoding.ASCII.GetBytes("Testing FileRetryHelper with Bytes array content");
        RetryFileHelper.WriteAllBytes(TestContext!.TestRunDirectory + "\\TestFileWrite.txt", byteArray);
    }

    /// <summary>
    /// Calls ReadAllLines with retry and throws pre listed exception after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(DirectoryNotFoundException))]
    public void ReadAllLines_ThrowException_InList()
    {
        string[] content = RetryFileHelper.ReadAllLines(TestContext!.TestRunDirectory + "\\RetryFileHelperFiles\\TestFileRead.txt");
    }

    /// <summary>
    /// Calls ReadAllLines with retry and throws exception which are not in the pre-determined list after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void ReadAllLines_ThrowException_NotInList()
    {
        string[] content = RetryFileHelper.ReadAllLines("");
    }

    /// <summary>
    /// Prerequisite calls WriteAllText_Success to create a file with content
    /// ReadAllLines is then called to read the previous file and check if its not returning null content
    /// </summary>
    [TestMethod]
    public void ReadAllLines_Success()
    {
        string fileName = Path.Combine(TestContext!.TestRunDirectory, "TestWriteAllTextForReadAllLines.txt");
        RetryFileHelper.WriteAllText(fileName, "ReadAllLines_Success", Log.InfoTelemetry);
        string[] content = RetryFileHelper.ReadAllLines(fileName);
        Assert.IsNotNull(content);
    }

    /// <summary>
    /// Delete the given file
    /// </summary>
    [TestMethod]
    public void Delete_Success()
    {
        string fileName = Path.Combine(TestContext!.TestRunDirectory, "TestWriteAllTextForDelete.txt");
        RetryFileHelper.WriteAllText(fileName, "Delete_Success");
        RetryFileHelper.DeleteFile(fileName, Log.InfoTelemetry);
    }

    /// <summary>
    /// Calls Delete with retry and throws exception which are not in the pre-determined list after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void Delete_ThrowException_NotInList()
    {
        RetryFileHelper.DeleteFile("", Log.InfoTelemetry);
    }

    /// <summary>
    /// copies the source file to destination
    /// </summary>
    [TestMethod]
    public void Copy_Success()
    {
        string sourceFileName = Path.Combine(TestContext!.TestRunDirectory, "TestWriteAllTextForCopy.txt");
        string destFileName = Path.Combine(TestContext!.TestRunDirectory, "TestWriteAllTextForCopyDest.txt");
        RetryFileHelper.WriteAllText(sourceFileName, "Copy_Success");
        RetryFileHelper.CopyFile(sourceFileName, destFileName, false, Log.InfoTelemetry);
        RetryFileHelper.DeleteFile(destFileName, Log.InfoTelemetry);
        RetryFileHelper.DeleteFile(sourceFileName, Log.InfoTelemetry);
    }

    /// <summary>
    /// Calls Copy with retry and throws exception which are not in the pre-determined list after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void Copy_ThrowException_NotInList()
    {
        string destFileName = Path.Combine(TestContext!.TestRunDirectory, "TestWriteAllTextForCopyDest.txt");
        RetryFileHelper.CopyFile("", destFileName, false, Log.InfoTelemetry);
    }

    /// <summary>
    /// Moves the source file to destination
    /// </summary>
    [TestMethod]
    public void Move_Success()
    {
        string sourceFileName = Path.Combine(TestContext!.TestRunDirectory, "TestWriteAllTextForMove.txt");
        string destFileName = Path.Combine(TestContext!.TestRunDirectory, "TestWriteAllTextForMoveDest.txt");
        RetryFileHelper.WriteAllText(sourceFileName, "Move_Success");
        RetryFileHelper.MoveFile(sourceFileName, destFileName, Log.InfoTelemetry);
        RetryFileHelper.DeleteFile(sourceFileName, Log.InfoTelemetry);
        RetryFileHelper.DeleteFile(destFileName, Log.InfoTelemetry);
    }

    /// <summary>
    /// Calls Move with retry and throws exception which are not in the pre-determined list after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void Move_ThrowException_NotInList()
    {
        string destFileName = Path.Combine(TestContext!.TestRunDirectory, "TestWriteAllTextForMoveDest.txt");
        RetryFileHelper.MoveFile("", destFileName, Log.InfoTelemetry);
    }

    /// <summary>
    /// Calls ReadLines with retry and throws pre listed exception after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(DirectoryNotFoundException))]
    public void ReadLines_ThrowException_InList()
    {
        RetryFileHelper.ReadLines(TestContext!.TestRunDirectory + "\\RetryFileHelperFiles\\TestFileRead.txt").ToArray();
    }

    /// <summary>
    /// Calls ReadLines with retry and throws exception which are not in the pre-determined list after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void ReadLines_ThrowException_NotInList()
    {
        RetryFileHelper.ReadLines("").ToArray();
    }

    /// <summary>
    /// Prerequisite: Calls WriteAllText and create a file
    /// ReadAllLines is then called to read the previous file and check if its not returning null content
    /// </summary>
    [TestMethod]
    public void ReadLines_Success()
    {
        string fileName = Path.Combine(TestContext!.TestRunDirectory, "TestWriteAllTextForReadLines.txt");
        RetryFileHelper.WriteAllText(fileName, "ReadLines_Success");
        string[] content = [.. RetryFileHelper.ReadLines(fileName)];
        Assert.IsNotNull(content);
        RetryFileHelper.DeleteFile(fileName, Log.InfoTelemetry);
    }

    /// <summary>
    /// Creates the given filename with empty content and return stream read of the file
    /// </summary>
    [TestMethod]
    public void Create_Success()
    {
        string fileName = Path.Combine(TestContext!.TestRunDirectory, "TestForCreateFileExists.txt");
        using FileStream fs = RetryFileHelper.CreateFile(fileName);
        Assert.IsNotNull(fs);
        Assert.IsTrue(File.Exists(fileName));
    }

    /// <summary>
    /// Calls Create with retry and throws exception which are not in the pre-determined list after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void Create_ThrowException_NotInList()
    {
        using FileStream fs = RetryFileHelper.CreateFile("");
    }

    /// <summary>
    /// Creates the given filename with empty content and return stream read of the file
    /// </summary>
    [TestMethod]
    public void Append_Success()
    {
        string fileName = Path.Combine(TestContext!.TestRunDirectory, "TestForAppendFileExists.txt");
        using FileStream fs = RetryFileHelper.OpenAppend(fileName);
        Assert.IsNotNull(fs);
        Assert.IsTrue(File.Exists(fileName));
    }

    /// <summary>
    /// Creates the given filename with empty content and return stream read of the file
    /// </summary>
    [TestMethod]
    public void Append_OpenedInAppend()
    {
        string fileName = Path.Combine(TestContext!.TestRunDirectory, "TestForAppendFileAppend.txt");
        string message = "hello";
        byte[] buffer = Encoding.UTF8.GetBytes(message);
        using (FileStream fs = RetryFileHelper.OpenAppend(fileName))
        {
            fs.Write(buffer, 0, buffer.Length);
        }

        using (FileStream fs = RetryFileHelper.OpenAppend(fileName))
        {
            fs.Write(buffer, 0, buffer.Length);

            fs.Seek(0, SeekOrigin.Begin);
            Assert.AreEqual(buffer.Length * 2, fs.Length);
        }
    }

    /// <summary>
    /// Calls Create with retry and throws exception which are not in the pre-determined list after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void Append_ThrowException_NotInList()
    {
        using FileStream fs = RetryFileHelper.OpenAppend("");
    }

    /// <summary>
    /// Test the Setattribute to set the given FileAttribute to the file
    /// </summary>
    [TestMethod]
    public void SetAttributes_Success()
    {
        string fileName = Path.Combine(TestContext!.TestRunDirectory, "TestFileForSetAttr.txt");
        RetryFileHelper.WriteAllText(fileName, "SetAttributes_Success");
        RetryFileHelper.SetFileAttributes(fileName, FileAttributes.ReadOnly, Log.InfoTelemetry);
    }

    /// <summary>
    /// Calls SetAttribtues with retry and throws exception among the pre-determined list after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(FileNotFoundException))]
    public void SetAttributes_ThrowException_InList()
    {
        string fileName = Path.Combine(TestContext!.TestRunDirectory, "TestFileForSetAttr1.txt");
        RetryFileHelper.SetFileAttributes(fileName, FileAttributes.ReadOnly, Log.InfoTelemetry);
    }

    /// <summary>
    /// Calls SteAttributes with retry and throws exception which are not in the pre-determined list after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void SetAttributes_ThrowException_NotInList()
    {
        RetryFileHelper.SetFileAttributes("", FileAttributes.ReadOnly, Log.InfoTelemetry);
    }

    /// <summary>
    /// Test the GetAttributes to get the FileAttribute of a file
    /// </summary>
    [TestMethod]
    public void GetAttributes_Success()
    {
        string fileName = Path.Combine(TestContext!.TestRunDirectory, "TestFileForGetAttr.txt");
        RetryFileHelper.WriteAllText(fileName, "GetAttributes_Success");
        FileAttributes fileAttr = RetryFileHelper.GetFileAttributes(fileName, Log.InfoTelemetry);
        Assert.IsTrue(fileAttr.Equals(FileAttributes.Archive), "GetAttributes_Success threw exception");
        RetryFileHelper.DeleteFile(fileName);
    }

    /// <summary>
    /// Calls GetAttributes with retry and throws exception among the pre-determined list after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(FileNotFoundException))]
    public void GetAttributes_ThrowException_InList()
    {
        string fileName = Path.Combine(TestContext!.TestRunDirectory, "TestFileForSetAttr1.txt");
        FileAttributes fileAttr = RetryFileHelper.GetFileAttributes(fileName, Log.InfoTelemetry);
    }

    /// <summary>
    /// Calls GetAttributes with retry and throws exception which are not in the pre-determined list after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void GetAttributes_ThrowException_NotInList()
    {
        FileAttributes fileAttr = RetryFileHelper.GetFileAttributes("", Log.InfoTelemetry);
    }

    /// <summary>
    /// Calls OpenText to open the file with returning StreamReader to work on further
    /// </summary>
    [TestMethod]
    public void OpenText_Success()
    {
        string fileName = Path.Combine(TestContext!.TestRunDirectory, "TestFileForOpenText.txt");
        string fileContent = "OpenText_Success test";
        RetryFileHelper.WriteAllText(fileName, fileContent);
        using StreamReader sr = RetryFileHelper.OpenText(fileName, Log.InfoTelemetry);
        Assert.IsTrue(sr.ReadLine() == fileContent);
    }

    /// <summary>
    /// Calls OpenText with retry and throws exception among the pre-determined list after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(FileNotFoundException))]
    public void OpenText_ThrowException_InList()
    {
        string filename = Path.Combine(TestContext!.TestRunDirectory, "TestFileForOpenTextExcp.txt");
        using StreamReader sr = RetryFileHelper.OpenText(filename, Log.InfoTelemetry);
    }

    /// <summary>
    /// Calls OpenText with retry and throws exception which are not in the pre-determined list after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void OpenText_ThrowException_NotInList()
    {
        using StreamReader sr = RetryFileHelper.OpenText("", Log.InfoTelemetry);
    }

    /// <summary>
    /// Calls OpenWrite to open the given file with filemode OpenOrWrite
    /// </summary>
    [TestMethod]
    public void OpenWrite_Success()
    {
        string filename = Path.Combine(TestContext!.TestRunDirectory, "TestFileForOpenWrite.txt");
        using FileStream sr = RetryFileHelper.OpenWrite(filename, Log.InfoTelemetry);
        Assert.IsNotNull(sr, "Exception in OpenText_Success");
    }

    /// <summary>
    /// Calls OpenWrite with retry and throws exception among the pre-determined list after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(DirectoryNotFoundException))]
    public void OpenWrite_ThrowException_InList()
    {
        string filename = Path.Combine(TestContext!.TestRunDirectory, "RetryFileHelperFiles\\TestFileForOpenWriteExcp.txt");
        using FileStream sr = RetryFileHelper.OpenWrite(filename, Log.InfoTelemetry);
    }

    /// <summary>
    /// Calls OpenWrite with retry and throws exception which are not in the pre-determined list after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void OpenWrite_ThrowException_NotInList()
    {
        using FileStream sr = RetryFileHelper.OpenWrite("", Log.InfoTelemetry);
    }

    /// <summary>
    /// Test the GetFileDetails to get the FileAttribute, timestamp, etc.., of a file
    /// </summary>
    [TestMethod]
    public void GetFileDetails_Success()
    {
        string fileName = Path.Combine(TestContext!.TestRunDirectory, "TestFileForGetAttr.txt");
        RetryFileHelper.WriteAllText(fileName, "GetAttributes_Success");
        File.Details fileDetails = RetryFileHelper.GetFileDetails(fileName, Log.InfoTelemetry);
        Assert.IsTrue(fileDetails.Attributes.Equals(FileAttributes.Archive), "GetAttributes_Success threw exception");
        RetryFileHelper.DeleteFile(fileName);
    }

    /// <summary>
    /// Calls GetFileDetails with retry and throws exception among the pre-determined list after all retry fails
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(FileNotFoundException))]
    public void GetFileDetails_ThrowException_InList()
    {
        string fileName = Path.Combine(TestContext!.TestRunDirectory, "TestFileForSetAttr1.txt");
        File.Details fileAttr = RetryFileHelper.GetFileDetails(fileName, Log.InfoTelemetry);
    }

    /// <summary>
    /// Tests directory exists handles bad arg
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void DirectoryExists_ThrowsArgumentNullException()
    {
        RetryFileHelper.DirectoryExists(null);
    }

    /// <summary>
    /// Tests directory exists returns correct value
    /// </summary>
    [TestMethod]
    public void DirectoryExists_Success()
    {
        string dirPath = "testDir";
        Directory.CreateDirectory(dirPath);

        bool shouldExist = RetryFileHelper.DirectoryExists(dirPath);
        bool shouldNotExist = RetryFileHelper.DirectoryExists("not a path");

        Assert.IsTrue(shouldExist);
        Assert.IsFalse(shouldNotExist);
    }

    /// <summary>
    /// Tests create directory handles bad arg
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void CreateDirectory_ThrowsArgumentNullException()
    {
        RetryFileHelper.CreateDirectory(null);
    }

    /// <summary>
    /// Verifies retry attempts on creating a directory
    /// </summary>
    [TestMethod]
    public void CreateDirectory_WithException_RetriesAndLogs()
    {
        string directoryPath = Path.Combine(TestContext.TestRunDirectory, "CreateDirectory", $"{Guid.NewGuid()}.txt");
        RetryFileHelper.WriteAllText(directoryPath, "TROGDOR!!!! The Burninator");
        int retryCount = 0;

        int exceptionCount = 0;

        try
        {
            RetryFileHelper.CreateDirectory(directoryPath, (message, actualKVPs, mvp) =>
            {
                retryCount++;

                KVP[] expectedKVPs =
                [
                    new KVP("DirectoryPath", directoryPath),
                    new KVP("ExceptionType", "System.IO.IOException"),
                    new KVP("WaitTimeBeforeRetry", RetryFileHelper.RetryDelayMilliseconds.ToString()),
                    new KVP("RetryCount", retryCount.ToString()),
                ];

                Assert.IsTrue(message.Contains("RetryFileHelper.CreateDirectory"));
                Assert.IsNotNull(actualKVPs);

                List<KVP> actualKVPsList = actualKVPs.ToList();
                for (int i = 0; i < expectedKVPs.Length; i++)
                {
                    string expected = $"{expectedKVPs[i].Key}:{expectedKVPs[i].Value}";
                    string actual = $"{actualKVPsList[i].Key}:{actualKVPsList[i].Value}";
                    Assert.AreEqual(expected, actual);
                }
            });
        }
        catch (Exception ex)
        {
            exceptionCount++;
            Assert.IsInstanceOfType(ex, typeof(IOException));
        }

        Assert.AreEqual(1, exceptionCount, $"unexpected {nameof(exceptionCount)}");
        Assert.AreEqual(RetryFileHelper.RetryCount, retryCount, $"unexpected {nameof(RetryFileHelper.RetryCount)}");
    }

    /// <summary>
    /// Tests loading xdocument handles bad arg
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void LoadXDocument_ThrowsArgumentNullException()
    {
        RetryFileHelper.LoadXDocument(null);
    }

    /// <summary>
    /// Tests loading xdocument can read xml correctly
    /// </summary>
    [TestMethod]
    public void LoadXDocument_Success()
    {
        string xmlPath = "test.xml";
        string xmlCotent = "<?xml version=\"1.0\" encoding=\"UTF-8\"?><test>hi</test>";
        File.WriteAllText(xmlPath, xmlCotent);

        XDocument document = RetryFileHelper.LoadXDocument(xmlPath);

        XElement element = document.Element("test");

        Assert.AreEqual("hi", element.Value);
    }
}