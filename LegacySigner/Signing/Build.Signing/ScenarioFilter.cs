// ----------------------------------------------------------------------------------------
// <copyright file="ScenarioFilter.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System.Collections.Generic;
    using System.Runtime.Serialization;

    /// <summary>
    /// A class representing a filter for a set of keys and their white listed scenarios.
    /// </summary>
    [DataContract]
    public sealed class ScenarioFilter
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ScenarioFilter"/> class.
        /// </summary>
        public ScenarioFilter()
        {
            this.Keys = new HashSet<string>();
            this.Scenarios = new HashSet<Scenario>();
        }

        /// <summary>
        /// Gets the keys the filter applies to.
        /// </summary>
        [DataMember]
        public ICollection<string> Keys { get; private set; }

        /// <summary>
        /// Gets the scenarios acceptable for the keys.
        /// </summary>
        [DataMember]
        public ICollection<Scenario> Scenarios { get; private set; }
    }
}
