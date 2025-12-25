// <copyright file="CertificateSubject.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// A class representing a certificate subject.
/// </summary>
public sealed class CertificateSubject
{
    /// <summary>
    /// Gets or sets the common name.
    /// </summary>
    public string? CommonName { get; set; }

    /// <summary>
    /// Gets or sets the country\region.
    /// </summary>
    public string? CountryOrRegion { get; set; }

    /// <summary>
    /// Gets or sets the country\region.
    /// </summary>
    /// <remarks>
    /// Policheck ID 79570
    /// Country by itself is a policheck violation, however we need it in this 1 spot for backward compatibility with os source
    /// </remarks>
    [Obsolete("Use CountryOrRegion instead")]
    public string? Country
    {
        get => CountryOrRegion;
        set => CountryOrRegion = value;
    }

    /// <summary>
    /// Gets or sets the location.
    /// </summary>
    public string? Location { get; set; }

    /// <summary>
    /// Gets or sets the organizational unit.
    /// </summary>
    public string? OrganizationalUnit { get; set; }

    /// <summary>
    /// Gets or sets the origin.
    /// </summary>
    public string? Origin { get; set; }

    /// <summary>
    /// Gets or sets the state.
    /// </summary>
    public string? State { get; set; }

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
            + FormatIfDefined("OU", OrganizationalUnit)
            + FormatIfDefined("L", Location)
            + FormatIfDefined("S", State)
            + FormatIfDefined("C", CountryOrRegion);

        return output.TrimEnd([',', ' ']);
    }

    private static string FormatIfDefined(string code, string value) => value is not null ? $"{code}={value}, " : string.Empty;
}