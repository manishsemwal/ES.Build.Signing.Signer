// <copyright file="NullLogger.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Telemetry;

using System;
using Microsoft.Extensions.Logging;

/// <summary>
/// The TDK requires at least 1 logger to function, in the case where we can't use application insights due to 
/// a bad argument, we must use a do nothing logger.
/// </summary>
internal sealed class NullLogger : ITelemetryLogger
{
    /// <summary>
    /// Creates the callback
    /// </summary>
    /// <returns>A delegate that knows how to build the logger</returns>
    public static Delegates.Construct BuildConstructor()
    {
        return (IWorkflow workflow, IService service) =>
        {
            return new NullLogger(workflow, service);
        };
    }

    /// <inheritdoc/>
    public IWorkflow Workflow { get; private set; }

    /// <inheritdoc/>
    public IService Service { get; private set; }

    /// <summary>
    /// Creates this object
    /// </summary>
    /// <param name="workflow">The workflow passed by the builder</param>
    /// <param name="service">The service passed by the builder</param>
    private NullLogger(IWorkflow workflow, IService service)
    {
        ArgumentNullException.ThrowIfNull(workflow);
        ArgumentNullException.ThrowIfNull(service);
        Workflow = workflow;
        Service = service;
    }

    #region ITelemetryLogger

    /// <inheritdoc/>
    public void Aborted(Operation operation)
    {
        // do nothing
    }

    /// <inheritdoc/>
    public void Audit(Operation operation)
    {
        // do nothing
    }

    /// <inheritdoc/>
    public Delegates.Construct CreateChildConstructor()
    {
        // we need to play nice with the TDK, they expect this to function
        return BuildConstructor();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        // do nothing (nothing to dispose)
    }

    /// <inheritdoc/>
    public void Duration(DurationOperation operation)
    {
        // do nothing
    }

    /// <inheritdoc/>
    public void Failed(ExceptionOperation operation)
    {
        // do nothing
    }

    /// <inheritdoc/>
    public void Info(Operation operation)
    {
        // do nothing
    }

    /// <inheritdoc/>
    public void Metric(MetricOperation operation)
    {
        // do nothing
    }

    /// <inheritdoc/>
    public void Register(ITelemetryContext telemetryContext)
    {
        // do nothing
    }

    /// <inheritdoc/>
    public void ReplaceService(IService service)
    {
        // we need to play nice with the TDK, they expect this to function
        Service = service;
    }

    /// <inheritdoc/>
    public void ReplaceWorkflow(IWorkflow workflow)
    {
        // we need to play nice with the TDK, they expect this to function
        Workflow = workflow;
    }

    /// <inheritdoc/>
    public void Started(Operation operation)
    {
        // do nothing
    }

    /// <inheritdoc/>
    public void Succeeded(Operation operation)
    {
        // do nothing
    }

    /// <inheritdoc/>
    public void Summary(SummaryOperation operation)
    {
        // do nothing
    }

    /// <inheritdoc/>
    public void Verbose(Operation operation)
    {
        // do nothing
    }

    /// <inheritdoc/>
    public void Warning(ExceptionOperation operation)
    {
        // do nothing
    }

    #endregion

    #region ILogger

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        // do nothing
    }

    public bool IsEnabled(LogLevel logLevel)
    {
        return false;
    }

    public IDisposable BeginScope<TState>(TState state) where TState : notnull
    {
        return new NullDisposable();
    }

    #endregion
}

/// <summary>
/// Just a class to when returning a disposable object that does nothing.
/// </summary>
file class NullDisposable : IDisposable
{
    public void Dispose()
    {
        // do nothing
    }
}
