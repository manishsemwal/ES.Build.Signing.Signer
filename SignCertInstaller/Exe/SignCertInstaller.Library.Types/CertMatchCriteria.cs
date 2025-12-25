// <copyright file="CertMatchCriteria.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

#pragma warning disable CA1717 // Only FlagsAttribute enums should have plural names
public enum CertMatchCriteria
{
    Thumbprint,
    SubjectName,
    SerialNumber,
    TemplateName,
    FriendlyName
}
#pragma warning restore CA1717 // Only FlagsAttribute enums should have plural names

