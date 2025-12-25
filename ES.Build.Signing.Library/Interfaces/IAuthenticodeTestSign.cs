// <copyright file="IAuthenticodeTestSign.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Authenticode

namespace ES.Build.Signing.Library;

/// <summary>
/// An interface defining a class that performs authenticode test signing.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Design", "CA1040", Justification = "Needed for MEF system")]
public interface IAuthenticodeTestSign : IAuthenticodeSign
{ }