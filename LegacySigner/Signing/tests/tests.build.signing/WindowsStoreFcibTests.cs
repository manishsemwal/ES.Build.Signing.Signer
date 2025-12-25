// ----------------------------------------------------------------------------------------
// <copyright file="WindowsStoreFcibTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Tests
{
    using System;
    using System.IO;
    using System.Security.Cryptography.X509Certificates;
    using Build.Utilities;
    using Microsoft.Build.Signing;
    using VisualStudio.TestTools.UnitTesting;

    public class InspectionHelper
    {
        public bool InspectCalled { get; set;  }

        public InspectionHelper()
        {
            InspectCalled = false;
        }

        public bool InspectFalse(X509Certificate2 notUsed)
        {
            InspectCalled = true;
            return false;
        }

        public bool InspectTrue(X509Certificate2 notUsed)
        {
            InspectCalled = true;
            return true;
        }
    }

    [TestClass]
    public sealed class WindowsStoreFcibTests
    {
        public static string TempPath { get; set; }

        public static string TestSourceFile { get; set;  }

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            TempPath = Environment.GetEnvironmentVariable("TEMP");
            if (string.IsNullOrWhiteSpace(TempPath))
            {
                throw new Exception("Environment variable TEMP must be defined");
            }
            TestSourceFile = LongPath.GetTempFileName();
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void WindowsStoreFcibConstructorThrowsOnNullSourceFile()
        {
            new WindowsStoreFcib(null, null);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void WindowsStoreFcibConstructorThrowsOnNullDestinationFile()
        {
            new WindowsStoreFcib("foo", null);
        }

        [TestMethod]
        [ExpectedException(typeof(FileNotFoundException))]
        public void WindowsStoreFcibConstructorThrowsOnSourceFileNotFound()
        {
            new WindowsStoreFcib("foo", "foo");
        }

        [TestMethod]
        public void WindowsStoreFcibConstructorNoErrorOnUnknownFile()
        {
            new WindowsStoreFcib(TestSourceFile, "foo");
        }

        [TestMethod]
        public void WindowsStoreFcibCallsInspect()
        {
            var inspector = new InspectionHelper();
            var windowsStoreFcib = new WindowsStoreFcib(TestSourceFile, "foo");
            windowsStoreFcib.ResignInspector = inspector.InspectTrue;

            windowsStoreFcib.InspectForResign();

            Assert.IsTrue(inspector.InspectCalled);
        }

        [TestMethod]
        public void WindowsStoreFcibNeedResigningOnInspectFalse()
        {
            var inspector = new InspectionHelper();
            var windowsStoreFcib = new WindowsStoreFcib(TestSourceFile, "foo");
            windowsStoreFcib.ResignInspector = inspector.InspectFalse;

            windowsStoreFcib.InspectForResign();

            Assert.IsTrue(inspector.InspectCalled);
            Assert.IsFalse(windowsStoreFcib.NeedResigning);
            Assert.IsTrue(string.IsNullOrWhiteSpace(windowsStoreFcib.SigningIntermedateFile));
        }

        [TestMethod]
        public void WindowsStoreFcibNeedResigningOnInspectTrue()
        {
            var inspector = new InspectionHelper();
            var windowsStoreFcib = new WindowsStoreFcib(TestSourceFile, "foo");
            windowsStoreFcib.ResignInspector = inspector.InspectTrue;

            windowsStoreFcib.InspectForResign();

            Assert.IsTrue(inspector.InspectCalled);
            Assert.IsTrue(windowsStoreFcib.NeedResigning);
            Assert.IsTrue(!string.IsNullOrWhiteSpace(windowsStoreFcib.SigningIntermedateFile));
        }

        [DeploymentItem("TestData\\SignedTest.appx")]
        [TestMethod]
        public void WindowsStoreResignInspectorIndicatesFalseOnTestSignedFile()
        {
            var cert = WindowsStoreFcib.CertFromFile("SignedTest.appx");

            Assert.IsFalse(WindowsStoreFcib.CheckCertificateChainsToStoreRoot(cert));
        }

        [DeploymentItem("TestData\\SignedFlight.appx")]
        [TestMethod]
        public void WindowsStoreResignInspectorIndicatesFalseOnFlightSignedFile()
        {
            var cert = WindowsStoreFcib.CertFromFile("SignedFlight.appx");

            Assert.IsFalse(WindowsStoreFcib.CheckCertificateChainsToStoreRoot(cert));
        }

        [DeploymentItem("TestData\\SignedProduction.appx")]
        [TestMethod]
        public void WindowsStoreResignInspectorIndicatesTrueOnProductionSignedFile()
        {
            var cert = WindowsStoreFcib.CertFromFile("SignedProduction.appx");

            Assert.IsTrue(WindowsStoreFcib.CheckCertificateChainsToStoreRoot(cert));
        }

        [TestMethod]
        public void WindowsStoreResignInspectorIndicatesFalseOnNullCert()
        {
            Assert.IsFalse(WindowsStoreFcib.CheckCertificateChainsToStoreRoot(null));
        }
    }
}
