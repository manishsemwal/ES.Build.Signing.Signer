// <copyright file="CertificateMatchingHelper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Shared;

using System.Security.Cryptography.X509Certificates;
using ES.Build.Signing.SignCertInstaller.Library.Types;

/// <summary>
/// Helper class for certificate matching operations used across multiple components.
/// Provides factory method to create the certificate matching delegate based on specified criteria.
/// </summary>
public static class CertificateMatchingHelper
{
    /// <summary>
    /// Creates a certificate matching function based on the specified criteria.
    /// </summary>
    /// <param name="criteria">The criteria to use for matching certificates</param>
    /// <returns>A delegate that matches certificates based on the criteria, or null for thumbprint (default)</returns>
    public static Func<X509Certificate2Collection, X509Certificate2, X509Certificate2Collection>? CreateMatchingFunction(CertMatchCriteria criteria)
    {
        return criteria switch
        {
            CertMatchCriteria.Thumbprint => null, // default is handled as thumbprint for us
            CertMatchCriteria.SubjectName => (X509Certificate2Collection collection, X509Certificate2 certificate) =>
            {
                return collection.Find(X509FindType.FindBySubjectDistinguishedName, certificate.Subject, validOnly: false);
            }
            ,
            CertMatchCriteria.SerialNumber => (X509Certificate2Collection collection, X509Certificate2 certificate) =>
            {
                return collection.Find(X509FindType.FindBySerialNumber, certificate.SerialNumber, validOnly: false);
            }
            ,
            CertMatchCriteria.TemplateName => (X509Certificate2Collection collection, X509Certificate2 certificate) =>
            {
                const string TemplateNameOID = "1.3.6.1.4.1.311.20.2";
                string templateName = certificate.Extensions.Cast<X509Extension>()
                    .Where(e => e.Oid.Value.Equals(TemplateNameOID, StringComparison.OrdinalIgnoreCase))
                    .Select(e => e.Format(false))
                    .FirstOrDefault();
                return collection.Find(X509FindType.FindByTemplateName, templateName, validOnly: false);
            }
            ,
            CertMatchCriteria.FriendlyName => (X509Certificate2Collection collection, X509Certificate2 certificate) =>
            {
                return [.. collection.Where(c => c.FriendlyName.Equals(certificate.FriendlyName, StringComparison.OrdinalIgnoreCase))];
            }
            ,
            _ => throw new NotImplementedException($"Search criteria {criteria} is not yet implemented")
        };
    }
}