// ---------------------------------------------------------------------------
// <copyright file="Usings.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

#pragma warning disable IDE0065
// System usings
global using System;
global using System.Collections.Generic;
global using System.ComponentModel;
global using System.Data;
global using System.Diagnostics;
global using System.IO;
global using System.Linq;
global using System.Reflection;
global using System.Text;
global using Microsoft.Internal.Windows.Tools.Build.Utilities;
global using Microsoft.Internal.Windows.Tools.Build.Utilities.Logging;
global using TDK;
global using TDK.Loggers;

// Aliased usings
global using FileInfo = Microsoft.Internal.Windows.Tools.Build.Utilities.LongFileInfo;

// Like a KVP, but the value is a numeric measurement
global using MVP = System.Collections.Generic.KeyValuePair<string, double>;

// Our usual KeyValuPair has a nullable value
global using KVP = System.Collections.Generic.KeyValuePair<string, string?>;

// A non-nullable version
global using KVPnn = System.Collections.Generic.KeyValuePair<string, string>;


#pragma warning restore IDE0065
