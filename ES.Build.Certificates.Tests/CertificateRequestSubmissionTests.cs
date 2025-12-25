// <copyright file="CertificateRequestSubmissionTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Req

namespace ES.Build.Certificates.Tests;

using ES.Build.Signing.Data.Enums;

[TestClass]
public class CertificateRequestSubmissionTests : CertificateRequestTestBase
{
    [TestMethod]
    public void MergeWithNullSignedCertificateFails_Test()

    {
        EkuValueProvider ekuValueProvider = new(ResourceConstants.EkuValuesFilePath);
        CertificateInfoProvider certProvider = new(ekuValueProvider, Path.Combine(TestDataPath, TestCertInfoFolder));
        CertificateInfo certInfo = certProvider.GetAllCertificateInfos().FirstOrDefault();
        ICertificateRequestSubmission sub = CertificateRequestHelper.GenerateCertificateSubmission(certInfo);

        Assert.ThrowsException<ArgumentNullException>(() => sub.Merge(null));
    }

    [TestMethod]
    public void MergeWithValidSignedCertificate_Test()
    {
        EkuValueProvider ekuValueProvider = new(ResourceConstants.EkuValuesFilePath);
        CertificateInfoProvider certProvider = new(ekuValueProvider, Path.Combine(TestDataPath, TestCertInfoFolder));
        CertificateInfo certInfo = certProvider.GetAllCertificateInfos().FirstOrDefault();
        ICertificateRequestSubmission sub = CertificateRequestHelper.GenerateCertificateSubmission(certInfo);

        using X509Certificate2 root = CertificateRequestHelper.CreateRsaTestCertificate(UnitTestRootName);

        CertificateRequest request =
            CertificateRequest.LoadSigningRequestPem(
                sub.Request.CreateSigningRequestPem(),
                HashAlgorithmName.SHA256,
                CertificateRequestLoadOptions.UnsafeLoadCertificateExtensions,
                RSASignaturePadding.Pkcs1);

        // Sign public key and merge in private key
        using X509Certificate2 signedPub = request.Create(root, root.NotBefore, root.NotAfter, [1, 2, 3, 4]);
        X509Certificate2 mergedCertificate = sub.Merge(signedPub);

        // Assert cert not null
        Assert.IsNotNull(mergedCertificate);
    }

    [TestMethod]
    public void MergeMismatchedCertificatesFails_Test()
    {
        EkuValueProvider ekuValueProvider = new(ResourceConstants.EkuValuesFilePath);
        CertificateInfoProvider certProvider = new(ekuValueProvider, Path.Combine(TestDataPath, TestCertInfoFolder));
        CertificateInfo certInfo = certProvider.GetAllCertificateInfos().FirstOrDefault();
        ICertificateRequestSubmission sub = CertificateRequestHelper.GenerateCertificateSubmission(certInfo);

        using X509Certificate2 root = CertificateRequestHelper.CreateRsaTestCertificate(UnitTestRootName);

        // Load in a completely different certificate request/public key
        string differentReqPEM = File.ReadAllText(Path.Combine(OldRequestFolderPath, "3rdParty.req"));
        CertificateRequest request =
            CertificateRequest.LoadSigningRequestPem(differentReqPEM,
                HashAlgorithmName.SHA256,
                CertificateRequestLoadOptions.UnsafeLoadCertificateExtensions,
                RSASignaturePadding.Pkcs1);

        // Sign public key and attempt to merge in private key
        using X509Certificate2 signedPub = request.Create(root, root.NotBefore, root.NotAfter, new byte[] { 1, 2, 3, 4 });
        ArgumentException e = Assert.ThrowsException<ArgumentException>(() => sub.Merge(signedPub));
        Assert.AreEqual("The provided key does not match the public key for this certificate. (Parameter 'privateKey')", e.Message);
    }

    /// <summary>
    /// Test RSA submission creation with valid certificate info
    /// </summary>
    [TestMethod]
    public void RsaSubmissionCreationSuccess_Test()
    {
        EkuValueProvider ekuValueProvider = new(ResourceConstants.EkuValuesFilePath);
        CertificateInfoProvider certProvider = new(ekuValueProvider, Path.Combine(TestDataPath, TestCertInfoFolder));
        CertificateInfo certInfo = certProvider.GetAllCertificateInfos().FirstOrDefault();

        ICertificateRequestSubmission submission = CertificateRequestHelper.GenerateCertificateSubmission(certInfo);

        Assert.IsNotNull(submission);
        Assert.AreEqual(AlgorithmType.RSA, submission.SignatureAlgorithm);
        Assert.IsNotNull(submission.Request);
        Assert.AreEqual(certInfo.Subject.ToString(), submission.Request.SubjectName.Name);
    }

