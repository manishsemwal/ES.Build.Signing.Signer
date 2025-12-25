// ----------------------------------------------------------------------------------------
// <copyright file="FlightIdMap.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System.Runtime.Serialization;

    /// <summary>
    /// A class representing a FlightIdMap.
    /// </summary>
    [DataContract]
    public sealed class FlightIDMap
    {
        /// <summary>
        /// Gets or sets the Flight ID.
        /// </summary>
        [DataMember(Order=1)]
        public long Id { get; set; }

        /// <summary>
        /// Gets or sets the certificate file name.
        /// </summary>
        [DataMember(Order = 2)]
        public string Cert { get; set; }


        /// <summary>
        /// Gets or sets the cert name.
        /// </summary>
        [DataMember(Order = 3)]
        public string Name { get; set; }


        /// <summary>
        /// Determines whether the specified <see cref="System.Object" />, is equal to this instance.
        /// </summary>
        /// <param name="obj">The <see cref="System.Object" /> to compare with this instance.</param>
        /// <returns>
        ///   <c>true</c> if the specified <see cref="System.Object" /> is equal to this instance; otherwise, <c>false</c>.
        /// </returns>
        public override bool Equals(object obj)
        {
            FlightIDMap flightIdMapObj = obj as FlightIDMap;
            return flightIdMapObj != null && this.Id == flightIdMapObj.Id;
        }

        /// <summary>
        /// Returns a hash code for this instance.
        /// </summary>
        /// <returns>
        /// A hash code for this instance, suitable for use in hashing algorithms and data structures like a hash table.
        /// </returns>
        public override int GetHashCode()
        {
            return this.Id.GetHashCode();
        }
    }
}
