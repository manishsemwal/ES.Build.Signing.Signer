// ----------------------------------------------------------------------------------------
// <copyright file="FlightCertificateDetails.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{

    using System;
    using System.Runtime.Serialization;

    [DataContract]
    public sealed class FlightCertificateDetails
    {

        /// <summary>
        /// Gets or sets the SignTool.exe command arguments.
        /// </summary>
        [DataMember(Order = 1)]
        public string SignToolCommandArguments { get; set; }

        /// <summary>
        /// Gets or sets if the certificate generates p7 files
        /// </summary>
        [DataMember(Order = 2)]
        public bool GenerateP7 { get; set; }

        /// <summary>
        /// Determines whether the specified <see cref="System.Object" />, is equal to this instance.
        /// </summary>
        /// <param name="obj">The <see cref="System.Object" /> to compare with this instance.</param>
        /// <returns>
        ///   <c>true</c> if the specified <see cref="System.Object" /> is equal to this instance; otherwise, <c>false</c>.
        /// </returns>
        public override bool Equals(object obj)
        {
            FlightCertificateDetails flightCertificate = obj as FlightCertificateDetails;
            return flightCertificate != null &&
                this.SignToolCommandArguments.Equals(flightCertificate.SignToolCommandArguments, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Returns a hash code for this instance.
        /// </summary>
        /// <returns>
        /// A hash code for this instance, suitable for use in hashing algorithms and data structures like a hash table.
        /// </returns>
        public override int GetHashCode()
        {
            return this.SignToolCommandArguments.GetHashCode();
        }



    }
}
