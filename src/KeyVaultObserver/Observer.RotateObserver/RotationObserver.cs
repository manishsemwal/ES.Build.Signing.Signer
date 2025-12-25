// ---------------------------------------------------------------------------
// <copyright file="LogQuery.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Observer.RotateObserver;
using Azure;
using Azure.Core;
using Azure.Messaging.ServiceBus;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Azure.WebJobs;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Observer.Common;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using TDK;
using KVP = System.Collections.Generic.KeyValuePair<string, string?>;
using MVP = System.Collections.Generic.KeyValuePair<string, double>;

public class RotationObserver
{
    // Maximum number of minutes between log query runs
    private const int MaxMinutes = 30;

    // Content type for JSON
    private const string JsonContentType = "application/json";

    // Workspace ID for Log Analytics
    private readonly string? WorkspaceId = Environment.GetEnvironmentVariable("LogAnalyticsWorkspaceId");

    // URI for querying the Log Analytics workspace
    private static string WorkspaceQueryUri => $"https://api.loganalytics.io/v1/workspaces/{Environment.GetEnvironmentVariable("LogAnalyticsWorkspaceId")}/query";

    /// <summary>
    ///  Gets the blob container client provided by the dependency injection
    /// </summary>
    private BlobContainerClient ContainerClient { get; }

    /// <summary>
    /// Gets the service bus client provided by the dependency injection
    /// </summary>
    private ServiceBusClient BusClient { get; }

    /// <summary>
    /// Gets the ITelemetry context provided by the dependency injection
    /// </summary>
    private ITelemetryContext Telemetry { get; }

    /// <summary>
    /// Gets the http client factory that will later be used to build an http client
    /// </summary>
    private IHttpClientFactory ClientFactory { get; }

    public RotationObserver(BlobServiceClient serviceClient, ServiceBusClient busClient, ITelemetryContext context, IHttpClientFactory clientFactory)
    {
        ContainerClient = serviceClient.GetBlobContainerClient("rotate-observer");
        ContainerClient.CreateIfNotExists();
        BusClient = busClient;
        Telemetry = context;
        ClientFactory = clientFactory;
    }

    /// <summary>
    /// This function calls RunAsync every 3 minutes to check for updated certificates in key vault
    /// </summary>
    /// <param name="timer"></param>
    /// <returns></returns>
    [FunctionName("LogQuery")]
    public async Task Run([TimerTrigger("0 */3 * * * *")] TimerInfo timer) => await RunAsync();

    /// <summary>
    /// Checks for updated certificates in key vault and sends notifications to the service bus
    /// </summary>
    /// <returns></returns>
    public async Task RunAsync()
    {
        using var w = Telemetry.WatchMethod();

        try
        {
            // Check if there is an existing blob for the last run time and update it
            DateTimeOffset lastRunTime = default;
            CheckForLastRunBlob();

            // If not defined, set last run time to 30 minutes ago  TODO: Why 30 minutes?
            if (lastRunTime == default)
            {
                lastRunTime = DateTimeOffset.UtcNow.Add(new TimeSpan(0, -1 * MaxMinutes, 0));
            }

            // We will use this string in our future query
            Telemetry.Info("Last queue time", [new KVP("LastQueueTime", lastRunTime.ToString())]);

            // if current offset is too old we need to create an alert
            if (DateTimeOffset.UtcNow - lastRunTime > (new TimeSpan(0, MaxMinutes, 0)))
            {
                Telemetry.Warning($"Last queue time was {MaxMinutes} minutes ago",
                [new KVP("LastQueueTime", lastRunTime.ToString())],
                [new MVP("MinutesDelayed", (DateTimeOffset.UtcNow - lastRunTime).TotalMinutes)]);
            }

            DateTimeOffset currentTime = DateTimeOffset.UtcNow;

            string query = JsonConvert.SerializeObject(new
            {
                query =
                $"AzureDiagnostics" +
                $"| where todatetime('{lastRunTime.ToUniversalTime()}') < ingestion_time() and ingestion_time() <= todatetime('{currentTime.ToUniversalTime()}') " +
                $"| where OperationName in ('CertificateImport', 'CertificateUpdate', 'CertificateRenew', 'CertificateCreate')"
            });

            Console.WriteLine(query);

            string? content = null;
            for (int i = 0; i < 3 && content is null; i++)
            {
                content = await SendHttpRequestAsync(query); 
            }

            content = content ?? throw new HttpRequestException("Failed to get data from Log Analytics");

            // parse the data to extract the resource id, operation name and ingestion time of each rotated/updated cert
            List<CertificateRotatetdNotification> notifications = CreateCertificateRotatedNotificationsFromJSON(content, out int? rowCount);
            SendNotificationsOnServiceBus(notifications);

            Telemetry.Info("Received data from query", context: null, metrics: [new MVP("Rows", rowCount ?? 0)]);

            // upload the content to the blob
            await UploadContentToBlob(currentTime);
            Telemetry.Verbose("Updated last queue time", "LastQueueName", currentTime.ToString());
        }
        catch (Exception e)
        {
            Telemetry.Failed(e);
            throw;
        }
    }

