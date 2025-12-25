// ----------------------------------------------------------------------------------------
// <copyright file="SnVerifierTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using System;
    using System.IO;
    using Autofac.Extras.Moq;
    using Build.Utilities;
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Build.Signing;
    using Microsoft.Build.Signing.Razzle;
    using Moq;
    using VisualStudio.TestTools.UnitTesting;

    [TestClass]
    public sealed class SnVerifierTests
    {
        private const string UrtVersion = "4.5";

        private AutoMock BaseAutoMock { get; set; }

        [TestInitialize]
        public void TestInitialize()
        {
            BaseAutoMock = AutoMock.GetLoose();
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void VerifyThrowsWhenFileNull()
        {
            var testVerifier = BaseAutoMock.Create<SnVerifier>();
            testVerifier.VerifyFileSigned(null, UrtVersion);
        }
        
        [TestMethod]
        [ExpectedException(typeof(FileNotFoundException))]
        public void VerifyThrowsWhenFileNotExists()
        {
            var testVerifier = BaseAutoMock.Create<SnVerifier>();
            testVerifier.VerifyFileSigned("foo", UrtVersion);
        }

        [TestMethod]
        public void VerifyReturnsTrueWhenSuccessful()
        {
            BaseAutoMock.Mock<IProcessExecutor>()
                .Setup(x => x.Execute(It.IsAny<Action<string>>(), It.IsAny<string>(), It.IsAny<string>()))
                .Returns(new ProcessResult(null, null, 0, null));
            var testVerifier = BaseAutoMock.Create<SnVerifier>();
            Assert.IsTrue(testVerifier.VerifyFileSigned(LongPath.GetTempFileName(), UrtVersion), "Verify did not return true.");
        }

        [TestMethod]
        public void VerifyReturnsFalseWhenFailed()
        {
            BaseAutoMock.Mock<IProcessExecutor>()
                .Setup(x => x.Execute(It.IsAny<Action<string>>(), It.IsAny<string>(), It.IsAny<string>()))
                .Returns(new ProcessResult(null, null, -1, null));
            var testVerifier = BaseAutoMock.Create<SnVerifier>();
            Assert.IsFalse(testVerifier.VerifyFileSigned(LongPath.GetTempFileName(), UrtVersion), "Verify did not return false.");
        }
    }
}
