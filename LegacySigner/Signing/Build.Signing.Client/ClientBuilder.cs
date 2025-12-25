// ----------------------------------------------------------------------------------------
// <copyright file="ClientBuilder.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Client
{
    using Autofac;
    using Microsoft.Build.Signing.Razzle;

    /// <summary>
    /// The builders for the Build.Signing.Client project
    /// </summary>
    public static class ClientBuilder
    {
        /// <summary>
        /// Gets the container for Build.Signing.Client's classes
        /// </summary>
        /// <returns></returns>
        public static ContainerBuilder GetClientContainer()
        {
            ContainerBuilder container = new ContainerBuilder();
            RazzleBuilder.RegisterRazzle(ref container);
            BuildSigningBuilder.RegisterBuildSigning(ref container);

            return container;
        }
    }
}