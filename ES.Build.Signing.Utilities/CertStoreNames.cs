// <copyright file="CertStoreNames.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Utilities;
public class CertStoreNames
{
    /// <summary>
    /// The certificate store for leaf node test and IC certificates
    /// </summary>
    public const string Test = @"ES_Test";

    /// <summary>
    /// The certificate store for leaf node flight certificates
    /// </summary>
    public const string Flight = @"ES_Flight";

    /// <summary>
    /// The certificate store for leaf node production certificates
    /// </summary>
    public const string Production = @"ES_Prod";

    /// <summary>
    /// The certificate store for auth certificates
    /// </summary>
    public const string Auth = @"ES_Auth";

    /// <summary>
    /// The "My" certificate store, which is the personal store for the current user
    /// </summary>
    public const string My = @"My";



}
