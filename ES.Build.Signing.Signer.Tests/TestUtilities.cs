// <copyright file="TestUtilities.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

public static class TestUtilities
{
    public static void CompareCertificateInfo(CertificateInfo certInfo1, CertificateInfo certInfo2)
    {
        Assert.AreEqual(certInfo1.AlgorithmType, certInfo2.AlgorithmType, "AlgorithmType not equal.");
        Assert.AreEqual(certInfo1.Architecture, certInfo2.Architecture, ignoreCase: true, message: "Architecture not equal.");
        Assert.AreEqual(certInfo1.Description, certInfo2.Description, ignoreCase: true, message: "Description not equal.");
        Assert.AreEqual(certInfo1.EkuType, certInfo2.EkuType, ignoreCase: true, message: "EkuType not equal.");
        Assert.AreEqual(certInfo1.HashAlgorithm, certInfo2.HashAlgorithm, "HashAlgorithm not equal.");
        Assert.AreEqual(certInfo1.TemplateName, certInfo2.TemplateName, ignoreCase: true, message: "TemplateName not equal.");

        // ReleaseCertificateDetails comparison - These may both be null, as they are not assigned in the XML, but by ScenarioHandleFactory.
        Assert.AreEqual(certInfo1.ReleaseCertificateDetails, certInfo2.ReleaseCertificateDetails, "ReleaseCertificateDetails.PrsId not equal.");

        // TestCertificateDetails comparison.
        Assert.AreEqual(certInfo1.TestCertificateDetails, certInfo2.TestCertificateDetails, message: "TestCertificateDetails not equal.");

        // Subject comparison.
        Assert.AreEqual(certInfo1.Subject.CommonName, certInfo2.Subject.CommonName, ignoreCase: true, message: "Subject.CommonName not equal.");
        Assert.AreEqual(certInfo1.Subject.CountryOrRegion, certInfo2.Subject.CountryOrRegion, ignoreCase: true, message: "Subject.CountryOrRegion not equal.");
        Assert.AreEqual(certInfo1.Subject.Location, certInfo2.Subject.Location, ignoreCase: true, message: "Subject.Location not equal.");
        Assert.AreEqual(certInfo1.Subject.Origin, certInfo2.Subject.Origin, ignoreCase: true, message: "Subject.Origin not equal.");
        Assert.AreEqual(certInfo1.Subject.State, certInfo2.Subject.State, ignoreCase: true, message: "Subject.State not equal.");

        // EKUs comparison.
        CollectionAssert.AreEquivalent(certInfo1.Ekus.ToArray(), certInfo2.Ekus.ToArray(), "EKUs are not equivalent.");
    }

    /// <summary>
    /// Deserialize Certificate info files
    /// </summary>
    /// <param name="path">Path the file or partial path relative to current directory</param>
    /// <returns></returns>
    internal static CertificateInfo DeserializeCertificateInfoXml(string path)
    {
        CertificateInfo? certificateInfo = CertificateInfo.Deserialize(path);
        Assert.IsNotNull(certificateInfo);
        return certificateInfo;
    }

    /// <summary>
    /// Construct failure message when command result assertion fails.
    /// </summary>
    /// <param name="command">Command executed by the test.</param>
    /// <param name="actualResult">Actual result of the command executed by the test.</param>
    /// <param name="actualResult">Expected result of the command executed by the test.</param>
    /// <returns>Failure message for the test console.</returns>
    public static string GetAssertFailedTestConsoleMessage(string[] command, int actualResult, int expectedResult)
    {
        return $"Actual: {actualResult}, Expected: {expectedResult}, Command: {string.Join(' ', command)}";
    }
}