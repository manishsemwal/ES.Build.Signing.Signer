// <copyright file="EkuValueProvider.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Eku

namespace ES.Build.Signing.Data;

using ES.Build.Signing.Data.DataModels;
using ES.Build.Signing.Data.Interfaces;

/// <summary>
/// A provider class for EKU values.
/// </summary>
public sealed class EkuValueProvider : IEkuValueProvider
{
    /// <summary>
    /// Gets the EKU values file path.
    /// </summary>
    public string EkuValuesFilePath { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="EkuValueProvider"/> class.
    /// </summary>
    /// <param name="ekuValuesFilePath">
    /// Optional. Specifies the file path to load EKU values from.
    /// In normal use, please use null, it will default to <see cref="ResourceConstants.EkuValuesFilePath"/>
    /// </param>
    public EkuValueProvider(string? ekuValuesFilePath = null)
    {
        EkuValuesFilePath = ekuValuesFilePath ?? ResourceConstants.EkuValuesFilePath;
    }

    /// <summary>
    /// Gets the EKU.
    /// </summary>
    /// <param name="ekuType">Type of the EKU.</param>
    /// <returns>The EKU matching the type.</returns>
    public EnhancedKeyUsage GetEku(string? ekuType)
    {
        ArgumentNullException.ThrowIfNull(ekuType);
        EnhancedKeyUsage? eku = GetEkuValues()?.SingleOrDefault(e => e.Type?.EqualsIgnoreCase(ekuType) is true);
        return eku ?? throw new ArgumentException($"Unable to find EKU '{ekuType}'.", nameof(ekuType));
    }

    /// <summary>
    /// Populates the EKU value.
    /// </summary>
    /// <param name="eku">The EKU whose value should be populated.</param>
    public void PopulateEkuValue(EnhancedKeyUsage eku)
    {
        ArgumentNullException.ThrowIfNull(eku?.Type);
        eku.Value = GetEku(eku.Type).Value;
    }

    /// <summary>
    /// Gets the EKU values.
    /// </summary>
    /// <returns>An enumerable of EKU values.</returns>
    public EnhancedKeyUsage[]? GetEkuValues()
    {
        if (!ResourceHelper.Exists(EkuValuesFilePath) && !RetryFileHelper.FileExists(EkuValuesFilePath))
        {
            throw new FileNotFoundException("Unable to find EKU values file.", EkuValuesFilePath);
        }

        string? xml = ResourceHelper.Exists(EkuValuesFilePath) ? ResourceHelper.ReadAllText(EkuValuesFilePath) : RetryFileHelper.ReadAllText(EkuValuesFilePath);

        return string.IsNullOrWhiteSpace(xml)
            ? throw new InvalidDataException("Unable to read EKU values file.")
            : (ArrayOfEnhancedKeyUsage.Deserialize(xml)?.EnhancedKeyUsageCollection);
    }
}