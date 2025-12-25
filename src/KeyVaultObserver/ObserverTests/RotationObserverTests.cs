// ---------------------------------------------------------------------------
// <copyright file="UnitTest1.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace ObserverTests
{
    using Azure.Messaging.ServiceBus;
    using Azure.Storage.Blobs;
    using Observer.Common;
    using Observer.RotateObserver;
    using TDK;

    [TestClass]
    public class RotationObserverTests : TestBase   // TODO: Implement once I work out the BlobServiceClient and ServiceBusClient
    {
        //private static ITelemetryContext Telemetry = TelemetryFactory.CreateEmptyTelemetryContext(Guid.NewGuid(), "Observer.ObserverChainUpdater");

        //[TestMethod]
        //public void SendNotificationsOnServiceBusReversible()
        //{
        //    BlobServiceClient serviceClient = new("BlobConnectionString");
        //    ServiceBusClient busClient = new("ServiceBusConnectionString");
        //    RotationObserver observer = new(serviceClient, busClient, Telemetry, null);
            
        //    CertificateRotatetdNotification crn1 = new()
        //    {
        //        ResourceId = "resource1",
        //        OperationName = "operation1",
        //        TimeGenerated = "time1",
        //    };

        //    CertificateRotatetdNotification crn2 = new()
        //    {
        //        ResourceId = "resource2",
        //        OperationName = "operation2",
        //        TimeGenerated = "time2",
        //    };

        //    List<CertificateRotatetdNotification> notifications = new()
        //    {
        //        crn1,
        //        crn2,
        //    };


        //    Task.Run(async () =>
        //    {
        //        observer.SendNotificationsOnServiceBus(notifications);
        //    }).Wait();
        //}

        // TODO: Set up a fake intermediate cert and set it to expire as part of the unit test
        // Verify that last queue time is being set correctly
        // Message on service bus if rotation needed, and verify message structure
    }
}