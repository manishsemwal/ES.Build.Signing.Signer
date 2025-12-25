// ----------------------------------------------------------------------------------------
// <copyright file="EsrpClientAuthModel.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System.Collections.Generic;
    using System.Security.Cryptography.X509Certificates;

    /// <summary>
    /// Represents EsrpClient authentication file.
    /// </summary>
    public sealed class EsrpClientAuthModel
    {
        /// <summary>
        /// Auth file version.
        /// </summary>
        public string Version { get; set; }

        /// <summary>
        /// Type of authentication.
        /// </summary>
        public string AuthenticationType { get; set; }

        /// <summary>
        /// Client Id to use for authentication.
        /// </summary>
        public string ClientId { get; set; }

        /// <summary>
        /// Deserialized authentication certificate object.
        /// </summary>
        public AuthCert AuthCert { get; set; }

        /// <summary>
        /// Deserialized request signing certificate object.
        /// </summary>
        public RequestSigningCert RequestSigningCert { get; set; }

        /// <summary>
        /// Holds certificates list in the cert chain for different certificate types defined in the auth file.
        /// </summary>
        public Dictionary<CertType, IEnumerable<X509Certificate2>> CertsChain { get; }
                                = new Dictionary<CertType, IEnumerable<X509Certificate2>>();
    }

    /// <summary>
    /// Represents authentication certificate data defined in the auth file.
    /// </summary>
    public sealed class AuthCert
    {
        /// <summary>
        /// Specifies certificate subject name.
        /// </summary>
        public string SubjectName { get; set; }

        /// <summary>
        /// Specifies certificate store location.
        /// </summary>
        public string StoreLocation { get; set; }

        /// <summary>
        /// Specifies certificate store name.
        /// </summary>
        public string StoreName { get; set; }

        /// <summary>
        /// Specifies if the x5c claim (public key of the certificate) should be sent.
        /// </summary>
        public string SendX5c { get; set; }
    }

    /// <summary>
    /// Represents request signing certificate data defined in the auth file.
    /// </summary>
    public sealed class RequestSigningCert
    {
        /// <summary>
        /// Specifies certificate subject name.
        /// </summary>
        public string SubjectName { get; set; }

        /// <summary>
        /// Specifies certificate store location.
        /// </summary>
        public string StoreLocation { get; set; }

        /// <summary>
        /// Specifies certificate store name.
        /// </summary>
        public string StoreName { get; set; }
    }

    /// <summary>
    /// Represents different certificate types defined in the auth file.
    /// </summary>
    public enum CertType
    {
        /// <summary>
        /// Default value.
        /// </summary>
        Undefined = 0,

        /// <summary>
        /// Represents authentication certificate type defined in the auth file.
        /// </summary>
        AuthCert = 1,

        /// <summary>
        /// Represents request signing certificate type defined in the auth file.
        /// </summary>
        RequestSigningCert = 2,
    }
}
