// <copyright file="HelperFunctions.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Tests;

using System;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;

public static class RestConverters
{
    public static Task<T> ToTask<T>(this T value)
    {
        Task<T> task = new(() => { return value; });
        task.Start();
        return task;
    }
}

public static class HelperFunctions
{
    /// <summary>
    /// Generates an X509Certificate2 with a private key that expires 5 years in the future
    /// </summary>
    public static X509Certificate2 GenerateTestCert(int extraDays = 0, string cn = "dontmatter")
    {
        return GenerateTestCert(DateTimeOffset.Now, DateTimeOffset.Now.AddYears(5).AddDays(extraDays), cn);
    }

    /// <summary>
    /// Generates an X509Certificate2 with a private key
    /// </summary>
    public static X509Certificate2 GenerateTestCert(DateTimeOffset notBefore, DateTimeOffset notAfter, string cn = "dontmatter")
    {
        using ECDsa ecdsa = ECDsa.Create(); // generate asymmetric key pair
        CertificateRequest req = new($"cn={cn}", ecdsa, HashAlgorithmName.SHA256);
        return req.CreateSelfSigned(notBefore, notAfter);
    }
}
