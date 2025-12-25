// <copyright file="SignCertInstallerWorkflowTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Tests
{
    using ES.Build.Signing.SignCertInstaller.Telemetry;
    using Microsoft.VisualStudio.TestTools.UnitTesting;

    using KVP = KeyValuePair<string, string>;

    [TestClass]
    public sealed class SignCertInstallerWorkflowTests
    {
        [TestMethod]
        public void SignCertInstallerWorkflowTestProperties()
        {
            SignCertInstallerWorkflow workflow = new(Guid.NewGuid());

            IEnumerable<KVP> properties = workflow.GetProperties();

            Assert.IsNotNull(properties);

            // Default properties from library
            this.AssertContainsKeyIgnoreCase(properties, "BuildId");
            this.AssertContainsKeyIgnoreCase(properties, "PlatformId");
            this.AssertContainsKeyIgnoreCase(properties, "BuildEngine");

            // Custom properties
            this.AssertContainsKeyIgnoreCase(properties, "Branch");
            this.AssertContainsKeyIgnoreCase(properties, "Revision");
            this.AssertContainsKeyIgnoreCase(properties, "Flavor");
            this.AssertContainsKeyIgnoreCase(properties, "RelatedActivityId");
            this.AssertContainsKeyIgnoreCase(properties, "UserName");
            this.AssertContainsKeyIgnoreCase(properties, "UserDomain");
        }

        private void AssertContainsKeyIgnoreCase(IEnumerable<KVP> properties, string key)
        {
            Assert.IsTrue(properties.Any(kvp => string.Equals(key, kvp.Key, StringComparison.OrdinalIgnoreCase)));
        }

    }
}
