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
using System.Data;
using System.Linq;
using RDFSharp.Model;
using RDFSharp.Query;

namespace RDFSharp.Test.Query;

[TestClass]
public class RDFTableTest
{
    #region Schema
    [TestMethod]
    public void ShouldCreateEmptyTable()
    {
        RDFTable table = new RDFTable();

        Assert.IsNotNull(table);
        Assert.AreEqual(0, table.ColumnsCount);
        Assert.AreEqual(0, table.RowsCount);
        Assert.AreEqual(0, table.Columns.Count);
        Assert.AreEqual(0, table.Rows.Count);
        Assert.IsFalse(table.IsOptional);
    }

    [TestMethod]
    public void ShouldAddColumnNormalizingName()
    {
        RDFTable table = new RDFTable();
        RDFTableColumn column = table.AddColumn("  ?subject ");

        Assert.AreEqual(1, table.ColumnsCount);
        Assert.AreEqual("?SUBJECT", column.Name);
        Assert.AreEqual(0, column.Ordinal);
        Assert.AreSame(column, table.Columns[0]);
        Assert.IsFalse(column.IsSynthetic);
    }

    [TestMethod]
    public void ShouldAddSyntheticColumn()
    {
        RDFTable table = new RDFTable();
        RDFTableColumn column = table.AddColumn("?__GROUPEXPR_0", isSynthetic: true);

        Assert.AreEqual(1, table.ColumnsCount);
        Assert.IsTrue(column.IsSynthetic);
    }

    [TestMethod]
    public void ShouldAddColumnsAssigningProgressiveOrdinals()
    {
        RDFTable table = new RDFTable();
        RDFTableColumn colS = table.AddColumn("?S");
        RDFTableColumn colP = table.AddColumn("?P");
        RDFTableColumn colO = table.AddColumn("?O");

        Assert.AreEqual(3, table.ColumnsCount);
        Assert.AreEqual(0, colS.Ordinal);
        Assert.AreEqual(1, colP.Ordinal);
        Assert.AreEqual(2, colO.Ordinal);
    }

    [TestMethod]
    public void ShouldNotAddDuplicateColumnEvenWithDifferentCasing()
    {
        RDFTable table = new RDFTable();
        RDFTableColumn first = table.AddColumn("?S");
        RDFTableColumn second = table.AddColumn("?s");

        Assert.AreEqual(1, table.ColumnsCount);
        Assert.AreSame(first, second);
    }

    [TestMethod]
    public void ShouldLookupColumnCaseInsensitively()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?S");

