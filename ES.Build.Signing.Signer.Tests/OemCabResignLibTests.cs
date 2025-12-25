// <copyright file="OemCabResignLibTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.OemCabResignTest;

using System.Collections.ObjectModel;
using ES.Build.Signing.Library;
using ES.Build.Signing.Library.OemCabResign;
using ES.Build.Signing.Signer.Tests;

[TestClass]
public class OemCabResignLibTests : TestBase
{
    public static string PathToTestAssembly { get; set; }

    [ClassInitialize]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0060:Remove unused parameter", Justification = "require for mstest contract")]
    public static void ClassInitialize(TestContext context)
    {
        PathToTestAssembly = new System.Uri(System.Reflection.Assembly.GetExecutingAssembly().Location).LocalPath;
    }

    [TestInitialize()]
    public override void TestInitialize()
    {
        base.TestInitialize();
        Variables.Temp = TestContext!.TestRunDirectory;
    }

    /// <summary>
    /// Checks if created instance is initialized with the passed values.
    /// </summary>
    [TestMethod]
    public void ResignDataConstructorSucceedsOnProperFormat()
    {
        ResignData resignData = new("huh", "bar");
        Assert.AreEqual("huh", resignData.Source);
        Assert.AreEqual("bar", resignData.Destination);
    }

    /// <summary>
    /// Checks if constructor throws exception when source is null.
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void ResignDataConstructorThrowsOnNullSource()
    {
        new ResignData(null, "bar");
    }

    /// <summary>
    /// Checks if constructor throws exception when source is empty.
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void ResignDataConstructorThrowsOnEmptySource()
    {
        new ResignData(string.Empty, "bar");
    }

    /// <summary>
    /// Checks if constructor throws exception when destination is null.
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void ResignDataConstructorThrowsOnNullDestination()
    {
        new ResignData("huh", null);
    }

    /// <summary>
    /// Checks if constructor throws exception when destination is empty.
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void ResignDataConstructorThrowsOnEmptyDestination()
    {
        new ResignData("huh", string.Empty);
    }

    /// <summary>
    /// Checks if constructor throws exception when list of cab files to sign is null.
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void OemCabResignLibConstructorThrowsOnNullCabList()
    {
        new OemCabResignLib(null, "dest", OptionsConstants.OemScenario);
    }

