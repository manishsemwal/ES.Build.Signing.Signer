// <copyright file="AllowListFile.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace Microsoft.Build.Signing
{
    using System;
    using System.Runtime.Serialization;

    /// <summary>
    /// A class representing the details of a certificate allow list file.
    /// </summary>
    [DataContract]
    public sealed class AllowListFile
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="AllowListFile"/> class.
        /// </summary>
        /// <param name="file">The file.</param>
        public AllowListFile(string file)
        {
            if (string.IsNullOrWhiteSpace(file))
            {
                throw new ArgumentException("File is null or whitespace.", nameof(file));
            }

            this.File = file;
        }

        /// <summary>
        /// Gets the name of the file that is allow listed.
        /// </summary>
        [DataMember]
        public string File { get; private set; }

        /// <summary>
        /// Gets or sets the description of the file in the allow list.
        /// </summary>
        [DataMember(EmitDefaultValue = false)]
        public string Description { get; set; }

        /// <summary>
        /// Gets or sets the owner of the file in the allow list.
        /// </summary>
        [DataMember(EmitDefaultValue = false)]
        public string Owner { get; set; }

        /// <summary>
        /// Determines whether the specified <see cref="System.Object" />, is equal to this instance.
        /// </summary>
        /// <param name="obj">The <see cref="System.Object" /> to compare with this instance.</param>
        /// <returns>
        ///   <c>true</c> if the specified <see cref="System.Object" /> is equal to this instance; otherwise, <c>false</c>.
        /// </returns>
        public override bool Equals(object obj)
        {
            AllowListFile file = obj as AllowListFile;
            return file != null && this.File.Equals(file.File, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Returns a hash code for this instance.
        /// </summary>
        /// <returns>
        /// A hash code for this instance, suitable for use in hashing algorithms and data structures like a hash table.
        /// </returns>
        public override int GetHashCode()
        {
            return this.File.GetHashCode();
        }
    }
}
