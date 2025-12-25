// ----------------------------------------------------------------------------------------
// <copyright file="OptionValueType.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools
{
    /// <summary>
    ///    Specifies the type of value a command line option can take.
    /// </summary>
    public enum OptionValueType
    {
        /// <summary>
        ///    Option cannot take a value.
        /// </summary>
        NoValue,

        /// <summary>
        ///    Value is required.
        /// </summary>
        ValueRequired,

        /// <summary>
        ///    Value is optional.
        /// </summary>
        ValueOptional
    }
}
