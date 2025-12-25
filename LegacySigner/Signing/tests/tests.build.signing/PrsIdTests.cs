// ----------------------------------------------------------------------------------------
// <copyright file="PrsIdTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Tests
{
    using Microsoft.Build.Signing;
    using VisualStudio.TestTools.UnitTesting;

    [TestClass]
    public sealed class PrsIdTests
    {
        [TestMethod]
        public void EqualsReturnsCorrectly()
        {
            PrsId prsId1 = new PrsId { Id = 500, Policy = "Preproduction" };
            PrsId prsId2 = new PrsId { Id = 500, Policy = "Preproduction" };

            Assert.AreEqual(prsId1, prsId2, "Equals does not return correctly.");
        }
    }
}
