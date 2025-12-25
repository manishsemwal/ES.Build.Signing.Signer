// ----------------------------------------------------------------------------------------
// <copyright file="WriteThumbprintsCommandTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Client.Tests
{
    using Autofac.Extras.Moq;
    using Moq;
    using Microsoft.Build.Signing;
    using Microsoft.Build.Signing.Client;
    using Microsoft.Build.Signing.Razzle;
    using System;
    using System.IO;
    using System.Collections.Generic;
    using VisualStudio.TestTools.UnitTesting;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System.Threading;

    [TestClass]
    [DeploymentItem("TestData\\builddata\\certificates\\", "TestData\\builddata\\certificates")]
    public sealed class WriteThumbprintsCommandTests
    {
        private const string ScenariosFilePath = "%RazzleToolPath%\\builddata\\certificates\\Scenarios.xml";
        private const string EkuValueFilePath =  "%RazzleToolPath%\\builddata\\certificates\\EkuValues.xml";
        private const string CertificateInfoFolderPath = "%RazzleToolPath%\\builddata\\certificates";
        private const int SyncEventTimeoutInMs = 1000;
        private static string DeploymentDirectory { get; set; }

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            DeploymentDirectory = context.DeploymentDirectory;
        }

        [TestInitialize]
        public void TestInitialize()
        {
            Environment.SetEnvironmentVariable("RazzleToolPath", LongPath.Combine(DeploymentDirectory, "TestData"));
        }

        [TestCleanup]
        public void TestCleanup()
        {
            Environment.SetEnvironmentVariable("RazzleToolPath", null);
        }

        private FileSystemWatcher CreateFileSystemWatcher(string folder)
        {
            return new FileSystemWatcher(folder)
            {
                NotifyFilter = NotifyFilters.LastWrite,
                Filter = "*.txt",
                EnableRaisingEvents = true
            };
        }

        private IThumbprintProvider GetThumbprintProviderMock1()
        {
            var mock = AutoMock.GetLoose();
            
            mock.Mock<IThumbprintProvider>().
                Setup(x => x.GetTestCertThumbprint(It.IsAny<string>(), It.IsAny<ICollection<EnhancedKeyUsage>>(), It.IsAny<bool>())).
                Returns("1234567890");
                
            return mock.Create<IThumbprintProvider>();
        }

        private IThumbprintProvider GetThumbprintProviderMock2()
        {
            var mock = AutoMock.GetLoose();
            
            mock.Mock<IThumbprintProvider>().
                Setup(x => x.GetTestCertThumbprint(It.IsAny<string>(), It.IsAny<ICollection<EnhancedKeyUsage>>(), It.IsAny<bool>())).
                Returns("123456789112345678911234567891");
                
            return mock.Create<IThumbprintProvider>();
        }

        [TestMethod]
        public void SuccessTest()
        {
            var syncEvent = new ManualResetEventSlim(false);
            var numberOfEvents = 0;
            const int ExpectedNumberOfEvents = 2;
            var thumbprintsFolderPath = LongPath.Combine(Path.GetTempPath(), "thumbprints1");
            LongDirectory.CreateDirectory(thumbprintsFolderPath);

            FileSystemWatcher watcher = CreateFileSystemWatcher(thumbprintsFolderPath);
            watcher.Changed += (_, e) => 
            {
                if (e.ChangeType != WatcherChangeTypes.Changed)
                {
                    return;
                }
                Console.WriteLine($"Changed: {e.FullPath}");
                ++numberOfEvents;
                if (numberOfEvents == ExpectedNumberOfEvents)
                {
                    syncEvent.Set();
                }
            };
            WriteThumbprintsCommand command = new WriteThumbprintsCommand();
            command.ThumbprintsFolderPath = thumbprintsFolderPath;

            command.Writethumbprints(
                new ScenarioProvider(ScenariosFilePath),
                new CertificateInfoProvider(new EkuValueProvider(EkuValueFilePath), CertificateInfoFolderPath, CertificateInfoFolderPath, CertificateInfoFolderPath),
                GetThumbprintProviderMock1());
            
            string content = LongFile.ReadAllText(LongPath.Combine(thumbprintsFolderPath, "CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US_Arm.txt"));
            Assert.AreEqual("1234567890", content);

            // Wait until either FileSystemWatcher gets the expected number of changed events or timeout.
            syncEvent.Wait(SyncEventTimeoutInMs);
            Assert.AreEqual(ExpectedNumberOfEvents, numberOfEvents);
            LongDirectory.Delete(thumbprintsFolderPath, true);
            watcher.Dispose();
            syncEvent.Dispose();
        }

        [TestMethod]
        public void NoOverwrite()
        {
            var syncEvent = new ManualResetEventSlim(false);
            var numberOfEvents = 0;
            const int ExpectedNumberOfEvents = 2;
            var thumbprintsFolderPath = LongPath.Combine(Path.GetTempPath(), "thumbprints2");
            LongDirectory.CreateDirectory(thumbprintsFolderPath);

            FileSystemWatcher watcher = CreateFileSystemWatcher(thumbprintsFolderPath);
            watcher.Changed += (_, e) =>
            {
                if (e.ChangeType != WatcherChangeTypes.Changed)
                {
                    return;
                }
                Console.WriteLine($"Changed: {e.FullPath}");
                ++numberOfEvents;
                if (numberOfEvents == ExpectedNumberOfEvents)
                {
                    syncEvent.Set();
                }
            };
            WriteThumbprintsCommand command = new WriteThumbprintsCommand();
            command.ThumbprintsFolderPath = thumbprintsFolderPath;

            command.Writethumbprints(
                new ScenarioProvider(ScenariosFilePath),
                new CertificateInfoProvider(new EkuValueProvider(EkuValueFilePath), CertificateInfoFolderPath, CertificateInfoFolderPath, CertificateInfoFolderPath),
                GetThumbprintProviderMock1());

            command.Writethumbprints(
                new ScenarioProvider(ScenariosFilePath),
                new CertificateInfoProvider(new EkuValueProvider(EkuValueFilePath), CertificateInfoFolderPath, CertificateInfoFolderPath, CertificateInfoFolderPath),
                GetThumbprintProviderMock1());
            
            string content = LongFile.ReadAllText(LongPath.Combine(thumbprintsFolderPath, "CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US_Arm.txt"));
            Assert.AreEqual("1234567890", content);

            // Wait until either FileSystemWatcher gets the expected number of changed events or timeout.
            syncEvent.Wait(SyncEventTimeoutInMs);
            Assert.AreEqual(ExpectedNumberOfEvents, numberOfEvents);
            LongDirectory.Delete(thumbprintsFolderPath, true);
            watcher.Dispose();
            syncEvent.Dispose();
        }

        [TestMethod]
        public void WithOverwrite()
        {
            var syncEvent = new ManualResetEventSlim(false);
            var numberOfEvents = 0;
            const int ExpectedNumberOfEvents = 6;
            var thumbprintsFolderPath = LongPath.Combine(Path.GetTempPath(), "thumbprints3");
            LongDirectory.CreateDirectory(thumbprintsFolderPath);

            FileSystemWatcher watcher = CreateFileSystemWatcher(thumbprintsFolderPath);
            watcher.Changed += (_, e) =>
            {
                if (e.ChangeType != WatcherChangeTypes.Changed)
                {
                    return;
                }
                Console.WriteLine($"Changed: {e.FullPath}");
                ++numberOfEvents;
                if (numberOfEvents == ExpectedNumberOfEvents)
                {
                    syncEvent.Set();
                }
            };
            WriteThumbprintsCommand command = new WriteThumbprintsCommand();
            command.ThumbprintsFolderPath = thumbprintsFolderPath;

            command.Writethumbprints(
                new ScenarioProvider(ScenariosFilePath),
                new CertificateInfoProvider(new EkuValueProvider(EkuValueFilePath), CertificateInfoFolderPath, CertificateInfoFolderPath, CertificateInfoFolderPath),
                GetThumbprintProviderMock1());

            command.Writethumbprints(
                new ScenarioProvider(ScenariosFilePath),
                new CertificateInfoProvider(new EkuValueProvider(EkuValueFilePath), CertificateInfoFolderPath, CertificateInfoFolderPath, CertificateInfoFolderPath),
                GetThumbprintProviderMock2());
            
            string content = LongFile.ReadAllText(LongPath.Combine(thumbprintsFolderPath, "CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US_Arm.txt"));
            Assert.AreEqual("123456789112345678911234567891", content);

            // Wait until either FileSystemWatcher gets the expected number of changed events or timeout.
            syncEvent.Wait(SyncEventTimeoutInMs);

            // Here there is a changed event for copy and another event for write during overwrite 
            Assert.AreEqual(ExpectedNumberOfEvents, numberOfEvents);
            LongDirectory.Delete(thumbprintsFolderPath, true);
            watcher.Dispose();
            syncEvent.Dispose();
        }

        [TestMethod]
        public void TestConcurrentFileAccess()
        {
            var thumbprintsFolderPath = LongPath.Combine(Path.GetTempPath(), "thumbprints4");
            LongDirectory.CreateDirectory(thumbprintsFolderPath);
            string thumbprintFile = LongPath.Combine(thumbprintsFolderPath, "CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US_Arm.txt");
            
            Thread t1 = new Thread(delegate() 
            {
                using (System.IO.StreamWriter file = new System.IO.StreamWriter(thumbprintFile))
                {
                    for (int i = 0; i < 10; i++)
                    {
                        file.WriteLine("ThreadProc: {0}", i);
                        Thread.Sleep(20);
                    }
                }
            });

            Thread t2 = new Thread(delegate ()
            {
                WriteThumbprintsCommand command = new WriteThumbprintsCommand();
                command.ThumbprintsFolderPath = thumbprintsFolderPath;

                command.Writethumbprints(
                    new ScenarioProvider(ScenariosFilePath),
                    new CertificateInfoProvider(new EkuValueProvider(EkuValueFilePath), CertificateInfoFolderPath, CertificateInfoFolderPath, CertificateInfoFolderPath),
                    GetThumbprintProviderMock1());
            });

            t1.Start();
            t2.Start();

            t1.Join();
            t2.Join();

            string content = LongFile.ReadAllText(thumbprintFile);
            Assert.AreEqual("1234567890", content);
            LongDirectory.Delete(thumbprintsFolderPath, true);
        }
    }
}
