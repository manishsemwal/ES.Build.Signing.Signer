// <copyright file="BoolConverter.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Utilities;
using System;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// Converts a boolean value to/from JSON.
/// System.Text.Json by default does not support parsing quoted "true" / "false"
/// as a boolean data type. Newtonsoft does this by default.
/// https://stackoverflow.com/a/68685773
/// </summary>
public class BoolConverter : JsonConverter<bool>
{
    /// <summary>
    /// Writes a boolean value to JSON.
    /// </summary>
    /// <param name="writer"></param>
    /// <param name="value"></param>
    /// <param name="options"></param>
    public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options) =>
        writer.WriteBooleanValue(value);

    /// <summary>
    /// Reads a boolean value from JSON.
    /// </summary>
    /// <param name="reader"></param>
    /// <param name="typeToConvert"></param>
    /// <param name="options"></param>
    /// <returns></returns>
    /// <exception cref="JsonException"></exception>
    public override bool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType switch
        {
            JsonTokenType.True => true,
            JsonTokenType.False => false,
            JsonTokenType.String => bool.TryParse(reader.GetString(), out var b) ? b : throw new JsonException(),
            JsonTokenType.Number => reader.TryGetInt64(out long l) ? Convert.ToBoolean(l) : reader.TryGetDouble(out double d) ? Convert.ToBoolean(d) : false,
            _ => throw new JsonException(),
        };
}