    /// <summary>
    /// Test RSA submission with custom key length
    /// </summary>
    [TestMethod]
    public void RsaSubmissionCustomKeyLength_Test()
    {
        EkuValueProvider ekuValueProvider = new(ResourceConstants.EkuValuesFilePath);
        CertificateInfoProvider certProvider = new(ekuValueProvider, Path.Combine(TestDataPath, TestCertInfoFolder));
        CertificateInfo certInfo = certProvider.GetAllCertificateInfos().FirstOrDefault();
        certInfo.KeyLength = 4096;

        ICertificateRequestSubmission submission = CertificateRequestHelper.GenerateCertificateSubmission(certInfo);

        Assert.IsNotNull(submission);
        Assert.AreEqual(4096, submission.Request.PublicKey.GetRSAPublicKey().KeySize);
    }

    /// <summary>
    /// Test RSA submission disposal
    /// </summary>
    [TestMethod]
    public void RsaSubmissionDisposal_Test()
    {
        EkuValueProvider ekuValueProvider = new(ResourceConstants.EkuValuesFilePath);
        CertificateInfoProvider certProvider = new(ekuValueProvider, Path.Combine(TestDataPath, TestCertInfoFolder));
        CertificateInfo certInfo = certProvider.GetAllCertificateInfos().FirstOrDefault();

        ICertificateRequestSubmission submission = CertificateRequestHelper.GenerateCertificateSubmission(certInfo);
        Assert.IsNotNull(submission);

        // Dispose should not throw
        submission.Dispose();
    }

    /// <summary>
    /// Test ECC submission creation with valid certificate info
    /// </summary>
    [TestMethod]
    public void ECDsaSubmissionCreationSuccess_Test()
    {
        EkuValueProvider ekuValueProvider = new(ResourceConstants.EkuValuesFilePath);
        CertificateInfoProvider certProvider = new(ekuValueProvider, Path.Combine(TestDataPath, TestCertInfoFolder));
        CertificateInfo certInfo = certProvider.GetAllCertificateInfos().FirstOrDefault();
        certInfo.AlgorithmType = AlgorithmType.Ecc;
        certInfo.HashAlgorithm = HashAlgorithm.Sha384;

        ICertificateRequestSubmission submission = CertificateRequestHelper.GenerateCertificateSubmission(certInfo);

        Assert.IsNotNull(submission);
        Assert.AreEqual(AlgorithmType.Ecc, submission.SignatureAlgorithm);
        Assert.IsNotNull(submission.Request);
        Assert.AreEqual(certInfo.Subject.ToString(), submission.Request.SubjectName.Name);
        Assert.IsNotNull(submission.Request.PublicKey.GetECDsaPublicKey());
    }

    /// <summary>
    /// Test ECC submission merge with valid signed certificate
    /// </summary>
    [TestMethod]
    public void ECDsaSubmissionMergeSuccess_Test()
    {
        EkuValueProvider ekuValueProvider = new(ResourceConstants.EkuValuesFilePath);
        CertificateInfoProvider certProvider = new(ekuValueProvider, Path.Combine(TestDataPath, TestCertInfoFolder));
        CertificateInfo certInfo = certProvider.GetAllCertificateInfos().FirstOrDefault();
        certInfo.AlgorithmType = AlgorithmType.Ecc;
        certInfo.HashAlgorithm = HashAlgorithm.Sha384;

        ICertificateRequestSubmission submission = CertificateRequestHelper.GenerateCertificateSubmission(certInfo);

        using X509Certificate2 root = CertificateRequestHelper.CreateECDsaTestCertificate(UnitTestRootName);

        CertificateRequest request = CertificateRequest.LoadSigningRequestPem(
            submission.Request.CreateSigningRequestPem(),
            HashAlgorithmName.SHA384,
            CertificateRequestLoadOptions.UnsafeLoadCertificateExtensions);

        using X509Certificate2 signedPub = request.Create(root, root.NotBefore, root.NotAfter, [1, 2, 3, 4]);
        using X509Certificate2 mergedCert = submission.Merge(signedPub);

        Assert.IsNotNull(mergedCert);
        Assert.IsTrue(mergedCert.HasPrivateKey);
        Assert.IsNotNull(mergedCert.GetECDsaPrivateKey());
    }

    /// <summary>
    /// Test ECC submission disposal
    /// </summary>
    [TestMethod]
    public void ECDsaSubmissionDisposal_Test()
    {
        EkuValueProvider ekuValueProvider = new(ResourceConstants.EkuValuesFilePath);
        CertificateInfoProvider certProvider = new(ekuValueProvider, Path.Combine(TestDataPath, TestCertInfoFolder));
        CertificateInfo certInfo = certProvider.GetAllCertificateInfos().FirstOrDefault();
        certInfo.AlgorithmType = AlgorithmType.Ecc;

        ICertificateRequestSubmission submission = CertificateRequestHelper.GenerateCertificateSubmission(certInfo);
        Assert.IsNotNull(submission);

        // Dispose should not throw
        submission.Dispose();
    }

