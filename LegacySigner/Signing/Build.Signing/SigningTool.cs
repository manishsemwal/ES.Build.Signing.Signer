// ----------------------------------------------------------------------------------------
// <copyright file="SigningTool.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An enumerated type representing the tools used for signing
    /// </summary>
    public enum SigningTool
    {
        // Used in: Test
        // Local
        SignTool,

        // Used in: Strongname
        // Includes 1.1, 2.0, and 4.0 versions
        // Local
        Sn,

        // Used in: Flight
        // Remote
        DigSign,

        // Used in: Production and Pre-Production
        // Remote
        SubmitToPRS,

        // Used in: Production and Pre-Production
        // Remote
        ESRP,
    }
}
