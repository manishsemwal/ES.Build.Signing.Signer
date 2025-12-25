// <copyright file="WriteOptionToResponseFileAttribute.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System;

/// <summary>
/// Marks the option to be written to response file when <see cref="GenerateStaticResponseFileCommand"/> is executed.
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public class WriteOptionToResponseFileAttribute : Attribute
{
}