// <copyright file="CertificateMigrator.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Migrator;

class CertificateRequester
{
    static int Main(string[] args)
    {
        return CommandLine.Execute(args);
    }
}
