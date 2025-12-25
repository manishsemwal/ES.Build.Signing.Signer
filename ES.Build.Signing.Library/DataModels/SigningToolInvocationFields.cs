// <copyright file="SigningToolInvocationFields.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System.Reflection;

/// <summary>
/// Class used to store telemetry information
/// </summary>
public class SigningToolInvocationFields
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SigningToolInvocationFields"/> class.
    /// </summary>
    public SigningToolInvocationFields()
    {
        // Intentionally left blank, used for serialization
    }

    /// <summary>
    /// Amount of time before the next attempt is made
    /// </summary>
    public int BackoffTime { get; set; }

    /// <summary>
    /// The attempt number of this invocation
    /// </summary>
    public int CurrentAttempt { get; set; }

    /// <summary>
    /// Number of files signed
    /// </summary>
    public int FileNum { get; set; }

    /// <summary>
    /// The maximum number of attempts before failing out
    /// </summary>
    public int MaximumAttempts { get; set; }

    /// <summary>
    /// The return code of the tool
    /// </summary>
    public int ReturnCode { get; set; }

    /// <summary>
    /// Runtime of the tool
    /// </summary>
    public int RunTime { get; set; }

    /// <summary>
    /// Tool used
    /// </summary>
    public string? SigningTool { get; set; }

    /// <summary>
    /// Type of signing used
    /// </summary>
    public string? SigningType { get; set; }

    /// <summary>
    /// Whether or not the tool succeeded
    /// </summary>
    public bool Succeeded { get; set; }

    /// <summary>
    /// Returns a <see cref="string"/> that represents this instance.
    /// </summary>
    /// <returns>A <see cref="string"/> that represents this instance.</returns>
    public override string ToString()
    {
        List<string> strings = [];
        foreach (PropertyInfo property in GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            object value = property.GetValue(this, null);
            if(value is not null)
            {
                strings.Add($"{property.Name}: {value}");
            }
        }

        return string.Join(" | ", strings);
    }
}