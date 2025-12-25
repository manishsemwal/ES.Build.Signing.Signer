// <copyright file="CertificateRequester.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificate.Requester;

using ES.Build.Certificates.Requester;

class CertificateRequester
{
    static int Main(string[] args)
    {
        return CommandLine.Execute(args);
    }
}

