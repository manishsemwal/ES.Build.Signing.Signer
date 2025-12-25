// ----------------------------------------------------------------------------------------
// <copyright file="PathProviderBase.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using Microsoft.Build.Signing.Razzle.Properties;
    using Microsoft.Internal.Windows.Tools;
    using System;
    using System.Diagnostics.CodeAnalysis;

    /// <summary>
    /// A base class with shared functionality for other path providers.
    /// </summary>
    [SuppressMessage("Microsoft.Design", "CA1053")]
    public class PathProviderBase
    {
        /// <summary>
        /// Tries to get the command for <paramref name="symbol"/> from Toolpaths.json. If that fails for any reason, 
        /// such as running in a branch that doesn't have Toolpaths.json, returns the default value from Settings.
        /// </summary>
        /// <param name="symbol"></param>
        /// <param name="defaultSettingName"></param>
        /// <returns>The command string that <paramref name="symbol"/> resolves to.</returns>
        public static string GetCommandForSymbol(string symbol, string defaultSettingName)
        {
            string command;
            try
            {
                command = ToolLocator.GetCommandForSymbol(symbol);
            }
            catch (Exception)
            {
                command = Settings.Default[defaultSettingName] as string;
                if (command == null)
                {
                    throw;
                }
            }
            return Environment.ExpandEnvironmentVariables(command);
        }
    }

    // TODO: If any of the required paths have more than one value depending on branch, we will have to process them as string[] instead of string.
}
