// ----------------------------------------------------------------------------------------
// <copyright file="ScenarioDescriptionTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Tests
{
    using System;
    using Microsoft.Build.Signing;
    using VisualStudio.TestTools.UnitTesting;

    [TestClass]
    public sealed class ScenarioDescriptionTests
    {
        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void ConstructorThrowsWhenScenarioNameNull()
        {
            ScenarioDescription description = new ScenarioDescription(null);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void ConstructorThrowsWhenEkuTypeNull()
        {
            ScenarioDescription description = new ScenarioDescription(null, AlgorithmType.Sha2, HashType.File);
        }
    }
}
