// ----------------------------------------------------------------------------------------
// <copyright file="DeferredSignTest.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using Microsoft.Build.Signing;
    using Microsoft.Build.Signing.Razzle;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System;
    //using System.IO; Use Long versions of Path, Directory, and File
    using System.Collections.Generic;
    using System.Linq;
    using VisualStudio.TestTools.UnitTesting;
    using DeferredSignRazzle = Microsoft.Build.Signing.Razzle.DeferredSign;

    [TestClass]
    public sealed class DeferredSignTest
    {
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
        }

        [TestCleanup]
        public void CleanupOnTestExit()
        {
            Environment.SetEnvironmentVariable(DeferredSignRazzle.WsdDelaySign, null);
        }

        [TestMethod]
        [DeploymentItem("TestData\\SigningFilterOptions.json")]
        public void DeferredFilterSanityTest()
        {
            DeferredFilterMainPathTest("SigningFilterOptions.json");
        }

        [TestMethod]
        public void DeferredSigningFilterOptionsNonExistingConfigFileProceedSilently()
        {
            // proceeded silently 
            new DeferredSignRazzle("DoesNotExist.json").FilterSignInfos(this.GetSignFilesForSanityTest());
        }

        [TestMethod]
        [DeploymentItem("TestData\\SigningFilterOptions.json")]
        public void IsEnabledReturnsFalseWhenEnvironmentVariableIsNotSet()
        {
            DeferredSignRazzle deferedSignRazzle = new DeferredSignRazzle("SigningFilterOptions.json");

            Environment.SetEnvironmentVariable(DeferredSignRazzle.WsdDelaySign, null);
            Assert.IsFalse(deferedSignRazzle.IsEnabled());

            Environment.SetEnvironmentVariable(DeferredSignRazzle.WsdDelaySign, "  ");
            Assert.IsFalse(deferedSignRazzle.IsEnabled());

            Environment.SetEnvironmentVariable(DeferredSignRazzle.WsdDelaySign, String.Empty);
            Assert.IsFalse(deferedSignRazzle.IsEnabled());
        }

        [TestMethod]
        [DeploymentItem("TestData\\SigningFilterOptions.json")]
        public void IsEnabledReturnsTrueWhenEnvVariableAndConfigExists()
        {
            Environment.SetEnvironmentVariable(DeferredSignRazzle.WsdDelaySign, "true");
            DeferredSignRazzle deferedSignRazzle = new DeferredSignRazzle("SigningFilterOptions.json");
            Assert.IsTrue(deferedSignRazzle.IsEnabled());
        }

        [TestMethod]
        [DeploymentItem("TestData\\SigningFilterOptions.json")]
        public void IsEnabledReturnsFalseWhenConfigExistsButNotEnvVariable()
        {
            Environment.SetEnvironmentVariable(DeferredSignRazzle.WsdDelaySign, null);
            DeferredSignRazzle deferedSignRazzle = new DeferredSignRazzle("SigningFilterOptions.json");
            Assert.IsFalse(deferedSignRazzle.IsEnabled());
        }

        [TestMethod]
        public void IsEnabledReturnsFalseWhenConfigDoesNotExist()
        {
            Environment.SetEnvironmentVariable(DeferredSignRazzle.WsdDelaySign, "true");
            DeferredSignRazzle deferedSignRazzle = new DeferredSignRazzle("file_should_never_exist.json");
            Assert.IsFalse(deferedSignRazzle.IsEnabled());
        }

        [TestMethod]
        [DeploymentItem("TestData\\SigningFilterOptions_Empty_json.json")]
        public void IsEnabledReturnsTrueWhenConfigExistsButEmptyJson()
        {
            Environment.SetEnvironmentVariable(DeferredSignRazzle.WsdDelaySign, "true");
            DeferredSignRazzle deferedSignRazzle = new DeferredSignRazzle("SigningFilterOptions_Empty_json.json");
            Assert.IsTrue(deferedSignRazzle.IsEnabled());

            deferedSignRazzle.FilterSignInfos(this.GetSignFilesForSanityTest());
        }

        [TestMethod]
        [DeploymentItem("TestData\\SigningFilterOptions_Empty.json")]
        public void IsEnabledReturnsTrueWhenConfigExistsButEmpty()
        {
            Environment.SetEnvironmentVariable(DeferredSignRazzle.WsdDelaySign, "true");
            DeferredSignRazzle deferedSignRazzle = new DeferredSignRazzle("SigningFilterOptions_Empty.json");
            Assert.IsTrue(deferedSignRazzle.IsEnabled());
            
            deferedSignRazzle.FilterSignInfos(this.GetSignFilesForSanityTest());
        }

        private IEnumerable<SignInfo> GetSignFilesForSanityTest()
        {
            return new List<SignInfo> {
                new SignInfo("Test1.dll"), new SignInfo("Test2.dll"), new SignInfo("Test3.bin"), new SignInfo("Test4.dat")
            };
        }

        private void DeferredFilterMainPathTest(string signingOptionsFilePath)
        {
            IEnumerable<SignInfo> filesToSign = GetSignFilesForSanityTest();

            DeferredSignRazzle deferedSignRazzle = new DeferredSignRazzle(signingOptionsFilePath);

            IEnumerable<SignInfo> filteredFiles = deferedSignRazzle.FilterSignInfos(filesToSign);

            Assert.AreEqual<int>(2, filteredFiles.Count());

            //Only Test1.dll and Test2.dll files should remain in the list.
            Assert.IsTrue(filteredFiles.Any(e => e.FileName.EqualsIgnoreCase("Test1.dll")));
            Assert.IsTrue(filteredFiles.Any(e => e.FileName.EqualsIgnoreCase("Test2.dll")));

            Assert.IsFalse(filteredFiles.Any(e => e.FileName.EqualsIgnoreCase("Test3.bin")));
        }
    }
}