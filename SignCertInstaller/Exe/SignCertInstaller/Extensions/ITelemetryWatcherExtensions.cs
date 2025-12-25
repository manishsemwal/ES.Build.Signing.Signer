// <copyright file="ITelemetryWatcherExtensions.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Extensions;

using System;
using System.Collections.Generic;
using TDK;

public static class ITelemetryWatcherExtensions
{
    public static void WarningAndThrow(this ITelemetryWatcher? watcher, string? message, Exception exception, IEnumerable<KVP>? context = null, IEnumerable<MVP>? metrics = null)
    {
        ArgumentNullException.ThrowIfNull(watcher, nameof(watcher));

        try
        {
            throw exception;
        }
        catch (Exception e)
        {
            watcher?.Warning(message, e, context, metrics);
            throw;
        }
    }

    public static void WarningAndThrow(this ITelemetryWatcher watcher, Exception exception, IEnumerable<KVP>? context = null, IEnumerable<MVP>? metrics = null)
    {
        WarningAndThrow(watcher, null, exception, context, metrics);
    }

    public static void FailedAndThrow(this ITelemetryWatcher? watcher, string? message, Exception exception, IEnumerable<KVP>? context = null, IEnumerable<MVP>? metrics = null)
    {
        ArgumentNullException.ThrowIfNull(watcher, nameof(watcher));

        try
        {
            throw exception;
        }
        catch (Exception e)
        {
            watcher?.Failed(message, e, context, metrics);
            throw;
        }
    }

    public static void FailedAndThrow(this ITelemetryWatcher watcher, Exception exception, IEnumerable<KVP>? context = null, IEnumerable<MVP>? metrics = null)
    {
        FailedAndThrow(watcher, null, exception, context, metrics);
    }
}
