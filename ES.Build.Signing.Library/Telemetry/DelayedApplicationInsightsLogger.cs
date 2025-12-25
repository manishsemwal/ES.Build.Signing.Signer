// <copyright file="DelayedApplicationInsightsLogger.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: workflow

namespace ES.Build.Signing.Library.Telmetry;

using System.Collections.Concurrent;
using System.Threading;
using Microsoft.ApplicationInsights.Extensibility;
using TDK;
using TDK.Loggers;

/// <summary>
/// Class used to delay the logging of telemetry events until an error happens.
/// We do not want to overwhelm the telemetry system unless we need the events for investigation.
/// </summary>
internal class DelayedApplicationInsightsLogger : ApplicationInsightsLogger
{
    /// <summary>
    /// A call back to construct this object.
    /// </summary>
    /// <param name="configuration">The application insights configuration.</param>
    /// <param name="eventTypeFilter">The types of events to emit.</param>
    /// <param name="useStaticFlush">Set to <c>True</c> if you want to control flushing manually.</param>
    /// <param name="useThreadedFlush">Set to <c>True</c> if you want to use a safety thread around flushing telemetry.</param>
    /// <returns>An a construct method to build a <see cref="ApplicationInsightsLogger"/>.</returns>
    public new static Delegates.Construct BuildConstructor(
        TelemetryConfiguration configuration,
        EventTypes eventTypeFilter = EventTypes.NotVerbose,
        bool useStaticFlush = false,
        bool useThreadedFlush = false)
    {
        return (IWorkflow workflow, IService service) =>
        {
            ITelemetryLogger logger = new DelayedApplicationInsightsLogger(
                configuration,
                workflow,
                service,
                eventTypeFilter,
                useStaticFlush,
                useThreadedFlush);

            // still required in some queries
            logger.Info(new Operation() { Id = "TelemetryInit" });

            return logger;
        };
    }

    /// <summary>
    /// Determines whether caching should be enabled for telemetry operations
    /// </summary>
    private bool EnableCaching = !Variables.DisableApplicationInsightsDelayedLogging;

    /// <summary>
    /// Allows the request events to be logged
    /// </summary>
    private bool EnableRequestEvents = false;

    /// <summary>
    /// Queue to store the telemetry info messages. We do not want to log these unless there is a failure
    /// due to the massive amount of signer calls and overwhelming data in a typical build
    /// </summary>
    private readonly ConcurrentQueue<OperationData> OperationsQueue = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="DelayedApplicationInsightsLogger"/> class.
    /// </summary>
    /// <param name="configuration">The application insights configuration.</param>
    /// <param name="workflow">The workflow container.</param>
    /// <param name="service">The service container.</param>
    /// <param name="eventTypeFilter">The types of events to emit.</param>
    /// <param name="useStaticFlush">Indicates if flush events should be bound to automatically.</param>
    /// <param name="useThreadedFlush">Indicates the flush pattern to be used.</param>
    protected internal DelayedApplicationInsightsLogger(
        TelemetryConfiguration configuration,
        IWorkflow workflow,
        IService service,
        EventTypes eventTypeFilter,
        bool useStaticFlush,
        bool useThreadedFlush) : base(configuration, workflow, service, eventTypeFilter, useStaticFlush, useThreadedFlush)
    {
    }

    /// <summary>
    /// Creates a non exception Aborted event for the operation in the customEvents table.
    /// </summary>
    /// <param name="operation">The operation.</param>
    public override void Aborted(Operation operation)
    {
        if (EnableCaching)
        {
            AddOperationToQueue(EventTypes.Aborted, operation);
        }
        else
        {
            base.Aborted(operation);
        }
    }

    /// <summary>
    /// Logs a duration event to the customMetrics table in application insights.
    /// </summary>
    /// <param name="operation">The operation with a duration.</param>
    public override void Duration(DurationOperation operation)
    {
        if (EnableCaching)
        {
            AddOperationToQueue(EventTypes.Duration, operation);
        }
        else
        {
            base.Duration(operation);
        }
    }

    /// <summary>
    /// Creates a non exception Failed event for the operation in the customEvents table.
    /// Creates a Failed exception event for the operation in the exceptions table.
    /// Flushes the operation queue to log all events up to this point.
    /// We only want to flush when we will need the telemetry data published.
    /// </summary>
    /// <param name="operation">The operation with an exception.</param>
    public override void Failed(ExceptionOperation operation)
    {
        EnableCaching = false;
        FlushOperationQueue();

        base.Failed(operation);
    }

    /// <summary>
    /// Creates a Info event for the operation in the customEvents table.
    /// </summary>
    /// <param name="operation">The operation.</param>
    public override void Info(Operation operation)
    {
        if (EnableCaching)
        {
            AddOperationToQueue(EventTypes.Info, operation);
        }
        else
        {
            base.Info(operation);
        }
    }

