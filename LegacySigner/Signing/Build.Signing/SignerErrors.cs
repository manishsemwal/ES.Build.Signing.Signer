// ------------------------------------------------------------------------------------
// Copyright(c) Microsoft Corporation.  All rights reserved.
// ------------------------------------------------------------------------------------
namespace Microsoft.Build.Signing
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Globalization;
    using System.Linq;
    using System.Resources;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System.Reflection;

    public static partial class SignerErrors
    {
        private static readonly Dictionary<string, string> stringsCache = new Dictionary<string, string>();

        /// <summary>
        /// Instantiates static instance of Strings
        /// Populates the stringsCache dictionary with errors from the external resource (.resx) file
        /// </summary>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1810")]
        static SignerErrors()
        {
            try
            {
                string stringResourcesFile = @"SignerErrors.resx";
                var assemblyDirectory = LongPath.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                var stringResourcesFilePath = LongPath.Combine(assemblyDirectory, stringResourcesFile);

                using (ResXResourceReader reader = new ResXResourceReader(stringResourcesFilePath))
                {
                    var enumerator = reader.GetEnumerator();
                    while (enumerator.MoveNext())
                    {
                        stringsCache.Add(enumerator.Key.ToString(), enumerator.Value.ToString());
                    }
                }
            }
            catch (Exception ex)
            {
                throw new SignerException("Error initializing Build Composition error handler", ex);
            }
        }

        /// <summary>
        /// Tries to get the error or string corresponding to stringName.
        /// If error found that starts with one of the common error types, turn error string into error message
        /// </summary>
        /// <exception cref="System.Exception"> Throws exception if no corresponding error </exception>
        /// <param name="stringCode"> Name of error or string to find in stringsCache </param>
        /// <param name="args"> Optional list of params to be used for formatting the returned string </param>
        /// <returns> String as found in stringsCache, as error message if applicable </returns>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA2204")]
        private static string GetString(string stringCode, params object[] args)
        {
            string stringValue = string.Empty;

            if (!stringsCache.TryGetValue(stringCode, out stringValue))
            {
                throw new KeyNotFoundException(stringCode);
            }

            if (string.IsNullOrWhiteSpace(stringValue))
            {
                throw new SignerException($"SGNR0000: Error message is empty. Name: {stringCode}. There is a mismatch with the SignerErrors.resx file - may need to update.");
            }

            string formattedString = stringValue;

            if (args != null && args.Length > 0)
            {
                if (args[0] is CultureInfo culture)
                {
                    args = args.Skip(1).ToArray();
                }
                else
                {
                    culture = CultureInfo.InvariantCulture;
                }

                formattedString = string.Format(culture, stringValue, args);
            }

            // Send telemetry only for ErrorCodes.
            //BuildCompositionTelemetry.Write(stringCode, stringValue, branchName, buildArch, buildType, buildVersion, buildCorrelationId, args);

            return $"{stringCode} : {formattedString}";
        }
    }
}