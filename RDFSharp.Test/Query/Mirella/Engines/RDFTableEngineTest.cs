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
using System.Globalization;
using System.Linq;
using System.Text;
using RDFSharp.Model;
using RDFSharp.Query;
using RDFSharp.Store;

namespace RDFSharp.Test.Query;

[TestClass]
public class RDFTableEngineTest
{
    #region Tests
    [TestMethod]
    public void ShouldAddDataRow()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?Y", typeof(RDFPatternMember));
        table.Columns.Add("?X", typeof(RDFPatternMember));
        Dictionary<string, RDFPatternMember> bindings = new Dictionary<string, RDFPatternMember>
        {
            { "?Y", new RDFResource("ex:pluto") },
            { "?X", new RDFResource("ex:topolino") }
        };
        RDFTableEngine.AddRow(table, bindings);

        Assert.AreEqual(1, table.Rows.Count);
        Assert.IsTrue(string.Equals(table.Rows[0]["?Y"].ToString(), "ex:pluto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?X"].ToString(), "ex:topolino", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldAddDataRowWithoutBindings()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?Y", typeof(RDFPatternMember));
        RDFTableEngine.AddRow(table, new Dictionary<string, RDFPatternMember>());

        //A solution that binds no variable keeps its row with an unbound cell
        Assert.AreEqual(1, table.Rows.Count);
        Assert.IsTrue(table.Rows[0].IsNull("?Y"));
    }

    [TestMethod]
    public void ShouldNotAddDataRowBecauseUnknownBinding()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?Y", typeof(RDFPatternMember));
        table.Columns.Add("?X", typeof(RDFPatternMember));
        Dictionary<string, RDFPatternMember> bindings = new Dictionary<string, RDFPatternMember>
        {
            { "?Z", new RDFResource("ex:pluto") } //Will not be added to the table, because it is not a column
        };
        RDFTableEngine.AddRow(table, bindings);

