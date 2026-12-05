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
        return new RDFTableRow(cells, ordinals);
    }
    #endregion

    #region Tests
    [TestMethod]
    public void ShouldAccessCellByColumnName()
    {
        RDFTableRow row = BuildRow("ex:s", "ex:p", "ex:o");

        Assert.AreEqual("ex:s", row["?S"]);
        Assert.AreEqual("ex:p", row["?P"]);
        Assert.AreEqual("ex:o", row["?O"]);
    }

    [TestMethod]
    public void ShouldAccessCellByColumnNameCaseInsensitively()
    {
        RDFTableRow row = BuildRow("ex:s", "ex:p", "ex:o");

        Assert.AreEqual("ex:s", row[" ?s "]);
        Assert.AreEqual("ex:p", row["?p"]);
    }

    [TestMethod]
    public void ShouldAccessCellByOrdinal()
    {
        RDFTableRow row = BuildRow("ex:s", "ex:p", "ex:o");

        Assert.AreEqual("ex:s", row[0]);
        Assert.AreEqual("ex:p", row[1]);
        Assert.AreEqual("ex:o", row[2]);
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

    //IP3.1 — full-row signature (used to tell distinct solutions apart, e.g. COUNT(DISTINCT *))

    [TestMethod]
    public void ShouldGiveRowSignature()
    {
        RDFTableRow row = BuildRow("ex:s", "ex:p", "ex:o");

        Assert.AreEqual("ex:s§ex:p§ex:o", row.Signature);
    }

    [TestMethod]
    public void ShouldGiveRowSignatureWithUnboundCell()
    {
        //An UNBOUND (null) cell contributes an empty chunk, so two differently-bound rows stay distinguishable
        RDFTableRow row = BuildRow("ex:s", null, "ex:o");

        Assert.AreEqual("ex:s§§ex:o", row.Signature);
    }
    #endregion
}
