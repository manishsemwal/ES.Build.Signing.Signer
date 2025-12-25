// <copyright file="DepotComponentData.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools.Depots
{
    using System;

    /// <summary>
    /// This class represents an element of the segmented depots file.
    /// </summary>
    public class DepotComponentData
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DepotComponentData"/> class.
        /// </summary>
        /// <param name="depot">The depot.</param>
        /// <param name="package">The package.</param>
        /// <param name="deployment">The deployment.</param>
        /// <param name="component">The component.</param>
        /// <exception cref="System.ArgumentNullException">
        /// depot invalid
        /// or
        /// package invalid
        /// or
        /// deployment invalid
        /// or
        /// component invalid
        /// </exception>
        public DepotComponentData(string depot, string package, string deployment, string component)
        {
            if (String.IsNullOrWhiteSpace(depot))
            {
                throw new ArgumentNullException("depot");
            }

            if (String.IsNullOrWhiteSpace(package))
            {
                throw new ArgumentNullException("package");
            }

            if (String.IsNullOrWhiteSpace(deployment))
            {
                throw new ArgumentNullException("deployment");
            }

            if (String.IsNullOrWhiteSpace(component))
            {
                throw new ArgumentNullException("component");
            }

            this.Depot = depot;
            this.Package = package;
            this.Deployment = deployment;
            this.Component = component;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DepotComponentData"/> class.
        /// </summary>
        /// <param name="depot">The depot.</param>
        /// <param name="package">The package.</param>
        /// <param name="deployment">The deployment.</param>
        /// <param name="component">The component.</param>
        /// <param name="architecture">The architecture.</param>
        /// <exception cref="System.ArgumentNullException">architecture is optional, but when specified cannot be empty.</exception>
        public DepotComponentData(string depot, string package, string deployment, string component, string architecture) : this(depot, package, deployment, component)
        {
            if (String.IsNullOrWhiteSpace(architecture))
            {
                throw new ArgumentNullException("architecture is optional, but when specified cannot be empty.");
            }

            this.Architecture = architecture;
        }

        /// <summary>
        /// Gets or sets the depot.
        /// </summary>
        /// <value>
        /// The depot.
        /// </value>
        public string Depot { get; set; }

        /// <summary>
        /// Gets or sets the package.
        /// </summary>
        /// <value>
        /// The package.
        /// </value>
        public string Package { get; set; }

        /// <summary>
        /// Gets or sets the deployment.
        /// </summary>
        /// <value>
        /// The deployment.
        /// </value>
        public string Deployment { get; set; }

        /// <summary>
        /// Gets or sets the component.
        /// </summary>
        /// <value>
        /// The component.
        /// </value>
        public string Component { get; set; }

        /// <summary>
        /// Gets or sets the architecture.
        /// </summary>
        /// <value>
        /// The architecture.
        /// </value>
        public string Architecture { get; set; }
    }
}
