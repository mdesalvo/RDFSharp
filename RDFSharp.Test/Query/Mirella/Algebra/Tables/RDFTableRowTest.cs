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

using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using RDFSharp.Model;
using RDFSharp.Query;

namespace RDFSharp.Test.Query;

[TestClass]
public class RDFTableRowTest
{
    #region Utilities
    private static RDFTableRow BuildRow(params string[] cells)
    {
        Dictionary<string, int> ordinals = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            { "?S", 0 },
            { "?P", 1 },
            { "?O", 2 }
        };
        return new RDFTableRow(cells.Select(RDFTestUtilities.ToTerm).ToArray(), ordinals);
    }
    #endregion

    #region Tests
    [TestMethod]
    public void ShouldAccessCellByColumnName()
    {
        RDFTableRow row = BuildRow("ex:s", "ex:p", "ex:o");

        Assert.AreEqual("ex:s", row["?S"]?.ToString());
        Assert.AreEqual("ex:p", row["?P"]?.ToString());
        Assert.AreEqual("ex:o", row["?O"]?.ToString());
    }

    [TestMethod]
    public void ShouldAccessCellByColumnNameCaseInsensitively()
    {
        RDFTableRow row = BuildRow("ex:s", "ex:p", "ex:o");

        Assert.AreEqual("ex:s", row[" ?s "]?.ToString());
        Assert.AreEqual("ex:p", row["?p"]?.ToString());
    }

    [TestMethod]
    public void ShouldAccessCellByOrdinal()
    {
        RDFTableRow row = BuildRow("ex:s", "ex:p", "ex:o");

        Assert.AreEqual("ex:s", row[0]?.ToString());
        Assert.AreEqual("ex:p", row[1]?.ToString());
        Assert.AreEqual("ex:o", row[2]?.ToString());
    }

    [TestMethod]
    public void ShouldTreatNullCellAsUnbound()
    {
        RDFTableRow row = BuildRow("ex:s", null, "ex:o");

        Assert.IsNull(row["?P"]);
        Assert.IsTrue(row.IsUnbound("?P"));
        Assert.IsFalse(row.IsBound("?P"));
    }

    [TestMethod]
    public void ShouldTreatNonNullCellAsBound()
    {
        RDFTableRow row = BuildRow("ex:s", "ex:p", "ex:o");

        Assert.IsTrue(row.IsBound("?S"));
        Assert.IsFalse(row.IsUnbound("?S"));
    }

    [TestMethod]
    public void ShouldThrowAccessingUnknownColumnByName()
    {
        RDFTableRow row = BuildRow("ex:s", "ex:p", "ex:o");

        Assert.ThrowsExactly<RDFQueryException>(() => { _ = row["?X"]; });
    }

    [TestMethod]
    public void ShouldThrowCheckingUnboundOnUnknownColumn()
    {
        RDFTableRow row = BuildRow("ex:s", "ex:p", "ex:o");

        Assert.ThrowsExactly<RDFQueryException>(() => row.IsUnbound("?X"));
    }

    [TestMethod]
    public void ShouldThrowCheckingBoundOnUnknownColumn()
    {
        RDFTableRow row = BuildRow("ex:s", "ex:p", "ex:o");

        Assert.ThrowsExactly<RDFQueryException>(() => row.IsBound("?X"));
    }

    [TestMethod]
    public void ShouldThrowAccessingNullColumnByName()
    {
        RDFTableRow row = BuildRow("ex:s", "ex:p", "ex:o");

        Assert.ThrowsExactly<RDFQueryException>(() => { _ = row[null]; });
    }

    [TestMethod]
    public void ShouldThrowCheckingUnboundOnNullColumn()
    {
        RDFTableRow row = BuildRow("ex:s", "ex:p", "ex:o");

        Assert.ThrowsExactly<RDFQueryException>(() => row.IsUnbound(null));
    }

    [TestMethod]
    public void ShouldThrowCheckingBoundOnNullColumn()
    {
        RDFTableRow row = BuildRow("ex:s", "ex:p", "ex:o");

        Assert.ThrowsExactly<RDFQueryException>(() => row.IsBound(null));
    }

    [TestMethod]
    public void ShouldThrowAccessingWhitespaceColumnByName()
    {
        RDFTableRow row = BuildRow("ex:s", "ex:p", "ex:o");

        Assert.ThrowsExactly<RDFQueryException>(() => { _ = row["   "]; });
    }

    [TestMethod]
    public void ShouldCheckHasColumn()
    {
        RDFTableRow row = BuildRow("ex:s", "ex:p", "ex:o");

        Assert.IsTrue(row.HasColumn("?S"));
        //Column names are normalized (Trim + UpperInvariant)
        Assert.IsTrue(row.HasColumn(" ?s "));
        //Absent and null names answer gracefully (no throw), like DataColumnCollection.Contains
        Assert.IsFalse(row.HasColumn("?X"));
        Assert.IsFalse(row.HasColumn(null));
    }

    [TestMethod]
    public void ShouldGetPatternMemberOfBoundResource()
    {
        RDFTableRow row = BuildRow("http://ex.org/s", "http://ex.org/p", "http://ex.org/o");

        RDFPatternMember patternMember = row.GetPatternMember("?S");

        Assert.IsInstanceOfType<RDFResource>(patternMember);
        Assert.IsTrue(patternMember.Equals(new RDFResource("http://ex.org/s")));
    }

    [TestMethod]
    public void ShouldGetPatternMemberOfBoundLiteral()
    {
        RDFTableRow row = BuildRow("http://ex.org/s", new RDFPlainLiteral("hello", "en").ToString(), "http://ex.org/o");

        RDFPatternMember patternMember = row.GetPatternMember("?P");

        Assert.IsInstanceOfType<RDFPlainLiteral>(patternMember);
        Assert.IsTrue(patternMember.Equals(new RDFPlainLiteral("hello", "en")));
    }

    [TestMethod]
    public void ShouldGetNullPatternMemberOfUnboundCell()
    {
        RDFTableRow row = BuildRow("http://ex.org/s", null, "http://ex.org/o");

        Assert.IsNull(row.GetPatternMember("?P"));
    }

    [TestMethod]
    public void ShouldGetPatternMemberOfEmptyLiteralAsBound()
    {
        //A bound empty literal is a value: only a null cell is UNBOUND
        RDFTableRow row = BuildRow("http://ex.org/s", new RDFPlainLiteral(string.Empty).ToString(), "http://ex.org/o");

        Assert.IsTrue(row.GetPatternMember("?P").Equals(RDFPlainLiteral.Empty));
    }

    [TestMethod]
    public void ShouldThrowGettingPatternMemberOfUnknownColumn()
    {
        RDFTableRow row = BuildRow("http://ex.org/s", "http://ex.org/p", "http://ex.org/o");

        Assert.ThrowsExactly<RDFQueryException>(() => row.GetPatternMember("?X"));
    }

    [TestMethod]
    public void ShouldGiveSameKeyToRowsWithSameTerms()
        => Assert.AreEqual(BuildRow("ex:s", null, "hello@en").GetKey(), BuildRow("ex:s", null, "hello@EN").GetKey());

    [TestMethod]
    public void ShouldGiveDifferentKeysToRowsWithSameTextButDifferentTerms()
    {
        Dictionary<string, int> ordinals = new Dictionary<string, int>(StringComparer.Ordinal) { { "?S", 0 } };
        RDFPatternMember[] terms =
        [
            new RDFResource("http://ex.org/"), new RDFPlainLiteral("http://ex.org/"),
            new RDFPlainLiteral("info@ACME"), new RDFPlainLiteral("info", "acme"),
            new RDFPlainLiteral($"5^^{RDFVocabulary.XSD.INTEGER}"), new RDFTypedLiteral("5", RDFModelEnums.RDFDatatypes.XSD_INTEGER),
            RDFPlainLiteral.Empty, null
        ];

        HashSet<string> keys = [.. terms.Select(term => new RDFTableRow([term], ordinals).GetKey())];

        Assert.HasCount(terms.Length, keys);
    }

    [TestMethod]
    public void ShouldGiveKeyOfRequestedColumnsOnly()
    {
        RDFTableRow row = BuildRow("ex:s", "ex:p1", null);
        RDFTableRow otherRow = BuildRow("ex:s", "ex:p2", null);

        Assert.AreEqual(row.GetKey([0, 2]), otherRow.GetKey([0, 2]));
        Assert.AreNotEqual(row.GetKey([0, 1]), otherRow.GetKey([0, 1]));
        //The place of an unbound cell counts: the same term in another column is another row
        Assert.AreNotEqual(BuildRow("ex:s", null, null).GetKey(), BuildRow(null, "ex:s", null).GetKey());
    }
    #endregion
}