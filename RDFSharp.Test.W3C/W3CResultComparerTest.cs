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
using System.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RDFSharp.Test.W3C;

[TestClass]
public class W3CResultComparerTest
{
    #region Tests
    [TestMethod]
    public void ShouldMatchEqualTablesWhateverTheColumnOrder()
    {
        DataTable expected = Table(new[] { "?s", "?o" }, new[] { "http://ex/a", "1" }, new[] { "http://ex/b", "2" });
        DataTable actual = Table(new[] { "?o", "?s" }, new[] { "2", "http://ex/b" }, new[] { "1", "http://ex/a" });

        Assert.IsNull(W3CResultComparer.FindDifference(expected, actual, false));
    }

    [TestMethod]
    public void ShouldReportDifferentColumnSets()
    {
        DataTable expected = Table(new[] { "?s" }, new[] { "http://ex/a" });
        DataTable actual = Table(new[] { "?s", "?o" }, new[] { "http://ex/a", "1" });

        string difference = W3CResultComparer.FindDifference(expected, actual, false);

        StringAssert.Contains(difference, "?o ?s");
    }

    [TestMethod]
    public void ShouldDistinguishUnboundFromBound()
    {
        DataTable expected = Table(new[] { "?s", "?o" }, new[] { "http://ex/a", null });
        DataTable actual = Table(new[] { "?s", "?o" }, new[] { "http://ex/a", "1" });

        Assert.IsNotNull(W3CResultComparer.FindDifference(expected, actual, false));
        Assert.IsNotNull(W3CResultComparer.FindDifference(actual, expected, false));
    }

    [TestMethod]
    public void ShouldTreatNullAndEmptyCellsAsUnbound()
    {
        DataTable expected = Table(new[] { "?s", "?o" }, new[] { "http://ex/a", null });
        DataTable actual = Table(new[] { "?s", "?o" }, new[] { "http://ex/a", string.Empty });

        Assert.IsNull(W3CResultComparer.FindDifference(expected, actual, false));
    }

    [TestMethod]
    public void ShouldEquateSimpleLiteralAndXsdStringLiteral()
    {
        DataTable expected = Table(new[] { "?o" }, new[] { "foo" });
        DataTable actual = Table(new[] { "?o" }, new[] { "foo^^http://www.w3.org/2001/XMLSchema#string" });

        Assert.IsNull(W3CResultComparer.FindDifference(expected, actual, false));
    }

    [TestMethod]
    public void ShouldEquateLanguageTagsWhateverTheirCase()
    {
        DataTable expected = Table(new[] { "?o" }, new[] { "bar@en-us" });
        DataTable actual = Table(new[] { "?o" }, new[] { "bar@EN-US" });

        Assert.IsNull(W3CResultComparer.FindDifference(expected, actual, false));
    }

    [TestMethod]
    public void ShouldNotCanonicalizeOtherLiterals()
    {
        DataTable expected = Table(new[] { "?o" }, new[] { "1^^http://www.w3.org/2001/XMLSchema#integer" });
        DataTable actual = Table(new[] { "?o" }, new[] { "01^^http://www.w3.org/2001/XMLSchema#integer" });

        Assert.IsNotNull(W3CResultComparer.FindDifference(expected, actual, false));
    }

    [TestMethod]
    public void ShouldMatchBlankNodesUnderConsistentRenaming()
    {
        DataTable expected = Table(new[] { "?x", "?y" }, new[] { "bnode:a", "bnode:b" }, new[] { "bnode:b", "bnode:a" });
        DataTable actual = Table(new[] { "?x", "?y" }, new[] { "_:q", "bnode:p" }, new[] { "bnode:p", "_:q" });

        Assert.IsNull(W3CResultComparer.FindDifference(expected, actual, false));
    }

    [TestMethod]
    public void ShouldRejectBlankNodeLabelUsedInconsistently()
    {
        DataTable expected = Table(new[] { "?x", "?y" }, new[] { "bnode:a", "http://ex/1" }, new[] { "bnode:a", "http://ex/2" });
        DataTable actual = Table(new[] { "?x", "?y" }, new[] { "bnode:p", "http://ex/1" }, new[] { "bnode:q", "http://ex/2" });

        Assert.IsNotNull(W3CResultComparer.FindDifference(expected, actual, false));
        Assert.IsNotNull(W3CResultComparer.FindDifference(actual, expected, false));
    }

    [TestMethod]
    public void ShouldBacktrackWhenTheFirstBlankNodePairingFails()
    {
        DataTable expected = Table(new[] { "?x", "?y" }, new[] { "bnode:a", null }, new[] { "bnode:a", "1" }, new[] { "bnode:c", null });
        DataTable actual = Table(new[] { "?x", "?y" }, new[] { "bnode:p", null }, new[] { "bnode:q", null }, new[] { "bnode:q", "1" });

        Assert.IsNull(W3CResultComparer.FindDifference(expected, actual, false));
    }

    [TestMethod]
    public void ShouldRespectRowOrderWhenOrdered()
    {
        DataTable expected = Table(new[] { "?o" }, new[] { "1" }, new[] { "2" });
        DataTable actual = Table(new[] { "?o" }, new[] { "2" }, new[] { "1" });

        Assert.IsNull(W3CResultComparer.FindDifference(expected, actual, false));
        Assert.IsNotNull(W3CResultComparer.FindDifference(expected, actual, true));
    }

    [TestMethod]
    public void ShouldCountDuplicateRowsAsAMultiset()
    {
        DataTable expected = Table(new[] { "?o" }, new[] { "1" }, new[] { "1" }, new[] { "2" });
        DataTable actual = Table(new[] { "?o" }, new[] { "1" }, new[] { "2" }, new[] { "2" });

        string difference = W3CResultComparer.FindDifference(expected, actual, false);

        StringAssert.Contains(difference, "missing");
        StringAssert.Contains(difference, "unexpected");
    }

    [TestMethod]
    public void ShouldReportDifferentRowCounts()
    {
        DataTable expected = Table(new[] { "?o" }, new[] { "1" });
        DataTable actual = Table(new[] { "?o" }, new[] { "1" }, new[] { "1" });

        StringAssert.Contains(W3CResultComparer.FindDifference(expected, actual, false), "1 rows expected but 2 found");
    }
    #endregion

    #region Utilities
    /// <summary>
    /// Builds a result table: a null cell becomes DBNull as in an unbound variable.
    /// </summary>
    private static DataTable Table(string[] columns, params string[][] rows)
    {
        DataTable table = new DataTable();
        foreach (string column in columns)
            table.Columns.Add(column);
        foreach (string[] row in rows)
            table.Rows.Add(Array.ConvertAll(row, cell => (object)cell ?? DBNull.Value));
        return table;
    }
    #endregion
}
