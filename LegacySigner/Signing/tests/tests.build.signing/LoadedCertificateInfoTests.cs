// ----------------------------------------------------------------------------------------
// <copyright file="LoadedCertificateInfoTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Tests
{
    using Microsoft.Build.Signing;
    using VisualStudio.TestTools.UnitTesting;

    [TestClass]
    public sealed class LoadedCertificateInfoTests
    {
        [TestMethod]
        public void LoadedCertificateInfoExtensionDoesNotSupportPrivateKey()
        {
            var noPrivateKey = new LoadedCertificateInfo() { CertificatePath = "foo.bar" };
            Assert.IsFalse(noPrivateKey.HasPrivateKey);
        }

        [TestMethod]
        public void LoadedCertificateInfoExtensionSupportsPrivateKey()
        {
            var noPrivateKey = new LoadedCertificateInfo() { CertificatePath = "foo.pfx" };
            Assert.IsTrue(noPrivateKey.HasPrivateKey);
        }

        [TestMethod]
        public void LoadedCertificateInfoNoExtension()
        {
            var noPrivateKey = new LoadedCertificateInfo() { CertificatePath = "foo" };
            Assert.IsFalse(noPrivateKey.HasPrivateKey);
        }
    }
}
