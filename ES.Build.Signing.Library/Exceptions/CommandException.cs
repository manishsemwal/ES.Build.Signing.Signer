// <copyright file="CommandException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

/// <summary>
///    Base exception class for all command exceptions.
/// </summary>
public class CommandException : Exception
{
    /// <summary>
    ///    Gets or sets the command associated with this exception.
    /// </summary>
    public OptionsParser? Command { get; set; }

    /// <summary>
    ///    Default constructor.
    /// </summary>
    public CommandException()
    {
    }

    /// <summary>
    ///    Create exception with specified message.
    /// </summary>
    /// <param name="message">
    ///    Error message.
    /// </param>
    public CommandException(string message)
        : base(message)
    {
    }

    /// <summary>
    ///    Create command line exception with inner exception.
    /// </summary>
    /// <param name="message">
    ///    Error message.
    /// </param>
    /// <param name="exception">
    ///    Inner exception.
    /// </param>
    public CommandException(string message, Exception exception)
        : base(message, exception)
    {
    }

    /// <summary>
    /// Create a command exception for the specified command.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="command">The command.</param>
    public CommandException(string message, OptionsParser command)
        : base(message)
    {
        Command = command;
    }
}