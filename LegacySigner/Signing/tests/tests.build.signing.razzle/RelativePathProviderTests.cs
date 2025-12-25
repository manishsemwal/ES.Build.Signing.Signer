// ----------------------------------------------------------------------------------------
// <copyright file="RelativePathProviderTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------
namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using System.Collections.Generic;
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Build.Signing;
    using VisualStudio.TestTools.UnitTesting;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System;
    using RelativePathProvider = Microsoft.Build.Signing.Razzle.RelativePathProvider;

    [TestClass]
    public class RelativePathProviderTests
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
            EmptyList = new List<string>();

            KnownRoots = new List<string>();
            KnownRoots.Add("root1");
            KnownRoots.Add("root2");

            KnownPrefixes = new List<string>();
            KnownPrefixes.Add("prefix1");
            KnownPrefixes.Add("prefix2");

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
}