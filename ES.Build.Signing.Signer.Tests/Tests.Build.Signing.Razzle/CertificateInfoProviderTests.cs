// <copyright file="CertificateInfoProviderTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using ES.Build.Signing.Data;

[TestClass]
[DeploymentItem("TestData\\TestCertificateInfo.xml")]
[DeploymentItem("TestData\\TestCertificateInfo2.xml")]
public sealed class CertificateInfoProviderTests : TestBase
{
    private const string TestCertificateInfoFileName = "TestData\\TestCertificateInfo.xml";
    private const string InvalidTestCertificateInfoFileName = "TestData\\InvalidTestCertificateInfo.xml";
    private NamedParameter[] FolderParameters;

    private static AutoMock BaseAutoMock;

    [TestInitialize]
    [DeploymentItem("TestData\\TestCertificateInfo.xml")]
    public override void TestInitialize()
    {
        base.TestInitialize();
        BaseAutoMock = AutoMock.GetLoose();
        FolderParameters =
        [
            new NamedParameter("certificateInfoFolder", Directory.GetCurrentDirectory()),
        ];
    }

    [TestMethod]
    public void ConstructorUsesDefaultsForNullArgs()
    {
        CertificateInfoProvider testProvider = new(null, null);

        Assert.AreEqual(ResourceConstants.CertificateInfoFolderPath, testProvider.CertificateInfoFolder);
        Assert.IsNotNull(testProvider.EkuValueProvider);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void GetCertificateInfoThrowsWithNullCertificateName()
    {
        CertificateInfoProvider testProvider = BaseAutoMock.Create<CertificateInfoProvider>(FolderParameters);
        testProvider.GetCertificateInfo(null);
    }

    [TestMethod]
    [ExpectedException(typeof(FileNotFoundException))]
    public void GetCertificateInfoThrowsWhenCertificateXmlDoesNotExist()
    {
        string xmlFileName = "foo";
        try
        {
            CertificateInfoProvider testProvider = BaseAutoMock.Create<CertificateInfoProvider>(FolderParameters);
            testProvider.GetCertificateInfo(xmlFileName);
        }
        catch (Exception e)
        {
            Assert.IsTrue(e is FileNotFoundException, $"expected FileNotFoundException but got {e.GetType()}");
            Assert.IsTrue(e.Message.Contains(xmlFileName), $"expected message to contain {xmlFileName}");
            throw;
        }
    }

    [TestMethod]
    [ExpectedException(typeof(System.Xml.XmlException))]
    public void GetCertificateInfoThrowsOnInvalidXml()
    {
        CertificateInfoProvider testProvider = BaseAutoMock.Create<CertificateInfoProvider>(FolderParameters);
        testProvider.GetCertificateInfo(InvalidTestCertificateInfoFileName);
    }

    [TestMethod]
    [ExpectedException(typeof(InvalidDataException))]
    public void GetCertificateInfoThrowsOnEmptyXml()
    {
        CertificateInfoProvider testProvider = BaseAutoMock.Create<CertificateInfoProvider>(FolderParameters);
        testProvider.GetCertificateInfo(@"TestData\Empty.xml");
    }

    [TestMethod]
    [DeploymentItem("TestData\\TestCertificateInfo.xml")]
    public void GetCertificateInfoLoadsXmlAndSetsFilePath()
    {
        CertificateInfoProvider testProvider = BaseAutoMock.Create<CertificateInfoProvider>(FolderParameters);
        var certInfo = testProvider.GetCertificateInfo(TestCertificateInfoFileName);
        Assert.AreEqual("TestCertificateInfo.xml", certInfo.FileName);
    }

    [TestMethod]
    [DeploymentItem("TestData\\TestCertificateInfo.xml")]
    public void GetCertificateInfoDeserializesUpdateMethod()
    {
        CertificateInfoProvider testProvider = BaseAutoMock.Create<CertificateInfoProvider>(FolderParameters);
        CertificateInfo certInfo = testProvider.GetCertificateInfo(TestCertificateInfoFileName);
        Assert.IsTrue(certInfo.TestCertificateDetails.UpdateMethod.Equals(UpdateMethod.Manual));
    }

    [TestMethod]
    [DeploymentItem("TestData\\InvalidTestCertificateInfo.xml")]
    [DeploymentItem("TestData\\TestCertificateInfo.xml")]
    [DeploymentItem("TestData\\Empty.xml")]
    public void GetAllCertificateInfosDoesNotThrowWhenInvalidCertificateInfosArePresent()
    {
        CertificateInfoProvider testProvider = BaseAutoMock.Create<CertificateInfoProvider>(FolderParameters);
        List<CertificateInfo> testList = testProvider.GetAllCertificateInfos();
    }

    [TestMethod]
    [DeploymentItem("TestData\\TestCertificateInfo.xml")]
    [DeploymentItem("TestData\\TestCertificateInfo2.xml")]
    public void GetAllCertificateInfosLoadsValidCertificateInfos()
    {
        CertificateInfoProvider testProvider = BaseAutoMock.Create<CertificateInfoProvider>(FolderParameters);
        List<CertificateInfo> testList = testProvider.GetAllCertificateInfos();
        Assert.IsTrue(testList.Count >= 2);
    }
}