    private async Task UploadContentToBlob(DateTimeOffset currentTime)
    {
        using MemoryStream stream = new();
        byte[] streamFeed = Encoding.ASCII.GetBytes(currentTime.ToString());
        await stream.WriteAsync(streamFeed);
        stream.Position = 0;

        BlobClient blobClient = ContainerClient.GetBlobClient("last-queue-time");
        await blobClient.UploadAsync(stream, overwrite: true);
    }

    private async Task<string?> SendHttpRequestAsync(string query)
    {
        AccessToken token = Startup.AzureCredential.Value.GetToken(new(["https://api.loganalytics.io/.default"]));
        using HttpClient httpClient = ClientFactory.CreateClient();
        httpClient.DefaultRequestHeaders.Accept.Clear();
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue(JsonContentType));
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

        StringContent postContent = new(query, Encoding.UTF8, JsonContentType);

        using (Telemetry.WatchDependency("LogAnalytics", [new KVP("WorkspaceId", WorkspaceId)]))
        {
            HttpResponseMessage response = await httpClient.PostAsync(WorkspaceQueryUri, postContent, default);

            // throw HtppRequestException if 4xx or 5xx
            response.EnsureSuccessStatusCode();
            string content = await response.Content.ReadAsStringAsync();
            return content;
        }
    }

    private async void CheckForLastRunBlob()
    {
        BlobClient blobClient = ContainerClient.GetBlobClient("last-queue-time");
        if (blobClient.Exists())
        {
            Response<BlobDownloadResult> blobContent = blobClient.DownloadContent();
            string blob = blobContent.Value.Content.ToString();
            if (DateTimeOffset.TryParse(blob, out DateTimeOffset lastRunTime))
            {
                Telemetry.Info("Parsed blob content", [new KVP("BlobContent", lastRunTime.ToString())]); // TODO: Verify this is of value
            }
            else
            {
                Telemetry.Warning("Cannot parse into DateTimeOffset", [new KVP("BlobContent", blob)]);
            }
        }
        else
        {
            Telemetry.Info("Last Run Blob does not exist");

            //create a stream whose backing store is memory
            using MemoryStream memoryStream = new();
            await blobClient.UploadAsync(memoryStream, true);
        }
    }

    public async void SendNotificationsOnServiceBus(List<CertificateRotatetdNotification> notifications)
    {
        // instantiate the service bus sender with the queue name
        ServiceBusSender sender = BusClient.CreateSender(Environment.GetEnvironmentVariable("ServiceBusQueueName"));

        foreach (CertificateRotatetdNotification notification in notifications)
        {
            string jsonNotification = JsonConvert.SerializeObject(notification);
            ServiceBusMessage message = new(jsonNotification);
            Console.WriteLine(jsonNotification);
            await sender.SendMessageAsync(message); 
        }
    }

    private static List<CertificateRotatetdNotification> CreateCertificateRotatedNotificationsFromJSON(string content, out int? rowCount)
    {
        JObject data = JObject.Parse(content);
        JToken primaryResult = data
            .SelectToken("tables")?
            .FirstOrDefault(t => t["name"]?.ToString() == "PrimaryResult")
            ?? throw new JsonReaderException($"HTTP response does not contain a PrimaryResult field: {content}");

        JToken columns = primaryResult["columns"]
            ?? throw new JsonReaderException($"PrimaryResult field from HTTP response does not include columns: {content}");
        JToken rows = primaryResult["rows"]
            ?? throw new JsonReaderException($"PrimaryResult field from HTTP response does not include rows: {content}"); ;
        rowCount = rows.Count();

        Dictionary<string, int> indexLookup = columns
            .Select((c, i) => new { Name = c["name"]?.ToString() ?? "unknown", Index = i })
            .ToDictionary(a => a.Name, a => a.Index);

        return rows
            .Select(r => new CertificateRotatetdNotification()
            {
                ResourceId = r[indexLookup["ResourceId"]]?.ToString() ?? "unknown",
                OperationName = r[indexLookup["OperationName"]]?.ToString() ?? "unknown",
                TimeGenerated = r[indexLookup["TimeGenerated"]]?.ToString() ?? "unknown"
            })
            .ToList();
    }
}
