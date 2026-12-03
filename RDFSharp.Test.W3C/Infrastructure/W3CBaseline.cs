/*
   Copyright 2012-2026 Marco De Salvo

   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at

     http://www.apache.org/licenses/LICENSE-2.0

   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.
*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RDFSharp.Test.W3C;

/// <summary>
/// The tests of a suite that RDFSharp is known to fail, each with the reason.
/// </summary>
internal sealed class W3CBaseline
{
    private readonly Dictionary<string, string> reasonsByTestId = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>
    /// Loads a baseline file made of "test IRI reason" lines.
    /// </summary>
    internal W3CBaseline(string baselinePath)
    {
        foreach (string line in File.ReadLines(baselinePath).Select(line => line.Trim()).Where(line => line.Length > 0 && !line.StartsWith('#')))
        {
            // The IRI never contains spaces: what follows the first one is the reason
            string[] fields = line.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            reasonsByTestId[fields[0]] = fields.Length > 1 ? fields[1] : "known failure";
        }
    }

    /// <summary>
    /// Settles a test run against the baseline: failureMessage is null when the test passed.
    /// </summary>
    internal void Settle(string testId, string failureMessage)
    {
        bool isKnownFailure = reasonsByTestId.TryGetValue(testId, out string reason);

        // A listed test that passes means the baseline is out of date: the entry must go so that the gain is locked in
        if (failureMessage == null && isKnownFailure)
            Assert.Fail($"{testId} passes now: remove it from the baseline.");

        // A listed test that fails is the expected state: it is shown as inconclusive and carries its reason
        if (failureMessage != null && isKnownFailure)
            Assert.Inconclusive(reason);

        // An unlisted test that fails is a regression or a gap that nobody has triaged yet
        if (failureMessage != null)
            Assert.Fail(failureMessage);
    }

    /// <summary>
    /// Fails when the baseline lists an IRI that none of the given tests has.
    /// </summary>
    internal void AssertNoStaleEntries(IEnumerable<W3CTestCase> testCases)
    {
        HashSet<string> testIds = new HashSet<string>(testCases.Select(testCase => testCase.Id), StringComparer.Ordinal);
        List<string> staleIds = reasonsByTestId.Keys.Where(testId => !testIds.Contains(testId)).ToList();
        Assert.IsEmpty(staleIds, "Stale baseline entries that match no test: " + string.Join(", ", staleIds));
    }
}
