// ----------------------------------------------------------------------------------------
// <copyright file="CertificateSubject.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System;
    using System.Globalization;
    using System.Runtime.Serialization;

    /// <summary>
    /// A class representing a certificate subject.
    /// </summary>
    [DataContract]
    public sealed class CertificateSubject
    {
        /// <summary>
        /// The subject format.
        /// </summary>
        /// <remarks>
        /// 0: Certificate common name, 1: Origin, 2: Location, 3: State, 4: Country
        /// </remarks>
        private const string SubjectFormat = "CN={0}, O={1}, L={2}, S={3}, C={4}";

        /// <summary>
        /// Gets or sets the common name.
        /// </summary>
        [DataMember]
        public string CommonName { get; set; }

        /// <summary>
        /// Gets or sets the origin.
        /// </summary>
        [DataMember]
        public string Origin { get; set; }

        /// <summary>
        /// Gets or sets the location.
        /// </summary>
        [DataMember]
        public string Location { get; set; }

        /// <summary>
        /// Gets or sets the state.
        /// </summary>
        [DataMember]
        public string State { get; set; }

        /// <summary>
        /// Gets or sets the country.
        /// </summary>
        [DataMember]
        public string Country { get; set; }

        /// <summary>
        /// Returns a <see cref="System.String" /> that represents this instance.
        /// </summary>
        /// <returns>
        /// A <see cref="System.String" /> that represents this instance.
        /// </returns>
        /// <remarks>TODO: Check if originator can be something other than Microsoft Corporation. If so, add property.</remarks>
        public override string ToString()
        {
            string output = FormatIfDefined("CN", CommonName)
                + FormatIfDefined("O", Origin)
                + FormatIfDefined("L", Location)
                + FormatIfDefined("S", State)
                + FormatIfDefined("C", Country);

            return output.TrimEnd(new[] { ',', ' ' });
        }

        private static string FormatIfDefined(string code, string value) => value != null ? $"{code}={value}, " : string.Empty; 
    }
}