    /// <summary>
    /// Test MLDsa44 submission creation with valid certificate info
    /// </summary>
    [TestMethod]
    public void MLDsa44SubmissionCreationSuccess_Test()
    {
        if (!MLDsa.IsSupported)
        {
            Assert.Inconclusive("MLDsa is not supported on this platform, skipping test.");
        }

        EkuValueProvider ekuValueProvider = new(ResourceConstants.EkuValuesFilePath);
        CertificateInfoProvider certProvider = new(ekuValueProvider, Path.Combine(TestDataPath, TestCertInfoFolder));
        CertificateInfo certInfo = certProvider.GetAllCertificateInfos().FirstOrDefault();
        certInfo.AlgorithmType = AlgorithmType.MLDsa44;

        ICertificateRequestSubmission submission = CertificateRequestHelper.GenerateCertificateSubmission(certInfo);

        Assert.IsNotNull(submission);
        Assert.AreEqual(AlgorithmType.MLDsa44, submission.SignatureAlgorithm);
        Assert.IsNotNull(submission.Request);
        Assert.AreEqual(certInfo.Subject.ToString(), submission.Request.SubjectName.Name);
    }

    /// <summary>
    /// Test MLDsa65 submission creation with valid certificate info
    /// </summary>
    [TestMethod]
    public void MLDsa65SubmissionCreationSuccess_Test()
    {
        if (!MLDsa.IsSupported)
        {
            Assert.Inconclusive("MLDsa is not supported on this platform, skipping test.");
        }

        EkuValueProvider ekuValueProvider = new(ResourceConstants.EkuValuesFilePath);
        CertificateInfoProvider certProvider = new(ekuValueProvider, Path.Combine(TestDataPath, TestCertInfoFolder));
        CertificateInfo certInfo = certProvider.GetAllCertificateInfos().FirstOrDefault();
        certInfo.AlgorithmType = AlgorithmType.MLDsa65;

        ICertificateRequestSubmission submission = CertificateRequestHelper.GenerateCertificateSubmission(certInfo);

        Assert.IsNotNull(submission);
        Assert.AreEqual(AlgorithmType.MLDsa65, submission.SignatureAlgorithm);
        Assert.IsNotNull(submission.Request);
    }

    /// <summary>
    /// Test MLDsa87 submission creation with valid certificate info
    /// </summary>
    [TestMethod]
    public void MLDsa87SubmissionCreationSuccess_Test()
    {
        if (!MLDsa.IsSupported)
        {
            Assert.Inconclusive("MLDsa is not supported on this platform, skipping test.");
        }

        EkuValueProvider ekuValueProvider = new(ResourceConstants.EkuValuesFilePath);
        CertificateInfoProvider certProvider = new(ekuValueProvider, Path.Combine(TestDataPath, TestCertInfoFolder));
        CertificateInfo certInfo = certProvider.GetAllCertificateInfos().FirstOrDefault();
        certInfo.AlgorithmType = AlgorithmType.MLDsa87;

        ICertificateRequestSubmission submission = CertificateRequestHelper.GenerateCertificateSubmission(certInfo);

        Assert.IsNotNull(submission);
        Assert.AreEqual(AlgorithmType.MLDsa87, submission.SignatureAlgorithm);
        Assert.IsNotNull(submission.Request);
    }

    /// <summary>
    /// Test MLDsa submission merge with valid signed certificate
    /// </summary>
    [TestMethod]
    public void MLDsaSubmissionMergeSuccess_Test()
    {
        if (!MLDsa.IsSupported)
        {
            Assert.Inconclusive("MLDsa is not supported on this platform, skipping test.");
        }

        EkuValueProvider ekuValueProvider = new(ResourceConstants.EkuValuesFilePath);
        CertificateInfoProvider certProvider = new(ekuValueProvider, Path.Combine(TestDataPath, TestCertInfoFolder));
        CertificateInfo certInfo = certProvider.GetAllCertificateInfos().FirstOrDefault();
        certInfo.AlgorithmType = AlgorithmType.MLDsa65;

        ICertificateRequestSubmission submission = CertificateRequestHelper.GenerateCertificateSubmission(certInfo);

#pragma warning disable SYSLIB5006 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.
        using X509Certificate2 root = CertificateRequestHelper.CreateMLDsaTestCertificate(UnitTestRootName, algo: MLDsaAlgorithm.MLDsa65);

        X509SignatureGenerator sigGenerator = X509SignatureGenerator.CreateForMLDsa(root.GetMLDsaPrivateKey());
        CertificateRequest request = CertificateRequest.LoadSigningRequestPem(
            submission.Request.CreateSigningRequestPem(),
            new HashAlgorithmName(MLDsaAlgorithm.MLDsa65.Name),
            CertificateRequestLoadOptions.UnsafeLoadCertificateExtensions);

        using X509Certificate2 signedPub = request.Create(root.IssuerName, sigGenerator, root.NotBefore, root.NotAfter, [1, 2, 3, 4]);
        using X509Certificate2 mergedCert = submission.Merge(signedPub);

        Assert.IsNotNull(mergedCert);
        Assert.IsTrue(mergedCert.HasPrivateKey);
        Assert.IsNotNull(mergedCert.GetMLDsaPrivateKey());
#pragma warning restore SYSLIB5006 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.
    }

