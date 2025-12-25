// <copyright file="ResignData.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library.OemCabResign;

/// <summary>
/// Holds data used to perform resign.
/// </summary>
public class ResignData
{
    /// <summary>
    /// Gets path to cab file to be signed.
    /// </summary>
    public string Source { get; }

    /// <summary>
    /// Gets path to the signed cab file.
    /// </summary>
    public string Destination { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResignData"/> class..
    /// </summary>
    /// <param name="source">Path to cab file to be signed</param>
    /// <param name="destination">Path to the signed cab file</param>
    /// <exception cref="ArgumentException">If the path to file to be signed or path to signed file is empty</exception>
    public ResignData(string source, string destination)
    {
        if (string.IsNullOrEmpty(source))
        {
            throw new ArgumentException("can not be null or empty", nameof(source));
        }
        if (string.IsNullOrEmpty(destination))
        {
            throw new ArgumentException("can not be null or empty", nameof(destination));
        }

        Source = source;
        Destination = destination;
    }
}