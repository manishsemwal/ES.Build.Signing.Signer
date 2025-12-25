// <copyright file="Constants.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data
{
    /// <summary>
    /// Class used for storing constants
    /// </summary>
    public static class Constants
    {
        /// <summary>
        /// Default JSON serializer options
        /// </summary>
        public static readonly JsonSerializerOptions DefaultJsonSerializerOptions = new()
        {
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        };
    }
}