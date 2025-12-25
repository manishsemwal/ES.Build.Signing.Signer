// ----------------------------------------------------------------------------------------
// <copyright file="EkuValueProvider.cs" company="Microsoft">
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
    /// A provider class for EKU values.
    /// </summary>
    public sealed class EkuValueProvider : IEkuValueProvider
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EkuValueProvider"/> class.
        /// </summary>
        /// <param name="ekuValuesFilePath">The EKU values file path.</param>
        public EkuValueProvider(string ekuValuesFilePath)
        {
            if (string.IsNullOrWhiteSpace(ekuValuesFilePath))
            {
                throw new ArgumentException("Path is null or whitespace.", "ekuValuesFilePath");
            }

            this.EkuValuesFilePath = Environment.ExpandEnvironmentVariables(ekuValuesFilePath);
        }

        /// <summary>
        /// Gets the EKU values file path.
        /// </summary>
        public string EkuValuesFilePath { get; private set; }

        /// <summary>
        /// Gets the EKU.
        /// </summary>
        /// <param name="ekuType">Type of the EKU.</param>
        /// <returns>The EKU matching the type.</returns>
        public EnhancedKeyUsage GetEku(string ekuType)
        {
            EnhancedKeyUsage eku = this.GetEkuValues().SingleOrDefault(e => e.EKUType.EqualsIgnoreCase(ekuType));
            if (eku == null)
            {
                throw new ArgumentException(string.Format(CultureInfo.InvariantCulture, "Unable to find EKU '{0}'.", ekuType), "ekuType");
            }

            return eku;
        }

        /// <summary>
        /// Populates the EKU value.
        /// </summary>
        /// <param name="eku">The EKU whose value should be populated.</param>
        public void PopulateEkuValue(EnhancedKeyUsage eku)
        {
            if (eku == null)
            {
                throw new ArgumentNullException("eku");
            }

            eku.Value = this.GetEku(eku.EKUType).Value;
        }

        /// <summary>
        /// Gets the EKU values.
        /// </summary>
        /// <returns>An enumerable of EKU values.</returns>
        private IEnumerable<EnhancedKeyUsage> GetEkuValues()
        {
            if (!LongFile.Exists(this.EkuValuesFilePath))
            {
                throw new System.IO.FileNotFoundException("Unable to find EKU values file.", this.EkuValuesFilePath);
            }

            using (System.IO.FileStream fileStream = LongFile.OpenRead(this.EkuValuesFilePath))
            {
                DataContractSerializer serializer = new DataContractSerializer(typeof(IEnumerable<EnhancedKeyUsage>));
                return (IEnumerable<EnhancedKeyUsage>)serializer.ReadObject(fileStream);
            }
        }
    }
}
