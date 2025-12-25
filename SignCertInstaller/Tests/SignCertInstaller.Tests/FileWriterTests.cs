// <copyright file="FileWriterTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>


namespace ES.Build.Signing.SignCertInstaller.Tests;

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Azure.Security.KeyVault.Secrets;
using ES.Build.Signing.SignCertInstaller.Implementations;
using Microsoft.Internal.Windows.Tools.Build.Utilities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass()]
public sealed class FileWriterTests
{
    private static readonly string[] Values = ["Rmlyc3Q=", "U2Vjb25k", "VGhpcmQ="];
    private static readonly string[] Names = ["First", "Second", "Third"];
    private static readonly KeyVaultSecret[] Bundles = Names.Zip(Values, (n, v) => new KeyVaultSecret(n, v)).ToArray();

    [TestMethod()]
    public void WriteToFileWritesFile()
    {
        string file = Environment.ExpandEnvironmentVariables($"%temp%\\{Guid.NewGuid()}\\{Path.GetRandomFileName()}");

        var writer = new FileWriter();
        writer.WriteSecretValueToFile(Bundles[0], file);
        Assert.IsTrue(LongFile.Exists(file));
        LongFile.Delete(file);
    }

    [TestMethod()]
    public async Task WriteToFileWritesFilesInParallel()
    {
        string dir = Environment.ExpandEnvironmentVariables($"%temp%\\{Guid.NewGuid()}");
        string[] files = Values.Select(v => $"{dir}\\{v}.cer").ToArray();
        var writer = new FileWriter();
        var tasks = files.Select(f => Task.Run(() => writer.WriteSecretValueToFile(Bundles[0], f)));

        await Task.WhenAll(tasks).ConfigureAwait(false);

        files.ToList().ForEach(f => Assert.IsTrue(LongFile.Exists(f)));
    }

}

