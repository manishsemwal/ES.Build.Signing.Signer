// <copyright file="Usings.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

global using System;
global using System.Collections.Generic;
global using System.Linq;
global using System.Security.Cryptography.X509Certificates;
global using Autofac;
global using Autofac.Extras.Moq;
global using ES.Build.Certificates.Interfaces;
global using ES.Build.Signing.Data;
global using ES.Build.Signing.Data.DataModels;
global using ES.Build.Signing.Data.Enums;
global using ES.Build.Signing.Extensions;
global using ES.Build.Signing.Library;
global using ES.Build.Signing.Utilities;
global using Microsoft.Internal.Windows.Tools.Build.Utilities;
global using Microsoft.VisualStudio.TestTools.UnitTesting;
global using Moq;
global using Directory = Microsoft.Internal.Windows.Tools.Build.Utilities.LongDirectory;
global using File = Microsoft.Internal.Windows.Tools.Build.Utilities.LongFile;
global using Path = Microsoft.Internal.Windows.Tools.Build.Utilities.LongPath;

// This is for logging and telemetry
global using MVP = System.Collections.Generic.KeyValuePair<string, double>;
global using KVP = System.Collections.Generic.KeyValuePair<string, string?>;