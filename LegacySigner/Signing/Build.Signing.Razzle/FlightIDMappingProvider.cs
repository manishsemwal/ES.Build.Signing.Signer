
// ----------------------------------------------------------------------------------------
// <copyright file="FlightIDMappingProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------
namespace Microsoft.Build.Signing.Razzle
{

    using System;
    using System.Collections.Generic;
    using System.ComponentModel.Composition;
    using System.Globalization;
    //using System.IO; Use Long versions of Path, Directory, and File
    using System.Linq;
    using System.Runtime.Serialization;
    using Microsoft.Build.Signing.Razzle.Properties;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    /// <summary>
    /// A provider class for Flight ID mapping values.
    /// </summary>
    public sealed class FlightIDMappingProvider : IFlightIDMappingProvider
    {
        /// <summary>
        /// holds listof flightIds loaded from mapping file
        /// </summary>
        private readonly List<FlightIDMap> flightIds;

        /// <summary>
        /// Get the Flight ID Mapping filepath.
        /// </summary>
        public string FlightIdMappingFilePath { get; private set; }

        /// <summary>
        /// Get the folder holding the flight certificate paths
        /// </summary>
        public string FlightCertFolder{ get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="FlightIDMappingProvider"/> class.
        /// </summary>
        /// <param name="flightIDMappingFilePath">Path to flight id mapping file.  Will had envrionmental variables expanded.</param>
        /// <param name="flightCertificateFolder">Path to flight certificate folder.  Will had envrionmental variables expanded.</param>
        /// <remarks>This override exists for dev tests</remarks>
        public FlightIDMappingProvider(
            string flightIDMappingFilePath,
            string flightCertificateFolder)
        {
            flightIds = new List<FlightIDMap>();

            if (string.IsNullOrWhiteSpace(flightIDMappingFilePath))
            {
                throw new ArgumentException("Path is null or whitespace.", nameof(flightIDMappingFilePath));
            }

            if (string.IsNullOrWhiteSpace(flightCertificateFolder))
            {
                throw new ArgumentException("Path is null or whitespace.", nameof(flightCertificateFolder));
            }

            this.FlightIdMappingFilePath = Environment.ExpandEnvironmentVariables(flightIDMappingFilePath);
            this.FlightCertFolder = Environment.ExpandEnvironmentVariables(flightCertificateFolder);
        }

        /// <summary>
        /// Gets the set of all flight ids
        /// </summary>
        public IEnumerable<long> FlightIds
        {
            get
            {
                return this.GetFlightMappings().Select(e => e.Id);
            }
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public string GetName(long id)
        {
            FlightIDMap map = this.GetFlightMappings().SingleOrDefault(e => e.Id == id);
            if (map == null)
            {
                throw new ArgumentException(string.Format(CultureInfo.InvariantCulture, "Unable to find Flight ID '{0}'.", id), nameof(id));
            }

            return map.Name;
        }

        public string GetFile(long id)
        {
            FlightIDMap map = this.GetFlightMappings().SingleOrDefault(e => e.Id == id);
            if (map == null)
            {
                throw new ArgumentException(string.Format(CultureInfo.InvariantCulture, "Unable to find Flight ID '{0}'.", id), nameof(id));
            }

            return LongPath.Combine(FlightCertFolder, map.Cert);
        }

        /// <summary>
        /// Gets the set of flight ids
        /// </summary>
        /// <returns>IEnumerable of FlightIdMap objects representing all known flight mappings</returns>
        private IEnumerable<FlightIDMap> GetFlightMappings()
        {
            if (flightIds.Count == 0)
            {
                lock (flightIds)
                {
                    if (flightIds.Count == 0)
                    {
                        LoadFlightIds();
                    }
                }
            }
            return flightIds;
        }

        /// <summary>
        /// Loads the set of flight id mappings in xml file
        /// </summary>
        private void LoadFlightIds()
        {
            if (!LongFile.Exists(this.FlightIdMappingFilePath))
            {
                throw new System.IO.FileNotFoundException(FormattableString.Invariant($"Unable to find Flight Id mapping file:{this.FlightIdMappingFilePath}."), this.FlightIdMappingFilePath);
            }

            flightIds.Clear();

            using (System.IO.FileStream fileStream = LongFile.OpenRead(this.FlightIdMappingFilePath))
            {
                DataContractSerializer serializer = new DataContractSerializer(typeof(IEnumerable<FlightIDMap>));
                foreach (var flightId in (IEnumerable<FlightIDMap>)serializer.ReadObject(fileStream))
                {
                    flightIds.Add(flightId);
                }
            }
        }
    }
}
