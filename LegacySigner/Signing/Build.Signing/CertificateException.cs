// ----------------------------------------------------------------------------------------
// <copyright file="SignerException.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System;

    /// <summary>
    /// A common exception for certificates
    /// </summary>
    [Serializable()]
    public class CertificateException : Exception
    {
        public CertificateException() : base() { }
        public CertificateException(string message) : base(message) { }
        public CertificateException(string message, Exception inner) : base(message, inner) { }
        protected CertificateException(System.Runtime.Serialization.SerializationInfo info,
            System.Runtime.Serialization.StreamingContext context) : base(info, context) { }
    }
}