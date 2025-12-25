// ---------------------------------------------------------------------------
// <copyright file="OemCabResignLibTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.OemResign.Tests
{
    using System;
    using System.Collections.Generic;
    using VisualStudio.TestTools.UnitTesting;
    using Microsoft.Internal.Windows.Tools.Signing.OemResign;
    using Microsoft.Internal.Windows.Tools.Signing.OemCabResign;
    using Microsoft.Internal.Windows.Tools.Signing.OemInfResign;

    [TestClass]
    public class OemCabResignLibTests
    {
        public static string PathToTestAssembly {
            get;
            set;
        }

        public static string TempPath { get; set; }

        [ClassCleanup]
        public static void ClassCleanup()
        {
        }

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            PathToTestAssembly = new System.Uri(System.Reflection.Assembly.GetExecutingAssembly().EscapedCodeBase).LocalPath;
            TempPath = Environment.GetEnvironmentVariable("TEMP");
            if (string.IsNullOrWhiteSpace(TempPath))
            {
                throw new Exception("Environment variable TEMP must be defined");
            }
        }

        [TestMethod]
        public void ResignDataConstructorSucceedsOnProperFormat()
        {
            var resignData = new OemCabResignLib.ResignData("huh", "bar");
            Assert.AreEqual("huh", resignData.SourceFile);
            Assert.AreEqual("bar", resignData.DestinationFile);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void ResignDataConstructorThrowsOnNullSource()
        {
            new OemCabResignLib.ResignData(null, "bar");
        }
        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void ResignDataConstructorThrowsOnEmptySource()
        {
            new OemCabResignLib.ResignData(string.Empty, "bar");
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void ResignDataConstructorThrowsOnNullDestination()
        {
            new OemCabResignLib.ResignData("huh", null);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void ResignDataConstructorThrowsOnEmptyDestination()
        {
            new OemCabResignLib.ResignData("huh", string.Empty);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void OemCabResignLibConstructorThrowsOnNullCabList()
        {
            new OemCabResignLib(null, "dest", "phone");
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentOutOfRangeException))]
        public void OemCabResignLibConstructorThrowsOnEmptyCabList()
        {
            new OemCabResignLib(new List<string>(), "dest", "phone");
        }

        [TestMethod]
        [ExpectedException(typeof(System.IO.FileNotFoundException))]
        public void OemCabResignLibConstructorThrowsOnNonExistingFiles()
        {
            new OemCabResignLib(new List<string>() {"fluffy"}, "dest", "phone");
        }

        [TestMethod]
        public void SignerWrapperToolPath()
        {
            var testWrapper = new SignerWrapper(PathToTestAssembly);
            Assert.IsTrue(string.Equals(testWrapper.ToolPath, PathToTestAssembly, StringComparison.OrdinalIgnoreCase));
        }

        [TestMethod]
        [ExpectedException(typeof(SignerWrapperException))]
        public void SignerWrapperThrowsWhenToolNotFound()
        {
            var testWrapper = new SignerWrapper(TempPath);
            testWrapper.SignFile("foo", "phone");
        }


        [TestMethod]
        public void HashUtilWrapperToolPath()
        {
            var testWrapper = new HashUtilWrapper(PathToTestAssembly);
            Assert.IsTrue(string.Equals(testWrapper.ToolPath, PathToTestAssembly, StringComparison.OrdinalIgnoreCase));
        }

        [TestMethod]
        [ExpectedException(typeof(HashUtilWrapperException))]
        public void HashUtilWrapperThrowsWhenToolNotFound()
        {
            var testWrapper = new HashUtilWrapper(TempPath);
            testWrapper.FileHasPageHashes("foo");
        }

        [TestMethod]
        public void MakeCatWrapperToolPath()
        {
            var testWrapper = new MakeCatWrapper(PathToTestAssembly);
            Assert.IsTrue(string.Equals(testWrapper.ToolPath, PathToTestAssembly, StringComparison.OrdinalIgnoreCase));
        }

        [TestMethod]
        [ExpectedException(typeof(MakeCatWrapperException))]
        public void MakeCatWrapperThrowsWhenToolNotFound()
        {
            var testWrapper = new MakeCatWrapper(TempPath);
            testWrapper.MakeCat("fluffy");
        }

        [TestMethod]
        public void ResignPolicyOemScenarioSaved()
        {
            var oemScenario = "phone";
            var resignPolicy = new ResignPolicy(oemScenario);
            Assert.AreEqual(oemScenario, resignPolicy.OemScenario);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentOutOfRangeException))]
        public void ResignPolicyThrowsWhenScenarioNotPhone()
        {
            new ResignPolicy("fluffy");
        }

        [TestMethod]
        public void HashUtilToolErrorDetected()
        {
            var lines = new List<string>
            {
                @"Error[0x80070002]: FindFirstFileW() failed."
            };
            Assert.IsTrue(HashUtilWrapper.HasErrors(lines));
        }

        [TestMethod]
        public void HashUtilToolNoErrorDetected()
        {
            var lines = new List<string>
            {
                @"File [0001] : D:\RS\OS\foo.exe",
                @"Algorithm : 0x800c",
                @"Image hash: F1325F7A2E2571DF0E0B347A8A95041596F385F237D73900C1A5B121DA874DF5",
            };
            Assert.IsFalse(HashUtilWrapper.HasErrors(lines));
        }

        [TestMethod]
        public void HashUtilPageHashesPresent()
        {
            var lines = new List<string>
            {
                @"File [0001] : D:\RS\OS\foo.exe",
                @"Algorithm : 0x800c",
                @"Image hash: F1325F7A2E2571DF0E0B347A8A95041596F385F237D73900C1A5B121DA874DF5",
                @"Page hash: 0x00000000 884643F92E96C1C9057EC622C06F937FAC53CAF201A047F45B07AC04A394C593",
                @"0x00040000 76746D8532E36EAD8BF0E43179DFC9C11AC6B8B5E60C76BA81422D0DB1E2959F",
                @"0x00140000 78025B0E99B11AE482F6EC1BEF16F267AEA3C189D8EB668B068B2F4D9CDB500B",
                @"0x00240000 D8B7F141C237F5246BB5B524BCC2AE8A37FEEB05938E70045C673B6AC783700B",
            };
            Assert.IsTrue(HashUtilWrapper.HasPageHashes(lines));
        }

        [TestMethod]
        public void HashUtilPageHashesNotPresent()
        {
            var lines = new List<string>
            {
                @"File [0001] : D:\RS\OS\foo.exe",
                @"Algorithm : 0x800c",
                @"Image hash: F1325F7A2E2571DF0E0B347A8A95041596F385F237D73900C1A5B121DA874DF5",
            };
            Assert.IsFalse(HashUtilWrapper.HasPageHashes(lines));
        }

        //Tests for OEMInfResign.lib
        [TestMethod]
        public void InfResignDataConstructorSucceedsOnProperFormat()
        {
            var resignData = new OemInfResignLib.ResignData("huh", "bar");
            Assert.AreEqual("huh", resignData.SourceFolder);
            Assert.AreEqual("bar", resignData.DestinationFolder);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void InfResignDataConstructorThrowsOnNullSource()
        {
            new OemInfResignLib.ResignData(null, "bar");
        }
        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void InfResignDataConstructorThrowsOnEmptySource()
        {
            new OemInfResignLib.ResignData(string.Empty, "bar");
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void InfResignDataConstructorThrowsOnNullDestination()
        {
            new OemInfResignLib.ResignData("huh", null);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void InfResignDataConstructorThrowsOnEmptyDestination()
        {
            new OemInfResignLib.ResignData("huh", string.Empty);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void OemInfResignLibConstructorThrowsOnNullInfList()
        {
            new OemInfResignLib(null, "dest", "phone", null);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void OemInfResignLibConstructorThrowsOnEmptyInfPath()
        {
            new OemInfResignLib(" ", "dest", "phone", null);
        }

        [TestMethod]
        [ExpectedException(typeof(System.IO.DirectoryNotFoundException))]
        public void OemInfResignLibConstructorThrowsOnNonExistingFiles()
        {
            new OemInfResignLib("fluffy", "dest", "phone", null);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentOutOfRangeException))]
        public void OemInfResignLibConstructorThrowsOnEomScenarioUnknown()
        {
             new OemInfResignLib(TempPath, "dest", "something", null);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentOutOfRangeException))]
        public void OemInfResignLibConstructorThrowsOnNestedFolders()
        {
            new OemInfResignLib(TempPath, TempPath + "\\subfolder", "something", null);
        }
        [TestMethod]
        public void Inf2CatWrapperToolPath()
        {
            var testWrapper = new Inf2CatWrapper(PathToTestAssembly, PathToTestAssembly, "x86");
            Assert.IsTrue(string.Equals(testWrapper.ToolPath, PathToTestAssembly, StringComparison.OrdinalIgnoreCase));
        }

        [TestMethod]
        [ExpectedException(typeof(Inf2CatWrapperException))]
        public void Inf2CatWrapperThrowsWhenTargetArchInvalid()
        {
            var testWrapper = new Inf2CatWrapper(TempPath, TempPath, "fluffy");
        }

        [TestMethod]
        [ExpectedException(typeof(Inf2CatWrapperException))]
        public void Inf2CatWrapperThrowsWhenToolNotFound()
        {
            var testWrapper = new Inf2CatWrapper(TempPath,TempPath, "x86");
            testWrapper.Inf2Cat("fluffy");
        }
    }
}