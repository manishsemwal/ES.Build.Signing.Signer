// <copyright file="RelativePathProvider.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// A class defining a RelativePathProvider
/// </summary>
public sealed class RelativePathProvider : IRelativePathProvider
{
    /*
     *
     * Do NOT change the implementation of RelativePath in any way without talking to the code integrity team
     *
     */

    /// <summary>
    /// Gets the root directory for binaries.
    /// </summary>
    /// <value>
    /// The root directory for binaries.
    /// </value>
    public List<string> RootPrefixes { get; }

    /// <summary>
    /// Gets the instrumentation prefixes.
    /// </summary>
    private List<string> InstrumentationPrefixes { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="RelativePathProvider"/> class.
    /// </summary>
    /// <param name="rootPrefixes">List of root prefixes</param>
    /// <param name="instrumentationPrefixes">List of instrumentation prefixes</param>
    public RelativePathProvider(IEnumerable<string> rootPrefixes, IEnumerable<string> instrumentationPrefixes)
    {
        RootPrefixes = [];
        foreach (string rootPrefix in rootPrefixes)
        {
            ArgumentNullException.ThrowIfNull(rootPrefix);
            RootPrefixes.Add(Variables.ExpandVariables(rootPrefix));
        }

        InstrumentationPrefixes = [];
        foreach (string instrumentationPrefix in instrumentationPrefixes)
        {
            ArgumentNullException.ThrowIfNull(instrumentationPrefix);
            InstrumentationPrefixes.Add(Variables.ExpandVariables(instrumentationPrefix));
        }
    }

    public string RelativePath(string fileName, bool foldInstrumentationPaths)
    {
        ArgumentNullException.ThrowIfNull(fileName);

        string trimmedFile = fileName;
        string fullFile = Variables.ExpandVariables(fileName);

        // In the constructor, each entry was trimmed to make sure there were no extra trailing separators, but add
        // in a single separator here to make sure that it really is the root for the path. e.g. S:\foo vs
        // S:\foobar, without the \, S:\foobar would give a false positive match for S:\foo.
        foreach (string rootPrefix in RootPrefixes)
        {
            if (fullFile.StartsWith(rootPrefix + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                trimmedFile = fullFile.Substring(rootPrefix.Length).TrimStart(Path.DirectorySeparatorChar);
                break;
            }
        }

        if (foldInstrumentationPaths)
        {
            // Similar to the binary root, add a single separator to ensure it really is the prefix. e.g. so
            // coveragemap\ would not give a false positive match for coverage.
            string? prefix = InstrumentationPrefixes.SingleOrDefault(instrumentationPrefix =>
                trimmedFile.StartsWith(instrumentationPrefix + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
            if (prefix is not null)
            {
                trimmedFile = trimmedFile.Substring(prefix.Length).TrimStart(Path.DirectorySeparatorChar);
            }
        }

        return trimmedFile;
    }
}