// ----------------------------------------------------------------------------------------
// <copyright file="EnhancedKeyUsage.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System;
    using System.Runtime.Serialization;

    /// <summary>
    /// A class representing an EKU.
    /// </summary>
    [DataContract]
    public sealed class EnhancedKeyUsage
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EnhancedKeyUsage"/> class.
        /// </summary>
        /// <param name="type">The type.</param>
        public EnhancedKeyUsage(string type)
        {
            if (string.IsNullOrWhiteSpace(type))
            {
                throw new ArgumentException($"{nameof(type)} is null or whitespace.", nameof(type));
            }

            this.EKUType = type;
        }

        /// <summary>
        /// Gets or sets the EKU type.
        /// </summary>
        [DataMember(Name = "Type")]
        public string EKUType { get; set; }

        /// <summary>
        /// Gets or sets the value.
        /// </summary>
        [DataMember(Name = "Value")]
        public string Value { get; set; }

        /// <summary>
        /// Determines whether the specified <see cref="System.Object" />, is equal to this instance.
        /// </summary>
        /// <param name="obj">The <see cref="System.Object" /> to compare with this instance.</param>
        /// <returns>
        ///   <c>true</c> if the specified <see cref="System.Object" /> is equal to this instance; otherwise, <c>false</c>.
        /// </returns>
        public override bool Equals(object obj)
        {
            EnhancedKeyUsage eku = obj as EnhancedKeyUsage;
            return eku != null && this.EKUType.Equals(eku.EKUType, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Returns a hash code for this instance.
        /// </summary>
        /// <returns>
        /// A hash code for this instance, suitable for use in hashing algorithms and data structures like a hash table.
        /// </returns>
        public override int GetHashCode()
        {
            return this.EKUType.GetHashCode();
        }
    }
}
