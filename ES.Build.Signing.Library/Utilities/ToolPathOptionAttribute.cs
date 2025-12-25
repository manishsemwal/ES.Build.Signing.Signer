// <copyright file="ToolPathOptionAttribute.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System;

/// <summary>
/// Marks the option to be updated with value from tool definition file.
/// The option will be considered to be written to response file by default.
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public class ToolPathOptionAttribute : WriteOptionToResponseFileAttribute
{
    /// <summary>
    /// Symbolic name of the tool.
    /// </summary>
    private readonly string ToolSymbolicName;

    /// <summary>
    /// Initializes a new instance of the <see cref="ToolPathOptionAttribute"/> class.
    /// </summary>
    /// <param name="toolSymbolicName">Symbolic name of the tool.</param>
    public ToolPathOptionAttribute(string toolSymbolicName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(toolSymbolicName, nameof(toolSymbolicName));
        ToolSymbolicName = toolSymbolicName;
    }

    /// <summary>
    /// Read tool definition files and return command string for the given symbolic name.
    /// </summary>
    /// <param name="toolDefinitionsPath">Path to the tool definition files.</param>
    /// <returns>Command string for the given symbolic name.</returns>
    public string? GetToolCommandString(string? toolDefinitionsPath)
    {
        return Utilities.GetToolCommandString(toolDefinitionsPath, ToolSymbolicName);
    }
}