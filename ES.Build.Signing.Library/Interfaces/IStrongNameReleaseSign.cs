// <copyright file="IStrongNameReleaseSign.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

/// <summary>
/// An interface defining a class that performs strong name release signing.
/// </summary>
/// <remarks>The type of the key for signing is an integer, and represents the cert ID used for release signing.</remarks>
public interface IStrongNameReleaseSign : IStrongNameSign<string>
{
    // Intentionally left blank
}