    /// <summary>
    /// Checks if constructor throws exception when list of cab files to sign is empty.
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentOutOfRangeException))]
    public void OemCabResignLibConstructorThrowsOnEmptyCabList()
    {
        new OemCabResignLib(new List<string>(), "dest", OptionsConstants.OemScenario);
    }

    /// <summary>
    /// Checks if constructor throws exception when files to sign don't exist.
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(System.IO.FileNotFoundException))]
    public void OemCabResignLibConstructorThrowsOnNonExistingFiles()
    {
        new OemCabResignLib(new List<string>() { "fluffy" }, "dest", OptionsConstants.OemScenario);
    }

    /// <summary>
    /// Checks if created instance is initialized with the passed value.
    /// </summary>
    [TestMethod]
    public void HashUtilWrapperToolPath()
    {
        HashUtilWrapper testWrapper = new(PathToTestAssembly);
        Assert.IsTrue(string.Equals(testWrapper.ToolPath, PathToTestAssembly, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Checks if FileHasPageHashes throws exception if the tool is not found.
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(HashUtilWrapperException))]
    public void HashUtilWrapperThrowsWhenToolNotFound()
    {
        HashUtilWrapper testWrapper = new(Variables.Temp);
        testWrapper.FileHasPageHashes("foo");
    }

    /// <summary>
    /// Checks if created instance is initialized with the passed value.
    /// </summary>
    [TestMethod]
    public void MakeCatWrapperToolPath()
    {
        MakeCatWrapper testWrapper = new(PathToTestAssembly);
        Assert.IsTrue(string.Equals(testWrapper.ToolPath, PathToTestAssembly, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Checks if MakeCat throws exception if the tool is not found.
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(MakeCatWrapperException))]
    public void MakeCatWrapperThrowsWhenToolNotFound()
    {
        MakeCatWrapper testWrapper = new(Variables.Temp);
        testWrapper.MakeCat("fluffy");
    }

    /// <summary>
    /// Checks if created instance is initialized with the passed value.
    /// </summary>
    [TestMethod]
    public void ResignPolicyOemScenarioSaved()
    {
        var oemScenario = OptionsConstants.OemScenario;
        ResignPolicy resignPolicy = new(oemScenario);
        Assert.AreEqual(oemScenario, resignPolicy.OemScenario);
    }

    /// <summary>
    /// Checks if ResignPolicy throws exception if the passed scenario is other than OptionsConstants.OemScenario.
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentOutOfRangeException))]
    public void ResignPolicyThrowsWhenScenarioNotPhone()
    {
        new ResignPolicy("fluffy");
    }

    /// <summary>
    /// Checks if HasErrors returns True if its input contains "Error".
    /// </summary>
    [TestMethod]
    public void HashUtilToolErrorDetected()
    {
        List<string> lines =
        [
            @"Error[0x80070002]: FindFirstFileW() failed."
        ];
        Assert.IsTrue(HashUtilWrapper.HasErrors(lines));
    }

    /// <summary>
    /// Checks if HasErrors returns False if its input doesn't contain "Error".
    /// </summary>
    [TestMethod]
    public void HashUtilToolNoErrorDetected()
    {
        List<string> lines =
        [
            @"File [0001] : D:\RS\OS\foo.exe",
            @"Algorithm : 0x800c",
            @"Image hash: F1325F7A2E2571DF0E0B347A8A95041596F385F237D73900C1A5B121DA874DF5",
        ];
        Assert.IsFalse(HashUtilWrapper.HasErrors(lines));
    }

    /// <summary>
    /// Checks if HasPageHashes returns True if its input contains "Page hash".
    /// </summary>
    [TestMethod]
    public void HashUtilPageHashesPresent()
    {
        List<string> lines =
        [
            @"File [0001] : D:\RS\OS\foo.exe",
            @"Algorithm : 0x800c",
            @"Image hash: F1325F7A2E2571DF0E0B347A8A95041596F385F237D73900C1A5B121DA874DF5",
            @"Page hash: 0x00000000 884643F92E96C1C9057EC622C06F937FAC53CAF201A047F45B07AC04A394C593",
            @"0x00040000 76746D8532E36EAD8BF0E43179DFC9C11AC6B8B5E60C76BA81422D0DB1E2959F",
            @"0x00140000 78025B0E99B11AE482F6EC1BEF16F267AEA3C189D8EB668B068B2F4D9CDB500B",
            @"0x00240000 D8B7F141C237F5246BB5B524BCC2AE8A37FEEB05938E70045C673B6AC783700B",
        ];
        Assert.IsTrue(HashUtilWrapper.HasPageHashes(lines));
    }

    /// <summary>
    /// Checks if HasPageHashes returns False if its input doesn't contain "Page hash".
    /// </summary>
    [TestMethod]
    public void HashUtilPageHashesNotPresent()
    {
        List<string> lines =
        [
            @"File [0001] : D:\RS\OS\foo.exe",
            @"Algorithm : 0x800c",
            @"Image hash: F1325F7A2E2571DF0E0B347A8A95041596F385F237D73900C1A5B121DA874DF5",
        ];
        Assert.IsFalse(HashUtilWrapper.HasPageHashes(lines));
    }

    /// <summary>
    /// Checks if created instance is initialized with the passed values.
    /// </summary>
    [TestMethod]
    public void InfResignDataConstructorSucceedsOnProperFormat()
    {
        ResignData resignData = new("huh", "bar");
        Assert.AreEqual("huh", resignData.Source);
        Assert.AreEqual("bar", resignData.Destination);
    }

    /// <summary>
    /// Checks if constructor throws exception when source is null.
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void InfResignDataConstructorThrowsOnNullSource()
    {
        new ResignData(null, "bar");
    }

    /// <summary>
    /// Checks if constructor throws exception when source is empty.
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void InfResignDataConstructorThrowsOnEmptySource()
    {
        new ResignData(string.Empty, "bar");
    }

    /// <summary>
    /// Checks if constructor throws exception when destination is null.
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void InfResignDataConstructorThrowsOnNullDestination()
    {
        new ResignData("huh", null);
    }

    /// <summary>
    /// Checks if constructor throws exception when destination is empty.
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void InfResignDataConstructorThrowsOnEmptyDestination()
    {
        new ResignData("huh", string.Empty);
    }

    /// <summary>
    /// Checks if constructor throws exception when path to folder conataining inf files to sign is null.
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void OemInfResignLibConstructorThrowsOnNullInfList()
    {
        new OemInfResignLib(null, "dest", OptionsConstants.OemScenario, null);
    }

    /// <summary>
    /// Checks if constructor throws exception when path to folder conataining inf files to sign is empty.
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void OemInfResignLibConstructorThrowsOnEmptyInfPath()
    {
        new OemInfResignLib(" ", "dest", OptionsConstants.OemScenario, null);
    }

    /// <summary>
    /// Checks if constructor throws exception when folder conataining inf files to sign is not found.
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(System.IO.DirectoryNotFoundException))]
    public void OemInfResignLibConstructorThrowsOnNonExistingFiles()
    {
        new OemInfResignLib("fluffy", "dest", OptionsConstants.OemScenario, null);
    }

    /// <summary>
    /// Checks if Resign throws exception if the passed scenario is other than OptionsConstants.OemScenario.
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(AggregateException))]
    public void OemInfResignLibConstructorThrowsOnOemScenarioUnknown()
    {
        var infFolder1 = @$"{TestContext!.TestRunDirectory}\Inf\InfFolder1";
        var infFolder2 = @$"{TestContext!.TestRunDirectory}\Inf\InfFolder2";

        Directory.CreateDirectory(infFolder1);
        Directory.CreateDirectory(infFolder2);

        File.Create(@$"{infFolder1}\Test1.inf");
        File.Create(@$"{infFolder2}\Test2.inf");

        OemInfResignLib oemInfResignLib = new($@"{TestContext!.TestRunDirectory}\Inf", "dest", "something", null)
        {
            HashUtilPath = "",
            Inf2CatPath = "",

            Urtrun64Path = @"c:\urt\run\64.cmd"
        };

        try
        {
            oemInfResignLib.Resign();
        }
        catch (AggregateException aggregateException)
        {
            ReadOnlyCollection<Exception> innerExceptions = aggregateException.Flatten().InnerExceptions;
            foreach (Exception innerException in innerExceptions)
            {
                Assert.IsTrue(innerException is ArgumentOutOfRangeException);
                Assert.IsTrue(innerException.Message.Contains("oemScenario", StringComparison.OrdinalIgnoreCase));
            }
            throw;
        }
    }

    /// <summary>
    /// Checks if constructor throws exception when destination folder is under source folder.
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentOutOfRangeException))]
    public void OemInfResignLibConstructorThrowsOnNestedFolders()
    {
        new OemInfResignLib(Variables.Temp, Path.Combine(Variables.Temp, "subfolder"), "something", null);
    }

    /// <summary>
    /// Checks if created instance is initialized with the passed value.
    /// </summary>
    [TestMethod]
    public void Inf2CatWrapperToolPath()
    {
        Inf2CatWrapper testWrapper = new(PathToTestAssembly, PathToTestAssembly, "x86");
        Assert.IsTrue(string.Equals(testWrapper.ToolPath, PathToTestAssembly, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Checks if Inf2CatWrapper throws exception if the passed target architecture is invalid.
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(Inf2CatWrapperException))]
    public void Inf2CatWrapperThrowsWhenTargetArchInvalid()
    {
        Inf2CatWrapper testWrapper = new(Variables.Temp, Variables.Temp, "fluffy");
    }

    /// <summary>
    /// Checks if Inf2Cat throws exception if the tool is not found.
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(Inf2CatWrapperException))]
    public void Inf2CatWrapperThrowsWhenToolNotFound()
    {
        Inf2CatWrapper testWrapper = new(Variables.Temp, Variables.Temp, "x86");
        testWrapper.Inf2Cat("fluffy");
    }

}