        Assert.IsTrue(table.HasColumn("?S"));
        Assert.IsTrue(table.HasColumn(" ?s "));
        Assert.IsFalse(table.HasColumn("?X"));
        Assert.IsFalse(table.HasColumn(null));
        Assert.AreEqual(0, table.OrdinalOf("?s"));
        Assert.AreEqual(-1, table.OrdinalOf("?X"));
        Assert.AreEqual(-1, table.OrdinalOf(null));
    }
    #endregion

    #region Data
    [TestMethod]
    public void ShouldAddRowFromBindings()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?S");
        table.AddColumn("?P");
        table.AddRow(new Dictionary<string, string> { { "?S", "ex:s" }, { "?P", "ex:p" } });

        Assert.AreEqual(1, table.RowsCount);
        RDFTableRow row = table.Rows[0];
        Assert.AreEqual("ex:s", row["?S"]?.ToString());
        Assert.AreEqual("ex:p", row["?P"]?.ToString());
    }

    [TestMethod]
    public void ShouldAddRowFromBindingsLeavingMissingColumnsUnbound()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?S");
        table.AddColumn("?P");
        table.AddRow(new Dictionary<string, string> { { "?S", "ex:s" } });

        Assert.AreEqual(1, table.RowsCount);
        RDFTableRow row = table.Rows[0];
        Assert.AreEqual("ex:s", row["?S"]?.ToString());
        Assert.IsNull(row["?P"]);
    }

    [TestMethod]
    public void ShouldAddRowFromBindingsIgnoringUnknownColumns()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?S");
        table.AddRow(new Dictionary<string, string> { { "?S", "ex:s" }, { "?UNKNOWN", "ex:x" } });

        Assert.AreEqual(1, table.RowsCount);
        Assert.AreEqual("ex:s", table.Rows[0]["?S"]?.ToString());
    }

    [TestMethod]
    public void ShouldNotAddRowWhenNoBindingMatchesAColumn()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?S");
        table.AddRow(new Dictionary<string, string> { { "?UNKNOWN", "ex:x" } });

        Assert.AreEqual(0, table.RowsCount);
    }

    [TestMethod]
    public void ShouldAddRowFromCells()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?S");
        table.AddColumn("?P");
        table.AddRow(["ex:s", null]);

        Assert.AreEqual(1, table.RowsCount);
        Assert.AreEqual("ex:s", table.Rows[0]["?S"]?.ToString());
        Assert.IsTrue(table.Rows[0].IsUnbound("?P"));
    }

    [TestMethod]
    public void ShouldThrowAddingNullCells()
        => Assert.ThrowsExactly<RDFQueryException>(() => new RDFTable().AddRow((string[])null));

    [TestMethod]
    public void ShouldThrowAddingCellsOfWrongLength()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?S");
        table.AddColumn("?P");

        Assert.ThrowsExactly<RDFQueryException>(() => table.AddRow(["ex:s"]));
    }

    [TestMethod]
    public void ShouldWidenExistingRowsWhenAddingColumnLater()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?S");
        table.AddRow(["ex:s"]);
        table.AddColumn("?P");

        Assert.AreEqual(2, table.ColumnsCount);
        Assert.AreEqual(1, table.RowsCount);
        Assert.AreEqual("ex:s", table.Rows[0]["?S"]?.ToString());
        Assert.IsTrue(table.Rows[0].IsUnbound("?P"));
    }
    #endregion

    #region Rows
    [TestMethod]
    public void ShouldEnumerateRows()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?S");
        table.AddRow(["ex:s1"]);
        table.AddRow(["ex:s2"]);

        List<string> subjects = [];
        foreach (RDFTableRow row in table.Rows)
            subjects.Add(row["?S"]?.ToString());

        CollectionAssert.AreEqual(new[] { "ex:s1", "ex:s2" }, subjects);
    }

    [TestMethod]
    public void ShouldEnumerateRowsViaLinq()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?S");
        table.AddRow(["ex:s1"]);
        table.AddRow(["ex:s2"]);

        Assert.AreEqual(2, table.Rows.Count());
        Assert.AreEqual("ex:s2", table.Rows.Last()["?S"]?.ToString());
    }

    [TestMethod]
    public void ShouldResetRowsEnumerator()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?S");
        table.AddRow(["ex:s1"]);
        table.AddRow(["ex:s2"]);

        RDFTableRowCollection.Enumerator enumerator = table.Rows.GetEnumerator();
        Assert.IsTrue(enumerator.MoveNext());
        Assert.AreEqual("ex:s1", enumerator.Current["?S"]?.ToString());
        enumerator.Reset();
        Assert.IsTrue(enumerator.MoveNext());
        Assert.AreEqual("ex:s1", enumerator.Current["?S"]?.ToString());
        Assert.IsTrue(enumerator.MoveNext());
        Assert.AreEqual("ex:s2", enumerator.Current["?S"]?.ToString());
        Assert.IsFalse(enumerator.MoveNext());
        enumerator.Dispose();
    }
    #endregion

    #region Interop
    [TestMethod]
    public void ShouldExportToDataTable()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?S");
        table.AddColumn("?P");
        table.AddRow(["ex:s", null]);

        DataTable dataTable = table.ToDataTable();

        Assert.AreEqual(2, dataTable.Columns.Count);
        Assert.AreEqual("?S", dataTable.Columns[0].ColumnName);
        Assert.AreEqual("?P", dataTable.Columns[1].ColumnName);
        Assert.AreEqual(typeof(RDFPatternMember), dataTable.Columns[0].DataType);
        Assert.AreEqual(1, dataTable.Rows.Count);
        Assert.AreEqual("ex:s", dataTable.Rows[0]["?S"].ToString());
        Assert.IsTrue(dataTable.Rows[0].IsNull("?P"));
        Assert.AreEqual(string.Empty, dataTable.TableName);
    }

    [TestMethod]
    public void ShouldExportToDataTableWithItsName()
    {
        RDFTable table = new RDFTable { Name = "ex:graph" };

        Assert.AreEqual("ex:graph", table.ToDataTable().TableName);
    }

    [TestMethod]
    public void ShouldKeepTheTermsOfTheRows()
    {
        //These 2 literals read as an IRI and as a language-tagged literal when only their text is kept
        RDFPlainLiteral pageLiteral = new RDFPlainLiteral("https://example.com/page");
        RDFPlainLiteral mailLiteral = new RDFPlainLiteral("info@acme");
        RDFTable table = new RDFTable();
        table.AddColumn("?PAGE");
        table.AddColumn("?MAIL");
        table.AddRow(new Dictionary<string, RDFPatternMember> { { "?PAGE", pageLiteral }, { "?MAIL", mailLiteral } });

        Assert.AreSame(pageLiteral, table.Rows[0]["?PAGE"]);
        Assert.AreSame(mailLiteral, table.Rows[0]["?MAIL"]);
    }

    #endregion

    #region Schema (utilities)
    [TestMethod]
    public void ShouldNormalizeColumnName()
    {
        Assert.AreEqual("?SUBJECT", RDFTable.NormalizeColumnName("  ?subject "));
        Assert.AreEqual("?S", RDFTable.NormalizeColumnName("?s"));
        Assert.IsNull(RDFTable.NormalizeColumnName(null));
    }

    [TestMethod]
    public void ShouldRemoveColumn()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?A");
        table.AddColumn("?B");
        table.AddColumn("?C");
        table.AddRow(["a1", "b1", "c1"]);
        table.AddRow(["a2", null, "c2"]);

        table.RemoveColumn("?b");

        //Column dropped and remaining ones re-indexed
        Assert.AreEqual(2, table.ColumnsCount);
        Assert.IsFalse(table.HasColumn("?B"));
        Assert.AreEqual(0, table.OrdinalOf("?A"));
        Assert.AreEqual(1, table.OrdinalOf("?C"));
        Assert.AreEqual(0, table.Columns[0].Ordinal);
        Assert.AreEqual(1, table.Columns[1].Ordinal);

        //Rows are shrunk, keeping the surviving cells aligned
        Assert.AreEqual(2, table.RowsCount);
        Assert.AreEqual("a1", table.Rows[0]["?A"]?.ToString());
        Assert.AreEqual("c1", table.Rows[0]["?C"]?.ToString());
        Assert.AreEqual("a2", table.Rows[1]["?A"]?.ToString());
        Assert.AreEqual("c2", table.Rows[1]["?C"]?.ToString());
    }

    [TestMethod]
    public void ShouldNotRemoveColumnBecauseAbsentOrNull()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?A");
        table.AddRow(["a1"]);

        table.RemoveColumn("?MISSING");
        table.RemoveColumn(null);

        Assert.AreEqual(1, table.ColumnsCount);
        Assert.AreEqual(1, table.RowsCount);
        Assert.AreEqual("a1", table.Rows[0]["?A"]?.ToString());
    }
    #endregion

    #region Data (utilities)
    [TestMethod]
    public void ShouldBuildNewUnboundRow()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?A");
        table.AddColumn("?B");
        table.AddRow(["a1", "b1"]);

        RDFTableRow unboundRow = table.NewRow();

        //The transient row is all-UNBOUND and is NOT added to the table
        Assert.IsTrue(unboundRow.IsUnbound("?A"));
        Assert.IsTrue(unboundRow.IsUnbound("?B"));
        Assert.AreEqual(1, table.RowsCount);
    }

    [TestMethod]
    public void ShouldGetRowArrayByReference()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?A");
        table.AddColumn("?B");
        table.AddRow(["a1", null]);

        RDFPatternMember[] cells = table.GetRowArray(0);
        Assert.AreEqual(new RDFPlainLiteral("a1"), cells[0]);
        Assert.IsNull(cells[1]);

        //Mutating the backing array is reflected by the row view (no defensive copy)
        cells[1] = new RDFPlainLiteral("b1");
        Assert.AreEqual(new RDFPlainLiteral("b1"), table.Rows[0]["?B"]);
    }

    [TestMethod]
    public void ShouldCloneSchemaAndFlagsWithoutRows()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?A");
        table.AddColumn("?B");
        table.AddRow(["a1", "b1"]);
        table.IsOptional = true;

        RDFTable clone = table.Clone();

        //Same columns and flags, but no rows; original is untouched
        Assert.AreEqual(2, clone.ColumnsCount);
        Assert.IsTrue(clone.HasColumn("?A"));
        Assert.IsTrue(clone.HasColumn("?B"));
        Assert.AreEqual(0, clone.RowsCount);
        Assert.IsTrue(clone.IsOptional);
        Assert.AreEqual(1, table.RowsCount);
    }
    #endregion
}
