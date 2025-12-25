// ----------------------------------------------------------------------------------------
// <copyright file="ScenarioFilterExtensionTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using System;
    using System.Collections.Generic;
    using Microsoft.Build.Signing;
    using Microsoft.Build.Signing.Razzle;
    using VisualStudio.TestTools.UnitTesting;

    [TestClass]
    public sealed class ScenarioFilterExtensionTests
    {
        private ScenarioFilter testFilter;

        private List<ScenarioFilter> testFilters;

        [TestInitialize]
        public void TestInitialize()
        {
            this.testFilter = new ScenarioFilter();
            this.testFilters = new List<ScenarioFilter> { this.testFilter };
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void ContainsKeyThrowsWhenScenarioFilterNull()
        {
            ScenarioFilterExtensions.ContainsKey(null, "foo");
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void ContainsKeyThrowsWhenKeyIsNullOrWhiteSpace()
        {
            this.testFilter.ContainsKey(null);
        }

        [TestMethod]
        public void ContainsKeyReturnsTrueWhenScenarioFilterHasExactMatch()
        {
            const string Key = "foo";
            this.testFilter.Keys.Add(Key);

            Assert.IsTrue(this.testFilter.ContainsKey(Key), "ContainsKey returns false when filter contains key.");
        }

        [TestMethod]
        public void ContainsKeyReturnsTrueWhenScenarioFilterHasWildCardMatch()
        {
            this.testFilter.Keys.Add("foo*");

            Assert.IsTrue(this.testFilter.ContainsKey("foobar"), "ContainsKey returns false when filter contains wild card match.");
        }

        [TestMethod]
        public void ContainsKeyReturnsTrueWhenScenarioFilterHasExactMatchAndWildCardMatch()
        {
            const string Key = "foobar";
            this.testFilter.Keys.Add(Key);
            this.testFilter.Keys.Add("foo*");

            Assert.IsTrue(this.testFilter.ContainsKey(Key), "ContainsKey returns false when filter contains an exact match and a wild card match.");
        }

        [TestMethod]
        public void ContainsKeyReturnsFalseWhenScenarioFilterHasNoMatches()
        {
            this.testFilter.Keys.Add("foo");
            this.testFilter.Keys.Add("foo*");

            Assert.IsFalse(this.testFilter.ContainsKey("bar"), "ContainsKey returns true when filter does not contain any match.");
        }

        [TestMethod]
        public void ContainsKeyReturnsFalseWhenFilterKeysEmpty()
        {
            Assert.IsFalse(this.testFilter.ContainsKey("foo"), "ContainsKeyReturns true when filter does not have any keys.");
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void GetBestMatchThrowsWhenFiltersNull()
        {
            ScenarioFilterExtensions.GetBestMatch(null, "foo");
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void GetBestMatchhrowsWhenKeyNullOrWhitespace()
        {
            this.testFilters.GetBestMatch(null);
        }

        [TestMethod]
        public void GetBestMatchReturnsScenarioWhenExactMatchFound()
        {
            const string Key = "foo";
            this.testFilter.Keys.Add(Key);

            Assert.AreEqual(this.testFilters.GetBestMatch(Key), this.testFilter, "GetBestMatch did not return filter on exact match.");
        }

        [TestMethod]
        public void GetBestMatchReturnScenarioFilterReturnsWhenWildCardMatchFound()
        {
            this.testFilter.Keys.Add("foo*");

            Assert.AreEqual(this.testFilters.GetBestMatch("foobar"), this.testFilter, "GetBestMatch did not return filter on wild card match.");
        }

        [TestMethod]
        public void GetBestMatchReturnsNullWhenNoMatch()
        {
            this.testFilter.Keys.Add("foo*");

            ScenarioFilter scenarioFilter = new ScenarioFilter();
            scenarioFilter.Keys.Add("foobar");
            this.testFilters.Add(scenarioFilter);

            Assert.IsNull(this.testFilters.GetBestMatch("bar"), "GetBestMatch returned filter when there is no match.");
        }

        [TestMethod]
        public void GetBestMatchReturnsScenarioWhenExactMatchFoundMultipleFilters()
        {
            const string Key = "foo";
            this.testFilter.Keys.Add(Key);

            ScenarioFilter scenarioFilter = new ScenarioFilter();
            scenarioFilter.Keys.Add("bar*");
            this.testFilters.Add(scenarioFilter);

            Assert.AreEqual(this.testFilters.GetBestMatch(Key), this.testFilter, "GetBestMatch did not return filter on exact match.");
        }

        [TestMethod]
        public void GetBestMatchReturnScenarioFilterReturnsWhenWildCardMatchFoundMultipleFilters()
        {
            this.testFilter.Keys.Add("foo*");

            ScenarioFilter scenarioFilter = new ScenarioFilter();
            scenarioFilter.Keys.Add("bar");
            this.testFilters.Add(scenarioFilter);

            Assert.AreEqual(this.testFilters.GetBestMatch("foobar"), this.testFilter, "GetBestMatch did not return filter on wild card match.");
        }

        [TestMethod]
        public void GetBestMatchPrefersExactMatchOverWildCardMatch()
        {
            const string Key = "foobar";
            this.testFilter.Keys.Add(Key);

            ScenarioFilter scenarioFilter = new ScenarioFilter();
            scenarioFilter.Keys.Add("foo*");
            this.testFilters.Add(scenarioFilter);

            Assert.AreEqual(this.testFilters.GetBestMatch(Key), this.testFilter, "GetBestMatch did not return exact match.");
        }

        [TestMethod]
        public void GetBestMatchPrefersLongestWildCardMatch()
        {
            this.testFilter.Keys.Add("foobar*");

            ScenarioFilter scenarioFilter = new ScenarioFilter();
            scenarioFilter.Keys.Add("foo*");
            this.testFilters.Add(scenarioFilter);

            Assert.AreEqual(this.testFilters.GetBestMatch("foobarfoo"), this.testFilter, "GetBestMatch did not return longest wild card match.");
        }
    }
}