    /// <summary>
    /// Test MLDsa submission disposal
    /// </summary>
    [TestMethod]
    public void MLDsaSubmissionDisposal_Test()
    {
        if (!MLDsa.IsSupported)
        {
            Assert.Inconclusive("MLDsa is not supported on this platform, skipping test.");
        }

        EkuValueProvider ekuValueProvider = new(ResourceConstants.EkuValuesFilePath);
        CertificateInfoProvider certProvider = new(ekuValueProvider, Path.Combine(TestDataPath, TestCertInfoFolder));
        CertificateInfo certInfo = certProvider.GetAllCertificateInfos().FirstOrDefault();
        certInfo.AlgorithmType = AlgorithmType.MLDsa65;

        ICertificateRequestSubmission submission = CertificateRequestHelper.GenerateCertificateSubmission(certInfo);
        Assert.IsNotNull(submission);

        // Dispose should not throw
        submission.Dispose();
    }

    /// <summary>
    /// Test that unsupported algorithm types throw exceptions for RSA submission
    /// </summary>
    [TestMethod]
    public void RsaSubmissionUnsupportedAlgorithmFails_Test()
    {
        EkuValueProvider ekuValueProvider = new(ResourceConstants.EkuValuesFilePath);
        CertificateInfoProvider certProvider = new(ekuValueProvider, Path.Combine(TestDataPath, TestCertInfoFolder));
        CertificateInfo certInfo = certProvider.GetAllCertificateInfos().FirstOrDefault();
        certInfo.AlgorithmType = AlgorithmType.Ecc; // Unsupported for RSA

        ArgumentException ex = Assert.ThrowsException<ArgumentException>(() => 
            new RsaX509RequestSubmission(certInfo));
        
        Assert.IsTrue(ex.Message.Contains($"not supported by {nameof(RsaX509RequestSubmission)}"));
    }

    /// <summary>
    /// Test that unsupported algorithm types throw exceptions for ECC submission
    /// </summary>
    [TestMethod]
    public void ECDsaSubmissionUnsupportedAlgorithmFails_Test()
    {
        EkuValueProvider ekuValueProvider = new(ResourceConstants.EkuValuesFilePath);
        CertificateInfoProvider certProvider = new(ekuValueProvider, Path.Combine(TestDataPath, TestCertInfoFolder));
        CertificateInfo certInfo = certProvider.GetAllCertificateInfos().FirstOrDefault();
        certInfo.AlgorithmType = AlgorithmType.RSA; // Unsupported for ECC

        ArgumentException ex = Assert.ThrowsException<ArgumentException>(() => 
            new ECDsaX509RequestSubmission(certInfo));
        
        Assert.IsTrue(ex.Message.Contains($"not supported by {nameof(ECDsaX509RequestSubmission)}"));
    }

    /// <summary>
    /// Test that unsupported algorithm types throw exceptions for MLDsa submission
    /// </summary>
    [TestMethod]
    public void MLDsaSubmissionUnsupportedAlgorithmFails_Test()
    {
        if (!MLDsa.IsSupported)
        {
            Assert.Inconclusive("MLDsa is not supported on this platform, skipping test.");
        }

        EkuValueProvider ekuValueProvider = new(ResourceConstants.EkuValuesFilePath);
        CertificateInfoProvider certProvider = new(ekuValueProvider, Path.Combine(TestDataPath, TestCertInfoFolder));
        CertificateInfo certInfo = certProvider.GetAllCertificateInfos().FirstOrDefault();
        certInfo.AlgorithmType = AlgorithmType.RSA; // Unsupported for MLDsa

        ArgumentException ex = Assert.ThrowsException<ArgumentException>(() => 
            new MLDsaX509RequestSubmission(certInfo));
        
        Assert.IsTrue(ex.Message.Contains($"not supported by {nameof(MLDsaX509RequestSubmission)}"));
    }
}
