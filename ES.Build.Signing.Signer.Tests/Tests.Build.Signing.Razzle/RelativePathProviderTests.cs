// <copyright file="RelativePathProviderTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using RelativePathProvider = ES.Build.Signing.Library.RelativePathProvider;

[TestClass]
public class RelativePathProviderTests : TestBase
{
    private static List<string> EmptyList;
    private static List<string> KnownRoots;
    private static List<string> KnownPrefixes;

    private static string BasePath = @"foo\bar.txt";
    private static string RelativePath;
    private static string PrefixedPath;
    private static string RelativePrefixedPath;

    [ClassInitialize]
    public static void ClassInitialize(TestContext contest)
    {
        EmptyList = [];

        KnownRoots = ["root1", "root2"];

        KnownPrefixes = ["prefix1", "prefix2"];

        RelativePath = LongPath.Combine(KnownRoots[0], BasePath);
        PrefixedPath = LongPath.Combine(KnownPrefixes[0], BasePath);
        RelativePrefixedPath = LongPath.Combine(KnownRoots[0], KnownPrefixes[0], BasePath);
    }

    [TestMethod]
    public void RelativePathProvider_NoFailureOnEmptyRootsList()
    {
        var localProvider = new RelativePathProvider(EmptyList, KnownPrefixes);
        string relativePath = localProvider.RelativePath(BasePath, false);
        Assert.AreEqual(relativePath, BasePath);
    }

    [TestMethod]
    public void RelativePathProvider_NoFailureOnEmptyPrefixList()
    {
        var localProvider = new RelativePathProvider(KnownRoots, EmptyList);
        string relativePath = localProvider.RelativePath(BasePath, false);
        Assert.AreEqual(relativePath, BasePath);
    }

    [TestMethod]
    public void RelativePathProvider_BasePath()
    {
        var localProvider = new RelativePathProvider(KnownRoots, KnownPrefixes);
        string relativePath = localProvider.RelativePath(BasePath, false);
        Assert.AreEqual(relativePath, BasePath);
    }

    [TestMethod]
    public void RelativePathProvider_RelativePath()
    {
        var localProvider = new RelativePathProvider(KnownRoots, KnownPrefixes);
        string relativePath = localProvider.RelativePath(BasePath, false);
        Assert.AreEqual(relativePath, BasePath);
    }

    [TestMethod]
    public void RelativePathProvider_PrefixPath()
    {
        var localProvider = new RelativePathProvider(KnownRoots, KnownPrefixes);
        string relativePath = localProvider.RelativePath(BasePath, false);
        Assert.AreEqual(relativePath, BasePath);
    }

    [TestMethod]
    public void RelativePathProvider_RelativePrefixPath()
    {
        var localProvider = new RelativePathProvider(KnownRoots, KnownPrefixes);
        string relativePath = localProvider.RelativePath(BasePath, false);
        Assert.AreEqual(relativePath, BasePath);
    }
}