// ----------------------------------------------------------------------------------------
// <copyright file="RazzleKeyPathProviderTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    //using System.IO; Use Long versions of Path, Directory, and File
    using Microsoft.Build.Signing;
    using Microsoft.Build.Signing.Razzle;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using Microsoft.VisualStudio.TestTools.UnitTesting;

    [TestClass]
    [DeploymentItem("TestData\\build.config")]
    [DeploymentItem("TestData\\merge.pl")]
    public sealed class BuildConfigProviderTests
    {
        [TestMethod]
        [ExpectedException(typeof(System.IO.FileNotFoundException))]
        public void BuildConfigGetsThrowsOnNoFile()
        {
            var buildConfig = new BuildConfigProvider(new List<string>() { "notfound.txt" }) as IBuildConfigProvider;
        }

        [TestMethod]
        public void BuildConfigOneEntryExists()
        {
            var buildConfig = new BuildConfigProvider(new List<string>() { "notfound.txt", "build.config" }) as IBuildConfigProvider;
            Assert.IsTrue(buildConfig != null);
        }

        [TestMethod]
        public void BuildConfigGetsEntry()
        {
            var buildConfig = new BuildConfigProvider(new List<string>() { "build.config" }) as IBuildConfigProvider;
            var policy = buildConfig.GetConfig("signing.policy.name");
            Assert.AreEqual(policy, "Test");
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void BuildConfigThrowsWhenKeyNotFound()
        {
            var buildConfig = new BuildConfigProvider(new List<string>() { "build.config" }) as IBuildConfigProvider;
            var notfound = buildConfig.GetConfig("notfoundkey");
        }

        [TestMethod]
        public void BuildConfigReturnsDefaultOnKeyNotFound()
        {
            var defaultValue = "default";
            var buildConfig = new BuildConfigProvider(new List<string>() { "build.config" }) as IBuildConfigProvider;
            var notfound = buildConfig.GetConfig("notfoundkey", defaultValue);
            Assert.AreEqual(notfound, defaultValue);
        }
    }
}
