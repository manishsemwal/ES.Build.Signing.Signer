// ----------------------------------------------------------------------------------------
// <copyright file="SigningType.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An enumerated type representing the type of signing to perform.
    /// </summary>
    /// <remarks>PRS signing always involves test signing first.</remarks>
    public enum SigningType
    {
        /// <summary>
        /// Test sign only.
        /// </summary>
        TestSignOnly,

        /// <summary>
        /// Test sign, then release sign if the build is configured to do so.
        /// </summary>
        ReleaseSignBuildConfigured,

        /// <summary>
        /// Test sign, then release sign always, regardless of the build configuration.
        /// </summary>
        ReleaseSignAlways,

        /// <summary>
        /// Flight sign the build via digest against remote signing service.
        /// </summary>
        FlightSignBuildConfigured,

        /// <summary>
        /// Flight sign always regardless of the build configuration.
        /// </summary>
        FlightSignAlways,

        /// <summary>
        /// No signing option
        /// </summary>
        NoSigning
    }
}
