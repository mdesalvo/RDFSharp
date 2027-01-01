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
using RDFSharp.Model;
using RDFSharp.Query;
using RDFSharp.Store;
using System;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using WireMock.Types;
using WireMock.Util;

namespace RDFSharp.Test.Query;

[TestClass]
public class RDFSelectQueryTest
{
    private WireMockServer server;

    [TestInitialize]
    public void Initialize() { server = WireMockServer.Start(); }

    //Every test starts its own mock endpoint: releasing it here keeps one host alive at a time,
    //since each leaked host holds a file watcher and exhausts the inotify instances of Linux machines
    [TestCleanup]
    public void Cleanup() { server?.Stop(); server?.Dispose(); }

    #region Tests
    [TestMethod]
    public void ShouldCreateSelectQuery()
    {
        RDFSelectQuery query = new RDFSelectQuery();

        Assert.IsNotNull(query);
        Assert.IsNotNull(query.QueryMembers);
        Assert.IsEmpty(query.QueryMembers);
        Assert.IsNotNull(query.Prefixes);
        Assert.IsEmpty(query.Prefixes);
        Assert.IsNotNull(query.ProjectionVars);
        Assert.IsEmpty(query.ProjectionVars);
        Assert.IsTrue(query.IsEvaluable);
        Assert.IsFalse(query.IsOptional);
        Assert.IsFalse(query.IsSubQuery);
        Assert.IsTrue(query.ToString().Equals("SELECT *" + Environment.NewLine + "WHERE {" + Environment.NewLine + "}" + Environment.NewLine, StringComparison.Ordinal));
        Assert.IsTrue(query.QueryMemberID.Equals(RDFModelUtilities.CreateHash(query.QueryMemberStringID)));
        Assert.AreEqual(0, query.GetEvaluableQueryMembers().Count());
        Assert.AreEqual(0, query.GetPatternGroups().Count());
        Assert.AreEqual(0, query.GetSubQueries().Count());
        Assert.AreEqual(0, query.GetModifiers().Count());
        Assert.IsEmpty(query.GetPrefixes());
    }

    [TestMethod]
    public void ShouldCreateOptionalSelectQuery()
    {
        RDFSelectQuery query = new RDFSelectQuery().Optional();

        Assert.IsNotNull(query);
        Assert.IsNotNull(query.QueryMembers);
        Assert.IsEmpty(query.QueryMembers);
        Assert.IsNotNull(query.Prefixes);
        Assert.IsEmpty(query.Prefixes);
        Assert.IsNotNull(query.ProjectionVars);
        Assert.IsEmpty(query.ProjectionVars);
        Assert.IsTrue(query.IsEvaluable);
        Assert.IsTrue(query.IsOptional);
        Assert.IsFalse(query.IsSubQuery);
        Assert.IsTrue(query.ToString().Equals("SELECT *" + Environment.NewLine + "WHERE {" + Environment.NewLine + "}" + Environment.NewLine, StringComparison.Ordinal));
        Assert.IsTrue(query.QueryMemberID.Equals(RDFModelUtilities.CreateHash(query.QueryMemberStringID)));
        Assert.AreEqual(0, query.GetEvaluableQueryMembers().Count());
        Assert.AreEqual(0, query.GetPatternGroups().Count());
        Assert.AreEqual(0, query.GetSubQueries().Count());
        Assert.AreEqual(0, query.GetModifiers().Count());
        Assert.IsEmpty(query.GetPrefixes());
    }

    [TestMethod]
    public void ShouldCreateSubSelectQuery()
    {
        RDFSelectQuery query = new RDFSelectQuery().SubQuery();

        Assert.IsNotNull(query);
        Assert.IsNotNull(query.QueryMembers);
        Assert.IsEmpty(query.QueryMembers);
        Assert.IsNotNull(query.Prefixes);
        Assert.IsEmpty(query.Prefixes);
        Assert.IsNotNull(query.ProjectionVars);
        Assert.IsEmpty(query.ProjectionVars);
        Assert.IsTrue(query.IsEvaluable);
        Assert.IsFalse(query.IsOptional);
        Assert.IsTrue(query.IsSubQuery);
        Assert.IsTrue(query.ToString().Equals("{" + Environment.NewLine + "SELECT *" + Environment.NewLine + "WHERE {" + Environment.NewLine + "}" + Environment.NewLine + "}" + Environment.NewLine, StringComparison.Ordinal));
        Assert.IsTrue(query.QueryMemberID.Equals(RDFModelUtilities.CreateHash(query.QueryMemberStringID)));
        Assert.AreEqual(0, query.GetEvaluableQueryMembers().Count());
        Assert.AreEqual(0, query.GetPatternGroups().Count());
        Assert.AreEqual(0, query.GetSubQueries().Count());
        Assert.AreEqual(0, query.GetModifiers().Count());
        Assert.IsEmpty(query.GetPrefixes());
    }

