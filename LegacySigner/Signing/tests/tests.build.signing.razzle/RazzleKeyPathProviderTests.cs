// ----------------------------------------------------------------------------------------
// <copyright file="RazzleKeyPathProviderTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using System;
    //using System.IO; Use Long versions of Path, Directory, and File
    using System.Runtime.Serialization;
    using Microsoft.Build.Signing.Razzle;
    using VisualStudio.TestTools.UnitTesting;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    [TestClass]
    [DeploymentItem("TestData\\TestVersions.xml")]
    public sealed class RazzleKeyPathProviderTests
    {
        private const string TestVersions = "TestVersions.xml";

        private string[] TestRootPath = { "%TEMP%" };

        private const string KeyName = "Test";

        private const string KeyFileName = "SnTestsKey.snk";

        private RazzleKeyPathProvider testProvider;

        [TestInitialize]
        public void TestInitialize()
        {
            this.testProvider = new RazzleKeyPathProvider(TestVersions, TestRootPath, KeyName);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void ConstructorThrowsWhenVersionsFileNull()
        {
            this.testProvider = new RazzleKeyPathProvider(null, TestRootPath, KeyName);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void ConstructorThrowsWhenKeyFileSearchPathsNull()
        {
            this.testProvider = new RazzleKeyPathProvider(TestVersions, null, KeyName);
        }

        [TestMethod]
        public void ConstructorDoesNotThrowWhenAlternateKeyNull()
        {
            this.testProvider = new RazzleKeyPathProvider(TestVersions, TestRootPath, null);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void GetKeyPathThrowsWhenKeyNull()
        {
            this.testProvider.GetKeyPath(null);
        }

        [TestMethod]
        [ExpectedException(typeof(System.IO.FileNotFoundException))]
        public void GetKeyPathThrowsWhenVersionsNotFound()
        {
            this.testProvider = new RazzleKeyPathProvider("foo", new string[] { }, KeyName);
            this.testProvider.GetKeyPath(KeyName);
        }

        [TestMethod]
        [DeploymentItem("TestData\\TestFakeSchema.xml")]
        [ExpectedException(typeof(SerializationException))]
        public void GetKeyPathThrowsWhenSchemaBad()
        {
            this.testProvider = new RazzleKeyPathProvider("TestFakeSchema.xml", TestRootPath, KeyName);
            this.testProvider.GetKeyPath(KeyName);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void GetKeyPathThrowsWhenKeyNotFound()
        {
            this.testProvider.GetKeyPath("foo");
        }

        [TestMethod]
        public void GetKeyPathReturnsCorrectly()
        {
            var keyName = KeyName;
            var fileName = Environment.ExpandEnvironmentVariables(LongPath.Combine(TestRootPath[0], KeyFileName));
            try
            {
                System.IO.File.WriteAllText(fileName, "random file content");
                Assert.AreEqual(fileName, this.testProvider.GetKeyPath(KeyName), "Key path did not correctly return path to '{0}' for '{1}'.", KeyFileName, keyName);
            }
            finally
            {
                if (System.IO.File.Exists(fileName))
                {
                    System.IO.File.Delete(fileName);
                }
            }
        }

        [TestMethod]
        public void GetKeyPathReturnsAltKeyCorrectly()
        {
            var fileName = Environment.ExpandEnvironmentVariables(LongPath.Combine(TestRootPath[0], KeyFileName));
            var keyName = "windows";
            try
            {
                System.IO.File.WriteAllText(fileName, "random file content");
                Assert.AreEqual(fileName, this.testProvider.GetKeyPath(keyName), "Key path did not correctly return path to '{0}' for '{1}'.", KeyFileName, keyName);
            }
            finally
            {
                if (System.IO.File.Exists(fileName))
                {
                    System.IO.File.Delete(fileName);
                }
            }
        }
    }
}
