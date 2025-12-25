// <copyright file="CoseSigner.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Cose;

using CoseSign1.Abstractions.Interfaces;
using ES.Build.Signing.Cose.Abstractions;

/// <summary>
/// Initializes a COSE signer using an implementation of <see cref="ICoseSigningKeyProvider"/>.
/// </summary>
/// <param name="signKeyProvider">The signing key provider.</param>
public class CoseSigner(ICoseSigningKeyProvider signKeyProvider) : CoseSignerBase
{
    internal override ICoseSigningKeyProvider SigningKeyProvider { get; } = signKeyProvider;
}
