// ----------------------------------------------------------------------------------------
// <copyright file="ScenarioHandleTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Tests
{
    using System;
    using Microsoft.Build.Signing;
    using VisualStudio.TestTools.UnitTesting;

    [TestClass]
    public sealed class ScenarioHandleTests
    {
        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void ConstructorThrowsWhenScenarioNull()
        {
            ScenarioHandle scenarioHandle = new ScenarioHandle(null);
        }
    }
}
