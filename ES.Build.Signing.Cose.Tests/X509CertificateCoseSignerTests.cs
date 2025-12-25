// <copyright file="X509CertificateCoseSignerTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Cose.Tests;

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using ES.Build.Certificates;
using ES.Build.Signing.Cose;

[TestClass]
public class X509CertificateCoseSignerTests : CoseSignerBaseTests
{
    [ClassInitialize]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0060:Remove unused parameter", Justification = "<Pending>")]
    public static void ClassSetup(TestContext context)
    {
        TrustRoot = CertificateRequestHelper.CreateRsaTestCertificate("CN=Test")!;
        Instance = new X509CertificateCoseSigner(TrustRoot);
    }

    [TestMethod]
    public void Constructor_WithValidCertificate_ShouldInitialize()
    {
        // Arrange
        using X509Certificate2 certificate = CertificateRequestHelper.CreateRsaTestCertificate("CN=Test");

        // Act
        X509CertificateCoseSigner signer = new(certificate);

        // Assert
        Assert.IsNotNull(signer);
    }

    [TestMethod]
    [ExpectedException(typeof(CryptographicException))]
    public void Constructor_WithCertificateWithoutPrivateKey_ShouldThrowCryptographicException()
    {
        // Arrange
        X509Certificate2 certificate = X509CertificateLoader.LoadCertificate(CertificateRequestHelper.CreateRsaTestCertificate("CN=Test").Export(X509ContentType.Cert));

        // Act
        _ = new X509CertificateCoseSigner(certificate);

        // Assert is handled by ExpectedException
    }
}
