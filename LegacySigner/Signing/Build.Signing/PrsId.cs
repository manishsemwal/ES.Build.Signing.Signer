// <copyright file="PrsId.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace Microsoft.Build.Signing
{
    using System;
    using System.Runtime.Serialization;

    /// <summary>
    /// A class representing a PRS identifier.
    /// </summary>
    [DataContract]
    public sealed class PrsId
    {
        /// <summary>
        /// Gets or sets the identifier.
        /// </summary>
        [DataMember]
        public long Id { get; set; }

        /// <summary>
        /// Gets or sets the policy (e.g. production, preproduction etc.).
        /// </summary>
        [DataMember]
        public string Policy { get; set; }

        /// <summary>
        /// Determines whether the specified <see cref="System.Object" />, is equal to this instance.
        /// </summary>
        /// <param name="obj">The <see cref="System.Object" /> to compare with this instance.</param>
        /// <returns>
        ///   <c>true</c> if the specified <see cref="System.Object" /> is equal to this instance; otherwise, <c>false</c>.
        /// </returns>
        public override bool Equals(object obj)
        {
            PrsId prsId = obj as PrsId;
            return prsId != null && this.Id == prsId.Id && this.Policy.Equals(prsId.Policy, StringComparison.Ordinal);
        }

        /// <summary>
        /// Returns a hash code for this instance.
        /// </summary>
        /// <returns>
        /// A hash code for this instance, suitable for use in hashing algorithms and data structures like a hash table.
        /// </returns>
        public override int GetHashCode()
        {
            return this.Id.GetHashCode() + this.Policy.GetHashCode();
        }
    }

    /// <summary>
    /// Collection of CopsIDs for the signing types
    /// </summary>
    public class CopsIDs
    {
        [DataMember]
        public long Production;

        [DataMember]
        public long Preproduction;

        [DataMember]
        public long Flight;

        public CopsIDs() { }
    }
}
