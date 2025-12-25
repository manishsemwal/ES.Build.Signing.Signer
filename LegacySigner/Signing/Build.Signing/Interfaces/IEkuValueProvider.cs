// ----------------------------------------------------------------------------------------
// <copyright file="IEkuValueProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An interface defining an EKU value provider.
    /// </summary>
    public interface IEkuValueProvider
    {
        /// <summary>
        /// Gets the EKU based on the type.
        /// </summary>
        /// <param name="ekuType">Type of the EKU.</param>
        /// <returns>The EKU.</returns>
        EnhancedKeyUsage GetEku(string ekuType);

        /// <summary>
        /// Populates the EKU's value.
        /// </summary>
        /// <param name="eku">The EKU.</param>
        void PopulateEkuValue(EnhancedKeyUsage eku);
    }
}
