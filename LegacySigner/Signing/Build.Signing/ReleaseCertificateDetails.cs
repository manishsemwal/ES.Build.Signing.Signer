// ----------------------------------------------------------------------------------------
// <copyright file="ReleaseCertificateDetails.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System;
    using System.Collections.Generic;
    using System.Runtime.Serialization;

    /// <summary>
    /// A class representing release certificate details.
    /// </summary>
    [DataContract]
    public sealed class ReleaseCertificateDetails
    {
        /// <summary>
        /// The display name.
        /// </summary>
        private string displayName;

        /// <summary>
        /// The URL.
        /// </summary>
        private Uri url;

        /// <summary>
        /// Gets or sets the root.
        /// </summary>
        [DataMember]
        public string Root { get; set; }

        /// <summary>
        /// Gets or sets the display name.
        /// </summary>
        [DataMember(EmitDefaultValue = false)]
        public string DisplayName
        {
            get { return this.displayName ?? "Microsoft Windows"; }
            set { this.displayName = value; }
        }

        /// <summary>
        /// Gets or sets the URL.
        /// </summary>
        [DataMember(EmitDefaultValue = false)]
        public Uri Url
        {
            get { return this.url ?? new Uri("http://www.microsoft.com/windows"); }
            set { this.url = value; }
        }

        /// <summary>
        /// Gets or sets the signers.
        /// </summary>
        [DataMember(EmitDefaultValue = false)]
        public IEnumerable<string> Signers { get; set; }

        /// <summary>
        /// Determines whether the specified <see cref="System.Object" />, is equal to this instance.
        /// </summary>
        /// <param name="obj">The <see cref="System.Object" /> to compare with this instance.</param>
        /// <returns>
        ///   <c>true</c> if the specified <see cref="System.Object" /> is equal to this instance; otherwise, <c>false</c>.
        /// </returns>
        public override bool Equals(object obj)
        {
            ReleaseCertificateDetails releaseCertificate = obj as ReleaseCertificateDetails;
            return releaseCertificate != null && this.Root.Equals(releaseCertificate.Root, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Returns a hash code for this instance.
        /// </summary>
        /// <returns>
        /// A hash code for this instance, suitable for use in hashing algorithms and data structures like a hash table.
        /// </returns>
        public override int GetHashCode()
        {
            return this.Root.GetHashCode();
        }
    }
}
