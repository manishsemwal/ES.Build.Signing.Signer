// <copyright file="Usings.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

global using Azure.Core;
global using Azure.Security.KeyVault.Secrets;
global using ES.Build.Signing.Extensions;
global using Microsoft.Internal.Windows.Tools.Build.Utilities;
global using Microsoft.Internal.Windows.Tools.Auth.Implementations;
global using Microsoft.Internal.Windows.Tools.Auth.Implementations.Configurations;
global using Microsoft.Internal.Windows.Tools.Auth.Interfaces;
global using ES.Build.Signing.SignCertInstaller.Interfaces;
global using ES.Build.Signing.SignCertInstaller.Types;
global using ES.Build.Signing.SignCertInstaller.Library.Types;
global using ES.Build.Signing.SignCertInstaller.Library.Types.Extensions;
global using Microsoft.Internal.Windows.Tools.Utilities.Certificates;
global using Microsoft.Internal.Windows.Tools.Utilities.Certificates.Implementations;
global using Microsoft.Internal.Windows.Tools.Utilities.Certificates.Interfaces;
global using Newtonsoft.Json;
global using System.Diagnostics;
global using System.Security.Cryptography;
global using System.Security.Cryptography.X509Certificates;
global using System.Text.RegularExpressions;
global using System.Xml.Linq;
global using TDK;

global using KVP = System.Collections.Generic.KeyValuePair<string, string>;
global using MVP = System.Collections.Generic.KeyValuePair<string, double>;