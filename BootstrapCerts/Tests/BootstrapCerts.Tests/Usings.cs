// ---------------------------------------------------------------------------
// <copyright file="Usings.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

#pragma warning disable IDE0065
// System usings
global using System;
global using System.Collections.Generic;
global using System.Data;
global using System.Linq;
global using System.Threading;
global using System.Threading.Tasks;

global using Microsoft.ApplicationInsights.Extensibility;
global using Microsoft.Internal.Windows.Build.Signing.CertInstallation.Telemetry;
global using Microsoft.Internal.Windows.Tools.Build.Utilities;
global using Microsoft.VisualStudio.TestTools.UnitTesting;

global using TDK;
global using TDK.Loggers;

// Aliased usings
global using DirectoryInfo = Microsoft.Internal.Windows.Tools.Build.Utilities.LongDirectoryInfo;
global using File = Microsoft.Internal.Windows.Tools.Build.Utilities.LongFile;
global using Path = Microsoft.Internal.Windows.Tools.Build.Utilities.LongPath;

global using KVP = System.Collections.Generic.KeyValuePair<string, string?>;
global using KVPnn = System.Collections.Generic.KeyValuePair<string, string>;
#pragma warning restore IDE0065
