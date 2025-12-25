// ----------------------------------------------------------------------------------------
// <copyright file="IFlightIDMappingProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System.Collections.Generic;

    /// <summary>
    /// An interface defining a class that provides flight ID mappings.
    /// </summary>
    public interface IFlightIDMappingProvider
    {
        /// <summary>
        /// Gets the set of all flight ids.
        /// </summary>
        IEnumerable<long> FlightIds { get; }

        /// <summary>
        /// Gets the signing file based off the ID.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The path to the signing file.</returns>
        string GetFile(long id);

        /// <summary>
        /// Gets the name based off the ID.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The name</returns>
        string GetName(long id);
    }
}
