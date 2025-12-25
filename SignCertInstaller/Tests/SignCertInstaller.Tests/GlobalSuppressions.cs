// <copyright file="GlobalSuppressions.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage("Naming", "CA1707:Identifiers should not contain underscores", Justification = "Unit Tests should use Snake Case according to ES Guidance in the form of {method under test}_{expected result}", Scope = "namespaceanddescendants", Target = "ES.Build.Signing.SignCertInstaller.Tests")]
