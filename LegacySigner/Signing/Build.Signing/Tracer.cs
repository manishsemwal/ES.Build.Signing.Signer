// ----------------------------------------------------------------------------------------
// <copyright file="Tracer.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// Static class that forwards the Trace* methods from System.Diagnostics.Trace to avoid
    /// the conditional function decorating the methods.
    /// </summary>
    /// <remarks>Comments are taken directly from VS metadata</remarks>
    public static class Tracer
    {
        //
        // Summary:
        //     Writes an error message to the trace listeners in the System.Diagnostics.Trace.Listeners
        //     collection using the specified message.
        //
        // Parameters:
        //   message:
        //     The informative message to write.
        public static void TraceError(string message)
        {
            System.Diagnostics.Trace.TraceError(message);
        }

        //
        // Summary:
        //     Writes an error message to the trace listeners in the System.Diagnostics.Trace.Listeners
        //     collection using the specified array of objects and formatting information.
        //
        // Parameters:
        //   format:
        //     A format string that contains zero or more format items, which correspond to
        //     objects in the args array.
        //
        //   args:
        //     An object array containing zero or more objects to format.
        public static void TraceError(string format, params object[] args)
        {
            System.Diagnostics.Trace.TraceError(format, args);
        }

        //
        // Summary:
        //     Writes an informational message to the trace listeners in the System.Diagnostics.Trace.Listeners
        //     collection using the specified message.
        //
        // Parameters:
        //   message:
        //     The informative message to write.
        public static void TraceInformation(string message)
        {
            System.Diagnostics.Trace.TraceInformation(message);
        }

        //
        // Summary:
        //     Writes an informational message to the trace listeners in the System.Diagnostics.Trace.Listeners
        //     collection using the specified array of objects and formatting information.
        //
        // Parameters:
        //   format:
        //     A format string that contains zero or more format items, which correspond to
        //     objects in the args array.
        //
        //   args:
        //     An object array containing zero or more objects to format.
        public static void TraceInformation(string format, params object[] args)
        {
            System.Diagnostics.Trace.TraceInformation(format, args);
        }

        //
        // Summary:
        //     Writes a warning message to the trace listeners in the System.Diagnostics.Trace.Listeners
        //     collection using the specified message.
        //
        // Parameters:
        //   message:
        //     The informative message to write.
        public static void TraceWarning(string message)
        {
            System.Diagnostics.Trace.TraceWarning(message);
        }

        //
        // Summary:
        //     Writes a warning message to the trace listeners in the System.Diagnostics.Trace.Listeners
        //     collection using the specified array of objects and formatting information.
        //
        // Parameters:
        //   format:
        //     A format string that contains zero or more format items, which correspond to
        //     objects in the args array.
        //
        //   args:
        //     An object array containing zero or more objects to format.
        public static void TraceWarning(string format, params object[] args)
        {
            System.Diagnostics.Trace.TraceWarning(format, args);
        }
    }
}