    /// <summary>
    /// Emits a metric event. It will show the name and the value.
    /// </summary>
    /// <param name="operation">The operation with a metric.</param>
    public override void Metric(MetricOperation operation)
    {
        if (EnableCaching)
        {
            AddOperationToQueue(EventTypes.Metric, operation);
        }
        else
        {
            base.Metric(operation);
        }
    }

    /// <summary>
    /// Called when disposing. Prevents the request tracking from happening.
    /// </summary>
    /// <param name="sender">The sender</param>
    protected override void OnDisposing(ITelemetryContext sender)
    {
        FlushOperationQueue();

        if (EnableRequestEvents)
        {
            base.OnDisposing(sender);
        }
    }

    /// <summary>
    /// Creates a Started event for the operation in the customEvents table.
    /// </summary>
    /// <param name="operation">The operation.</param>
    public override void Started(Operation operation)
    {
        if (EnableCaching)
        {
            AddOperationToQueue(EventTypes.Started, operation);
        }
        else
        {
            base.Started(operation);
        }
    }

    /// <summary>
    /// Creates a Succeeded event for the operation in the customEvents table.
    /// </summary>
    /// <param name="operation">The operation.</param>
    public override void Succeeded(Operation operation)
    {
        if (EnableCaching)
        {
            AddOperationToQueue(EventTypes.Succeeded, operation);
        }
        else
        {
            base.Succeeded(operation);
        }
    }

    /// <summary>
    /// Creates a Verbose event for the operation in the customEvents table.
    /// </summary>
    /// <param name="operation">The operation.</param>
    public override void Verbose(Operation operation)
    {
        if (EnableCaching)
        {
            AddOperationToQueue(EventTypes.Verbose, operation);
        }
        else
        {
            base.Verbose(operation);
        }
    }

    /// <summary>
    /// Creates a non exception Error event for the operation in the customEvents table.
    /// </summary>
    /// <param name="operation">The operation with an exception.</param>
    public override void Warning(ExceptionOperation operation)
    {
        EnableCaching = false;
        FlushOperationQueue();

        base.Warning(operation);
    }

    /// <summary>
    /// This method is used to flush all of the events in the buffer.
    /// </summary>
    /// <param name="sender">FlushContext sender.</param>
    /// <param name="flushMode">FlushMode: Auto or Manual.</param>
    /// <param name="token">Cancellation Token.</param>
    protected override void FlushInstanced(IFlushContext sender, FlushMode flushMode, CancellationToken token)
    {
        base.FlushInstanced(sender, flushMode, token);

        FlushOperationQueue();
    }

    /// <summary>
    /// Flush the operation queue
    /// </summary>
    private void FlushOperationQueue()
    {
        if (OperationsQueue is not null && EnableCaching is false)
        {
            while (OperationsQueue.Count != 0)
            {
                OperationsQueue.TryDequeue(out OperationData? operationData);
                if (operationData is not null)
                {
                    // Summary and Failed are not in this list because we never want to delay log them.
                    switch (operationData.EventType)
                    {
                        case EventTypes.Info: base.Info(operationData.Operation); break;
                        case EventTypes.Error: base.Warning(operationData.Operation as ExceptionOperation ?? new ExceptionOperation(operationData.Operation, null)); break;
                        case EventTypes.Verbose: base.Verbose(operationData.Operation); break;
                        case EventTypes.Succeeded: base.Succeeded(operationData.Operation); break;
                        case EventTypes.Aborted: base.Aborted(operationData.Operation); break;
                        case EventTypes.Duration: base.Duration(operationData.Operation as DurationOperation ?? new DurationOperation(operationData.Operation, 0)); break;
                        case EventTypes.Metric: base.Metric(operationData.Operation as MetricOperation ?? new MetricOperation(operationData.Operation, string.Empty, 0)); break;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Add operation to queue for delayed logging
    /// </summary>
    /// <param name="eventType">The event type</param>
    /// <param name="operation">The operation</param>
    private void AddOperationToQueue(EventTypes eventType, Operation operation)
    {
        if (operation is not null)
        {
            OperationsQueue.Enqueue(new OperationData()
            {
                EventType = eventType,
                Operation = operation,
            });
        }
    }

    /// <summary>
    /// Class used to store the operation data
    /// </summary>
    private class OperationData
    {
        /// <summary>
        /// Gets or sets the operation event type
        /// </summary>
        public EventTypes EventType { get; set; }

        /// <summary>
        /// Gets or sets the operation
        /// </summary>
        public Operation? Operation { get; set; }
    }
}