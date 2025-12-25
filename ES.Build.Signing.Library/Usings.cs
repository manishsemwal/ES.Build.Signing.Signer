// <copyright file="Usings.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

global using System;
global using System.Collections.Generic;
global using System.Linq;
global using System.Security.Cryptography.X509Certificates;
global using ES.Build.Certificates.Interfaces;
global using ES.Build.Signing.Data;
global using ES.Build.Signing.Data.DataModels;
global using ES.Build.Signing.Data.Enums;
global using ES.Build.Signing.Data.Interfaces;
global using ES.Build.Signing.Extensions;
global using ES.Build.Signing.Utilities;
global using Microsoft.Internal.Windows.Tools.Build.Utilities;
global using TDK;

global using Directory = Microsoft.Internal.Windows.Tools.Build.Utilities.LongDirectory;
global using File = Microsoft.Internal.Windows.Tools.Build.Utilities.LongFile;
global using FileInfo = Microsoft.Internal.Windows.Tools.Build.Utilities.LongFileInfo;
global using Path = Microsoft.Internal.Windows.Tools.Build.Utilities.LongPath;

// This is for logging and telemetry
global using MVP = System.Collections.Generic.KeyValuePair<string, double>;
global using KVP = System.Collections.Generic.KeyValuePair<string, string?>;