    [TestMethod]
    public void ShouldCreateSelectQueryWithQueryMembers()
    {
        RDFSelectQuery query = new RDFSelectQuery();
        query.AddPrefix(RDFNamespaceRegister.GetByPrefix("rdf"));
        query.AddPatternGroup(
            new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS))
                .AddFilter(new RDFFilter(new RDFIsUriExpression(new RDFVariable("?S")))));
        query.AddSubQuery(
            new RDFSelectQuery()
                .AddPrefix(RDFNamespaceRegister.GetByPrefix("owl"))
                .AddPatternGroup(
                    new RDFPatternGroup()
                        .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.OWL.CLASS))
                        .AddValues(new RDFValues().AddColumn(new RDFVariable("?S"), [RDFVocabulary.RDFS.CLASS])))
                .AddProjectionVariable(new RDFVariable("?S"))
                .AddProjectionVariable(new RDFVariable("?S")) //Will be discarded, since duplicate projection variables are not allowed
                .AddProjectionVariable(null) //Will be discarded, since null projection variables are not allowed
        );
        query.AddModifier(new RDFGroupByModifier([new RDFVariable("?S")]));
        query.AddModifier(new RDFGroupByModifier([new RDFVariable("?P")])); //Will be discarded, since duplicate modifiers are not allowed
        query.AddModifier(new RDFDistinctModifier());
        query.AddModifier(new RDFDistinctModifier()); //Will be discarded, since duplicate modifiers are not allowed
        query.AddModifier(new RDFLimitModifier(100));
        query.AddModifier(new RDFLimitModifier(75)); //Will be discarded, since duplicate modifiers are not allowed
        query.AddModifier(new RDFOffsetModifier(20));
        query.AddModifier(new RDFOffsetModifier(25)); //Will be discarded, since duplicate modifiers are not allowed
        query.AddModifier(new RDFOrderByModifier(new RDFVariable("?S"), RDFQueryEnums.RDFOrderByFlavors.DESC));
        query.AddModifier(new RDFOrderByModifier(new RDFVariable("?S"), RDFQueryEnums.RDFOrderByFlavors.ASC)); //Will be discarded, since duplicate modifiers are not allowed

        Assert.IsTrue(query.ToString().Equals("PREFIX rdf: <http://www.w3.org/1999/02/22-rdf-syntax-ns#>" + Environment.NewLine + "PREFIX owl: <http://www.w3.org/2002/07/owl#>" + Environment.NewLine + Environment.NewLine + "SELECT DISTINCT ?S " + Environment.NewLine + "WHERE {" + Environment.NewLine + "  {" + Environment.NewLine + "    ?S rdf:type <http://www.w3.org/2000/01/rdf-schema#Class> ." + Environment.NewLine + "    FILTER ( (ISURI(?S)) ) " + Environment.NewLine + "  }" + Environment.NewLine + "  {" + Environment.NewLine + "    SELECT ?S" + Environment.NewLine + "    WHERE {" + Environment.NewLine + "      {" + Environment.NewLine + "        ?S ?P owl:Class ." + Environment.NewLine + "        VALUES ?S { <http://www.w3.org/2000/01/rdf-schema#Class> } ." + Environment.NewLine + "      }" + Environment.NewLine + "    }" + Environment.NewLine + "  }" + Environment.NewLine + "}" + Environment.NewLine + "GROUP BY ?S" + Environment.NewLine + "ORDER BY DESC(?S)" + Environment.NewLine + "LIMIT 100" + Environment.NewLine + "OFFSET 20" + Environment.NewLine, StringComparison.Ordinal));
        Assert.IsTrue(query.QueryMemberID.Equals(RDFModelUtilities.CreateHash(query.QueryMemberStringID)));
        Assert.AreEqual(3, query.GetEvaluableQueryMembers().Count()); //SPARQL Values is managed by Mirella
        Assert.AreEqual(1, query.GetPatternGroups().Count());
        Assert.AreEqual(1, query.GetSubQueries().Count());
        Assert.AreEqual(5, query.GetModifiers().Count());
        Assert.HasCount(2, query.GetPrefixes());
    }

    [TestMethod]
    public void ShouldCreateSelectQueryWithOptionalQueryMembers()
    {
        RDFSelectQuery query = new RDFSelectQuery();
        query.AddPrefix(RDFNamespaceRegister.GetByPrefix("rdf"));
        query.AddPatternGroup(
            new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS))
                .AddFilter(new RDFFilter(new RDFIsUriExpression(new RDFVariable("?S")))));
        query.AddSubQuery(
            new RDFSelectQuery()
                .AddPrefix(RDFNamespaceRegister.GetByPrefix("owl"))
                .AddPatternGroup(
                    new RDFPatternGroup()
                        .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.OWL.CLASS))
                        .AddValues(new RDFValues().AddColumn(new RDFVariable("?S"), [RDFVocabulary.RDFS.CLASS])))
                .AddProjectionVariable(new RDFVariable("?S"))
                .Optional());
        query.AddModifier(new RDFGroupByModifier([new RDFVariable("?S")]));
        query.AddModifier(new RDFDistinctModifier());
        query.AddModifier(new RDFLimitModifier(100));
        query.AddModifier(new RDFOffsetModifier(20));
        query.AddModifier(new RDFOrderByModifier(new RDFVariable("?S"), RDFQueryEnums.RDFOrderByFlavors.DESC));

        Assert.IsTrue(query.ToString().Equals("PREFIX rdf: <http://www.w3.org/1999/02/22-rdf-syntax-ns#>" + Environment.NewLine + "PREFIX owl: <http://www.w3.org/2002/07/owl#>" + Environment.NewLine + Environment.NewLine + "SELECT DISTINCT ?S " + Environment.NewLine + "WHERE {" + Environment.NewLine + "  {" + Environment.NewLine + "    ?S rdf:type <http://www.w3.org/2000/01/rdf-schema#Class> ." + Environment.NewLine + "    FILTER ( (ISURI(?S)) ) " + Environment.NewLine + "  }" + Environment.NewLine + "  OPTIONAL {" + Environment.NewLine + "    SELECT ?S" + Environment.NewLine + "    WHERE {" + Environment.NewLine + "      {" + Environment.NewLine + "        ?S ?P owl:Class ." + Environment.NewLine + "        VALUES ?S { <http://www.w3.org/2000/01/rdf-schema#Class> } ." + Environment.NewLine + "      }" + Environment.NewLine + "    }" + Environment.NewLine + "  }" + Environment.NewLine + "}" + Environment.NewLine + "GROUP BY ?S" + Environment.NewLine + "ORDER BY DESC(?S)" + Environment.NewLine + "LIMIT 100" + Environment.NewLine + "OFFSET 20" + Environment.NewLine, StringComparison.Ordinal));
        Assert.IsTrue(query.QueryMemberID.Equals(RDFModelUtilities.CreateHash(query.QueryMemberStringID)));
        Assert.AreEqual(3, query.GetEvaluableQueryMembers().Count()); //SPARQL Values is managed by Mirella
        Assert.AreEqual(1, query.GetPatternGroups().Count());
        Assert.AreEqual(1, query.GetSubQueries().Count());
        Assert.IsTrue(query.GetSubQueries().First() is RDFSelectQuery { IsOptional: true });
        Assert.AreEqual(5, query.GetModifiers().Count());
        Assert.HasCount(2, query.GetPrefixes());
    }

    [TestMethod]
    public void ShouldCreateSelectQueryWithUnionQueryMembers()
    {
        RDFSelectQuery subQuery1 = new RDFSelectQuery()
                .AddPrefix(RDFNamespaceRegister.GetByPrefix("owl"))
                .AddPatternGroup(
                    new RDFPatternGroup()
                        .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.OWL.CLASS))
                        .AddValues(new RDFValues().AddColumn(new RDFVariable("?S"), [RDFVocabulary.RDFS.CLASS])))
                .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQuery subQuery2 = new RDFSelectQuery()
                .AddPrefix(RDFNamespaceRegister.GetByPrefix("owl"))
                .AddPatternGroup(
                    new RDFPatternGroup()
                        .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.OWL.CLASS)))
                .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQuery query = new RDFSelectQuery();
        query.AddPrefix(RDFNamespaceRegister.GetByPrefix("rdf"));
        query.AddPatternGroup(
            new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS))
                .AddFilter(new RDFFilter(new RDFIsUriExpression(new RDFVariable("?S")))));
        query.AddBinaryQueryMember(subQuery1.Union(subQuery2));
        query.AddModifier(new RDFGroupByModifier([new RDFVariable("?S")]));
        query.AddModifier(new RDFDistinctModifier());
        query.AddModifier(new RDFLimitModifier(100));
        query.AddModifier(new RDFOffsetModifier(20));
        query.AddModifier(new RDFOrderByModifier(new RDFVariable("?S"), RDFQueryEnums.RDFOrderByFlavors.DESC));

        Assert.IsTrue(query.ToString().Equals("PREFIX rdf: <http://www.w3.org/1999/02/22-rdf-syntax-ns#>" + Environment.NewLine + "PREFIX owl: <http://www.w3.org/2002/07/owl#>" + Environment.NewLine + Environment.NewLine + "SELECT DISTINCT ?S " + Environment.NewLine + "WHERE {" + Environment.NewLine + "  {" + Environment.NewLine + "    ?S rdf:type <http://www.w3.org/2000/01/rdf-schema#Class> ." + Environment.NewLine + "    FILTER ( (ISURI(?S)) ) " + Environment.NewLine + "  }" + Environment.NewLine + "  {" + Environment.NewLine + "    {" + Environment.NewLine + "      SELECT ?S" + Environment.NewLine + "      WHERE {" + Environment.NewLine + "        {" + Environment.NewLine + "          ?S ?P owl:Class ." + Environment.NewLine + "          VALUES ?S { <http://www.w3.org/2000/01/rdf-schema#Class> } ." + Environment.NewLine + "        }" + Environment.NewLine + "      }" + Environment.NewLine + "    }" + Environment.NewLine + "    UNION" + Environment.NewLine + "    {" + Environment.NewLine + "      SELECT ?S" + Environment.NewLine + "      WHERE {" + Environment.NewLine + "        {" + Environment.NewLine + "          ?S ?P owl:Class ." + Environment.NewLine + "        }" + Environment.NewLine + "      }" + Environment.NewLine + "    }" + Environment.NewLine + "  }" + Environment.NewLine + "}" + Environment.NewLine + "GROUP BY ?S" + Environment.NewLine + "ORDER BY DESC(?S)" + Environment.NewLine + "LIMIT 100" + Environment.NewLine + "OFFSET 20" + Environment.NewLine, StringComparison.Ordinal));
        Assert.IsTrue(query.QueryMemberID.Equals(RDFModelUtilities.CreateHash(query.QueryMemberStringID)));
        Assert.AreEqual(3, query.GetEvaluableQueryMembers().Count()); //SPARQL Values is managed by Mirella
        Assert.AreEqual(1, query.GetPatternGroups().Count());
        Assert.AreEqual(0, query.GetSubQueries().Count());
        Assert.AreEqual(5, query.GetModifiers().Count());
        Assert.HasCount(2, query.GetPrefixes());
    }

    [TestMethod]
    public void ShouldCreateSelectQueryWithProjectionExpression()
    {
        RDFSelectQuery query = new RDFSelectQuery()
            .AddProjectionVariable(new RDFVariable("?SUM"), new RDFAddExpression(new RDFVariable("?V"),new RDFTypedLiteral("2",RDFModelEnums.RDFDatatypes.XSD_INT)));

        Assert.IsNotNull(query);
        Assert.IsNotNull(query.QueryMembers);
        Assert.IsEmpty(query.QueryMembers);
        Assert.IsNotNull(query.Prefixes);
        Assert.IsEmpty(query.Prefixes);
        Assert.IsNotNull(query.ProjectionVars);
        Assert.HasCount(1, query.ProjectionVars);
        Assert.IsTrue(query.IsEvaluable);
        Assert.IsFalse(query.IsOptional);
        Assert.IsFalse(query.IsSubQuery);
        Assert.IsTrue(query.ToString().Equals("SELECT ((?V + 2) AS ?SUM)" + Environment.NewLine + "WHERE {" + Environment.NewLine + "}" + Environment.NewLine, StringComparison.Ordinal));
        Assert.IsTrue(query.QueryMemberID.Equals(RDFModelUtilities.CreateHash(query.QueryMemberStringID)));
        Assert.AreEqual(0, query.GetEvaluableQueryMembers().Count());
        Assert.AreEqual(0, query.GetPatternGroups().Count());
        Assert.AreEqual(0, query.GetSubQueries().Count());
        Assert.AreEqual(0, query.GetModifiers().Count());
        Assert.IsEmpty(query.GetPrefixes());
    }

    [TestMethod]
    public void ShouldCreateSelectQueryWithProjectionVariablesAndExpressions()
    {
        RDFSelectQuery query = new RDFSelectQuery()
            .AddProjectionVariable(new RDFVariable("?V1"))
            .AddProjectionVariable(new RDFVariable("?SUM"), new RDFAddExpression(new RDFVariable("?V"), new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INT)))
            .AddProjectionVariable(new RDFVariable("?V2"));

        Assert.IsNotNull(query);
        Assert.IsNotNull(query.QueryMembers);
        Assert.IsEmpty(query.QueryMembers);
        Assert.IsNotNull(query.Prefixes);
        Assert.IsEmpty(query.Prefixes);
        Assert.IsNotNull(query.ProjectionVars);
        Assert.HasCount(3, query.ProjectionVars);
        Assert.IsTrue(query.IsEvaluable);
        Assert.IsFalse(query.IsOptional);
        Assert.IsFalse(query.IsSubQuery);
        Assert.IsTrue(query.ToString().Equals("SELECT ?V1 ((?V + 2) AS ?SUM) ?V2" + Environment.NewLine + "WHERE {" + Environment.NewLine + "}" + Environment.NewLine, StringComparison.Ordinal));
        Assert.IsTrue(query.QueryMemberID.Equals(RDFModelUtilities.CreateHash(query.QueryMemberStringID)));
        Assert.AreEqual(0, query.GetEvaluableQueryMembers().Count());
        Assert.AreEqual(0, query.GetPatternGroups().Count());
        Assert.AreEqual(0, query.GetSubQueries().Count());
        Assert.AreEqual(0, query.GetModifiers().Count());
        Assert.IsEmpty(query.GetPrefixes());
    }

    [TestMethod]
    public void ShouldCreateSelectQueryWithMultipleProjectionExpressions()
    {
        RDFSelectQuery query = new RDFSelectQuery()
            .AddProjectionVariable(new RDFVariable("?SUM"), new RDFAddExpression(new RDFVariable("?V"), new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INT)))
            .AddProjectionVariable(new RDFVariable("?MULTIPLY"), new RDFMultiplyExpression(new RDFAddExpression(new RDFVariable("?V1"), new RDFVariable("?V2")), new RDFVariable("?V3")));

        Assert.IsNotNull(query);
        Assert.IsNotNull(query.QueryMembers);
        Assert.IsEmpty(query.QueryMembers);
        Assert.IsNotNull(query.Prefixes);
        Assert.IsEmpty(query.Prefixes);
        Assert.IsNotNull(query.ProjectionVars);
        Assert.HasCount(2, query.ProjectionVars);
        Assert.IsTrue(query.IsEvaluable);
        Assert.IsFalse(query.IsOptional);
        Assert.IsFalse(query.IsSubQuery);
        Assert.IsTrue(query.ToString().Equals("SELECT ((?V + 2) AS ?SUM) (((?V1 + ?V2) * ?V3) AS ?MULTIPLY)" + Environment.NewLine + "WHERE {" + Environment.NewLine + "}" + Environment.NewLine, StringComparison.Ordinal));
        Assert.IsTrue(query.QueryMemberID.Equals(RDFModelUtilities.CreateHash(query.QueryMemberStringID)));
        Assert.AreEqual(0, query.GetEvaluableQueryMembers().Count());
        Assert.AreEqual(0, query.GetPatternGroups().Count());
        Assert.AreEqual(0, query.GetSubQueries().Count());
        Assert.AreEqual(0, query.GetModifiers().Count());
        Assert.IsEmpty(query.GetPrefixes());
    }

    [TestMethod]
    public void ShouldCreateSelectQueryWithProjectionVariablesAndRejectExpressionBecauseNameCollision()
    {
        RDFSelectQuery query = new RDFSelectQuery()
            .AddProjectionVariable(new RDFVariable("?V1"))
            .AddProjectionVariable(new RDFVariable("?V1"), new RDFAddExpression(new RDFVariable("?V"), new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INT))) //?V1 collision
            .AddProjectionVariable(new RDFVariable("?V2"));

        Assert.IsNotNull(query);
        Assert.IsNotNull(query.QueryMembers);
        Assert.IsEmpty(query.QueryMembers);
        Assert.IsNotNull(query.Prefixes);
        Assert.IsEmpty(query.Prefixes);
        Assert.IsNotNull(query.ProjectionVars);
        Assert.HasCount(2, query.ProjectionVars);
        Assert.IsTrue(query.IsEvaluable);
        Assert.IsFalse(query.IsOptional);
        Assert.IsFalse(query.IsSubQuery);
        Assert.IsTrue(query.ToString().Equals("SELECT ?V1 ?V2" + Environment.NewLine + "WHERE {" + Environment.NewLine + "}" + Environment.NewLine, StringComparison.Ordinal));
        Assert.IsTrue(query.QueryMemberID.Equals(RDFModelUtilities.CreateHash(query.QueryMemberStringID)));
        Assert.AreEqual(0, query.GetEvaluableQueryMembers().Count());
        Assert.AreEqual(0, query.GetPatternGroups().Count());
        Assert.AreEqual(0, query.GetSubQueries().Count());
        Assert.AreEqual(0, query.GetModifiers().Count());
        Assert.IsEmpty(query.GetPrefixes());
    }

    [TestMethod]
    public void ShouldApplySelectQueryToGraphAndHaveResults()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = query.ApplyToGraph(graph);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToGraphAndHaveResultsWithBindAndProjectExpressions()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?V"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS))
                .AddBind(new RDFBind(new RDFStrLenExpression(new RDFVariable("?V")), new RDFVariable("?VLENGTH"))))
            .AddProjectionVariable(new RDFVariable("?V"))
            .AddProjectionVariable(new RDFVariable("?VLENGTH"))
            .AddProjectionVariable(new RDFVariable("?VLENGTHISMORETHAN7"),
                new RDFComparisonExpression(RDFQueryEnums.RDFComparisonFlavors.GreaterThan, new RDFVariable("?VLENGTH"), new RDFConstantExpression(new RDFTypedLiteral("14/2", RDFModelEnums.RDFDatatypes.OWL_RATIONAL))));
        RDFSelectQueryResult result = query.ApplyToGraph(graph);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(3, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?V", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?V"].ToString().Equals("ex:flower"));
        Assert.IsTrue(result.SelectResults.Columns[1].ColumnName.Equals("?VLENGTH", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?VLENGTH"].ToString().Equals($"9^^{RDFVocabulary.XSD.INTEGER}"));
        Assert.IsTrue(result.SelectResults.Columns[2].ColumnName.Equals("?VLENGTHISMORETHAN7", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?VLENGTHISMORETHAN7"].ToString().Equals(RDFTypedLiteral.True.ToString()));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToGraphAndHaveUnboundBindAndProjectExpressionsBecauseBindOnTop()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddBind(new RDFBind(new RDFStrLenExpression(new RDFVariable("?V")), new RDFVariable("?VLENGTH")))
                .AddPattern(new RDFPattern(new RDFVariable("?V"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)))
            .AddProjectionVariable(new RDFVariable("?V"))
            .AddProjectionVariable(new RDFVariable("?VLENGTH"))
            .AddProjectionVariable(new RDFVariable("?VLENGTHISMORETHAN7"),
                new RDFComparisonExpression(RDFQueryEnums.RDFComparisonFlavors.GreaterThan, new RDFVariable("?VLENGTH"), new RDFConstantExpression(new RDFTypedLiteral("7", RDFModelEnums.RDFDatatypes.XSD_DOUBLE))));
        RDFSelectQueryResult result = query.ApplyToGraph(graph);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(3, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?V", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Columns[1].ColumnName.Equals("?VLENGTH", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Columns[2].ColumnName.Equals("?VLENGTHISMORETHAN7", StringComparison.Ordinal));
        //The BIND runs before ?V is bound: its error leaves ?VLENGTH and the expression over it unbound
        Assert.IsTrue(result.SelectResults.Rows[0]["?V"].ToString().Equals("ex:flower"));
        Assert.IsTrue(result.SelectResults.Rows[0].IsNull("?VLENGTH"));
        Assert.IsTrue(result.SelectResults.Rows[0].IsNull("?VLENGTHISMORETHAN7"));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToGraphAndHaveResultsWithValuesAfter()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:tree"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:grass"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS))
                .AddValues(new RDFValues().AddColumn(new RDFVariable("?S"), [ new RDFResource("ex:flower") ])))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = query.ApplyToGraph(graph);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToGraphAndHaveResultsWithValuesFromSubQuery()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:tree"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:grass"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
            .AddSubQuery(new RDFSelectQuery()
                .AddPatternGroup(new RDFPatternGroup()
                    .AddValues(new RDFValues().AddColumn(new RDFVariable("?S"), [new RDFResource("ex:flower")]))))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = query.ApplyToGraph(graph);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToGraphAndHaveResultsWithValuesFromMinusSubQuery()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:tree"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:grass"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        RDFPatternGroup pg1 = new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS));
        RDFSelectQuery sq1 = new RDFSelectQuery()
                .AddPatternGroup(new RDFPatternGroup()
                    .AddValues(new RDFValues().AddColumn(new RDFVariable("?S"), [new RDFResource("ex:fruit"), new RDFResource("ex:tree")]))
                    .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS).Optional()));
        RDFSelectQuery sq2 = new RDFSelectQuery()
                .AddPatternGroup(new RDFPatternGroup()
                    .AddValues(new RDFValues().AddColumn(new RDFVariable("?S"), [new RDFResource("ex:grass"), new RDFResource("ex:lemon")])));
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDFS.PREFIX))
            .AddBinaryQueryMember(pg1.Minus(sq1.Union(sq2)));
        RDFSelectQueryResult result = query.ApplyToGraph(graph);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(2, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Columns[1].ColumnName.Equals("?P", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
        Assert.IsTrue(result.SelectResults.Rows[0]["?P"].ToString().Equals($"{RDFVocabulary.RDF.TYPE}"));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToGraphAndHaveResultsWithUnprojectedValuesFromSubQuery()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:tree"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:grass"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
            .AddSubQuery(new RDFSelectQuery()
                .AddPatternGroup(new RDFPatternGroup()
                    .AddValues(new RDFValues().AddColumn(new RDFVariable("?S"), [new RDFResource("ex:flower")]))
                    .AddValues(new RDFValues().AddColumn(new RDFVariable("?X"), [new RDFResource("ex:flower")])))
                .AddProjectionVariable(new RDFVariable("?X")))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = query.ApplyToGraph(graph);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(3, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
        Assert.IsTrue(result.SelectResults.Rows[1]["?S"].ToString().Equals("ex:tree"));
        Assert.IsTrue(result.SelectResults.Rows[2]["?S"].ToString().Equals("ex:grass"));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToGraphAndHaveResultsWithMinusValuesFromSubQuery()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:tree"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:grass"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        RDFPatternGroup pg1 = new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS));
        RDFSelectQuery sq1 = new RDFSelectQuery()
                .AddPatternGroup(new RDFPatternGroup()
                    .AddValues(new RDFValues().AddColumn(new RDFVariable("?S"), [new RDFResource("ex:flower")])));
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddBinaryQueryMember(pg1.Minus(sq1))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = query.ApplyToGraph(graph);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(2, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:tree"));
        Assert.IsTrue(result.SelectResults.Rows[1]["?S"].ToString().Equals("ex:grass"));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToGraphAndHaveResultsWithValuesBefore()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:tree"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:grass"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddValues(new RDFValues().AddColumn(new RDFVariable("?S"), [new RDFResource("ex:flower")]))
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = query.ApplyToGraph(graph);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToGraphAndNotHaveResults()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.DATATYPE)))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = query.ApplyToGraph(graph);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToNullGraphAndNotHaveResults()
    {
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = query.ApplyToGraph(null);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(0, result.SelectResults.Columns.Count);
    }

    [TestMethod]
    public void ShouldApplySelectQueryOnGraphWithServicePatternGroupAndThrowExceptionAccordingToTimingAndBehavior()
    {
        const string mockedResponseXml =
            """
            <?xml version="1.0" encoding="utf-8"?>
            <sparql xmlns="http://www.w3.org/2005/sparql-results#">
              <head>
                <variable name="?S" />
              </head>
              <results>
                <result>
                  <binding name="?S">
                    <uri>ex:flower</uri>
                  </binding>
                </result>
              </results>
            </sparql>
            """;
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldApplySelectQueryOnGraphWithServicePatternGroupAndThrowExceptionAccordingToTimingAndBehavior/sparql")
                    .UsingGet()
                    .WithParam(queryParams => queryParams.ContainsKey("query")))
            .RespondWith(
                Response.Create()
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithCallback(_ => new WireMock.ResponseMessage
                    {
                        BodyData = new BodyData
                        {
                            BodyAsString = mockedResponseXml,
                            Encoding = Encoding.UTF8,
                            DetectedBodyType = BodyType.String
                        }
                    })
                    .WithStatusCode(HttpStatusCode.OK)
                    .WithDelay(200));

        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplySelectQueryOnGraphWithServicePatternGroupAndThrowExceptionAccordingToTimingAndBehavior/sparql"));
        RDFPatternGroup pg1 = new RDFPatternGroup()
                .AddBind(new RDFBind(new RDFConstantExpression(new RDFResource("ex:topolino")), new RDFVariable("?X")));
        RDFPatternGroup pg2 = new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?Y"), new RDFResource("ex:dogOf"), new RDFVariable("?X")));
        RDFService svc = new RDFService(endpoint, pg2, new RDFSPARQLEndpointQueryOptions(100, RDFQueryEnums.RDFSPARQLEndpointQueryErrorBehaviors.ThrowException));
        RDFSelectQuery query = new RDFSelectQuery()
            .AddBinaryQueryMember(pg1.Union(svc));

        try
        {
            _ = query.ApplyToGraph(new RDFGraph());
        }
        catch (RDFQueryException qex)
        {
            Assert.IsTrue(string.Equals(qex.Message, "SELECT query on SPARQL endpoint failed because: The operation has timed out.", StringComparison.Ordinal));
        }
    }

    [TestMethod]
    public void ShouldApplySelectQueryOnGraphWithServicePatternGroupAndThrowExceptionAccordingToTimingAndBehaviorViaPost()
    {
        const string mockedResponseXml =
            """
            <?xml version="1.0" encoding="utf-8"?>
            <sparql xmlns="http://www.w3.org/2005/sparql-results#">
              <head>
                <variable name="?S" />
              </head>
              <results>
                <result>
                  <binding name="?S">
                    <uri>ex:flower</uri>
                  </binding>
                </result>
              </results>
            </sparql>
            """;
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldApplySelectQueryOnGraphWithServicePatternGroupAndThrowExceptionAccordingToTimingAndBehaviorViaPost/sparql")
                    .UsingPost())
            .RespondWith(
                Response.Create()
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithCallback(_ => new WireMock.ResponseMessage
                    {
                        BodyData = new BodyData
                        {
                            BodyAsString = mockedResponseXml,
                            Encoding = Encoding.UTF8,
                            DetectedBodyType = BodyType.String
                        }
                    })
                    .WithStatusCode(HttpStatusCode.OK)
                    .WithDelay(200));

        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplySelectQueryOnGraphWithServicePatternGroupAndThrowExceptionAccordingToTimingAndBehaviorViaPost/sparql"));
        RDFPatternGroup pg1 = new RDFPatternGroup()
                .AddBind(new RDFBind(new RDFConstantExpression(new RDFResource("ex:topolino")), new RDFVariable("?X")));
        RDFPatternGroup pg2 = new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?Y"), new RDFResource("ex:dogOf"), new RDFVariable("?X")));
        RDFService svc = new RDFService(endpoint, pg2, new RDFSPARQLEndpointQueryOptions(100,
                    RDFQueryEnums.RDFSPARQLEndpointQueryErrorBehaviors.ThrowException, RDFQueryEnums.RDFSPARQLEndpointQueryMethods.Post));
        RDFSelectQuery query = new RDFSelectQuery()
            .AddBinaryQueryMember(pg1.Union(svc));

        try
        {
            _ = query.ApplyToGraph(new RDFGraph());
        }
        catch (RDFQueryException qex)
        {
            Assert.IsTrue(string.Equals(qex.Message, "SELECT query on SPARQL endpoint failed because: The operation has timed out.", StringComparison.Ordinal));
        }
    }

    [TestMethod]
    public void ShouldApplySelectQueryOnGraphWithServicePatternGroupAndGiveEmptyResultAccordingToTimingAndBehavior()
    {
        const string mockedResponseXml =
            """
            <?xml version="1.0" encoding="utf-8"?>
            <sparql xmlns="http://www.w3.org/2005/sparql-results#">
              <head>
                <variable name="?S" />
              </head>
              <results>
                <result>
                  <binding name="?S">
                    <uri>ex:flower</uri>
                  </binding>
                </result>
              </results>
            </sparql>
            """;
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldApplySelectQueryOnGraphWithServicePatternGroupAndGiveEmptyResultAccordingToTimingAndBehavior/sparql")
                    .UsingGet()
                    .WithParam(queryParams => queryParams.ContainsKey("query")))
            .RespondWith(
                Response.Create()
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithCallback(_ => new WireMock.ResponseMessage
                    {
                        BodyData = new BodyData
                        {
                            BodyAsString = mockedResponseXml,
                            Encoding = Encoding.UTF8,
                            DetectedBodyType = BodyType.String
                        }
                    })
                    .WithStatusCode(HttpStatusCode.OK)
                    .WithDelay(200));

        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplySelectQueryOnGraphWithServicePatternGroupAndGiveEmptyResultAccordingToTimingAndBehavior/sparql"));
        RDFPatternGroup pg1 = new RDFPatternGroup()
                .AddBind(new RDFBind(new RDFConstantExpression(new RDFResource("ex:topolino")), new RDFVariable("?X")));
        RDFPatternGroup pg2 = new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?Y"), new RDFResource("ex:dogOf"), new RDFVariable("?X")));
        RDFService svc = new RDFService(endpoint, pg2, new RDFSPARQLEndpointQueryOptions(100, RDFQueryEnums.RDFSPARQLEndpointQueryErrorBehaviors.GiveEmptyResult));
        RDFSelectQuery query = new RDFSelectQuery()
            .AddBinaryQueryMember(pg1.Union(svc));
        RDFSelectQueryResult result = query.ApplyToGraph(new RDFGraph());

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?X", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?X"].ToString().Equals("ex:topolino"));
    }

    [TestMethod]
    public void ShouldApplySelectQueryOnGraphWithServicePatternGroupAndGiveEmptyResultAccordingToTimingAndBehaviorViaPost()
    {
        const string mockedResponseXml =
            """
            <?xml version="1.0" encoding="utf-8"?>
            <sparql xmlns="http://www.w3.org/2005/sparql-results#">
              <head>
                <variable name="?S" />
              </head>
              <results>
                <result>
                  <binding name="?S">
                    <uri>ex:flower</uri>
                  </binding>
                </result>
              </results>
            </sparql>
            """;
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldApplySelectQueryOnGraphWithServicePatternGroupAndGiveEmptyResultAccordingToTimingAndBehaviorViaPost/sparql")
                    .UsingPost())
            .RespondWith(
                Response.Create()
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithCallback(_ => new WireMock.ResponseMessage
                    {
                        BodyData = new BodyData
                        {
                            BodyAsString = mockedResponseXml,
                            Encoding = Encoding.UTF8,
                            DetectedBodyType = BodyType.String
                        }
                    })
                    .WithStatusCode(HttpStatusCode.OK)
                    .WithDelay(200));

        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplySelectQueryOnGraphWithServicePatternGroupAndGiveEmptyResultAccordingToTimingAndBehaviorViaPost/sparql"));
        RDFPatternGroup pg1 = new RDFPatternGroup()
                .AddBind(new RDFBind(new RDFConstantExpression(new RDFResource("ex:topolino")), new RDFVariable("?X")));
        RDFPatternGroup pg2 = new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?Y"), new RDFResource("ex:dogOf"), new RDFVariable("?X")));
        RDFService svc = new RDFService(endpoint, pg2, new RDFSPARQLEndpointQueryOptions(100,
                    RDFQueryEnums.RDFSPARQLEndpointQueryErrorBehaviors.GiveEmptyResult, RDFQueryEnums.RDFSPARQLEndpointQueryMethods.Post));
        RDFSelectQuery query = new RDFSelectQuery()
            .AddBinaryQueryMember(pg1.Union(svc));
        RDFSelectQueryResult result = query.ApplyToGraph(new RDFGraph());

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?X", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?X"].ToString().Equals("ex:topolino"));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToStoreAndHaveResults()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext(), new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?C"), new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
            .AddProjectionVariable(new RDFVariable("?C"))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = query.ApplyToStore(store);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(2, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?C", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Columns[1].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?C"].ToString().Equals(RDFNamespaceRegister.DefaultNamespace.ToString()));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToStoreAndNotHaveResults()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext(), new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFContext("ex:ctx"), new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = query.ApplyToStore(store);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToNullStoreAndNotHaveResults()
    {
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = query.ApplyToStore(null);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(0, result.SelectResults.Columns.Count);
    }

    [TestMethod]
    public void ShouldApplySelectQueryToFederationAndHaveResults()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        RDFFederation federation = new RDFFederation().AddGraph(graph);
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = query.ApplyToFederation(federation);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToFederationAndNotHaveResults()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        RDFFederation federation = new RDFFederation().AddGraph(graph);
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.DATATYPE)))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = query.ApplyToFederation(federation);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToNullFederationAndNotHaveResults()
    {
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = query.ApplyToFederation(null);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(0, result.SelectResults.Columns.Count);
    }

    [TestMethod]
    public void ShouldApplySelectQueryToSPARQLEndpointAndHaveResults()
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAndHaveResults/sparql")
                    .UsingGet()
                    .WithParam(queryParams => queryParams.ContainsKey("query")))
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="?S" />
                          </head>
                          <results>
                            <result>
                              <binding name="?S">
                                <uri>ex:flower</uri>
                              </binding>
                            </result>
                          </results>
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithStatusCode(HttpStatusCode.OK));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAndHaveResults/sparql"));
        RDFSelectQueryResult result = query.ApplyToSPARQLEndpoint(endpoint);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToSPARQLEndpointAndHaveResultsViaPost()
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAndHaveResultsViaPost/sparql")
                    .UsingPost())
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="?S" />
                          </head>
                          <results>
                            <result>
                              <binding name="?S">
                                <uri>ex:flower</uri>
                              </binding>
                            </result>
                          </results>
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithStatusCode(HttpStatusCode.OK));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAndHaveResultsViaPost/sparql"));
        RDFSelectQueryResult result = query.ApplyToSPARQLEndpoint(endpoint, new RDFSPARQLEndpointQueryOptions {
            QueryMethod = RDFQueryEnums.RDFSPARQLEndpointQueryMethods.Post });

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
    }

    [TestMethod]
    public void ShouldApplyRawSelectQueryToSPARQLEndpoint()
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldApplyRawSelectQueryToSPARQLEndpoint/sparql")
                    .UsingGet()
                    .WithParam(queryParams => queryParams.ContainsKey("query")))
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="?S" />
                          </head>
                          <results>
                            <result>
                              <binding name="?S">
                                <uri>ex:flower</uri>
                              </binding>
                            </result>
                          </results>
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithStatusCode(HttpStatusCode.OK));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplyRawSelectQueryToSPARQLEndpoint/sparql"));
        RDFSelectQueryResult result = RDFSelectQuery.ApplyRawToSPARQLEndpoint(query.ToString(), endpoint);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
    }

    [TestMethod]
    public void ShouldApplyRawSelectQueryToSPARQLEndpointViaPost()
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldApplyRawSelectQueryToSPARQLEndpointViaPost/sparql")
                    .UsingPost())
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="?S" />
                          </head>
                          <results>
                            <result>
                              <binding name="?S">
                                <uri>ex:flower</uri>
                              </binding>
                            </result>
                          </results>
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithStatusCode(HttpStatusCode.OK));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplyRawSelectQueryToSPARQLEndpointViaPost/sparql"));
        RDFSelectQueryResult result = RDFSelectQuery.ApplyRawToSPARQLEndpoint(query.ToString(), endpoint, new RDFSPARQLEndpointQueryOptions {
            QueryMethod = RDFQueryEnums.RDFSPARQLEndpointQueryMethods.Post });

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToSPARQLEndpointAndHaveResultsWithBasicAuthorizationHeader()
    {
        string authHeaderValue = Convert.ToBase64String(Encoding.GetEncoding("ISO-8859-1").GetBytes("user:pwd"));

        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAndHaveResultsWithBasicAuthorizationHeader/sparql")
                    .WithHeader("Authorization", $"Basic {authHeaderValue}")
                    .UsingGet()
                    .WithParam(queryParams => queryParams.ContainsKey("query")))
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="?S" />
                          </head>
                          <results>
                            <result>
                              <binding name="?S">
                                <uri>ex:flower</uri>
                              </binding>
                            </result>
                          </results>
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithStatusCode(HttpStatusCode.OK));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAndHaveResultsWithBasicAuthorizationHeader/sparql"));
        endpoint.SetBasicAuthorizationHeader(authHeaderValue);

        RDFSelectQueryResult result = query.ApplyToSPARQLEndpoint(endpoint);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToSPARQLEndpointAndHaveResultsWithBasicAuthorizationHeaderViaPost()
    {
        string authHeaderValue = Convert.ToBase64String(Encoding.GetEncoding("ISO-8859-1").GetBytes("user:pwd"));

        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAndHaveResultsWithBasicAuthorizationHeaderViaPost/sparql")
                    .WithHeader("Authorization", $"Basic {authHeaderValue}")
                    .UsingPost())
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="?S" />
                          </head>
                          <results>
                            <result>
                              <binding name="?S">
                                <uri>ex:flower</uri>
                              </binding>
                            </result>
                          </results>
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithStatusCode(HttpStatusCode.OK));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAndHaveResultsWithBasicAuthorizationHeaderViaPost/sparql"));
        endpoint.SetBasicAuthorizationHeader(authHeaderValue);

        RDFSelectQueryResult result = query.ApplyToSPARQLEndpoint(endpoint, new RDFSPARQLEndpointQueryOptions {
            QueryMethod = RDFQueryEnums.RDFSPARQLEndpointQueryMethods.Post });

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
    }

    [TestMethod]
    [TestProperty("Warning", "This is a physical test! It tries to contact https://dbpedia.org/sparql service, which may be unavailable! We are not going to mock tests like this.")]
    public void ShouldApplySelectQueryToRealSPARQLEndpointAndHaveResults()
    {
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), new RDFVariable("?O"))))
            .AddModifier(new RDFLimitModifier(2));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri("https://dbpedia.org/sparql"));

        RDFSelectQueryResult result = query.ApplyToSPARQLEndpoint(endpoint, new RDFSPARQLEndpointQueryOptions {
            QueryMethod = RDFQueryEnums.RDFSPARQLEndpointQueryMethods.Get,
            TimeoutMilliseconds = 30000 });

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(2, result.SelectResultsCount);
        Assert.AreEqual(3, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Columns[1].ColumnName.Equals("?P", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Columns[2].ColumnName.Equals("?O", StringComparison.Ordinal));
    }

    [TestMethod]
    [TestProperty("Warning", "This is a physical test! It tries to contact https://dbpedia.org/sparql service, which may be unavailable! We are not going to mock tests like this.")]
    public void ShouldApplySelectQueryToRealSPARQLEndpointAndHaveResultsViaPost()
    {
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), new RDFVariable("?O"))))
            .AddModifier(new RDFLimitModifier(2));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri("https://dbpedia.org/sparql"));

        RDFSelectQueryResult result = query.ApplyToSPARQLEndpoint(endpoint, new RDFSPARQLEndpointQueryOptions {
            QueryMethod = RDFQueryEnums.RDFSPARQLEndpointQueryMethods.Get,
            TimeoutMilliseconds = 30000 });

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(2, result.SelectResultsCount);
        Assert.AreEqual(3, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Columns[1].ColumnName.Equals("?P", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Columns[2].ColumnName.Equals("?O", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToSPARQLEndpointAndHaveResultsWithBearerAuthorizationHeader()
    {
        const string authHeaderValue = "vF9dft4qmT";

        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAndHaveResultsWithBearerAuthorizationHeader/sparql")
                    .WithHeader("Authorization", $"Bearer {authHeaderValue}")
                    .UsingGet()
                    .WithParam(queryParams => queryParams.ContainsKey("query")))
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="?S" />
                          </head>
                          <results>
                            <result>
                              <binding name="?S">
                                <uri>ex:flower</uri>
                              </binding>
                            </result>
                          </results>
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithStatusCode(HttpStatusCode.OK));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAndHaveResultsWithBearerAuthorizationHeader/sparql"));
        endpoint.SetBearerAuthorizationHeader(authHeaderValue);

        RDFSelectQueryResult result = query.ApplyToSPARQLEndpoint(endpoint);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToSPARQLEndpointAndHaveResultsWithBearerAuthorizationHeaderViaPost()
    {
        const string authHeaderValue = "vF9dft4qmT";

        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAndHaveResultsWithBearerAuthorizationHeaderViaPost/sparql")
                    .WithHeader("Authorization", $"Bearer {authHeaderValue}")
                    .UsingPost())
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="?S" />
                          </head>
                          <results>
                            <result>
                              <binding name="?S">
                                <uri>ex:flower</uri>
                              </binding>
                            </result>
                          </results>
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithStatusCode(HttpStatusCode.OK));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAndHaveResultsWithBearerAuthorizationHeaderViaPost/sparql"));
        endpoint.SetBearerAuthorizationHeader(authHeaderValue);

        RDFSelectQueryResult result = query.ApplyToSPARQLEndpoint(endpoint, new RDFSPARQLEndpointQueryOptions {
            QueryMethod = RDFQueryEnums.RDFSPARQLEndpointQueryMethods.Post });

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToSPARQLEndpointAndHaveResultsAdjustingVariableNames()
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAndHaveResultsAdjustingVariableNames/sparql")
                    .UsingGet()
                    .WithParam(queryParams => queryParams.ContainsKey("query")))
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="S" />
                          </head>
                          <results>
                            <result>
                              <binding name="S">
                                <uri>ex:flower</uri>
                              </binding>
                            </result>
                          </results>
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithStatusCode(HttpStatusCode.OK));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAndHaveResultsAdjustingVariableNames/sparql"));
        RDFSelectQueryResult result = query.ApplyToSPARQLEndpoint(endpoint, null);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToSPARQLEndpointAndHaveResultsAdjustingVariableNamesViaPost()
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAndHaveResultsAdjustingVariableNamesViaPost/sparql")
                    .UsingPost())
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="S" />
                          </head>
                          <results>
                            <result>
                              <binding name="S">
                                <uri>ex:flower</uri>
                              </binding>
                            </result>
                          </results>
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithStatusCode(HttpStatusCode.OK));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAndHaveResultsAdjustingVariableNamesViaPost/sparql"));
        RDFSelectQueryResult result = query.ApplyToSPARQLEndpoint(endpoint, new RDFSPARQLEndpointQueryOptions {
            QueryMethod = RDFQueryEnums.RDFSPARQLEndpointQueryMethods.Post });

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToSPARQLEndpointAndNotHaveResults()
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAndNotHaveResults/sparql")
                    .UsingGet()
                    .WithParam(queryParams => queryParams.ContainsKey("query")))
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="?S" />
                          </head>
                          <results />
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithStatusCode(HttpStatusCode.OK));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAndNotHaveResults/sparql"));
        RDFSelectQueryResult result = query.ApplyToSPARQLEndpoint(endpoint);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToSPARQLEndpointAndNotHaveResultsViaPost()
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAndNotHaveResultsViaPost/sparql")
                    .UsingPost())
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="?S" />
                          </head>
                          <results />
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithStatusCode(HttpStatusCode.OK));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAndNotHaveResultsViaPost/sparql"));
        RDFSelectQueryResult result = query.ApplyToSPARQLEndpoint(endpoint, new RDFSPARQLEndpointQueryOptions {
            QueryMethod = RDFQueryEnums.RDFSPARQLEndpointQueryMethods.Post });

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldApplySelectQueryToNullSPARQLEndpointAndNotHaveResults()
    {
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSelectQueryResult result = query.ApplyToSPARQLEndpoint(null);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(0, result.SelectResults.Columns.Count);
    }

    [TestMethod]
    public void ShouldThrowExceptionWhenApplyingSelectQueryToSPARQLEndpointAccordingToTimingAndBehavior()
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldThrowExceptionWhenApplyingSelectQueryToSPARQLEndpointAccordingToTimingAndBehavior/sparql")
                    .UsingGet()
                    .WithParam(queryParams => queryParams.ContainsKey("query")))
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="?S" />
                          </head>
                          <results>
                            <result>
                              <binding name="?S">
                                <uri>ex:flower</uri>
                              </binding>
                            </result>
                          </results>
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithStatusCode(HttpStatusCode.OK)
                    .WithDelay(200));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldThrowExceptionWhenApplyingSelectQueryToSPARQLEndpointAccordingToTimingAndBehavior/sparql"));

        Assert.ThrowsExactly<RDFQueryException>(() => query.ApplyToSPARQLEndpoint(endpoint, new RDFSPARQLEndpointQueryOptions(100, RDFQueryEnums.RDFSPARQLEndpointQueryErrorBehaviors.ThrowException)));
    }

    [TestMethod]
    public void ShouldThrowExceptionWhenApplyingSelectQueryToSPARQLEndpointAccordingToTimingAndBehaviorViaPost()
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldThrowExceptionWhenApplyingSelectQueryToSPARQLEndpointAccordingToTimingAndBehaviorViaPost/sparql")
                    .UsingPost())
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="?S" />
                          </head>
                          <results>
                            <result>
                              <binding name="?S">
                                <uri>ex:flower</uri>
                              </binding>
                            </result>
                          </results>
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithStatusCode(HttpStatusCode.OK)
                    .WithDelay(200));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldThrowExceptionWhenApplyingSelectQueryToSPARQLEndpointAccordingToTimingAndBehaviorViaPost/sparql"));

        Assert.ThrowsExactly<RDFQueryException>(() => query.ApplyToSPARQLEndpoint(endpoint, new RDFSPARQLEndpointQueryOptions(100,
            RDFQueryEnums.RDFSPARQLEndpointQueryErrorBehaviors.ThrowException, RDFQueryEnums.RDFSPARQLEndpointQueryMethods.Post)));
    }

    [TestMethod]
    public void ShouldGiveEmptyResultWhenApplyingSelectQueryToSPARQLEndpointAccordingToTimingAndBehavior()
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldGiveEmptyResultWhenApplyingSelectQueryToSPARQLEndpointAccordingToTimingAndBehavior/sparql")
                    .UsingGet()
                    .WithParam(queryParams => queryParams.ContainsKey("query")))
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="?S" />
                          </head>
                          <results>
                            <result>
                              <binding name="?S">
                                <uri>ex:flower</uri>
                              </binding>
                            </result>
                          </results>
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithStatusCode(HttpStatusCode.OK)
                    .WithDelay(200));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldGiveEmptyResultWhenApplyingSelectQueryToSPARQLEndpointAccordingToTimingAndBehavior/sparql"));

        RDFSelectQueryResult result = query.ApplyToSPARQLEndpoint(endpoint, new RDFSPARQLEndpointQueryOptions(100, RDFQueryEnums.RDFSPARQLEndpointQueryErrorBehaviors.GiveEmptyResult));

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(0, result.SelectResults.Columns.Count);
    }

    [TestMethod]
    public void ShouldGiveEmptyResultWhenApplyingSelectQueryToSPARQLEndpointAccordingToTimingAndBehaviorViaPost()
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldGiveEmptyResultWhenApplyingSelectQueryToSPARQLEndpointAccordingToTimingAndBehaviorViaPost/sparql")
                    .UsingPost())
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="?S" />
                          </head>
                          <results>
                            <result>
                              <binding name="?S">
                                <uri>ex:flower</uri>
                              </binding>
                            </result>
                          </results>
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithStatusCode(HttpStatusCode.OK)
                    .WithDelay(200));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldGiveEmptyResultWhenApplyingSelectQueryToSPARQLEndpointAccordingToTimingAndBehaviorViaPost/sparql"));

        RDFSelectQueryResult result = query.ApplyToSPARQLEndpoint(endpoint, new RDFSPARQLEndpointQueryOptions(100,
            RDFQueryEnums.RDFSPARQLEndpointQueryErrorBehaviors.GiveEmptyResult, RDFQueryEnums.RDFSPARQLEndpointQueryMethods.Post));

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(0, result.SelectResults.Columns.Count);
    }

    [TestMethod]
    public void ShouldThrowExceptionWhenApplyingSelectQueryToSPARQLEndpointAccordingToBehavior()
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldThrowExceptionWhenApplyingSelectQueryToSPARQLEndpointAccordingToBehavior/sparql")
                    .UsingGet()
                    .WithParam(queryParams => queryParams.ContainsKey("query")))
            .RespondWith(
                Response.Create()
                    .WithBody("Internal Server Error")
                    .WithStatusCode(HttpStatusCode.InternalServerError)
                    .WithFault(FaultType.NONE));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldThrowExceptionWhenApplyingSelectQueryToSPARQLEndpointAccordingToBehavior/sparql"));

        Assert.ThrowsExactly<RDFQueryException>(() => query.ApplyToSPARQLEndpoint(endpoint, new RDFSPARQLEndpointQueryOptions(750, RDFQueryEnums.RDFSPARQLEndpointQueryErrorBehaviors.ThrowException)));
    }

    [TestMethod]
    public void ShouldThrowExceptionWhenApplyingSelectQueryToSPARQLEndpointAccordingToBehaviorViaPost()
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldThrowExceptionWhenApplyingSelectQueryToSPARQLEndpointAccordingToBehaviorViaPost/sparql")
                    .UsingPost())
            .RespondWith(
                Response.Create()
                    .WithBody("Internal Server Error")
                    .WithStatusCode(HttpStatusCode.InternalServerError)
                    .WithFault(FaultType.NONE));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldThrowExceptionWhenApplyingSelectQueryToSPARQLEndpointAccordingToBehaviorViaPost/sparql"));

        Assert.ThrowsExactly<RDFQueryException>(() => query.ApplyToSPARQLEndpoint(endpoint, new RDFSPARQLEndpointQueryOptions(750,
            RDFQueryEnums.RDFSPARQLEndpointQueryErrorBehaviors.ThrowException, RDFQueryEnums.RDFSPARQLEndpointQueryMethods.Post)));
    }

    [TestMethod]
    public void ShouldGiveEmptyResultWhenApplyingSelectQueryToSPARQLEndpointAccordingToBehavior()
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldGiveEmptyResultWhenApplyingSelectQueryToSPARQLEndpointAccordingToBehavior/sparql")
                    .UsingGet()
                    .WithParam(queryParams => queryParams.ContainsKey("query")))
            .RespondWith(
                Response.Create()
                    .WithBody("Internal Server Error")
                    .WithStatusCode(HttpStatusCode.InternalServerError)
                    .WithFault(FaultType.NONE));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldGiveEmptyResultWhenApplyingSelectQueryToSPARQLEndpointAccordingToBehavior/sparql"));

        RDFSelectQueryResult result = query.ApplyToSPARQLEndpoint(endpoint, new RDFSPARQLEndpointQueryOptions(1000, RDFQueryEnums.RDFSPARQLEndpointQueryErrorBehaviors.GiveEmptyResult));

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(0, result.SelectResults.Columns.Count);
    }

    [TestMethod]
    public void ShouldGiveEmptyResultWhenApplyingSelectQueryToSPARQLEndpointAccordingToBehaviorViaPost()
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldGiveEmptyResultWhenApplyingSelectQueryToSPARQLEndpointAccordingToBehaviorViaPost/sparql")
                    .UsingPost())
            .RespondWith(
                Response.Create()
                    .WithBody("Internal Server Error")
                    .WithStatusCode(HttpStatusCode.InternalServerError)
                    .WithFault(FaultType.NONE));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldGiveEmptyResultWhenApplyingSelectQueryToSPARQLEndpointAccordingToBehaviorViaPost/sparql"));

        RDFSelectQueryResult result = query.ApplyToSPARQLEndpoint(endpoint, new RDFSPARQLEndpointQueryOptions(1000,
            RDFQueryEnums.RDFSPARQLEndpointQueryErrorBehaviors.GiveEmptyResult, RDFQueryEnums.RDFSPARQLEndpointQueryMethods.Post));

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(0, result.SelectResults.Columns.Count);
    }

    [TestMethod]
    [DataRow("Graph")]
    [DataRow("Store")]
    [DataRow("Federation")]
    [DataRow("SPARQLEndpoint")]
    public void ShouldApplySelectQueryToDataSourceAndHaveResults(string dsType)
    {
        switch (dsType)
        {
            case "Graph":
            {
                RDFGraph graph = new RDFGraph();
                graph.AddTriple(new RDFTriple(new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
                RDFSelectQuery query = new RDFSelectQuery()
                    .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
                    .AddPatternGroup(new RDFPatternGroup()
                        .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
                    .AddProjectionVariable(new RDFVariable("?S"));
                RDFSelectQueryResult result = query.ApplyToDataSource(graph);

                Assert.IsNotNull(result);
                Assert.IsNotNull(result.SelectResults);
                Assert.AreEqual(1, result.SelectResultsCount);
                Assert.AreEqual(1, result.SelectResults.Columns.Count);
                Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
                Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
                break;
            }
            case "Store":
            {
                RDFMemoryStore store = new RDFMemoryStore();
                store.AddQuadruple(new RDFQuadruple(new RDFContext(), new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
                RDFSelectQuery query = new RDFSelectQuery()
                    .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
                    .AddPatternGroup(new RDFPatternGroup()
                        .AddPattern(new RDFPattern(new RDFVariable("?C"), new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
                    .AddProjectionVariable(new RDFVariable("?C"))
                    .AddProjectionVariable(new RDFVariable("?S"));
                RDFSelectQueryResult result = query.ApplyToDataSource(store);

                Assert.IsNotNull(result);
                Assert.IsNotNull(result.SelectResults);
                Assert.AreEqual(1, result.SelectResultsCount);
                Assert.AreEqual(2, result.SelectResults.Columns.Count);
                Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?C", StringComparison.Ordinal));
                Assert.IsTrue(result.SelectResults.Columns[1].ColumnName.Equals("?S", StringComparison.Ordinal));
                Assert.IsTrue(result.SelectResults.Rows[0]["?C"].ToString().Equals(RDFNamespaceRegister.DefaultNamespace.ToString()));
                Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
                break;
            }
            case "Federation":
            {
                RDFGraph graph = new RDFGraph();
                graph.AddTriple(new RDFTriple(new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
                RDFFederation federation = new RDFFederation().AddGraph(graph);
                RDFSelectQuery query = new RDFSelectQuery()
                    .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
                    .AddPatternGroup(new RDFPatternGroup()
                        .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
                    .AddProjectionVariable(new RDFVariable("?S"));
                RDFSelectQueryResult result = query.ApplyToDataSource(federation);

                Assert.IsNotNull(result);
                Assert.IsNotNull(result.SelectResults);
                Assert.AreEqual(1, result.SelectResultsCount);
                Assert.AreEqual(1, result.SelectResults.Columns.Count);
                Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
                Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
                break;
            }
            case "SPARQLEndpoint":
            {
                server
                    .Given(
                        Request.Create()
                            .WithPath("/RDFSelectQueryTest/ShouldApplySelectQueryToDataSourceAndHaveResults/sparql")
                            .UsingGet()
                            .WithParam(queryParams => queryParams.ContainsKey("query")))
                    .RespondWith(
                        Response.Create()
                            .WithBody(
                                """
                                <?xml version="1.0" encoding="utf-8"?>
                                <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                                  <head>
                                    <variable name="?S" />
                                  </head>
                                  <results>
                                    <result>
                                      <binding name="?S">
                                        <uri>ex:flower</uri>
                                      </binding>
                                    </result>
                                  </results>
                                </sparql>
                                """, encoding: Encoding.UTF8)
                            .WithHeader("Content-Type", "application/sparql-results+xml")
                            .WithStatusCode(HttpStatusCode.OK));

                RDFSelectQuery query = new RDFSelectQuery()
                    .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
                    .AddPatternGroup(new RDFPatternGroup()
                        .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
                RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplySelectQueryToDataSourceAndHaveResults/sparql"));
                RDFSelectQueryResult result = query.ApplyToDataSource(endpoint);

                Assert.IsNotNull(result);
                Assert.IsNotNull(result.SelectResults);
                Assert.AreEqual(1, result.SelectResultsCount);
                Assert.AreEqual(1, result.SelectResults.Columns.Count);
                Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
                Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
                break;
            }
        }
    }

    [TestMethod]
    public void ShouldApplySelectQueryToNullDataSourceAndNotHaveResults()
    {
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSelectQueryResult result = query.ApplyToDataSource(null);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(0, result.SelectResults.Columns.Count);
    }

    //ASYNC

    [TestMethod]
    public async Task ShouldApplySelectQueryToGraphAsyncAndHaveResults()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = await query.ApplyToGraphAsync(graph);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
    }

    [TestMethod]
    public async Task ShouldApplySelectQueryToGraphAsyncAndNotHaveResults()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.DATATYPE)))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = await query.ApplyToGraphAsync(graph);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldApplySelectQueryToNullGraphAsyncAndNotHaveResults()
    {
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = await query.ApplyToGraphAsync(null);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(0, result.SelectResults.Columns.Count);
    }

    [TestMethod]
    public async Task ShouldApplySelectQueryToStoreAsyncAndHaveResults()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext(), new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?C"), new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
            .AddProjectionVariable(new RDFVariable("?C"))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = await query.ApplyToStoreAsync(store);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(2, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?C", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Columns[1].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?C"].ToString().Equals(RDFNamespaceRegister.DefaultNamespace.ToString()));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
    }

    [TestMethod]
    public async Task ShouldApplySelectQueryToStoreAsyncAndNotHaveResults()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext(), new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFContext("ex:ctx"), new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = await query.ApplyToStoreAsync(store);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldApplySelectQueryToNullStoreAsyncAndNotHaveResults()
    {
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = await query.ApplyToStoreAsync(null);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(0, result.SelectResults.Columns.Count);
    }

    [TestMethod]
    public async Task ShouldApplySelectQueryToFederationAsyncAndHaveResults()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        RDFFederation federation = new RDFFederation().AddGraph(graph);
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = await query.ApplyToFederationAsync(federation);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
    }

    [TestMethod]
    public async Task ShouldApplySelectQueryToFederationAsyncAndNotHaveResults()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        RDFFederation federation = new RDFFederation().AddGraph(graph);
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.DATATYPE)))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = await query.ApplyToFederationAsync(federation);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldApplySelectQueryToNullFederationAsyncAndNotHaveResults()
    {
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
            .AddProjectionVariable(new RDFVariable("?S"));
        RDFSelectQueryResult result = await query.ApplyToFederationAsync(null);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(0, result.SelectResults.Columns.Count);
    }

    [TestMethod]
    public async Task ShouldApplySelectQueryToSPARQLEndpointAsyncAndHaveResults()
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAsyncAndHaveResults/sparql")
                    .UsingGet()
                    .WithParam(queryParams => queryParams.ContainsKey("query")))
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="?S" />
                          </head>
                          <results>
                            <result>
                              <binding name="?S">
                                <uri>ex:flower</uri>
                              </binding>
                            </result>
                          </results>
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithStatusCode(HttpStatusCode.OK));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAsyncAndHaveResults/sparql"));
        RDFSelectQueryResult result = await query.ApplyToSPARQLEndpointAsync(endpoint);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
    }

    [TestMethod]
    public async Task ShouldApplySelectQueryToSPARQLEndpointAsyncAndHaveResultsWithBnodeLabel()
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAsyncAndHaveResultsWithBnodeLabel/sparql")
                    .UsingGet()
                    .WithParam(queryParams => queryParams.ContainsKey("query")))
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="?S" />
                          </head>
                          <results>
                            <result>
                              <binding name="?S">
                                <bnode>b0</bnode>
                              </binding>
                            </result>
                            <result>
                              <binding name="?S">
                                <uri>http://example.org/a</uri>
                              </binding>
                            </result>
                          </results>
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithStatusCode(HttpStatusCode.OK));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAsyncAndHaveResultsWithBnodeLabel/sparql"));
        RDFSelectQueryResult result = await query.ApplyToSPARQLEndpointAsync(endpoint);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(2, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("bnode:b0"));
        Assert.IsTrue(result.SelectResults.Rows[1]["?S"].ToString().Equals("http://example.org/a"));
    }

    [TestMethod]
    public async Task ShouldApplySelectQueryToSPARQLEndpointAsyncAndNotHaveResults()
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAsyncAndNotHaveResults/sparql")
                    .UsingGet()
                    .WithParam(queryParams => queryParams.ContainsKey("query")))
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="?S" />
                          </head>
                          <results />
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithStatusCode(HttpStatusCode.OK));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointAsyncAndNotHaveResults/sparql"));
        RDFSelectQueryResult result = await query.ApplyToSPARQLEndpointAsync(endpoint);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldApplyRawSelectQueryToSPARQLEndpointAsync()
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldApplyRawSelectQueryToSPARQLEndpointAsync/sparql")
                    .UsingGet()
                    .WithParam(queryParams => queryParams.ContainsKey("query")))
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="?S" />
                          </head>
                          <results>
                            <result>
                              <binding name="?S">
                                <uri>ex:flower</uri>
                              </binding>
                            </result>
                          </results>
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithStatusCode(HttpStatusCode.OK));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplyRawSelectQueryToSPARQLEndpointAsync/sparql"));
        RDFSelectQueryResult result = await RDFSelectQuery.ApplyRawToSPARQLEndpointAsync(query.ToString(), endpoint);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(1, result.SelectResults.Columns.Count);
        Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
        Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
    }

    [TestMethod]
    public async Task ShouldApplySelectQueryToNullSPARQLEndpointAsyncAndNotHaveResults()
    {
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
        RDFSelectQueryResult result = await query.ApplyToSPARQLEndpointAsync(null);

        Assert.IsNotNull(result);
        Assert.IsNotNull(result.SelectResults);
        Assert.AreEqual(0, result.SelectResultsCount);
        Assert.AreEqual(0, result.SelectResults.Columns.Count);
    }

    [TestMethod]
    [DataRow("Graph")]
    [DataRow("Store")]
    [DataRow("Federation")]
    [DataRow("SPARQLEndpoint")]
    public async Task ShouldApplySelectQueryToDataSourceAsyncAndHaveResults(string dsType)
    {
        switch (dsType)
        {
            case "Graph":
            {
                RDFGraph graph = new RDFGraph();
                graph.AddTriple(new RDFTriple(new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
                RDFSelectQuery query = new RDFSelectQuery()
                    .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
                    .AddPatternGroup(new RDFPatternGroup()
                        .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
                    .AddProjectionVariable(new RDFVariable("?S"));
                RDFSelectQueryResult result = await query.ApplyToDataSourceAsync(graph);

                Assert.IsNotNull(result);
                Assert.IsNotNull(result.SelectResults);
                Assert.AreEqual(1, result.SelectResultsCount);
                Assert.AreEqual(1, result.SelectResults.Columns.Count);
                Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
                Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
                break;
            }
            case "Store":
            {
                RDFMemoryStore store = new RDFMemoryStore();
                store.AddQuadruple(new RDFQuadruple(new RDFContext(), new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
                RDFSelectQuery query = new RDFSelectQuery()
                    .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
                    .AddPatternGroup(new RDFPatternGroup()
                        .AddPattern(new RDFPattern(new RDFVariable("?C"), new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
                    .AddProjectionVariable(new RDFVariable("?C"))
                    .AddProjectionVariable(new RDFVariable("?S"));
                RDFSelectQueryResult result = await query.ApplyToDataSourceAsync(store);

                Assert.IsNotNull(result);
                Assert.IsNotNull(result.SelectResults);
                Assert.AreEqual(1, result.SelectResultsCount);
                Assert.AreEqual(2, result.SelectResults.Columns.Count);
                Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?C", StringComparison.Ordinal));
                Assert.IsTrue(result.SelectResults.Columns[1].ColumnName.Equals("?S", StringComparison.Ordinal));
                Assert.IsTrue(result.SelectResults.Rows[0]["?C"].ToString().Equals(RDFNamespaceRegister.DefaultNamespace.ToString()));
                Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
                break;
            }
            case "Federation":
            {
                RDFGraph graph = new RDFGraph();
                graph.AddTriple(new RDFTriple(new RDFResource("ex:flower"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
                RDFFederation federation = new RDFFederation().AddGraph(graph);
                RDFSelectQuery query = new RDFSelectQuery()
                    .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
                    .AddPatternGroup(new RDFPatternGroup()
                        .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFVariable("?P"), RDFVocabulary.RDFS.CLASS)))
                    .AddProjectionVariable(new RDFVariable("?S"));
                RDFSelectQueryResult result = await query.ApplyToDataSourceAsync(federation);

                Assert.IsNotNull(result);
                Assert.IsNotNull(result.SelectResults);
                Assert.AreEqual(1, result.SelectResultsCount);
                Assert.AreEqual(1, result.SelectResults.Columns.Count);
                Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
                Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
                break;
            }
            case "SPARQLEndpoint":
            {
                server
                    .Given(
                        Request.Create()
                            .WithPath("/RDFSelectQueryTest/ShouldApplySelectQueryToDataSourceAsyncAndHaveResults/sparql")
                            .UsingGet()
                            .WithParam(queryParams => queryParams.ContainsKey("query")))
                    .RespondWith(
                        Response.Create()
                            .WithBody(
                                """
                                <?xml version="1.0" encoding="utf-8"?>
                                <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                                  <head>
                                    <variable name="?S" />
                                  </head>
                                  <results>
                                    <result>
                                      <binding name="?S">
                                        <uri>ex:flower</uri>
                                      </binding>
                                    </result>
                                  </results>
                                </sparql>
                                """, encoding: Encoding.UTF8)
                            .WithHeader("Content-Type", "application/sparql-results+xml")
                            .WithStatusCode(HttpStatusCode.OK));

                RDFSelectQuery query = new RDFSelectQuery()
                    .AddPrefix(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))
                    .AddPatternGroup(new RDFPatternGroup()
                        .AddPattern(new RDFPattern(new RDFVariable("?S"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS)));
                RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplySelectQueryToDataSourceAsyncAndHaveResults/sparql"));
                RDFSelectQueryResult result = await query.ApplyToDataSourceAsync(endpoint);

                Assert.IsNotNull(result);
                Assert.IsNotNull(result.SelectResults);
                Assert.AreEqual(1, result.SelectResultsCount);
                Assert.AreEqual(1, result.SelectResults.Columns.Count);
                Assert.IsTrue(result.SelectResults.Columns[0].ColumnName.Equals("?S", StringComparison.Ordinal));
                Assert.IsTrue(result.SelectResults.Rows[0]["?S"].ToString().Equals("ex:flower"));
                break;
            }
        }
    }

    [TestMethod]
    [DataRow("x\" } . ?s ?p ?o . FILTER(\"1\"=\"1")]
    [DataRow("a\" } ; x\nb\\c")]
    [DataRow("\\u0022 } \\u007D")]
    public void ShouldApplySelectQueryToSPARQLEndpointSendingHostileLiteralAsSingleLiteral(string hostileValue)
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointSendingHostileLiteralAsSingleLiteral/sparql")
                    .UsingGet()
                    .WithParam(queryParams => queryParams.ContainsKey("query")))
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="?S" />
                          </head>
                          <results />
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithStatusCode(HttpStatusCode.OK));

        RDFPlainLiteral hostileLiteral = new RDFPlainLiteral(hostileValue);
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFResource("http://ex/p"), hostileLiteral)));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldApplySelectQueryToSPARQLEndpointSendingHostileLiteralAsSingleLiteral/sparql"));
        _ = query.ApplyToSPARQLEndpoint(endpoint);

        string sentQuery = server.LogEntries.Single().RequestMessage.Query["query"].Single();
        RDFSelectQuery sentAndReparsedQuery = RDFSelectQuery.FromString(sentQuery);
        RDFPattern sentPattern = sentAndReparsedQuery.GetPatternGroups().Single().GetPatterns().Single();
        Assert.IsTrue(sentPattern.Object.Equals(hostileLiteral));
        Assert.AreEqual(hostileValue, ((RDFLiteral)sentPattern.Object).Value);
    }

    [TestMethod]
    public void ShouldNotTurnHostileIriReturnedByEndpointIntoResource()
    {
        server
            .Given(
                Request.Create()
                    .WithPath("/RDFSelectQueryTest/ShouldNotTurnHostileIriReturnedByEndpointIntoResource/sparql")
                    .UsingGet()
                    .WithParam(queryParams => queryParams.ContainsKey("query")))
            .RespondWith(
                Response.Create()
                    .WithBody(
                        """
                        <?xml version="1.0" encoding="utf-8"?>
                        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
                          <head>
                            <variable name="?S" />
                          </head>
                          <results>
                            <result>
                              <binding name="?S">
                                <uri>http://ex/a&gt; } ; DROP ALL ; &lt;b</uri>
                              </binding>
                            </result>
                          </results>
                        </sparql>
                        """, encoding: Encoding.UTF8)
                    .WithHeader("Content-Type", "application/sparql-results+xml")
                    .WithStatusCode(HttpStatusCode.OK));

        RDFSelectQuery query = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?S"), new RDFResource("http://ex/p"), new RDFVariable("?O"))));
        RDFSPARQLEndpoint endpoint = new RDFSPARQLEndpoint(new Uri(server.Url + "/RDFSelectQueryTest/ShouldNotTurnHostileIriReturnedByEndpointIntoResource/sparql"));

        Assert.ThrowsExactly<RDFQueryException>(() => query.ApplyToSPARQLEndpoint(endpoint, new RDFSPARQLEndpointQueryOptions(3000, RDFQueryEnums.RDFSPARQLEndpointQueryErrorBehaviors.ThrowException)));
    }
    #endregion

    #region FromString
    [TestMethod]
    public void ShouldCreateSelectQueryFromString()
    {
        RDFSelectQuery query = RDFSelectQuery.FromString("SELECT ?s WHERE { ?s ?p ?o }");

        Assert.IsNotNull(query);
        Assert.AreEqual(1, query.ProjectionVars.Count);
        Assert.IsTrue(query.ProjectionVars.Keys.Any(v => v.VariableName == "?S"));
        Assert.AreEqual(1, query.GetPatternGroups().Count());
    }

    [TestMethod]
    public void ShouldCreateSelectQueryFromStringAndPreserveItThroughRoundTrip()
    {
        //Building a query, printing it and parsing the print back must yield the very same printed form
        RDFSelectQuery originalQuery = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("s"), new RDFVariable("p"), new RDFVariable("o"))))
            .AddProjectionVariable(new RDFVariable("s"))
            .AddModifier(new RDFDistinctModifier())
            .AddModifier(new RDFLimitModifier(10));

        RDFSelectQuery reparsedQuery = RDFSelectQuery.FromString(originalQuery.ToString());

        Assert.AreEqual(
            RDFTestUtilities.NormalizeEOL(originalQuery.ToString()),
            RDFTestUtilities.NormalizeEOL(reparsedQuery.ToString()));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingSelectQueryFromNullOrEmptyString()
        => Assert.ThrowsExactly<RDFQueryException>(() => RDFSelectQuery.FromString("   "));

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingSelectQueryFromInvalidString()
        => Assert.ThrowsExactly<RDFQueryException>(() => RDFSelectQuery.FromString("SELECT WHERE { ?s ?p ?o }"));


    [TestMethod]
    [DataRow("x\" } . ?s ?p ?o . FILTER(\"1\"=\"1")]
    [DataRow("a\" } ; x\nb\\c")]
    [DataRow("first line\n} ; DROP ALL ; INSERT DATA {")]
    [DataRow("ends with quote\"")]
    [DataRow("a\\u0022 } b")]
    [DataRow("\\u007D \\u0022 \\u003E")]
    [DataRow("\\\"} ?s ?p ?o")]
    public void ShouldPrintAndReparseLiteralHavingHostileContentWithoutInjectingPatterns(string hostileValue)
    {
        RDFGraph graph = new RDFGraph([
            new RDFTriple(new RDFResource("http://ex/a"), new RDFResource("http://ex/p"), new RDFResource("http://ex/b")),
            new RDFTriple(new RDFResource("http://ex/a"), new RDFResource("http://ex/q"), new RDFPlainLiteral("unrelated"))]);
        RDFLiteral[] literals = [new RDFPlainLiteral(hostileValue), new RDFPlainLiteral(hostileValue, "en"), new RDFTypedLiteral(hostileValue, RDFModelEnums.RDFDatatypes.XSD_STRING)];
        foreach (RDFLiteral literal in literals)
        {
            RDFSelectQuery query = new RDFSelectQuery()
                .AddPatternGroup(new RDFPatternGroup()
                    .AddPattern(new RDFPattern(new RDFVariable("?s"), new RDFResource("http://ex/p"), literal)));

            RDFSelectQuery reparsedQuery = RDFSelectQuery.FromString(query.ToString());

            RDFPatternGroup reparsedPatternGroup = reparsedQuery.GetPatternGroups().Single();
            RDFPattern reparsedPattern = reparsedPatternGroup.GetPatterns().Single();
            Assert.IsTrue(reparsedPattern.Object.Equals(literal));
            Assert.AreEqual(hostileValue, ((RDFLiteral)reparsedPattern.Object).Value);
            Assert.AreEqual(0, reparsedQuery.ApplyToGraph(graph).SelectResultsCount);
        }
    }

    [TestMethod]
    public void ShouldPrintEscapedLiteralHavingQuotesBackslashesAndLineBreaks()
    {
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?s"), new RDFResource("http://ex/p"), new RDFPlainLiteral("a\" } ; x\nb\\c"))));

        Assert.IsTrue(query.ToString().Contains("\"a\\\" } ; x\\nb\\\\c\"", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPrintAndReparsePercentEncodedIriWithoutDecodingIt()
    {
        RDFResource percentEncodedResource = new RDFResource("http://ex/a%3E%20%22%7Bb");
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(percentEncodedResource, new RDFResource("http://ex/p"), new RDFVariable("?o"))));
        string printedQuery = query.ToString();

        RDFSelectQuery reparsedQuery = RDFSelectQuery.FromString(printedQuery);

        Assert.IsTrue(printedQuery.Contains("<http://ex/a%3E%20%22%7Bb>", StringComparison.Ordinal));
        RDFPattern reparsedPattern = reparsedQuery.GetPatternGroups().Single().GetPatterns().Single();
        Assert.AreEqual("http://ex/a%3E%20%22%7Bb", reparsedPattern.Subject.ToString());
        Assert.AreEqual(percentEncodedResource.PatternMemberID, reparsedPattern.Subject.PatternMemberID);
    }

    [TestMethod]
    [DataRow("SELECT * WHERE { <http://ex/a>> ?p ?o }")]
    [DataRow("SELECT * WHERE { <http://ex/a\\u003Eb> ?p ?o }")]
    [DataRow("SELECT * WHERE { <http://ex/a b> ?p ?o }")]
    [DataRow("SELECT * WHERE { ?s <http://ex/p\\u003E> ?o }")]
    [DataRow("SELECT * WHERE { ?s ?p <http://ex/a\\u0022b> }")]
    [DataRow("BASE <http://ex/a\\u003Eb> SELECT * WHERE { <> ?p ?o }")]
    [DataRow("PREFIX ex: <http://ex/a\\u003Eb> SELECT * WHERE { ?s ?p ex:o }")]
    public void ShouldThrowExceptionOnCreatingSelectQueryFromStringBecauseIriLeavingItsDelimiters(string selectQuery)
        => Assert.ThrowsExactly<RDFQueryException>(() => RDFSelectQuery.FromString(selectQuery));

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingSelectQueryFromStringBecauseDatatypeIriLeavingItsDelimiters()
        => Assert.ThrowsExactly<RDFQueryException>(() => RDFSelectQuery.FromString("SELECT * WHERE { ?s ?p \"x\"^^<http://ex/d\\u003Eq> }"));
    #endregion
}