        Assert.AreEqual(0, table.Rows.Count);
    }

    [TestMethod]
    public void ShouldPopulateTableFromGraphWithPatternHoleS()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?S");
        RDFPattern pattern = new RDFPattern(new RDFVariable("?S"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"));
        List<RDFTriple> matchingTriples =
        [
            new RDFTriple(new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingTriples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?S"]?.ToString(), "ex:pluto", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPopulateTableFromGraphWithPatternHoleP()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?P");
        RDFPattern pattern = new RDFPattern(new RDFResource("ex:pluto"), new RDFVariable("?P"), new RDFResource("ex:topolino"));
        List<RDFTriple> matchingTriples =
        [
            new RDFTriple(new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingTriples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?P"]?.ToString(), "ex:dogOf", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPopulateTableFromGraphWithPatternHoleO()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?O");
        RDFPattern pattern = new RDFPattern(new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFVariable("?O"));
        List<RDFTriple> matchingTriples =
        [
            new RDFTriple(new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingTriples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?O"]?.ToString(), "ex:topolino", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPopulateTableFromGraphWithPatternHoleSP()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?S");
        table.AddColumn("?P");
        RDFPattern pattern = new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), new RDFResource("ex:topolino"));
        List<RDFTriple> matchingTriples =
        [
            new RDFTriple(new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingTriples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?S"]?.ToString(), "ex:pluto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?P"]?.ToString(), "ex:dogOf", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPopulateTableFromGraphWithPatternHoleSO()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?S");
        table.AddColumn("?O");
        RDFPattern pattern = new RDFPattern(new RDFVariable("?S"), new RDFResource("ex:dogOf"), new RDFVariable("?O"));
        List<RDFTriple> matchingTriples =
        [
            new RDFTriple(new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingTriples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?S"]?.ToString(), "ex:pluto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?O"]?.ToString(), "ex:topolino", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPopulateTableFromGraphWithPatternHolePO()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?P");
        table.AddColumn("?O");
        RDFPattern pattern = new RDFPattern(new RDFResource("ex:pluto"), new RDFVariable("?P"), new RDFVariable("?O"));
        List<RDFTriple> matchingTriples =
        [
            new RDFTriple(new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingTriples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?P"]?.ToString(), "ex:dogOf", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?O"]?.ToString(), "ex:topolino", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPopulateTableFromGraphWithPatternHoleSPO()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?S");
        table.AddColumn("?P");
        table.AddColumn("?O");
        RDFPattern pattern = new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), new RDFVariable("?O"));
        List<RDFTriple> matchingTriples =
        [
            new RDFTriple(new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingTriples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?S"]?.ToString(), "ex:pluto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?P"]?.ToString(), "ex:dogOf", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?O"]?.ToString(), "ex:topolino", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPopulateTableFromStoreWithPatternHoleC()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?C");
        RDFPattern pattern = new RDFPattern(new RDFVariable("?C"), new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"));
        List<RDFQuadruple> matchingQuadruples =
        [
            new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingQuadruples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?C"]?.ToString(), "ex:ctx", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPopulateTableFromStoreWithPatternHoleS()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?S");
        RDFPattern pattern = new RDFPattern(new RDFVariable("?S"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"));
        List<RDFQuadruple> matchingQuadruples =
        [
            new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingQuadruples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?S"]?.ToString(), "ex:pluto", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPopulateTableFromStoreWithPatternHoleP()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?P");
        RDFPattern pattern = new RDFPattern(new RDFResource("ex:pluto"), new RDFVariable("?P"), new RDFResource("ex:topolino"));
        List<RDFQuadruple> matchingQuadruples =
        [
            new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingQuadruples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?P"]?.ToString(), "ex:dogOf", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPopulateTableFromStoreWithPatternHoleO()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?O");
        RDFPattern pattern = new RDFPattern(new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFVariable("?O"));
        List<RDFQuadruple> matchingQuadruples =
        [
            new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingQuadruples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?O"]?.ToString(), "ex:topolino", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPopulateTableFromStoreWithPatternHoleCS()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?C");
        table.AddColumn("?S");
        RDFPattern pattern = new RDFPattern(new RDFVariable("?C"), new RDFVariable("?S"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"));
        List<RDFQuadruple> matchingQuadruples =
        [
            new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingQuadruples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?C"]?.ToString(), "ex:ctx", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?S"]?.ToString(), "ex:pluto", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPopulateTableFromStoreWithPatternHoleCP()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?C");
        table.AddColumn("?P");
        RDFPattern pattern = new RDFPattern(new RDFVariable("?C"), new RDFResource("ex:pluto"), new RDFVariable("?P"), new RDFResource("ex:topolino"));
        List<RDFQuadruple> matchingQuadruples =
        [
            new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingQuadruples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?C"]?.ToString(), "ex:ctx", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?P"]?.ToString(), "ex:dogOf", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPopulateTableFromStoreWithPatternHoleCO()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?C");
        table.AddColumn("?O");
        RDFPattern pattern = new RDFPattern(new RDFVariable("?C"), new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFVariable("?O"));
        List<RDFQuadruple> matchingQuadruples =
        [
            new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingQuadruples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?C"]?.ToString(), "ex:ctx", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?O"]?.ToString(), "ex:topolino", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPopulateTableFromStoreWithPatternHoleSP()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?S");
        table.AddColumn("?P");
        RDFPattern pattern = new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), new RDFResource("ex:topolino"));
        List<RDFQuadruple> matchingQuadruples =
        [
            new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingQuadruples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?S"]?.ToString(), "ex:pluto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?P"]?.ToString(), "ex:dogOf", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPopulateTableFromStoreWithPatternHoleSO()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?S");
        table.AddColumn("?O");
        RDFPattern pattern = new RDFPattern(new RDFVariable("?S"), new RDFResource("ex:dogOf"), new RDFVariable("?O"));
        List<RDFQuadruple> matchingQuadruples =
        [
            new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingQuadruples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?S"]?.ToString(), "ex:pluto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?O"]?.ToString(), "ex:topolino", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPopulateTableFromStoreWithPatternHolePO()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?P");
        table.AddColumn("?O");
        RDFPattern pattern = new RDFPattern(new RDFResource("ex:pluto"), new RDFVariable("?P"), new RDFVariable("?O"));
        List<RDFQuadruple> matchingQuadruples =
        [
            new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingQuadruples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?P"]?.ToString(), "ex:dogOf", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?O"]?.ToString(), "ex:topolino", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPopulateTableFromStoreWithPatternHoleCSP()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?C");
        table.AddColumn("?S");
        table.AddColumn("?P");
        RDFPattern pattern = new RDFPattern(new RDFVariable("?C"), new RDFVariable("?S"), new RDFVariable("?P"), new RDFResource("ex:topolino"));
        List<RDFQuadruple> matchingQuadruples =
        [
            new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingQuadruples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?C"]?.ToString(), "ex:ctx", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?S"]?.ToString(), "ex:pluto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?P"]?.ToString(), "ex:dogOf", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPopulateTableFromStoreWithPatternHoleCSO()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?C");
        table.AddColumn("?S");
        table.AddColumn("?O");
        RDFPattern pattern = new RDFPattern(new RDFVariable("?C"), new RDFVariable("?S"), new RDFResource("ex:dogOf"), new RDFVariable("?O"));
        List<RDFQuadruple> matchingQuadruples =
        [
            new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingQuadruples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?C"]?.ToString(), "ex:ctx", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?S"]?.ToString(), "ex:pluto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?O"]?.ToString(), "ex:topolino", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPopulateTableFromStoreWithPatternHoleCPO()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?C");
        table.AddColumn("?P");
        table.AddColumn("?O");
        RDFPattern pattern = new RDFPattern(new RDFVariable("?C"), new RDFResource("ex:pluto"), new RDFVariable("?P"), new RDFVariable("?O"));
        List<RDFQuadruple> matchingQuadruples =
        [
            new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingQuadruples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?C"]?.ToString(), "ex:ctx", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?P"]?.ToString(), "ex:dogOf", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?O"]?.ToString(), "ex:topolino", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPopulateTableFromStoreWithPatternHoleSPO()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?S");
        table.AddColumn("?P");
        table.AddColumn("?O");
        RDFPattern pattern = new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), new RDFVariable("?O"));
        List<RDFQuadruple> matchingQuadruples =
        [
            new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingQuadruples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?S"]?.ToString(), "ex:pluto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?P"]?.ToString(), "ex:dogOf", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?O"]?.ToString(), "ex:topolino", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPopulateTableFromStoreWithPatternHoleCSPO()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?C");
        table.AddColumn("?S");
        table.AddColumn("?P");
        table.AddColumn("?O");
        RDFPattern pattern = new RDFPattern(new RDFVariable("?C"), new RDFVariable("?S"), new RDFVariable("?P"), new RDFVariable("?O"));
        List<RDFQuadruple> matchingQuadruples =
        [
            new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:pluto"), new RDFResource("ex:dogOf"), new RDFResource("ex:topolino"))
        ];
        RDFTableEngine.PopulateTable(pattern, matchingQuadruples, table);

        Assert.AreEqual(1, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?C"]?.ToString(), "ex:ctx", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?S"]?.ToString(), "ex:pluto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?P"]?.ToString(), "ex:dogOf", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[0]["?O"]?.ToString(), "ex:topolino", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldProjectStarTable()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("ex:pluto"),new RDFResource("ex:dogOf"),new RDFResource("ex:topolino")),
            new RDFTriple(new RDFResource("ex:topolino"),new RDFResource("ex:hasName"),new RDFPlainLiteral("Mickey Mouse", "en-US")),
            new RDFTriple(new RDFResource("ex:fido"),new RDFResource("ex:dogOf"),new RDFResource("ex:paperino")),
            new RDFTriple(new RDFResource("ex:paperino"),new RDFResource("ex:hasName"),new RDFPlainLiteral("Donald Duck", "en-US")),
            new RDFTriple(new RDFResource("ex:balto"),new RDFResource("ex:dogOf"),new RDFResource("ex:whoever"))
        ]);

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?Y"), new RDFResource("ex:dogOf"), new RDFVariable("?X")))
                .AddPattern(new RDFPattern(new RDFVariable("?X"), new RDFResource("ex:hasName"), new RDFVariable("?N")).Optional()));
        RDFSelectQueryResult result = new RDFQueryEngine().EvaluateSelectQuery(query, graph);

        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(3, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?Y"));
        Assert.AreEqual(0, result.SelectResults.Columns["?Y"].Ordinal);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?X"));
        Assert.AreEqual(1, result.SelectResults.Columns["?X"].Ordinal);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?N"));
        Assert.AreEqual(2, result.SelectResults.Columns["?N"].Ordinal);
        Assert.AreEqual(3, result.SelectResults.Rows.Count);
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?Y"].ToString(), "ex:pluto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?X"].ToString(), "ex:topolino", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?N"].ToString(), "Mickey Mouse@EN-US", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?Y"].ToString(), "ex:fido", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?X"].ToString(), "ex:paperino", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?N"].ToString(), "Donald Duck@EN-US", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?Y"].ToString(), "ex:balto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?X"].ToString(), "ex:whoever", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?N"].ToString(), DBNull.Value.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldProjectNonStarTable()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("ex:pluto"),new RDFResource("ex:dogOf"),new RDFResource("ex:topolino")),
            new RDFTriple(new RDFResource("ex:topolino"),new RDFResource("ex:hasName"),new RDFPlainLiteral("Mickey Mouse", "en-US")),
            new RDFTriple(new RDFResource("ex:fido"),new RDFResource("ex:dogOf"),new RDFResource("ex:paperino")),
            new RDFTriple(new RDFResource("ex:paperino"),new RDFResource("ex:hasName"),new RDFPlainLiteral("Donald Duck", "en-US")),
            new RDFTriple(new RDFResource("ex:balto"),new RDFResource("ex:dogOf"),new RDFResource("ex:whoever"))
        ]);

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?Y"), new RDFResource("ex:dogOf"), new RDFVariable("?X")))
                .AddPattern(new RDFPattern(new RDFVariable("?X"), new RDFResource("ex:hasName"), new RDFVariable("?N")).Optional()))
            .AddProjectionVariable(new RDFVariable("?X"));
        RDFSelectQueryResult result = new RDFQueryEngine().EvaluateSelectQuery(query, graph);

        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?X"));
        Assert.AreEqual(0, result.SelectResults.Columns["?X"].Ordinal);
        Assert.AreEqual(3, result.SelectResults.Rows.Count);
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?X"].ToString(), "ex:topolino", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?X"].ToString(), "ex:paperino", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?X"].ToString(), "ex:whoever", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldProjectNonStarTableWithAllUnexistingVariable()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("ex:pluto"),new RDFResource("ex:dogOf"),new RDFResource("ex:topolino")),
            new RDFTriple(new RDFResource("ex:topolino"),new RDFResource("ex:hasName"),new RDFPlainLiteral("Mickey Mouse", "en-US")),
            new RDFTriple(new RDFResource("ex:fido"),new RDFResource("ex:dogOf"),new RDFResource("ex:paperino")),
            new RDFTriple(new RDFResource("ex:paperino"),new RDFResource("ex:hasName"),new RDFPlainLiteral("Donald Duck", "en-US")),
            new RDFTriple(new RDFResource("ex:balto"),new RDFResource("ex:dogOf"),new RDFResource("ex:whoever"))
        ]);

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?Y"), new RDFResource("ex:dogOf"), new RDFVariable("?X")))
                .AddPattern(new RDFPattern(new RDFVariable("?X"), new RDFResource("ex:hasName"), new RDFVariable("?N")).Optional()))
            .AddProjectionVariable(new RDFVariable("?Q"));
        RDFSelectQueryResult result = new RDFQueryEngine().EvaluateSelectQuery(query, graph);

        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?Q"));
        Assert.AreEqual(0, result.SelectResults.Columns["?Q"].Ordinal);
        Assert.AreEqual(3, result.SelectResults.Rows.Count);
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?Q"].ToString(), DBNull.Value.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?Q"].ToString(), DBNull.Value.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?Q"].ToString(), DBNull.Value.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldProjectNonStarTableWithAlsoUnexistingVariable()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("ex:pluto"),new RDFResource("ex:dogOf"),new RDFResource("ex:topolino")),
            new RDFTriple(new RDFResource("ex:topolino"),new RDFResource("ex:hasName"),new RDFPlainLiteral("Mickey Mouse", "en-US")),
            new RDFTriple(new RDFResource("ex:fido"),new RDFResource("ex:dogOf"),new RDFResource("ex:paperino")),
            new RDFTriple(new RDFResource("ex:paperino"),new RDFResource("ex:hasName"),new RDFPlainLiteral("Donald Duck", "en-US")),
            new RDFTriple(new RDFResource("ex:balto"),new RDFResource("ex:dogOf"),new RDFResource("ex:whoever"))
        ]);

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?Y"), new RDFResource("ex:dogOf"), new RDFVariable("?X")))
                .AddPattern(new RDFPattern(new RDFVariable("?X"), new RDFResource("ex:hasName"), new RDFVariable("?N")).Optional()))
            .AddProjectionVariable(new RDFVariable("?Y"))
            .AddProjectionVariable(new RDFVariable("?Q"));
        RDFSelectQueryResult result = new RDFQueryEngine().EvaluateSelectQuery(query, graph);

        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(2, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?Y"));
        Assert.AreEqual(0, result.SelectResults.Columns["?Y"].Ordinal);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?Q"));
        Assert.AreEqual(1, result.SelectResults.Columns["?Q"].Ordinal);
        Assert.AreEqual(3, result.SelectResults.Rows.Count);
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?Y"].ToString(), "ex:pluto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?Q"].ToString(), DBNull.Value.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?Y"].ToString(), "ex:fido", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?Q"].ToString(), DBNull.Value.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?Y"].ToString(), "ex:balto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?Q"].ToString(), DBNull.Value.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldProjectNonStarTableWithCommonProjectionFromSubQuery()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("ex:pluto"),new RDFResource("ex:dogOf"),new RDFResource("ex:topolino")),
            new RDFTriple(new RDFResource("ex:topolino"),new RDFResource("ex:hasName"),new RDFPlainLiteral("Mickey Mouse", "en-US")),
            new RDFTriple(new RDFResource("ex:fido"),new RDFResource("ex:dogOf"),new RDFResource("ex:paperino")),
            new RDFTriple(new RDFResource("ex:paperino"),new RDFResource("ex:hasName"),new RDFPlainLiteral("Donald Duck", "en-US")),
            new RDFTriple(new RDFResource("ex:balto"),new RDFResource("ex:dogOf"),new RDFResource("ex:whoever"))
        ]);

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?Y"), new RDFResource("ex:dogOf"), new RDFVariable("?X"))))
            .AddSubQuery(new RDFSelectQuery()
                .AddPatternGroup(new RDFPatternGroup()
                    .AddPattern(new RDFPattern(new RDFVariable("?X"), new RDFResource("ex:hasName"), new RDFVariable("?N"))))
                .Optional()
                .AddProjectionVariable(new RDFVariable("?X")))
            .AddProjectionVariable(new RDFVariable("?Y"))
            .AddProjectionVariable(new RDFVariable("?X"));
        RDFSelectQueryResult result = new RDFQueryEngine().EvaluateSelectQuery(query, graph);

        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(2, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?Y"));
        Assert.AreEqual(0, result.SelectResults.Columns["?Y"].Ordinal);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?X"));
        Assert.AreEqual(1, result.SelectResults.Columns["?X"].Ordinal);
        Assert.AreEqual(3, result.SelectResults.Rows.Count);
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?Y"].ToString(), "ex:pluto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?X"].ToString(), "ex:topolino", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?Y"].ToString(), "ex:fido", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?X"].ToString(), "ex:paperino", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?Y"].ToString(), "ex:balto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?X"].ToString(), "ex:whoever", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldProjectNonStarTableWithUncommonProjectionFromSubQuery()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("ex:pluto"),new RDFResource("ex:dogOf"),new RDFResource("ex:topolino")),
            new RDFTriple(new RDFResource("ex:topolino"),new RDFResource("ex:hasName"),new RDFPlainLiteral("Mickey Mouse", "en-US")),
            new RDFTriple(new RDFResource("ex:fido"),new RDFResource("ex:dogOf"),new RDFResource("ex:paperino")),
            new RDFTriple(new RDFResource("ex:paperino"),new RDFResource("ex:hasName"),new RDFPlainLiteral("Donald Duck", "en-US")),
            new RDFTriple(new RDFResource("ex:balto"),new RDFResource("ex:dogOf"),new RDFResource("ex:whoever"))
        ]);

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?Y"), new RDFResource("ex:dogOf"), new RDFVariable("?X"))))
            .AddSubQuery(new RDFSelectQuery()
                .AddPatternGroup(new RDFPatternGroup()
                    .AddPattern(new RDFPattern(new RDFVariable("?X"), new RDFResource("ex:hasName"), new RDFVariable("?N"))))
                .Optional()
                .AddProjectionVariable(new RDFVariable("?N")))
            .AddModifier(new RDFDistinctModifier())
            .AddProjectionVariable(new RDFVariable("?Y"))
            .AddProjectionVariable(new RDFVariable("?X"));
        RDFSelectQueryResult result = new RDFQueryEngine().EvaluateSelectQuery(query, graph);

        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(2, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?Y"));
        Assert.AreEqual(0, result.SelectResults.Columns["?Y"].Ordinal);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?X"));
        Assert.AreEqual(1, result.SelectResults.Columns["?X"].Ordinal);
        Assert.AreEqual(3, result.SelectResults.Rows.Count);
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?Y"].ToString(), "ex:pluto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?X"].ToString(), "ex:topolino", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?Y"].ToString(), "ex:fido", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?X"].ToString(), "ex:paperino", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?Y"].ToString(), "ex:balto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?X"].ToString(), "ex:whoever", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldProjectStarTableWithProjectionFromSubQuery()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("ex:pluto"),new RDFResource("ex:dogOf"),new RDFResource("ex:topolino")),
            new RDFTriple(new RDFResource("ex:topolino"),new RDFResource("ex:hasName"),new RDFPlainLiteral("Mickey Mouse", "en-US")),
            new RDFTriple(new RDFResource("ex:fido"),new RDFResource("ex:dogOf"),new RDFResource("ex:paperino")),
            new RDFTriple(new RDFResource("ex:paperino"),new RDFResource("ex:hasName"),new RDFPlainLiteral("Donald Duck", "en-US")),
            new RDFTriple(new RDFResource("ex:balto"),new RDFResource("ex:dogOf"),new RDFResource("ex:whoever"))
        ]);

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?Y"), new RDFResource("ex:dogOf"), new RDFVariable("?X"))))
            .AddSubQuery(new RDFSelectQuery()
                .AddPatternGroup(new RDFPatternGroup()
                    .AddPattern(new RDFPattern(new RDFVariable("?X"), new RDFResource("ex:hasName"), new RDFVariable("?N"))))
                .Optional())
            .AddProjectionVariable(new RDFVariable("?N"));
        RDFSelectQueryResult result = new RDFQueryEngine().EvaluateSelectQuery(query, graph);

        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?N"));
        Assert.AreEqual(0, result.SelectResults.Columns["?N"].Ordinal);
        Assert.AreEqual(3, result.SelectResults.Rows.Count);
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?N"].ToString(), "Mickey Mouse@EN-US", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?N"].ToString(), "Donald Duck@EN-US", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?N"].ToString(), DBNull.Value.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldProjectExpressions()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?Y");
        table.AddColumn("?X");
        table.AddColumn("?N");
        table.AddColumn("?A");
        Dictionary<string, string> tableBindings1 = new Dictionary<string, string>
        {
            { "?Y", "ex:pluto" },
            { "?X", "ex:topolino" },
            { "?N", "Mickey Mouse@EN-US" },
            { "?A", $"85^^{RDFVocabulary.XSD.INTEGER}" }
        };
        table.AddRow(tableBindings1);
        Dictionary<string, string> tableBindings2 = new Dictionary<string, string>
        {
            { "?Y", "ex:fido" },
            { "?X", "ex:paperino" },
            { "?N", "Donald Duck@EN-US" },
            { "?A", $"83^^{RDFVocabulary.XSD.INTEGER}" }
        };
        table.AddRow(tableBindings2);
        Dictionary<string, string> tableBindings3 = new Dictionary<string, string>
        {
            { "?Y", "ex:balto" },
            { "?X", "ex:whoever" },
            { "?N", null },
            { "?A", null }
        };
        table.AddRow(tableBindings3);

        RDFSelectQuery query = new RDFSelectQuery()
            .AddProjectionVariable(new RDFVariable("?A"))
            .AddProjectionVariable(new RDFVariable("?AGEX2"), new RDFMultiplyExpression(new RDFVariable("?A"), new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INT)));

        RDFTableEngine.ProjectExpressions(query, table);

        Assert.IsNotNull(table);
        Assert.AreEqual(5, table.ColumnsCount);
        Assert.IsTrue(table.HasColumn("?AGEX2"));
        Assert.AreEqual(3, table.RowsCount);
        Assert.IsTrue(string.Equals(table.Rows[0]["?AGEX2"]?.ToString(), $"170^^{RDFVocabulary.XSD.INTEGER}", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(table.Rows[1]["?AGEX2"]?.ToString(), $"166^^{RDFVocabulary.XSD.INTEGER}", StringComparison.Ordinal));
        Assert.IsTrue(table.Rows[2].IsUnbound("?AGEX2"));
    }

    [TestMethod]
    public void ShouldProjectExpressionsWithUnexistingVariable()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?Y");
        table.AddColumn("?X");
        table.AddColumn("?N");
        table.AddColumn("?A");
        Dictionary<string, string> tableBindings1 = new Dictionary<string, string>
        {
            { "?Y", "ex:pluto" },
            { "?X", "ex:topolino" },
            { "?N", "Mickey Mouse@EN-US" },
            { "?A", $"85^^{RDFVocabulary.XSD.INTEGER}" }
        };
        table.AddRow(tableBindings1);
        Dictionary<string, string> tableBindings2 = new Dictionary<string, string>
        {
            { "?Y", "ex:fido" },
            { "?X", "ex:paperino" },
            { "?N", "Donald Duck@EN-US" },
            { "?A", $"83^^{RDFVocabulary.XSD.INTEGER}" }
        };
        table.AddRow(tableBindings2);
        Dictionary<string, string> tableBindings3 = new Dictionary<string, string>
        {
            { "?Y", "ex:balto" },
            { "?X", "ex:whoever" },
            { "?N", null },
            { "?A", null }
        };
        table.AddRow(tableBindings3);

        RDFSelectQuery query = new RDFSelectQuery()
            .AddProjectionVariable(new RDFVariable("?AGEX2"), new RDFMultiplyExpression(new RDFVariable("?Q"), new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INT)));

        RDFTableEngine.ProjectExpressions(query, table);

        Assert.IsNotNull(table);
        Assert.AreEqual(5, table.ColumnsCount);
        Assert.IsTrue(table.HasColumn("?AGEX2"));
        Assert.AreEqual(3, table.RowsCount);
        Assert.IsTrue(table.Rows[0].IsUnbound("?AGEX2"));
        Assert.IsTrue(table.Rows[1].IsUnbound("?AGEX2"));
        Assert.IsTrue(table.Rows[2].IsUnbound("?AGEX2"));
    }

    [TestMethod]
    public void ShouldProjectExpressionsWithoutHavingExpressions()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?Y");
        table.AddColumn("?X");
        table.AddColumn("?N");
        table.AddColumn("?A");
        Dictionary<string, string> tableBindings1 = new Dictionary<string, string>
        {
            { "?Y", "ex:pluto" },
            { "?X", "ex:topolino" },
            { "?N", "Mickey Mouse@EN-US" },
            { "?A", $"85^^{RDFVocabulary.XSD.INTEGER}" }
        };
        table.AddRow(tableBindings1);
        Dictionary<string, string> tableBindings2 = new Dictionary<string, string>
        {
            { "?Y", "ex:fido" },
            { "?X", "ex:paperino" },
            { "?N", "Donald Duck@EN-US" },
            { "?A", $"83^^{RDFVocabulary.XSD.INTEGER}" }
        };
        table.AddRow(tableBindings2);
        Dictionary<string, string> tableBindings3 = new Dictionary<string, string>
        {
            { "?Y", "ex:balto" },
            { "?X", "ex:whoever" },
            { "?N", null },
            { "?A", null }
        };
        table.AddRow(tableBindings3);

        RDFSelectQuery query = new RDFSelectQuery()
            .AddProjectionVariable(new RDFVariable("?A"));

        RDFTableEngine.ProjectExpressions(query, table);

        Assert.IsNotNull(table);
        Assert.AreEqual(4, table.ColumnsCount);
        Assert.AreEqual(3, table.RowsCount);
    }

    [TestMethod]
    public void ShouldProjectTableAlsoWithExpressions()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("ex:pluto"),new RDFResource("ex:dogOf"),new RDFResource("ex:topolino")),
            new RDFTriple(new RDFResource("ex:topolino"),new RDFResource("ex:hasAge"),new RDFTypedLiteral("85", RDFModelEnums.RDFDatatypes.XSD_DECIMAL)),
            new RDFTriple(new RDFResource("ex:fido"),new RDFResource("ex:dogOf"),new RDFResource("ex:paperino")),
            new RDFTriple(new RDFResource("ex:paperino"),new RDFResource("ex:hasAge"),new RDFTypedLiteral("83.0", RDFModelEnums.RDFDatatypes.XSD_DOUBLE)),
            new RDFTriple(new RDFResource("ex:balto"),new RDFResource("ex:dogOf"),new RDFResource("ex:whoever"))
        ]);

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?Y"), new RDFResource("ex:dogOf"), new RDFVariable("?X")))
                .AddPattern(new RDFPattern(new RDFVariable("?X"), new RDFResource("ex:hasAge"), new RDFVariable("?A")).Optional()))
            .AddProjectionVariable(new RDFVariable("?X"))
            .AddProjectionVariable(new RDFVariable("?AGEX2"), new RDFMultiplyExpression(new RDFVariable("?A"), new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INT)));
        RDFSelectQueryResult result = new RDFQueryEngine().EvaluateSelectQuery(query, graph);

        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(2, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?X"));
        Assert.AreEqual(0, result.SelectResults.Columns["?X"].Ordinal);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?AGEX2"));
        Assert.AreEqual(1, result.SelectResults.Columns["?AGEX2"].Ordinal);
        Assert.AreEqual(3, result.SelectResults.Rows.Count);
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?X"].ToString(), "ex:topolino", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?AGEX2"].ToString(), "170.0^^http://www.w3.org/2001/XMLSchema#decimal", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?X"].ToString(), "ex:paperino", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?AGEX2"].ToString(), "166^^http://www.w3.org/2001/XMLSchema#double", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?X"].ToString(), "ex:whoever", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?AGEX2"].ToString(), DBNull.Value.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldProjectTableAlsoWithSubsequentExpressions()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("ex:pluto"),new RDFResource("ex:dogOf"),new RDFResource("ex:topolino")),
            new RDFTriple(new RDFResource("ex:topolino"),new RDFResource("ex:hasAge"),new RDFTypedLiteral("85", RDFModelEnums.RDFDatatypes.XSD_DECIMAL)),
            new RDFTriple(new RDFResource("ex:fido"),new RDFResource("ex:dogOf"),new RDFResource("ex:paperino")),
            new RDFTriple(new RDFResource("ex:paperino"),new RDFResource("ex:hasAge"),new RDFTypedLiteral("83.0", RDFModelEnums.RDFDatatypes.XSD_DOUBLE)),
            new RDFTriple(new RDFResource("ex:balto"),new RDFResource("ex:dogOf"),new RDFResource("ex:whoever"))
        ]);

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?Y"), new RDFResource("ex:dogOf"), new RDFVariable("?X")))
                .AddPattern(new RDFPattern(new RDFVariable("?X"), new RDFResource("ex:hasAge"), new RDFVariable("?A")).Optional()))
            .AddProjectionVariable(new RDFVariable("?X"))
            .AddProjectionVariable(new RDFVariable("?AGEX2"), new RDFMultiplyExpression(new RDFVariable("?A"), new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INT)))
            .AddProjectionVariable(new RDFVariable("?AGEX4"), new RDFMultiplyExpression(new RDFVariable("?AGEX2"), new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INT)))
            .AddProjectionVariable(new RDFVariable("?AGEX4PLUS1"), new RDFVariableExpression(new RDFAddExpression(new RDFVariable("?AGEX4"), RDFTypedLiteral.One)));
        RDFSelectQueryResult result = new RDFQueryEngine().EvaluateSelectQuery(query, graph);

        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(4, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?X"));
        Assert.AreEqual(0, result.SelectResults.Columns["?X"].Ordinal);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?AGEX2"));
        Assert.AreEqual(1, result.SelectResults.Columns["?AGEX2"].Ordinal);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?AGEX4"));
        Assert.AreEqual(2, result.SelectResults.Columns["?AGEX4"].Ordinal);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?AGEX4PLUS1"));
        Assert.AreEqual(3, result.SelectResults.Columns["?AGEX4PLUS1"].Ordinal);
        Assert.AreEqual(3, result.SelectResults.Rows.Count);
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?X"].ToString(), "ex:topolino", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?AGEX2"].ToString(), "170.0^^http://www.w3.org/2001/XMLSchema#decimal", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?AGEX4"].ToString(), "340.0^^http://www.w3.org/2001/XMLSchema#decimal", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?AGEX4PLUS1"].ToString(), "341.0^^http://www.w3.org/2001/XMLSchema#decimal", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?X"].ToString(), "ex:paperino", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?AGEX2"].ToString(), "166^^http://www.w3.org/2001/XMLSchema#double", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?AGEX4"].ToString(), "332^^http://www.w3.org/2001/XMLSchema#double", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?AGEX4PLUS1"].ToString(), "333^^http://www.w3.org/2001/XMLSchema#double", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?X"].ToString(), "ex:whoever", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?AGEX2"].ToString(), DBNull.Value.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?AGEX4"].ToString(), DBNull.Value.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?AGEX4PLUS1"].ToString(), DBNull.Value.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldProjectTableAlsoWithSubsequentExpressionsWorkingOnValues()
    {
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddValues(new RDFValues().AddColumn(new RDFVariable("?X"), [new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INTEGER)])))
            .AddProjectionVariable(new RDFVariable("?X"))
            .AddProjectionVariable(new RDFVariable("?AGEX2"), new RDFMultiplyExpression(new RDFVariable("?X"), new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INT)))
            .AddProjectionVariable(new RDFVariable("?AGEX4"), new RDFMultiplyExpression(new RDFVariable("?AGEX2"), new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INT)));
        RDFSelectQueryResult result = new RDFQueryEngine().EvaluateSelectQuery(query, new RDFGraph());

        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(3, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?X"));
        Assert.AreEqual(0, result.SelectResults.Columns["?X"].Ordinal);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?AGEX2"));
        Assert.AreEqual(1, result.SelectResults.Columns["?AGEX2"].Ordinal);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?AGEX4"));
        Assert.AreEqual(2, result.SelectResults.Columns["?AGEX4"].Ordinal);
        Assert.AreEqual(1, result.SelectResults.Rows.Count);
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?X"].ToString(), "2^^http://www.w3.org/2001/XMLSchema#integer", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?AGEX2"].ToString(), "4^^http://www.w3.org/2001/XMLSchema#integer", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?AGEX4"].ToString(), "8^^http://www.w3.org/2001/XMLSchema#integer", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldProjectTableAlsoWithExpressionsFromSubQuery()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("ex:pluto"),new RDFResource("ex:dogOf"),new RDFResource("ex:topolino")),
            new RDFTriple(new RDFResource("ex:topolino"),new RDFResource("ex:hasAge"),new RDFTypedLiteral("85", RDFModelEnums.RDFDatatypes.XSD_DECIMAL)),
            new RDFTriple(new RDFResource("ex:fido"),new RDFResource("ex:dogOf"),new RDFResource("ex:paperino")),
            new RDFTriple(new RDFResource("ex:paperino"),new RDFResource("ex:hasAge"),new RDFTypedLiteral("83.0", RDFModelEnums.RDFDatatypes.XSD_DOUBLE)),
            new RDFTriple(new RDFResource("ex:balto"),new RDFResource("ex:dogOf"),new RDFResource("ex:whoever"))
        ]);

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?Y"), new RDFResource("ex:dogOf"), new RDFVariable("?X"))))
            .AddSubQuery(new RDFSelectQuery()
                .AddPatternGroup(new RDFPatternGroup()
                    .AddPattern(new RDFPattern(new RDFVariable("?X"), new RDFResource("ex:hasAge"), new RDFVariable("?A"))))
                .Optional()
                .AddProjectionVariable(new RDFVariable("?X"))
                .AddProjectionVariable(new RDFVariable("?AGEX2"), new RDFMultiplyExpression(new RDFVariable("?A"), new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INT))))
            .AddProjectionVariable(new RDFVariable("?Y"))
            .AddProjectionVariable(new RDFVariable("?AGEX2"))
            .AddProjectionVariable(new RDFVariable("?X"));
        RDFSelectQueryResult result = new RDFQueryEngine().EvaluateSelectQuery(query, graph);

        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(3, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?Y"));
        Assert.AreEqual(0, result.SelectResults.Columns["?Y"].Ordinal);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?AGEX2"));
        Assert.AreEqual(1, result.SelectResults.Columns["?AGEX2"].Ordinal);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?X"));
        Assert.AreEqual(2, result.SelectResults.Columns["?X"].Ordinal);
        Assert.AreEqual(3, result.SelectResults.Rows.Count);
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?Y"].ToString(), "ex:pluto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?AGEX2"].ToString(), "170.0^^http://www.w3.org/2001/XMLSchema#decimal", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?X"].ToString(), "ex:topolino", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?Y"].ToString(), "ex:fido", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?AGEX2"].ToString(), "166^^http://www.w3.org/2001/XMLSchema#double", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?X"].ToString(), "ex:paperino", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?Y"].ToString(), "ex:balto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?AGEX2"].ToString(), DBNull.Value.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?X"].ToString(), "ex:whoever", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldProjectTableAlsoWithExpressionsAndExpressionsFromSubQuery()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("ex:pluto"),new RDFResource("ex:dogOf"),new RDFResource("ex:topolino")),
            new RDFTriple(new RDFResource("ex:topolino"),new RDFResource("ex:hasAge"),new RDFTypedLiteral("85", RDFModelEnums.RDFDatatypes.XSD_DECIMAL)),
            new RDFTriple(new RDFResource("ex:fido"),new RDFResource("ex:dogOf"),new RDFResource("ex:paperino")),
            new RDFTriple(new RDFResource("ex:paperino"),new RDFResource("ex:hasAge"),new RDFTypedLiteral("83.0", RDFModelEnums.RDFDatatypes.XSD_DOUBLE)),
            new RDFTriple(new RDFResource("ex:balto"),new RDFResource("ex:dogOf"),new RDFResource("ex:whoever"))
        ]);

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?Y"), new RDFResource("ex:dogOf"), new RDFVariable("?X"))))
            .AddSubQuery(new RDFSelectQuery()
                .AddPatternGroup(new RDFPatternGroup()
                    .AddPattern(new RDFPattern(new RDFVariable("?X"), new RDFResource("ex:hasAge"), new RDFVariable("?A"))))
                .Optional()
                .AddProjectionVariable(new RDFVariable("?X"))
                .AddProjectionVariable(new RDFVariable("?AGEX2"), new RDFMultiplyExpression(new RDFVariable("?A"), new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INT))))
            .AddProjectionVariable(new RDFVariable("?Y"))
            .AddProjectionVariable(new RDFVariable("?AGEX2"))
            .AddProjectionVariable(new RDFVariable("?AGEX4"), new RDFMultiplyExpression(new RDFVariable("?AGEX2"), new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INT)))
            .AddProjectionVariable(new RDFVariable("?X"));
        RDFSelectQueryResult result = new RDFQueryEngine().EvaluateSelectQuery(query, graph);

        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(4, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?Y"));
        Assert.AreEqual(0, result.SelectResults.Columns["?Y"].Ordinal);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?AGEX2"));
        Assert.AreEqual(1, result.SelectResults.Columns["?AGEX2"].Ordinal);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?AGEX4"));
        Assert.AreEqual(2, result.SelectResults.Columns["?AGEX4"].Ordinal);
        Assert.IsTrue(result.SelectResults.Columns.Contains("?X"));
        Assert.AreEqual(3, result.SelectResults.Columns["?X"].Ordinal);
        Assert.AreEqual(3, result.SelectResults.Rows.Count);
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?Y"].ToString(), "ex:pluto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?AGEX2"].ToString(), "170.0^^http://www.w3.org/2001/XMLSchema#decimal", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?AGEX4"].ToString(), "340.0^^http://www.w3.org/2001/XMLSchema#decimal", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[0]["?X"].ToString(), "ex:topolino", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?Y"].ToString(), "ex:fido", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?AGEX2"].ToString(), "166^^http://www.w3.org/2001/XMLSchema#double", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?AGEX4"].ToString(), "332^^http://www.w3.org/2001/XMLSchema#double", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[1]["?X"].ToString(), "ex:paperino", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?Y"].ToString(), "ex:balto", StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?AGEX2"].ToString(), DBNull.Value.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?AGEX4"].ToString(), DBNull.Value.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
        Assert.IsTrue(string.Equals(result.SelectResults.Rows[2]["?X"].ToString(), "ex:whoever", StringComparison.Ordinal));
    }

    #region Utilities
    /// <summary>
    /// Builds an RDFTable from a column list and a set of row arrays (a null cell models an UNBOUND value)
    /// </summary>
    private static RDFTable BuildTable(string[] columns, params string[][] rows)
    {
        RDFTable table = new RDFTable();
        foreach (string column in columns)
            table.AddColumn(column);
        foreach (string[] row in rows)
            table.AddRow(row);
        return table;
    }

    /// <summary>
    /// Renders a table to a compact, assert-friendly string: header line "col|col", then one "v|v" line per row
    /// (UNBOUND cells shown as "U"). Two tables are equal iff their renderings are equal, order included.
    /// </summary>
    private static string RenderTable(RDFTable table)
    {
        StringBuilder sb = new StringBuilder();
        sb.Append(string.Join("|", table.Columns.Select(c => c.Name)));
        foreach (RDFTableRow row in table.Rows)
            sb.Append('\n').Append(string.Join("|", Enumerable.Range(0, table.ColumnsCount).Select(i => row[i]?.ToString() ?? "<U>")));
        return sb.ToString();
    }

    //Canonical join fixtures: left [?S,?X] and right [?X,?O] share ?X and carry UNBOUND cells in that shared
    //column on BOTH sides, so they exercise the wildcard/coalescing paths of inner/outer/diff joins
    private static RDFTable LeftWithNulls() => BuildTable(["?S", "?X"], ["s1", "v1"], ["s2", null], ["s3", "v3"]);
    private static RDFTable RightWithNulls() => BuildTable(["?X", "?O"], ["v1", "o1"], [null, "o2"], ["v3", "o3"]);

    #region Naive reference joins (oracle for the hash-based OuterJoin/DiffJoin)
    // These helpers re-implement the join semantics in the simplest possible way (plain O(n*m) nested loops,
    // no hashing/partitioning). They are intentionally "obviously correct" so they can serve as the ORACLE
    // the optimized production joins are diff-tested against: if the fast version ever diverges from this
    // naive version on any random input, the differential test below fails.

    /// <summary>
    /// Two rows are "join-compatible" on their shared columns when, for EACH shared column, at least one side
    /// is UNBOUND (null acts as a wildcard) or both sides hold the very same value. leftCommon[i]/rightCommon[i]
    /// are the column ordinals of the i-th shared variable on the left/right row respectively.
    /// </summary>
    private static bool AreRowsJoinCompatible(RDFTableRow leftRow, int[] leftCommon, RDFTableRow rightRow, int[] rightCommon)
    {
        for (int i = 0; i < leftCommon.Length; i++)
        {
            RDFPatternMember leftCell = leftRow[leftCommon[i]];
            RDFPatternMember rightCell = rightRow[rightCommon[i]];
            //Incompatible only when BOTH sides are bound to DIFFERENT values
            if (leftCell != null && rightCell != null && !leftCell.Equals(rightCell))
                return false;
        }
        return true;
    }

    /// <summary>
    /// Naive outer-join oracle: for every left row, emit one joined row per compatible right row (coalescing
    /// shared columns); if a left row matches nothing and the right side is OPTIONAL, emit the padded left row.
    /// </summary>
    private static RDFTable NaiveOuterJoin(RDFTable leftTable, RDFTable rightTable)
    {
        RDFTable joinTable = new RDFTable();

        //Result schema = all left columns, then the right columns NOT already present on the left
        List<string> common = leftTable.Columns.Where(c => rightTable.HasColumn(c.Name)).Select(c => c.Name).ToList();
        foreach (RDFTableColumn leftColumn in leftTable.Columns)
            joinTable.AddColumn(leftColumn.Name);
        List<int> rightNonCommon = [];
        foreach (RDFTableColumn rightColumn in rightTable.Columns)
            if (!leftTable.HasColumn(rightColumn.Name))
            {
                joinTable.AddColumn(rightColumn.Name);
                rightNonCommon.Add(rightColumn.Ordinal);   //remember where to read these from the right row
            }

        int leftWidth = leftTable.ColumnsCount, joinWidth = joinTable.ColumnsCount;
        //Ordinals of the shared variables, aligned by position (leftCommon[i] <-> rightCommon[i])
        int[] leftCommon = common.Select(leftTable.OrdinalOf).ToArray();
        int[] rightCommon = common.Select(rightTable.OrdinalOf).ToArray();

        foreach (RDFTableRow leftRow in leftTable.Rows)
        {
            bool found = false;
            //Scan every right row in order (this is the O(m) the production code replaces with a hash lookup)
            for (int ri = 0; ri < rightTable.Rows.Count; ri++)
            {
                RDFTableRow rightRow = rightTable.Rows[ri];
                if (!AreRowsJoinCompatible(leftRow, leftCommon, rightRow, rightCommon))
                    continue;

                found = true;
                RDFPatternMember[] cells = new RDFPatternMember[joinWidth];
                //1) copy the left row as-is
                for (int i = 0; i < leftWidth; i++)
                    cells[i] = leftRow[i];
                //2) coalesce shared columns: if left is UNBOUND there, take the (bound) right value
                for (int c = 0; c < leftCommon.Length; c++)
                    cells[leftCommon[c]] ??= rightRow[rightCommon[c]];
                //3) append the right-only columns
                for (int k = 0; k < rightNonCommon.Count; k++)
                    cells[leftWidth + k] = rightRow[rightNonCommon[k]];
                joinTable.AddRow(cells);
            }

            //OPTIONAL right with no match => keep the left row, right-only columns stay UNBOUND
            if (!found && rightTable.IsOptional)
            {
                RDFPatternMember[] cells = new RDFPatternMember[joinWidth];
                for (int i = 0; i < leftWidth; i++)
                    cells[i] = leftRow[i];
                joinTable.AddRow(cells);
            }
        }
        return joinTable;
    }

    /// <summary>
    /// Naive set-difference (MINUS) oracle: keep a left row only when NO right row is compatible with it while
    /// binding a shared variable the left row binds too. When the two tables share no variable, MINUS removes nothing.
    /// </summary>
    private static RDFTable NaiveDiffJoin(RDFTable leftTable, RDFTable rightTable)
    {
        RDFTable diffTable = new RDFTable();
        //Result schema = the left schema unchanged (MINUS never adds right columns)
        foreach (RDFTableColumn leftColumn in leftTable.Columns)
            diffTable.AddColumn(leftColumn.Name);

        List<string> common = leftTable.Columns.Where(c => rightTable.HasColumn(c.Name)).Select(c => c.Name).ToList();
        int width = leftTable.ColumnsCount;

        //No shared variable => keep all left rows verbatim
        if (common.Count == 0)
        {
            foreach (RDFTableRow leftRow in leftTable.Rows)
            {
                RDFPatternMember[] cells = new RDFPatternMember[width];
                for (int i = 0; i < width; i++)
                    cells[i] = leftRow[i];
                diffTable.AddRow(cells);
            }
            return diffTable;
        }

        int[] leftCommon = common.Select(leftTable.OrdinalOf).ToArray();
        int[] rightCommon = common.Select(rightTable.OrdinalOf).ToArray();
        foreach (RDFTableRow leftRow in leftTable.Rows)
        {
            //Stop at the first compatible right row binding a variable the left row binds too (SPARQL 1.1 section 8.3)
            bool hasMatch = false;
            for (int ri = 0; ri < rightTable.Rows.Count && !hasMatch; ri++)
            {
                RDFTableRow rightRow = rightTable.Rows[ri];
                bool sharesBoundVariable = Enumerable.Range(0, leftCommon.Length).Any(i => leftRow[leftCommon[i]] != null && rightRow[rightCommon[i]] != null);
                hasMatch = sharesBoundVariable && AreRowsJoinCompatible(leftRow, leftCommon, rightRow, rightCommon);
            }

            if (!hasMatch)
            {
                RDFPatternMember[] cells = new RDFPatternMember[width];
                for (int i = 0; i < width; i++)
                    cells[i] = leftRow[i];
                diffTable.AddRow(cells);
            }
        }
        return diffTable;
    }

    /// <summary>
    /// Builds a random table over the given columns: 0..4 rows, each cell drawn from {a,b,c,null}. The null
    /// entry models an UNBOUND cell, so the generated data exercises the wildcard paths of the joins.
    /// </summary>
    private static RDFTable RandomTable(string[] columns, Random rng)
    {
        string[] domain = ["a", "b", "c", null];
        RDFTable table = new RDFTable();
        foreach (string column in columns)
            table.AddColumn(column);
        int rows = rng.Next(0, 5);
        for (int r = 0; r < rows; r++)
        {
            string[] cells = new string[columns.Length];
            for (int i = 0; i < columns.Length; i++)
                cells[i] = domain[rng.Next(domain.Length)];   //may be null => UNBOUND
            table.AddRow(cells);
        }
        return table;
    }
    #endregion

    [TestMethod]
    public void ShouldInnerJoinOnCommonColumnDroppingUnbound()
    {
        Assert.AreEqual(
            "?S|?X|?O\n" +
            "s1|v1|o1\n" +
            "s3|v3|o3",
            RenderTable(RDFTableEngine.InnerJoinTables(LeftWithNulls(), RightWithNulls())));
    }

    [TestMethod]
    public void ShouldInnerJoinAsProductWhenNoCommonColumn()
    {
        Assert.AreEqual(
            "?S|?O\n" +
            "a|p1\n" +
            "a|p2\n" +
            "b|p1\n" +
            "b|p2",
            RenderTable(RDFTableEngine.InnerJoinTables(BuildTable(["?S"], ["a"], ["b"]), BuildTable(["?O"], ["p1"], ["p2"]))));
    }

    [TestMethod]
    public void ShouldInnerJoinCaseSensitivelyWithOrdinal()
    {
        //Deliberate v4 change: "ABC" no longer matches "abc" (old DataRelation was case-insensitive)
        Assert.AreEqual(
            "?X|?S|?O",
            RenderTable(RDFTableEngine.InnerJoinTables(BuildTable(["?X", "?S"], ["ABC", "s1"]), BuildTable(["?X", "?O"], ["abc", "o1"]))));
    }

    [TestMethod]
    public void ShouldProduceIdenticalResultsForInnerAndOuterWhenFullyBound()
    {
        //The pure-inner fast-path is sound only when there is no UNBOUND in the common columns: on such fully
        //bound data InnerJoinTables and OuterJoinTables must agree EXACTLY (rows AND order) in all three regimes.

        //Equi-join with matches on the shared column ?X
        RDFTable left = BuildTable(["?S", "?X"], ["s1", "v1"], ["s2", "v2"], ["s3", "v1"]);
        RDFTable right = BuildTable(["?X", "?O"], ["v1", "o1"], ["v1", "o2"], ["v2", "o3"]);
        Assert.AreEqual(RenderTable(RDFTableEngine.OuterJoinTables(left, right)),
                        RenderTable(RDFTableEngine.InnerJoinTables(left, right)));

        //Equi-join with NO matching key => empty result on both
        RDFTable leftNoMatch = BuildTable(["?S", "?X"], ["s1", "vX"]);
        RDFTable rightNoMatch = BuildTable(["?X", "?O"], ["vY", "o1"]);
        Assert.AreEqual(RenderTable(RDFTableEngine.OuterJoinTables(leftNoMatch, rightNoMatch)),
                        RenderTable(RDFTableEngine.InnerJoinTables(leftNoMatch, rightNoMatch)));

        //Product (no common column) => full cartesian product on both
        RDFTable leftProd = BuildTable(["?S"], ["a"], ["b"]);
        RDFTable rightProd = BuildTable(["?O"], ["p1"], ["p2"]);
        Assert.AreEqual(RenderTable(RDFTableEngine.OuterJoinTables(leftProd, rightProd)),
                        RenderTable(RDFTableEngine.InnerJoinTables(leftProd, rightProd)));
    }

    [TestMethod]
    public void ShouldMaintainIsFullyBoundHint()
    {
        //Default is the safe (pessimistic) false
        Assert.IsFalse(new RDFTable().IsFullyBound);
        //Adding a column lowers the hint (widening introduces an UNBOUND cell on existing/future rows)
        Assert.IsFalse(BuildTable(["?S"], ["a"]).IsFullyBound);

        //PopulateTable raises it: a pattern binds all its variables in every row
        RDFTable populated = new RDFTable();
        populated.AddColumn("?S");
        populated.AddColumn("?O");
        RDFTableEngine.PopulateTable(
            new RDFPattern(new RDFVariable("?s"), new RDFResource("ex:p"), new RDFVariable("?o")),
            [new RDFTriple(new RDFResource("ex:a"), new RDFResource("ex:p"), new RDFResource("ex:b"))],
            populated);
        Assert.IsTrue(populated.IsFullyBound);

        //InnerJoin of two fully-bound tables stays fully bound; if either input is not, the result is not
        RDFTable boundLeft = BuildTable(["?S", "?X"], ["s1", "v1"]);
        boundLeft.IsFullyBound = true;
        RDFTable boundRight = BuildTable(["?X", "?O"], ["v1", "o1"]);
        boundRight.IsFullyBound = true;
        Assert.IsTrue(RDFTableEngine.InnerJoinTables(boundLeft, boundRight).IsFullyBound);

        RDFTable unboundRight = BuildTable(["?X", "?O"], ["v1", "o1"]); //IsFullyBound stays false
        Assert.IsFalse(RDFTableEngine.InnerJoinTables(boundLeft, unboundRight).IsFullyBound);

        //OuterJoin never claims fully-bound (it may synthesize UNBOUND cells via optional/coalescing)
        Assert.IsFalse(RDFTableEngine.OuterJoinTables(boundLeft, boundRight).IsFullyBound);
    }

    [TestMethod]
    public void ShouldOuterJoinWithNullCoalescing()
    {
        Assert.AreEqual(
            "?S|?X|?O\n" +
            "s1|v1|o1\n" +
            "s1|v1|o2\n" +
            "s2|v1|o1\n" +
            "s2|<U>|o2\n" +
            "s2|v3|o3\n" +
            "s3|v3|o2\n" +
            "s3|v3|o3",
            RenderTable(RDFTableEngine.OuterJoinTables(LeftWithNulls(), RightWithNulls())));
    }

    [TestMethod]
    public void ShouldOuterJoinPadUnmatchedLeftWhenOptional()
    {
        RDFTable right = BuildTable(["?X", "?O"], ["vA", "o1"]);
        right.IsOptional = true;
        Assert.AreEqual(
            "?S|?X|?O\n" +
            "s1|vA|o1\n" +
            "s2|vB|<U>",
            RenderTable(RDFTableEngine.OuterJoinTables(BuildTable(["?S", "?X"], ["s1", "vA"], ["s2", "vB"]), right)));
    }

    [TestMethod]
    public void ShouldOuterJoinDropUnmatchedLeftWhenNotOptional()
    {
        Assert.AreEqual(
            "?S|?X|?O\n" +
            "s1|vA|o1",
            RenderTable(RDFTableEngine.OuterJoinTables(BuildTable(["?S", "?X"], ["s1", "vA"], ["s2", "vB"]), BuildTable(["?X", "?O"], ["vA", "o1"]))));
    }

    [TestMethod]
    public void ShouldDiffJoinRemovingOnlyLeftRowsSharingABoundVariable()
    {
        //s1 and s3 meet a right row binding ?X to their value, while s2 leaves ?X unbound so no right row shares a binding with it
        Assert.AreEqual(
            "?S|?X\n" +
            "s2|<U>",
            RenderTable(RDFTableEngine.DiffJoinTables(LeftWithNulls(), RightWithNulls())));
    }

    [TestMethod]
    public void ShouldDiffJoinKeepLeftRowsWhenRightLeavesCommonVariablesUnbound()
    {
        //The right row leaves both ?B and ?C unbound (OPTIONAL parts that did not match): disjoint domains subtract nothing
        Assert.AreEqual(
            "?A|?B|?C\n" +
            "a0|b0|c0",
            RenderTable(RDFTableEngine.DiffJoinTables(BuildTable(["?A", "?B", "?C"], ["a0", "b0", "c0"]), BuildTable(["?D", "?B", "?C"], ["d0", null, null]))));
    }

    [TestMethod]
    public void ShouldDiffJoinRemoveLeftRowWhenRightBindsOneCommonVariable()
    {
        //The right row binds ?B to the left value and leaves ?C unbound: compatible with a shared binding, so it subtracts
        Assert.AreEqual(
            "?A|?B|?C",
            RenderTable(RDFTableEngine.DiffJoinTables(BuildTable(["?A", "?B", "?C"], ["a0", "b0", "c0"]), BuildTable(["?D", "?B", "?C"], ["d0", "b0", null]))));
    }

    [TestMethod]
    public void ShouldDiffJoinKeepAllLeftWhenNoCommonColumn()
    {
        Assert.AreEqual(
            "?S\n" +
            "a\n" +
            "b",
            RenderTable(RDFTableEngine.DiffJoinTables(BuildTable(["?S"], ["a"], ["b"]), BuildTable(["?O"], ["p1"], ["p2"]))));
    }

    [TestMethod]
    public void ShouldDiffJoinKeepOnlyUnmatchedLeftRows()
    {
        Assert.AreEqual(
            "?S|?X\n" +
            "s2|vB",
            RenderTable(RDFTableEngine.DiffJoinTables(BuildTable(["?S", "?X"], ["s1", "vA"], ["s2", "vB"]), BuildTable(["?X", "?O"], ["vA", "o1"]))));
    }

    [TestMethod]
    public void ShouldOuterJoinAsProductWhenNoCommonColumn()
    {
        //No shared variable => every left row is compatible with every right row (cartesian product)
        Assert.AreEqual(
            "?S|?O\n" +
            "a|p1\n" +
            "a|p2\n" +
            "b|p1\n" +
            "b|p2",
            RenderTable(RDFTableEngine.OuterJoinTables(BuildTable(["?S"], ["a"], ["b"]), BuildTable(["?O"], ["p1"], ["p2"]))));
    }

    [TestMethod]
    public void ShouldOuterJoinOnTwoCommonColumns()
    {
        //Two shared variables (?X,?Y) => the join key is composite: only rows agreeing on BOTH match
        RDFTable left = BuildTable(["?S", "?X", "?Y"], ["s1", "a", "b"], ["s2", "a", "c"]);
        RDFTable right = BuildTable(["?X", "?Y", "?O"], ["a", "b", "o1"], ["a", "c", "o2"], ["a", "b", "o3"]);
        Assert.AreEqual(
            "?S|?X|?Y|?O\n" +
            "s1|a|b|o1\n" +
            "s1|a|b|o3\n" +
            "s2|a|c|o2",
            RenderTable(RDFTableEngine.OuterJoinTables(left, right)));
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    public void ShouldJoinOnlyTheSameTermsOnEveryNumberOfSharedVariables(int sharedVariables)
    {
        //The IRI and the literal of each side are written with the same text
        RDFTable BuildTermsTable(string ownVariable)
        {
            RDFTable table = new RDFTable();
            for (int i = 0; i < sharedVariables; i++)
                table.AddColumn($"?X{i}");
            table.AddColumn(ownVariable);
            foreach (RDFPatternMember term in new RDFPatternMember[] { new RDFResource("ex:a"), new RDFPlainLiteral("ex:a") })
                table.AddRow([.. Enumerable.Repeat(term, sharedVariables), new RDFPlainLiteral($"{ownVariable}{term.TermKind}")]);
            return table;
        }
        RDFTable leftTable = BuildTermsTable("?L");
        RDFTable rightTable = BuildTermsTable("?R");
        RDFTable resourceTable = new RDFTable();
        for (int i = 0; i < sharedVariables; i++)
            resourceTable.AddColumn($"?X{i}");
        resourceTable.AddRow([.. Enumerable.Repeat<RDFPatternMember>(new RDFResource("ex:a"), sharedVariables)]);

        foreach (RDFTable joinTable in new[] { RDFTableEngine.InnerJoinTables(leftTable, rightTable), RDFTableEngine.OuterJoinTables(leftTable, rightTable) })
            CollectionAssert.AreEqual(new[] { "?LResource ?RResource", "?LPlainLiteral ?RPlainLiteral" }, joinTable.Rows.Select(row => $"{row["?L"]} {row["?R"]}").ToArray());
        Assert.AreEqual("?LPlainLiteral", RDFTableEngine.DiffJoinTables(leftTable, resourceTable).Rows.Single()["?L"].ToString());
    }

    [TestMethod]
    public void ShouldMatchBruteForceOuterAndDiffJoinsOnRandomTables()
    {
        //Differential test: the hash-based joins must be byte-for-byte equal to a nested-loop oracle across
        //many random shapes (one/two common columns, UNBOUND cells on both sides, OPTIONAL right, empties)
        Random rng = new Random(20260605);
        for (int iteration = 0; iteration < 3000; iteration++)
        {
            bool twoCommon = rng.Next(2) == 0;
            string[] leftColumns = twoCommon ? ["?S", "?X", "?Y"] : ["?S", "?X"];
            string[] rightColumns = twoCommon ? ["?X", "?Y", "?O"] : ["?X", "?O"];
            RDFTable left = RandomTable(leftColumns, rng);
            RDFTable right = RandomTable(rightColumns, rng);
            right.IsOptional = rng.Next(2) == 0;

            Assert.AreEqual(
                RenderTable(NaiveOuterJoin(left, right)),
                RenderTable(RDFTableEngine.OuterJoinTables(left, right)),
                $"OuterJoin mismatch at iteration {iteration} (twoCommon={twoCommon}, optional={right.IsOptional})");
            Assert.AreEqual(
                RenderTable(NaiveDiffJoin(left, right)),
                RenderTable(RDFTableEngine.DiffJoinTables(left, right)),
                $"DiffJoin mismatch at iteration {iteration} (twoCommon={twoCommon})");
        }
    }

    [TestMethod]
    public void ShouldCombineDispatchingOuterJoinOnOptional()
    {
        RDFTable a = BuildTable(["?S", "?X"], ["s1", "vA"], ["s2", "vB"]);
        RDFTable b = BuildTable(["?X", "?O"], ["vA", "o1"]);
        b.IsOptional = true;
        Assert.AreEqual(
            "?S|?X|?O\n" +
            "s1|vA|o1\n" +
            "s2|vB|<U>",
            RenderTable(RDFTableEngine.CombineTables([a, b])));
    }

    [TestMethod]
    public void ShouldCombineReturnEmptySolutionOnNoTables()
    {
        RDFTable emptySolution = RDFTableEngine.CombineTables([]);

        //The empty solution is one row binding no variable and carrying no UNBOUND cell
        Assert.AreEqual(0, emptySolution.ColumnsCount);
        Assert.AreEqual(1, emptySolution.RowsCount);
        Assert.IsTrue(emptySolution.IsFullyBound);
    }

    [TestMethod]
    public void ShouldCombineEmptySolutionWithTableActingAsIdentity()
    {
        RDFTable table = BuildTable(["?S", "?X"], ["s1", "vA"], ["s2", "vB"]);

        //The empty solution is the identity of the join on both sides
        Assert.AreEqual(RenderTable(table), RenderTable(RDFTableEngine.CombineTables([RDFTableEngine.CombineTables([]), table])));
        Assert.AreEqual(RenderTable(table), RenderTable(RDFTableEngine.CombineTables([table, RDFTableEngine.CombineTables([])])));
    }

    [TestMethod]
    public void ShouldCombineReturnSingleTableUnchanged()
    {
        RDFTable only = BuildTable(["?X"], ["a"]);
        Assert.AreSame(only, RDFTableEngine.CombineTables([only]));
    }

    [TestMethod]
    public void ShouldSortAscendingWithUnboundFirst()
    {
        RDFTable table = BuildTable(["?N"], ["N2"], [null], ["N1"]);
        Assert.AreEqual(
            "?N\n<U>\nN1\nN2",
            RenderTable(RDFTableEngine.SortTable(table, [("?N", false)])));
    }

    [TestMethod]
    public void ShouldSortDescendingWithUnboundLast()
    {
        RDFTable table = BuildTable(["?N"], ["N2"], [null], ["N1"]);
        Assert.AreEqual(
            "?N\nN2\nN1\n<U>",
            RenderTable(RDFTableEngine.SortTable(table, [("?N", true)])));
    }

    [TestMethod]
    public void ShouldSortStablyKeepingInsertionOrderOnTies()
    {
        //Two rows tie on ?N=T; their ?S order (s1 before s2) must be preserved in both directions
        RDFTable table = BuildTable(["?N", "?S"], ["T", "s1"], ["A", "s0"], ["T", "s2"]);
        Assert.AreEqual(
            "?N|?S\nA|s0\nT|s1\nT|s2",
            RenderTable(RDFTableEngine.SortTable(table, [("?N", false)])));
        Assert.AreEqual(
            "?N|?S\nT|s1\nT|s2\nA|s0",
            RenderTable(RDFTableEngine.SortTable(table, [("?N", true)])));
    }

    [TestMethod]
    public void ShouldSortByOrdinalCodePointNotCulture()
    {
        //Ordinal puts uppercase before lowercase (A<B<C<a<b), unlike DataView's culture collation
        RDFTable table = BuildTable(["?N"], ["B"], ["a"], ["C"], ["b"], ["A"]);
        Assert.AreEqual(
            "?N\nA\nB\nC\na\nb",
            RenderTable(RDFTableEngine.SortTable(table, [("?N", false)])));
    }

    [TestMethod]
    public void ShouldSortByMultipleKeys()
    {
        RDFTable table = BuildTable(["?A", "?B"], ["x", "2"], ["x", "1"], ["y", "1"]);
        Assert.AreEqual(
            "?A|?B\nx|1\nx|2\ny|1",
            RenderTable(RDFTableEngine.SortTable(table, [("?A", false), ("?B", false)])));
    }

    [TestMethod]
    public void ShouldSortIgnoringKeysWhoseColumnIsAbsent()
    {
        RDFTable table = BuildTable(["?N"], ["b"], ["a"]);
        Assert.AreEqual(
            "?N\na\nb",
            RenderTable(RDFTableEngine.SortTable(table, [("?MISSING", false), ("?N", false)])));
    }

    [TestMethod]
    public void ShouldSortIntegersByNumericValue()
    {
        //120, 12 and 9 are in the order that the ordinal comparison of their cells would get wrong ("9" follows "12" and "120")
        RDFTable table = BuildTable(["?N"],
            ["120^^http://www.w3.org/2001/XMLSchema#integer"],
            ["12^^http://www.w3.org/2001/XMLSchema#integer"],
            ["9^^http://www.w3.org/2001/XMLSchema#integer"]);

        //Ascending order follows the numeric value
        Assert.AreEqual(
            "?N\n9^^http://www.w3.org/2001/XMLSchema#integer\n12^^http://www.w3.org/2001/XMLSchema#integer\n120^^http://www.w3.org/2001/XMLSchema#integer",
            RenderTable(RDFTableEngine.SortTable(table, [("?N", false)])));
        //Descending order is the exact reverse of the numeric one
        Assert.AreEqual(
            "?N\n120^^http://www.w3.org/2001/XMLSchema#integer\n12^^http://www.w3.org/2001/XMLSchema#integer\n9^^http://www.w3.org/2001/XMLSchema#integer",
            RenderTable(RDFTableEngine.SortTable(table, [("?N", true)])));
    }

    [TestMethod]
    public void ShouldSortMixedNumericDatatypesByNumericValue()
    {
        //SPARQL compares numbers across decimal, double and integer datatypes by their value
        RDFTable table = BuildTable(["?N"],
            ["10^^http://www.w3.org/2001/XMLSchema#double"],
            ["3^^http://www.w3.org/2001/XMLSchema#integer"],
            ["2.5^^http://www.w3.org/2001/XMLSchema#decimal"]);

        //The datatype does not influence the order: only the numeric value does
        Assert.AreEqual(
            "?N\n2.5^^http://www.w3.org/2001/XMLSchema#decimal\n3^^http://www.w3.org/2001/XMLSchema#integer\n10^^http://www.w3.org/2001/XMLSchema#double",
            RenderTable(RDFTableEngine.SortTable(table, [("?N", false)])));
    }

    [TestMethod]
    public void ShouldSortDatesChronologically()
    {
        //The dates are not given in chronological order, so that the sort has to reorder them
        RDFTable table = BuildTable(["?N"],
            ["2023-05-01Z^^http://www.w3.org/2001/XMLSchema#date"],
            ["2021-12-31Z^^http://www.w3.org/2001/XMLSchema#date"],
            ["2022-01-15Z^^http://www.w3.org/2001/XMLSchema#date"]);

        //Ascending order is the chronological one
        Assert.AreEqual(
            "?N\n2021-12-31Z^^http://www.w3.org/2001/XMLSchema#date\n2022-01-15Z^^http://www.w3.org/2001/XMLSchema#date\n2023-05-01Z^^http://www.w3.org/2001/XMLSchema#date",
            RenderTable(RDFTableEngine.SortTable(table, [("?N", false)])));
    }

    [TestMethod]
    public void ShouldSortGregorianYearsChronologically()
    {
        //The years are not given in chronological order, so that the sort has to reorder them by value
        RDFTable table = BuildTable(["?N"],
            ["2021Z^^http://www.w3.org/2001/XMLSchema#gYear"],
            ["2015Z^^http://www.w3.org/2001/XMLSchema#gYear"],
            ["2019Z^^http://www.w3.org/2001/XMLSchema#gYear"]);

        //Ascending order is the chronological one
        Assert.AreEqual(
            "?N\n2015Z^^http://www.w3.org/2001/XMLSchema#gYear\n2019Z^^http://www.w3.org/2001/XMLSchema#gYear\n2021Z^^http://www.w3.org/2001/XMLSchema#gYear",
            RenderTable(RDFTableEngine.SortTable(table, [("?N", false)])));
        //Descending order is the reverse chronological one
        Assert.AreEqual(
            "?N\n2021Z^^http://www.w3.org/2001/XMLSchema#gYear\n2019Z^^http://www.w3.org/2001/XMLSchema#gYear\n2015Z^^http://www.w3.org/2001/XMLSchema#gYear",
            RenderTable(RDFTableEngine.SortTable(table, [("?N", true)])));
    }

    [TestMethod]
    public void ShouldSortUnboundThenBlankNodesThenIRIsThenLiterals()
    {
        //One cell per kind of term, given in the reverse of the SPARQL 1.1 order
        RDFTable table = BuildTable(["?N"], ["lit"], ["http://example.org/res"], ["bnode:x"], [null]);

        //Ascending order is UNBOUND then blank node then IRI then literal
        Assert.AreEqual(
            "?N\n<U>\nbnode:x\nhttp://example.org/res\nlit",
            RenderTable(RDFTableEngine.SortTable(table, [("?N", false)])));
    }

    [TestMethod]
    public void ShouldSortIncomparableLiteralsByOrdinalOrderOfCellsOnEveryRun()
    {
        //An integer and a date are incomparable by value, so only the ordinal order of their cells can place them
        RDFTable table = BuildTable(["?N"],
            ["5^^http://www.w3.org/2001/XMLSchema#integer"],
            ["2022-01-15Z^^http://www.w3.org/2001/XMLSchema#date"]);
        //The same rows in the opposite insertion order, to prove that the result does not depend on it
        RDFTable reversedTable = BuildTable(["?N"],
            ["2022-01-15Z^^http://www.w3.org/2001/XMLSchema#date"],
            ["5^^http://www.w3.org/2001/XMLSchema#integer"]);
        //"2" precedes "5" in code-point order, so the date comes first
        string expected = "?N\n2022-01-15Z^^http://www.w3.org/2001/XMLSchema#date\n5^^http://www.w3.org/2001/XMLSchema#integer";

        //Repeating the sort proves that the order of incomparable terms is fixed
        for (int run = 0; run < 3; run++)
        {
            //Insertion order: integer then date
            Assert.AreEqual(expected, RenderTable(RDFTableEngine.SortTable(table, [("?N", false)])));
            //Insertion order: date then integer
            Assert.AreEqual(expected, RenderTable(RDFTableEngine.SortTable(reversedTable, [("?N", false)])));
        }
    }

    [TestMethod]
    public void ShouldDistinctCollapsingDuplicatesPreservingOrder()
    {
        RDFTable table = BuildTable(["?N"], ["N2"], ["N1"], ["N2"], ["N1"]);
        Assert.AreEqual(
            "?N\nN2\nN1",
            RenderTable(RDFTableEngine.DistinctTable(table)));
    }

    [TestMethod]
    public void ShouldDistinctTreatingUnboundAsEqual()
    {
        RDFTable table = BuildTable(["?N"], [null], ["N1"], [null]);
        Assert.AreEqual(
            "?N\n<U>\nN1",
            RenderTable(RDFTableEngine.DistinctTable(table)));
    }

    [TestMethod]
    public void ShouldDistinctCaseSensitively()
    {
        RDFTable table = BuildTable(["?N"], ["ABC"], ["abc"], ["ABC"]);
        Assert.AreEqual(
            "?N\nABC\nabc",
            RenderTable(RDFTableEngine.DistinctTable(table)));
    }

    [TestMethod]
    public void ShouldDistinctOverMultipleColumnsIncludingUnbound()
    {
        RDFTable table = BuildTable(["?S", "?N"], ["s", "N1"], ["s", null], ["s", "N1"], ["s", null]);
        Assert.AreEqual(
            "?S|?N\ns|N1\ns|<U>",
            RenderTable(RDFTableEngine.DistinctTable(table)));
    }
    #endregion

    #endregion
}