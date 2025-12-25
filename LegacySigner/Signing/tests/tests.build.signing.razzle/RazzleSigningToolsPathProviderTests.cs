// ----------------------------------------------------------------------------------------
// <copyright file="RazzleSigningToolsPathProviderTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using Microsoft.Build.Signing.Razzle;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using Microsoft.VisualStudio.TestTools.UnitTesting;
    using System;
    using System.Collections.Generic;
    using System.Reflection;

    [TestClass]
    [DeploymentItem("TestData\\TestVersions.xml")]
    public sealed class RazzleSigningToolsPathProviderTests
    {
        [TestMethod]
        public void ValidValuesPass32()
        {
            var provider = new RazzleSigningToolsPathProvider();
            string[] urtRunVersions = { "4.LaTest", "4.5", "4.3", "4.0", "2.0", "1.1" };

            for (int i = 0; i < urtRunVersions.Length; i++)
            {
                try
                {
                    Assert.AreNotEqual("AnyString", provider.SnToolPath(urtRunVersions[i])); // In other words, getting any string back is success
                }
                catch (FatalError) { } // FatalError is expected because we probably don't have a valid path for ToolLocator
            }
        }

        [TestMethod]
        public void InvalidValuesThrow32()
        {
            var provider = new RazzleSigningToolsPathProvider();
            string[] urtRunVersions = { "4.blah", "3.5", "2" };

            for (int i = 0; i < urtRunVersions.Length; i++)
            {
                try
                {
                    Assert.AreEqual("AnyString", provider.SnToolPath(urtRunVersions[i])); // Getting any string back means we failed
                }
                catch (NotSupportedException) { } // If we fail to throw this, ToolLocator will probably throw a FatalError
            }
        }

        [TestMethod]
        public void ValidValuesPass64()
        {
            var provider = new RazzleSigningToolsPathProvider();
            string[] urtRunVersions = { "4.LaTest", "4.5", "4.3", "4.0" };

            for (int i = 0; i < urtRunVersions.Length; i++)
            {
                try
                {
                    Assert.AreNotEqual("AnyString", provider.Sn64ToolPath(urtRunVersions[i])); // In other words, getting any string back is success
                }
                catch (FatalError) { } // FatalError is expected because we probably don't have a valid path for ToolLocator
            }
        }

        [TestMethod]
        public void InvalidValuesThrow64()
        {
            var provider = new RazzleSigningToolsPathProvider();
            string[] urtRunVersions = { "4.blah", "3.5", "2.0" };

            for (int i = 0; i < urtRunVersions.Length; i++)
            {
                try
                {
                    Assert.AreEqual("AnyString", provider.Sn64ToolPath(urtRunVersions[i])); // Getting any string back means we failed
                }
                catch (NotSupportedException) { } // If we fail to throw this, ToolLocator will probably throw a FatalError
            }
        }

        [TestMethod]
        [DeploymentItem("TestData\\generated_toolpaths.json")]
        public void GetToolPaths()
        {
            Dictionary<string, string> keyValuePairs = new Dictionary<string, string>()
            {
                ["SIGNTOOL"] = "SignToolPath",
                ["COSESIGNTOOL"] = "CoseSignToolPath",
                ["NUGET"] = "NugetExePath",
                ["VSIXSIGNTOOL"] = "VsixSignToolPath",
                ["ESRPCLIENT"] = "EsrpClientPath"
            };

            try
            {
                Environment.SetEnvironmentVariable("ToolDefinitionsPath", Environment.CurrentDirectory);

                foreach (var kvp in keyValuePairs)
                {
                    string moniker = kvp.Key;
                    string methodName = kvp.Value;

                    var provider = new RazzleSigningToolsPathProvider();
                    string expectedString = Environment.ExpandEnvironmentVariables($"%TEMP%\\{moniker}");

                    MethodInfo method = provider.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);

                    string signToolPath = (string)method.Invoke(provider, Array.Empty<object>());

                    Assert.AreEqual(expectedString, signToolPath);
                }
            }
            finally
            {
                Environment.SetEnvironmentVariable("ToolDefinitionsPath", null);
            }
        }
    }
}
