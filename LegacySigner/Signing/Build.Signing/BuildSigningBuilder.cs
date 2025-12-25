// <copyright file="BuildSigningBuilder.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace Microsoft.Build.Signing
{
    using Autofac;

    /// <summary>
    /// The builders for the Build.Signing project
    /// </summary>
    public static class BuildSigningBuilder
    {
        /// <summary>
        /// Registers Build.Signing implementations to the given container
        /// </summary>
        public static ContainerBuilder RegisterBuildSigning(ref ContainerBuilder container)
        {
            container.RegisterType<AuthenticodeSigner>().As<AuthenticodeSigner>();
            container.RegisterType<CertificateUpdater>().As<CertificateUpdater>();
            container.RegisterType<OfficialBuildBootstrapFunctions>().As<OfficialBuildBootstrapFunctions>();
            container.RegisterType<StrongNameSigner>().As<StrongNameSigner>();

            return container;
        }
    }
}