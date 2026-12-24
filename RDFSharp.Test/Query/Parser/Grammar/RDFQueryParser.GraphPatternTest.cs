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

using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RDFSharp.Model;
using RDFSharp.Query;
using RDFSharp.Store;

namespace RDFSharp.Test.Query;

/// <summary>
/// Unit tests for the graph-pattern half of RDFQueryParser: the OPTIONAL/UNION/MINUS algebra and the GRAPH clause (structure, round-trips and end-to-end execution).
/// </summary>
public partial class RDFQueryParserTest
{
    #region GraphPatternAlgebra (F2a round-trips)
    //Helper: PatternGroup with a single triple ?varS <predUri> ?varO
    private static RDFPatternGroup MakePG(string varS, string predUri, string varO)
        => new RDFPatternGroup()
            .AddPattern(new RDFPattern(new RDFVariable(varS), new RDFResource(predUri), new RDFVariable(varO)));

    [TestMethod]
    public void ShouldRoundTripUnion()
    {
        RDFPatternGroup pgA = MakePG("s", "http://example.org/p1", "o");
        RDFPatternGroup pgB = MakePG("s", "http://example.org/p2", "o");
        RDFSelectQuery query = new RDFSelectQuery()
            .AddBinaryQueryMember(pgA.Union(pgB));
        AssertSelectQueryRoundTrips(query);
    }

    [TestMethod]
    public void ShouldRoundTripUnionChain()
    {
        RDFPatternGroup pgA = MakePG("s", "http://example.org/p1", "o");
        RDFPatternGroup pgB = MakePG("s", "http://example.org/p2", "o");
        RDFPatternGroup pgC = MakePG("s", "http://example.org/p3", "o");
        RDFSelectQuery query = new RDFSelectQuery()
            .AddBinaryQueryMember(pgA.Union(pgB).Union(pgC));
        AssertSelectQueryRoundTrips(query);
    }

    [TestMethod]
    public void ShouldRoundTripMinus()
    {
        RDFPatternGroup pgA = MakePG("s", "http://example.org/p1", "o");
        RDFPatternGroup pgB = MakePG("s", "http://example.org/p2", "o");
        RDFSelectQuery query = new RDFSelectQuery()
            .AddBinaryQueryMember(pgA.Minus(pgB));
        AssertSelectQueryRoundTrips(query);
    }

    [TestMethod]
    public void ShouldRoundTripOptional()
    {
        RDFPatternGroup pgA = MakePG("s", "http://example.org/p1", "o");
        RDFPatternGroup pgB = MakePG("s", "http://example.org/p2", "name");
        pgB.Optional();
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPatternGroup(pgA)
            .AddPatternGroup(pgB);
        AssertSelectQueryRoundTrips(query);
    }

    [TestMethod]
    public void ShouldRoundTripUnionOfMinus()
    {
        //A ∪ (B ∖ C)
        RDFPatternGroup pgA = MakePG("s", "http://example.org/p1", "o");
        RDFPatternGroup pgB = MakePG("s", "http://example.org/p2", "o");
        RDFPatternGroup pgC = MakePG("s", "http://example.org/p3", "o");
        RDFSelectQuery query = new RDFSelectQuery()
            .AddBinaryQueryMember(pgA.Union(pgB.Minus(pgC)));
        AssertSelectQueryRoundTrips(query);
    }

    [TestMethod]
    public void ShouldRoundTripMinusOfUnion()
    {
        //(A ∪ B) ∖ C
        RDFPatternGroup pgA = MakePG("s", "http://example.org/p1", "o");
        RDFPatternGroup pgB = MakePG("s", "http://example.org/p2", "o");
        RDFPatternGroup pgC = MakePG("s", "http://example.org/p3", "o");
        RDFSelectQuery query = new RDFSelectQuery()
            .AddBinaryQueryMember(pgA.Union(pgB).Minus(pgC));
        AssertSelectQueryRoundTrips(query);
    }

    [TestMethod]
    public void ShouldRoundTripOptionalOperator()
    {
        //OPTIONAL (A ∪ B)
        RDFPatternGroup pgA = MakePG("s", "http://example.org/p1", "o");
        RDFPatternGroup pgB = MakePG("s", "http://example.org/p2", "o");
        RDFBinaryQueryMember op = pgA.Union(pgB);
        op.Optional();
        RDFPatternGroup pgC = MakePG("s", "http://example.org/p3", "o");
        RDFSelectQuery query = new RDFSelectQuery()
            .AddPatternGroup(pgC)
            .AddBinaryQueryMember(op);
        AssertSelectQueryRoundTrips(query);
    }
    #endregion

    #region GraphPatternAlgebra (F2a spec syntax)
    [TestMethod]
    public void ShouldParseUnionFromSpecSyntax()
    {
        //SPARQL spec: GroupOrUnionGraphPattern ::= GroupGraphPattern ('UNION' GroupGraphPattern)*
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "SELECT * WHERE { { ?s <http://example.org/p1> ?o } UNION { ?s <http://example.org/p2> ?o } }");

        List<RDFQueryMember> evaluable = query.GetEvaluableQueryMembers().ToList();
        Assert.AreEqual(1, evaluable.Count);
        RDFBinaryQueryMember op = (RDFBinaryQueryMember)evaluable[0];
        Assert.AreEqual(RDFQueryEnums.RDFBinaryOperatorType.Union, op.OperatorType);
        Assert.IsInstanceOfType<RDFPatternGroup>(op.LeftOperand);
        Assert.IsInstanceOfType<RDFPatternGroup>(op.RightOperand);
    }

    [TestMethod]
    public void ShouldParseUnionChainFromSpecSyntax()
    {
        //Three-way UNION: left-associative Union(Union(A,B),C)
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "SELECT * WHERE { { ?s <http://example.org/p1> ?o } UNION { ?s <http://example.org/p2> ?o } UNION { ?s <http://example.org/p3> ?o } }");

        List<RDFQueryMember> evaluable = query.GetEvaluableQueryMembers().ToList();
        Assert.AreEqual(1, evaluable.Count);
        RDFBinaryQueryMember op = (RDFBinaryQueryMember)evaluable[0];
        Assert.AreEqual(RDFQueryEnums.RDFBinaryOperatorType.Union, op.OperatorType);
        //Left operand is itself a Union(A,B)
        Assert.IsInstanceOfType<RDFBinaryQueryMember>(op.LeftOperand);
        Assert.AreEqual(RDFQueryEnums.RDFBinaryOperatorType.Union,
            ((RDFBinaryQueryMember)op.LeftOperand).OperatorType);
        Assert.IsInstanceOfType<RDFPatternGroup>(op.RightOperand);
    }

    [TestMethod]
    public void ShouldParseMinusFromSpecSyntax()
    {
        //SPARQL spec: MinusGraphPattern ::= 'MINUS' GroupGraphPattern
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "SELECT * WHERE { { ?s <http://example.org/p1> ?o } MINUS { ?s <http://example.org/p2> ?o } }");

        List<RDFQueryMember> evaluable = query.GetEvaluableQueryMembers().ToList();
        Assert.AreEqual(1, evaluable.Count);
        RDFBinaryQueryMember op = (RDFBinaryQueryMember)evaluable[0];
        Assert.AreEqual(RDFQueryEnums.RDFBinaryOperatorType.Minus, op.OperatorType);
        Assert.IsInstanceOfType<RDFPatternGroup>(op.LeftOperand);
        Assert.IsInstanceOfType<RDFPatternGroup>(op.RightOperand);
    }

    [TestMethod]
    public void ShouldParseOptionalFromSpecSyntax()
    {
        //SPARQL spec: OptionalGraphPattern ::= 'OPTIONAL' GroupGraphPattern
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "SELECT * WHERE { { ?s <http://example.org/p1> ?o } OPTIONAL { ?s <http://example.org/name> ?name } }");

        List<RDFQueryMember> evaluable = query.GetEvaluableQueryMembers().ToList();
        Assert.AreEqual(2, evaluable.Count);
        RDFPatternGroup main = (RDFPatternGroup)evaluable[0];
        RDFPatternGroup optional = (RDFPatternGroup)evaluable[1];
        Assert.IsFalse(main.IsOptional);
        Assert.IsTrue(optional.IsOptional);
    }

    [TestMethod]
    public void ShouldParseInlineTriplesWithOptional()
    {
        //Inline BGP followed by OPTIONAL — TriplesBlock must stop at the keyword
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "SELECT * WHERE { ?s <http://example.org/p1> ?o OPTIONAL { ?s <http://example.org/name> ?name } }");

        List<RDFQueryMember> evaluable = query.GetEvaluableQueryMembers().ToList();
        Assert.AreEqual(2, evaluable.Count);
        Assert.IsInstanceOfType<RDFPatternGroup>(evaluable[0]);
        RDFPatternGroup optional = (RDFPatternGroup)evaluable[1];
        Assert.IsTrue(optional.IsOptional);
    }

    [TestMethod]
    public void ShouldParseInlineTriplesWithMinus()
    {
        //Inline BGP followed by MINUS — the BGP becomes the left operand of the tree node
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "SELECT * WHERE { ?s <http://example.org/p1> ?o . MINUS { ?s <http://example.org/p2> ?o2 } }");

        List<RDFQueryMember> evaluable = query.GetEvaluableQueryMembers().ToList();
        Assert.AreEqual(1, evaluable.Count);
        RDFBinaryQueryMember op = (RDFBinaryQueryMember)evaluable[0];
        Assert.AreEqual(RDFQueryEnums.RDFBinaryOperatorType.Minus, op.OperatorType);
        Assert.IsInstanceOfType<RDFPatternGroup>(op.LeftOperand);
        Assert.IsInstanceOfType<RDFPatternGroup>(op.RightOperand);
    }

    [TestMethod]
    public void ShouldParseMinusWithUnionRightOperand()
    {
        //A ∖ (B ∪ C) — right operand of MINUS is a union group per the spec
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "SELECT * WHERE { { ?s <http://example.org/p1> ?o } MINUS { { ?s <http://example.org/p2> ?o } UNION { ?s <http://example.org/p3> ?o } } }");

        List<RDFQueryMember> evaluable = query.GetEvaluableQueryMembers().ToList();
        Assert.AreEqual(1, evaluable.Count);
        RDFBinaryQueryMember minus = (RDFBinaryQueryMember)evaluable[0];
        Assert.AreEqual(RDFQueryEnums.RDFBinaryOperatorType.Minus, minus.OperatorType);
        Assert.IsInstanceOfType<RDFPatternGroup>(minus.LeftOperand);
        //Right operand is Union(B,C)
        RDFBinaryQueryMember rightUnion = (RDFBinaryQueryMember)minus.RightOperand;
        Assert.AreEqual(RDFQueryEnums.RDFBinaryOperatorType.Union, rightUnion.OperatorType);
    }

    [TestMethod]
    public void ShouldParseUnionOfMinus()
    {
        //A ∪ (B ∖ C) — SPARQL-compliant: Union left-operand A, right-operand is a Minus group
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "SELECT * WHERE { { ?s <http://example.org/p1> ?o } UNION { { ?s <http://example.org/p2> ?o } MINUS { ?s <http://example.org/p3> ?o } } }");

        List<RDFQueryMember> evaluable = query.GetEvaluableQueryMembers().ToList();
        Assert.AreEqual(1, evaluable.Count);
        RDFBinaryQueryMember union = (RDFBinaryQueryMember)evaluable[0];
        Assert.AreEqual(RDFQueryEnums.RDFBinaryOperatorType.Union, union.OperatorType);
        Assert.IsInstanceOfType<RDFPatternGroup>(union.LeftOperand);
        //Right operand is Minus(B,C)
        RDFBinaryQueryMember rightMinus = (RDFBinaryQueryMember)union.RightOperand;
        Assert.AreEqual(RDFQueryEnums.RDFBinaryOperatorType.Minus, rightMinus.OperatorType);
    }

    [TestMethod]
    public void ShouldParseMultiGroupMinusWrapsAccumulator()
    {
        //{ {A} {B} MINUS {C} } — MINUS binds the whole accumulated left side: Minus(subquery(A,B), C)
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "SELECT * WHERE { { ?s <http://example.org/p1> ?o } { ?s <http://example.org/p2> ?x } MINUS { ?s <http://example.org/p3> ?o } }");

        List<RDFQueryMember> evaluable = query.GetEvaluableQueryMembers().ToList();
        Assert.AreEqual(1, evaluable.Count);
        RDFBinaryQueryMember op = (RDFBinaryQueryMember)evaluable[0];
        Assert.AreEqual(RDFQueryEnums.RDFBinaryOperatorType.Minus, op.OperatorType);
        //Left operand must be a subquery wrapping A and B
        Assert.IsInstanceOfType<RDFSelectQuery>(op.LeftOperand);
        RDFSelectQuery leftSubQuery = (RDFSelectQuery)op.LeftOperand;
        Assert.AreEqual(2, leftSubQuery.GetPatternGroups().Count());
        Assert.IsInstanceOfType<RDFPatternGroup>(op.RightOperand);
    }

    [TestMethod]
    public void ShouldDropLeadingMinusResiliently()
    {
        //A leading MINUS with no left side: the right operand is kept as a plain element
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "SELECT * WHERE { MINUS { ?s <http://example.org/p> ?o } }");

        List<RDFQueryMember> evaluable = query.GetEvaluableQueryMembers().ToList();
        Assert.AreEqual(1, evaluable.Count);
        Assert.IsInstanceOfType<RDFPatternGroup>(evaluable[0]);
    }

    [TestMethod]
    [DataRow("SELECT * WHERE { UNION { ?s ?p ?o } }")]
    [DataRow("SELECT * WHERE { ?s ?p ?o UNION ?s ?q ?o }")]
    [DataRow("SELECT * WHERE { ?s ?p ?o UNION { ?s ?q ?o } }")]
    [DataRow("SELECT * WHERE { { ?s ?p ?o } UNION ?s ?q ?o }")]
    public void ShouldThrowOnUnionWithoutBraces(string query)
        => Assert.ThrowsExactly<RDFQueryException>(() => RDFSelectQuery.FromString(query));

    [TestMethod]
    public async Task ShouldBindOverAggregateOfNestedQuery()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://example.org/s"), new RDFResource("http://example.org/p"), new RDFPlainLiteral("o")));

        //The BIND reads the count, which the nested query shows although its GROUP BY holds it
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "SELECT ?n ?next WHERE { { SELECT (COUNT(?s) AS ?n) WHERE { ?s ?p ?o } } BIND(?n + 1 AS ?next) }");
        RDFSelectQueryResult result = await query.ApplyToGraphAsync(graph);

        Assert.AreEqual(1, result.SelectResults.Rows.Count);
        Assert.AreEqual("1^^http://www.w3.org/2001/XMLSchema#integer", result.SelectResults.Rows[0]["?N"].ToString());
        Assert.AreEqual("2^^http://www.w3.org/2001/XMLSchema#integer", result.SelectResults.Rows[0]["?NEXT"].ToString());
    }

    [TestMethod]
    public void ShouldParseFilterOnlyGroup()
    {
        //A group whose only member is a FILTER is legal: since a FILTER scopes the whole group graph pattern (not a
        //single basic graph pattern), it is kept at WHERE-clause scope and the (empty) pattern group is not emitted
        RDFSelectQuery query = RDFSelectQuery.FromString("SELECT * WHERE { FILTER(?x > 0) }");

        Assert.AreEqual(0, query.GetEvaluableQueryMembers().Count());
        Assert.AreEqual(1, query.QueryFilters.Count);
    }
    #endregion

    #region GraphPatternAlgebra (F2a end-to-end execution)
    //These tests close the loop that the round-trip and structural tests leave open: they parse a SPARQL
    //string, EXECUTE it against a real in-memory graph, and assert on the actual RESULT SET. This is what
    //actually proves that the algebra TREE the parser builds is evaluated by the engine with SPARQL-compliant
    //semantics — in particular that mixed nested operators bind as the spec requires (e.g. A ∪ (B ∖ C)) and
    //not with the fixed-precedence flattening of the old model (which computed (A ∪ B) ∖ C).

    //Membership dataset shared by the execution tests below.
    //Three predicates mark membership in the synthetic sets A, B, C:
    //  A = {x1,x2,x5}   (via <http://ex/inA>)
    //  B = {x2,x3}      (via <http://ex/inB>)
    //  C = {x3,x4,x5}   (via <http://ex/inC>)
    //The subjects deliberately overlap so that union/minus interplay is observable in the result set.
    private static RDFGraph BuildMembershipDataset()
    {
        RDFResource predicateInA = new RDFResource("http://ex/inA");
        RDFResource predicateInB = new RDFResource("http://ex/inB");
        RDFResource predicateInC = new RDFResource("http://ex/inC");
        RDFResource membershipFlag = new RDFResource("http://ex/yes");

        RDFGraph dataset = new RDFGraph();
        foreach (string subjectLocalName in new[] { "x1", "x2", "x5" })
            dataset.AddTriple(new RDFTriple(new RDFResource("http://ex/" + subjectLocalName), predicateInA, membershipFlag));
        foreach (string subjectLocalName in new[] { "x2", "x3" })
            dataset.AddTriple(new RDFTriple(new RDFResource("http://ex/" + subjectLocalName), predicateInB, membershipFlag));
        foreach (string subjectLocalName in new[] { "x3", "x4", "x5" })
            dataset.AddTriple(new RDFTriple(new RDFResource("http://ex/" + subjectLocalName), predicateInC, membershipFlag));
        return dataset;
    }

    //Helper: run the query against the dataset and return the bound values of ?s, sorted, including duplicates
    //(SPARQL bag semantics — we deliberately do NOT de-duplicate, so multiset cardinality is observable).
    private static string[] ExecuteAndCollectSubjects(string sparqlQuery, RDFGraph dataset)
    {
        DataTable results = RDFSelectQuery.FromString(sparqlQuery).ApplyToGraph(dataset).SelectResults;
        return results.AsEnumerable()
                      .Select(row => row.Field<string>("?s"))
                      .OrderBy(subjectValue => subjectValue, System.StringComparer.Ordinal)
                      .ToArray();
    }

    [TestMethod]
    public void ShouldExecuteUnionOfMinusWithSparqlCompliantBindingAndBagSemantics()
    {
        //Spec grouping: A ∪ (B ∖ C). With B ∖ C = {x2,x3} ∖ {x3,x4,x5} = {x2}, the bag union with
        //A = {x1,x2,x5} yields {x1,x2,x2,x5} (x2 appears once from A and once from B∖C — bag union keeps both).
        //Crucially x5 SURVIVES, which would be impossible under the old fixed-precedence (A ∪ B) ∖ C = {x1,x2}.
        RDFGraph dataset = BuildMembershipDataset();
        string[] subjects = ExecuteAndCollectSubjects(
            "SELECT ?s WHERE { { ?s <http://ex/inA> ?f } UNION { { ?s <http://ex/inB> ?f } MINUS { ?s <http://ex/inC> ?f } } }",
            dataset);

        CollectionAssert.AreEqual(
            new[] { "http://ex/x1", "http://ex/x2", "http://ex/x2", "http://ex/x5" }, subjects,
            "Expected SPARQL-compliant A ∪ (B ∖ C) in bag semantics; actual: " + string.Join(",", subjects));
    }

    [TestMethod]
    public void ShouldExecuteMinusOfUnionWithSparqlCompliantBinding()
    {
        //Spec grouping: (A ∪ B) ∖ C. With A ∪ B = {x1,x2,x2,x3,x5} and C = {x3,x4,x5},
        //removing every left row whose ?s is in C drops x3 and x5, leaving {x1,x2,x2}.
        //This is the DUAL of the previous test and must differ from it, proving the tree honors the braces.
        RDFGraph dataset = BuildMembershipDataset();
        string[] subjects = ExecuteAndCollectSubjects(
            "SELECT ?s WHERE { { { ?s <http://ex/inA> ?f } UNION { ?s <http://ex/inB> ?f } } MINUS { ?s <http://ex/inC> ?f } }",
            dataset);

        CollectionAssert.AreEqual(
            new[] { "http://ex/x1", "http://ex/x2", "http://ex/x2" }, subjects,
            "Expected SPARQL-compliant (A ∪ B) ∖ C; actual: " + string.Join(",", subjects));
    }

    [TestMethod]
    public void ShouldExecuteOptionalKeepingLeftRowsWhenRightIsAbsent()
    {
        //OPTIONAL must preserve every left (A) row even when the right (C) pattern does not match, leaving ?c
        //unbound for those rows. A = {x1,x2,x5}; only x5 is also in C, so x1 and x2 keep ?c UNBOUND.
        RDFGraph dataset = BuildMembershipDataset();
        DataTable results = RDFSelectQuery.FromString(
            "SELECT ?s ?c WHERE { ?s <http://ex/inA> ?f OPTIONAL { ?s <http://ex/inC> ?c } }")
            .ApplyToGraph(dataset).SelectResults;

        //All three A-subjects survive the left join
        string[] subjects = results.AsEnumerable()
            .Select(row => row.Field<string>("?s"))
            .OrderBy(subjectValue => subjectValue, System.StringComparer.Ordinal).ToArray();
        CollectionAssert.AreEqual(new[] { "http://ex/x1", "http://ex/x2", "http://ex/x5" }, subjects);

        //x5 has ?c bound (it is in C); x1 and x2 have ?c UNBOUND (left-join padding)
        int boundOptionalCount = results.AsEnumerable().Count(row => row.Field<string>("?c") != null);
        Assert.AreEqual(1, boundOptionalCount, "Only x5 should carry a bound ?c value");
    }
    #endregion

    #region GraphClause (F3 structural)
    //Helper: returns the single pattern of the single pattern group of a query member that the parser
    //produced for a GRAPH scope. Used to inspect the per-pattern Context the GRAPH clause fixes.
    private static RDFPattern SinglePatternOf(RDFQueryMember member)
    {
        RDFPatternGroup patternGroup = (RDFPatternGroup)member;
        return patternGroup.GetPatterns().Single();
    }

    [TestMethod]
    public void ShouldParseGraphWithVariableContext()
    {
        //GRAPH ?g { ?s ?p ?o } — the graph specifier is a variable, so every pattern in the scope is
        //decorated with that same RDFVariable as its context (the engine binds it per-quadruple).
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "SELECT * WHERE { GRAPH ?g { ?s <http://example.org/p> ?o } }");

        List<RDFQueryMember> evaluable = query.GetEvaluableQueryMembers().ToList();
        Assert.AreEqual(1, evaluable.Count);
        RDFPattern pattern = SinglePatternOf(evaluable[0]);
        Assert.IsInstanceOfType<RDFVariable>(pattern.Context);
        Assert.AreEqual("?G", pattern.Context.ToString());
    }

    [TestMethod]
    public void ShouldParseGraphWithFixedIriContext()
    {
        //GRAPH <iri> { ... } — the graph specifier is a fixed IRI, so the pattern context is an RDFContext
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "SELECT * WHERE { GRAPH <http://example.org/g1> { ?s <http://example.org/p> ?o } }");

        RDFPattern pattern = SinglePatternOf(query.GetEvaluableQueryMembers().Single());
        Assert.IsInstanceOfType<RDFContext>(pattern.Context);
        Assert.AreEqual("http://example.org/g1", pattern.Context.ToString());
    }

    [TestMethod]
    public void ShouldParseGraphWithPrefixedNameContext()
    {
        //The IRI graph specifier may be a prefixed name resolved through the prologue
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "PREFIX ex: <http://example.org/> SELECT * WHERE { GRAPH ex:g1 { ?s ex:p ?o } }");

        RDFPattern pattern = SinglePatternOf(query.GetEvaluableQueryMembers().Single());
        Assert.IsInstanceOfType<RDFContext>(pattern.Context);
        Assert.AreEqual("http://example.org/g1", pattern.Context.ToString());
    }

    [TestMethod]
    public void ShouldParseGraphAroundInlineTriples()
    {
        //GRAPH applies to a TriplesBlock with several patterns: ALL of them carry the same context
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "SELECT * WHERE { GRAPH ?g { ?s <http://example.org/p1> ?o1 . ?s <http://example.org/p2> ?o2 } }");

        RDFPatternGroup patternGroup = (RDFPatternGroup)query.GetEvaluableQueryMembers().Single();
        List<RDFPattern> patterns = patternGroup.GetPatterns().ToList();
        Assert.AreEqual(2, patterns.Count);
        Assert.IsTrue(patterns.All(p => p.Context is RDFVariable && p.Context.ToString() == "?G"));
    }

    [TestMethod]
    public void ShouldPropagateGraphContextThroughUnion()
    {
        //GRAPH ?g { {A} UNION {B} } — the context FULL-propagates through the UNION to every pattern
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "SELECT * WHERE { GRAPH ?g { { ?s <http://example.org/p1> ?o } UNION { ?s <http://example.org/p2> ?o } } }");

        RDFBinaryQueryMember union = (RDFBinaryQueryMember)query.GetEvaluableQueryMembers().Single();
        Assert.AreEqual(RDFQueryEnums.RDFBinaryOperatorType.Union, union.OperatorType);
        RDFPattern leftPattern = ((RDFPatternGroup)union.LeftOperand).GetPatterns().Single();
        RDFPattern rightPattern = ((RDFPatternGroup)union.RightOperand).GetPatterns().Single();
        Assert.AreEqual("?G", leftPattern.Context.ToString());
        Assert.AreEqual("?G", rightPattern.Context.ToString());
    }

    [TestMethod]
    public void ShouldShadowOuterGraphContextWithInnerGraph()
    {
        //SPARQL §18.4 innermost shadowing: the inner GRAPH ?h overrides ?g for its own sub-scope.
        //GRAPH ?g { ?s ?p ?o GRAPH ?h { ?a ?b ?c } } → ?s?p?o contextualised by ?g, ?a?b?c by ?h.
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "SELECT * WHERE { GRAPH ?g { ?s <http://example.org/p> ?o GRAPH ?h { ?a <http://example.org/q> ?c } } }");

        //The ?g scope holds two members (the outer BGP and the inner GRAPH), collapsed into a subquery
        RDFSelectQuery graphScopeSubQuery = (RDFSelectQuery)query.GetEvaluableQueryMembers().Single();
        List<RDFPatternGroup> patternGroups = graphScopeSubQuery.GetPatternGroups().ToList();
        Assert.AreEqual(2, patternGroups.Count);

        RDFPattern outerPattern = patternGroups[0].GetPatterns().Single();
        RDFPattern innerPattern = patternGroups[1].GetPatterns().Single();
        Assert.AreEqual("?G", outerPattern.Context.ToString());
        Assert.AreEqual("?H", innerPattern.Context.ToString());
    }

    [TestMethod]
    [DataRow("SELECT * WHERE { GRAPH ?g { } }", "?G")]
    [DataRow("SELECT * WHERE { GRAPH <http://example.org/g1> { } }", "http://example.org/g1")]
    [DataRow("SELECT * WHERE { GRAPH ?g { VALUES ?x { 1 2 } } }", "?G")]
    [DataRow("SELECT * WHERE { GRAPH ?g { ?s <http://example.org/p>+ ?o } }", "?G")]
    public void ShouldScopeGraphWithoutPatternsAsSubQuery(string sparqlQuery, string expectedGraph)
    {
        //No triple pattern can carry the graph: the whole group becomes a subquery scoped by it
        RDFSelectQuery query = RDFSelectQuery.FromString(sparqlQuery);

        RDFSelectQuery graphScope = (RDFSelectQuery)query.GetEvaluableQueryMembers().Single();
        Assert.AreEqual(expectedGraph, graphScope.GraphContext.ToString());
    }

    [TestMethod]
    public void ShouldScopeUserSubQueryInPlaceInsideGraph()
    {
        //The SubSelect itself is scoped, so that its OFFSET/LIMIT apply within each graph
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "SELECT ?x WHERE { GRAPH ?g { SELECT ?x { VALUES ?x { 1 2 3 } } ORDER BY ?x OFFSET 1 LIMIT 1 } }");

        RDFSelectQuery graphScope = (RDFSelectQuery)query.GetEvaluableQueryMembers().Single();
        Assert.AreEqual("?G", graphScope.GraphContext.ToString());
        Assert.AreEqual(1, graphScope.ProjectionVars.Count);
    }

    [TestMethod]
    [DataRow("SELECT * WHERE { GRAPH ?g { ?s <http://example.org/p> ?o . ?o <http://example.org/p>+ ?z } }")]
    [DataRow("SELECT * WHERE { GRAPH ?g { ?s <http://example.org/p> ?o { SELECT ?t { ?t <http://example.org/p> ?u } } } }")]
    public void ShouldScopeGraphHoldingPatternsNextToPathOrSubSelect(string sparqlQuery)
    {
        //The patterns carry ?g, yet the path or the SubSelect reads the active graph: the whole group is scoped by ?g
        RDFSelectQuery query = RDFSelectQuery.FromString(sparqlQuery);

        RDFSelectQuery graphScope = (RDFSelectQuery)query.GetEvaluableQueryMembers().Single();
        Assert.AreEqual("?G", graphScope.GraphContext.ToString());
    }

    [TestMethod]
    public void ShouldCloseGraphScopeForSubSelectPatterns()
    {
        //The ?g of the SubSelect is its own variable: its pattern carries no graph and matches the active graph
        RDFSelectQuery query = RDFSelectQuery.FromString("SELECT ?x WHERE { GRAPH ?g { { SELECT ?x { ?x <http://example.org/p> ?g } } } }");

        RDFSelectQuery graphScope = (RDFSelectQuery)query.GetEvaluableQueryMembers().Single();
        RDFPatternGroup subSelectGroup = graphScope.GetPatternGroups().Single();
        Assert.AreEqual("?G", graphScope.GraphContext.ToString());
        Assert.IsNull(subSelectGroup.GetPatterns().Single().Context);
    }

    [TestMethod]
    public void ShouldKeepGraphOnPatternsAfterSubSelectOutsideGraph()
    {
        //A SubSelect outside any GRAPH clause leaves the patterns of a following GRAPH clause carrying its graph
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "SELECT * WHERE { { SELECT ?x { ?x <http://example.org/p> ?y } } GRAPH ?g { ?x <http://example.org/q> ?z } }");

        RDFPatternGroup graphGroup = query.GetPatternGroups().Single();
        Assert.AreEqual("?G", graphGroup.GetPatterns().Single().Context.ToString());
    }

    [TestMethod]
    public void ShouldWrapNestedGraphScopeKeepingItsOwnGraph()
    {
        //GRAPH ?g { GRAPH ?h { ... } }: ?g carries no pattern of its own, so it scopes the inner GRAPH, whose patterns keep ?h
        RDFSelectQuery query = RDFSelectQuery.FromString("SELECT * WHERE { GRAPH ?g { GRAPH ?h { ?a <http://example.org/q> ?c } } }");

        RDFSelectQuery graphScope = (RDFSelectQuery)query.GetEvaluableQueryMembers().Single();
        Assert.AreEqual("?G", graphScope.GraphContext.ToString());
        RDFPatternGroup innerGroup = (RDFPatternGroup)graphScope.GetEvaluableQueryMembers().Single();
        Assert.AreEqual("?H", innerGroup.GetPatterns().Single().Context.ToString());
    }

    [TestMethod]
    public void ShouldWrapInnerGraphScopeInsteadOfOverwritingItsGraph()
    {
        //GRAPH ?g { GRAPH ?h { } }: the inner scope keeps ?h, the outer one wraps it under ?g
        RDFSelectQuery query = RDFSelectQuery.FromString("SELECT * WHERE { GRAPH ?g { GRAPH ?h { } } }");

        RDFSelectQuery outerScope = (RDFSelectQuery)query.GetEvaluableQueryMembers().Single();
        RDFSelectQuery innerScope = (RDFSelectQuery)outerScope.GetEvaluableQueryMembers().Single();
        Assert.AreEqual("?G", outerScope.GraphContext.ToString());
        Assert.AreEqual("?H", innerScope.GraphContext.ToString());
    }

    [TestMethod]
    [DataRow("SELECT * WHERE { GRAPH ?g { VALUES ?x { 1 2 } } }")]
    [DataRow("SELECT * WHERE { ?s ?p ?o OPTIONAL { GRAPH ?g { } } }")]
    [DataRow("SELECT * WHERE { GRAPH ?g { GRAPH ?h { } } }")]
    [DataRow("SELECT * WHERE { { ?s ?p ?o } UNION { GRAPH <http://example.org/g1> { ?s <http://example.org/p>* ?o } } }")]
    [DataRow("SELECT ?x WHERE { GRAPH ?g { SELECT ?x { VALUES ?x { 1 2 3 } } ORDER BY ?x LIMIT 1 } }")]
    [DataRow("ASK WHERE { FILTER EXISTS { GRAPH ?g { } } }")]
    [DataRow("SELECT ?x WHERE { GRAPH ?g { { SELECT ?x { ?x <http://example.org/p> ?g } } } }")]
    public void ShouldRoundTripGraphScopedSubQuery(string sparqlQuery)
    {
        //The printed GRAPH scope is legal SPARQL that parses back to the same query
        string printedQuery = sparqlQuery.StartsWith("ASK")
            ? RDFAskQuery.FromString(sparqlQuery).ToString()
            : RDFSelectQuery.FromString(sparqlQuery).ToString();
        string reprintedQuery = sparqlQuery.StartsWith("ASK")
            ? RDFAskQuery.FromString(printedQuery).ToString()
            : RDFSelectQuery.FromString(printedQuery).ToString();

        Assert.Contains("GRAPH ", printedQuery);
        Assert.AreEqual(RDFTestUtilities.NormalizeEOL(printedQuery), RDFTestUtilities.NormalizeEOL(reprintedQuery));
    }

    [TestMethod]
    public void ShouldThrowOnLiteralGraphSpecifier()
        => Assert.ThrowsExactly<RDFQueryException>(() =>
            RDFSelectQuery.FromString("SELECT * WHERE { GRAPH \"notagraph\" { ?s ?p ?o } }"));
    #endregion

    #region GraphClause (F3 end-to-end execution against a store)
    //Named-graphs dataset for the GRAPH execution tests. Predicate <http://ex/p> links subjects to objects
    //across two named graphs:
    //  graph <http://ex/g1>: s1, s2
    //  graph <http://ex/g2>: s3
    private static RDFMemoryStore BuildNamedGraphsStore()
    {
        RDFContext graph1 = new RDFContext("http://ex/g1");
        RDFContext graph2 = new RDFContext("http://ex/g2");
        RDFResource predicate = new RDFResource("http://ex/p");
        RDFResource objectFlag = new RDFResource("http://ex/o");

        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(graph1, new RDFResource("http://ex/s1"), predicate, objectFlag));
        store.AddQuadruple(new RDFQuadruple(graph1, new RDFResource("http://ex/s2"), predicate, objectFlag));
        store.AddQuadruple(new RDFQuadruple(graph2, new RDFResource("http://ex/s3"), predicate, objectFlag));
        return store;
    }

    [TestMethod]
    public void ShouldExecuteGraphWithFixedIriFilteringToThatGraph()
    {
        //GRAPH <http://ex/g1> { ... } restricts matching to graph g1: only s1 and s2 are returned
        RDFMemoryStore store = BuildNamedGraphsStore();
        DataTable results = RDFSelectQuery.FromString(
            "SELECT ?s WHERE { GRAPH <http://ex/g1> { ?s <http://ex/p> ?o } }")
            .ApplyToStore(store).SelectResults;

        string[] subjects = results.AsEnumerable()
            .Select(row => row.Field<string>("?s"))
            .OrderBy(s => s, System.StringComparer.Ordinal).ToArray();
        CollectionAssert.AreEqual(new[] { "http://ex/s1", "http://ex/s2" }, subjects);
    }

    [TestMethod]
    public void ShouldExecuteGraphWithVariableBindingTheGraphName()
    {
        //GRAPH ?g { ... } binds ?g to the named graph each solution comes from: g1 (twice) and g2 (once)
        RDFMemoryStore store = BuildNamedGraphsStore();
        DataTable results = RDFSelectQuery.FromString(
            "SELECT ?g ?s WHERE { GRAPH ?g { ?s <http://ex/p> ?o } }")
            .ApplyToStore(store).SelectResults;

        string[] graphs = results.AsEnumerable()
            .Select(row => row.Field<string>("?G"))
            .OrderBy(g => g, System.StringComparer.Ordinal).ToArray();
        CollectionAssert.AreEqual(
            new[] { "http://ex/g1", "http://ex/g1", "http://ex/g2" }, graphs,
            "Expected ?g bound per-quadruple to the source named graph; actual: " + string.Join(",", graphs));
    }

    [TestMethod]
    public void ShouldExecuteGraphVariableJoinForcingSameGraph()
    {
        //Two patterns sharing the same ?g context must come from the SAME named graph (the shared context
        //is the join key). s1 and s2 are both in g1, s3 alone in g2: pairing ?s and ?s2 within one graph.
        RDFMemoryStore store = BuildNamedGraphsStore();
        DataTable results = RDFSelectQuery.FromString(
            "SELECT ?g ?s ?s2 WHERE { GRAPH ?g { ?s <http://ex/p> ?o . ?s2 <http://ex/p> ?o } }")
            .ApplyToStore(store).SelectResults;

        //g1 contributes the 2x2 cross of {s1,s2}, g2 the 1x1 of {s3}: 5 rows total, all within a single graph
        Assert.AreEqual(5, results.Rows.Count);
        Assert.IsTrue(results.AsEnumerable().All(row =>
            (row.Field<string>("?G") == "http://ex/g1") || (row.Field<string>("?G") == "http://ex/g2")));
    }

    //Sorted "graph|value" pairs of the given columns, for order-independent comparison of the solutions
    private static string[] PairsOf(DataTable results, string graphColumn, string valueColumn)
        => results.AsEnumerable()
                  .Select(row => row[graphColumn] + "|" + row[valueColumn])
                  .OrderBy(pair => pair, System.StringComparer.Ordinal).ToArray();

    [TestMethod]
    public async Task ShouldEnumerateNamedGraphsWithEmptyGraphGroup()
    {
        DataTable results = (await RDFSelectQuery.FromString("SELECT DISTINCT ?g WHERE { GRAPH ?g { } }")
                                                 .ApplyToStoreAsync(BuildNamedGraphsStore())).SelectResults;

        string[] graphs = results.AsEnumerable().Select(row => row.Field<string>("?G")).OrderBy(g => g, System.StringComparer.Ordinal).ToArray();
        CollectionAssert.AreEqual(new[] { "http://ex/g1", "http://ex/g2" }, graphs);
    }

    [TestMethod]
    [DataRow("http://ex/g1", 1)]
    [DataRow("http://ex/missing", 0)]
    public async Task ShouldExecuteEmptyGraphGroupWithFixedIri(string graphName, int expectedRows)
    {
        //The empty group has one solution in a graph of the store and none in a graph the store does not hold
        RDFAskQueryResult askResult = await RDFAskQuery.FromString($"ASK WHERE {{ GRAPH <{graphName}> {{ }} }}")
                                                       .ApplyToStoreAsync(BuildNamedGraphsStore());
        DataTable results = (await RDFSelectQuery.FromString($"SELECT * WHERE {{ GRAPH <{graphName}> {{ VALUES ?x {{ 1 }} }} }}")
                                                 .ApplyToStoreAsync(BuildNamedGraphsStore())).SelectResults;

        Assert.AreEqual(expectedRows == 1, askResult.AskResult);
        Assert.AreEqual(expectedRows, results.Rows.Count);
    }

    [TestMethod]
    public async Task ShouldJoinValuesInsideGraphWithEveryNamedGraph()
    {
        DataTable results = (await RDFSelectQuery.FromString("SELECT ?x ?g WHERE { GRAPH ?g { VALUES ?x { \"a\" \"b\" } } }")
                                                 .ApplyToStoreAsync(BuildNamedGraphsStore())).SelectResults;

        CollectionAssert.AreEqual(new[] { "http://ex/g1|a", "http://ex/g1|b", "http://ex/g2|a", "http://ex/g2|b" }, PairsOf(results, "?G", "?X"));
    }

    [TestMethod]
    public async Task ShouldKeepValuesRowsCompatibleWithTheGraphName()
    {
        //A VALUES row leaving the graph variable UNDEF joins every graph, one naming another graph (or no graph) joins none
        DataTable results = (await RDFSelectQuery.FromString(
            "SELECT ?g ?t WHERE { GRAPH ?g { VALUES (?g ?t) { (UNDEF \"foo\") (<http://ex/g1> \"bar\") (<http://ex/unknown> \"baz\") } } }")
            .ApplyToStoreAsync(BuildNamedGraphsStore())).SelectResults;

        CollectionAssert.AreEqual(new[] { "http://ex/g1|bar", "http://ex/g1|foo", "http://ex/g2|foo" }, PairsOf(results, "?G", "?T"));
    }

    [TestMethod]
    public async Task ShouldEvaluatePropertyPathWithinEachNamedGraph()
    {
        //p/^p pairs the subjects sharing an object: s1 and s2 meet in g1, while s3 (in g2) never meets them across graphs
        DataTable results = (await RDFSelectQuery.FromString("SELECT ?g ?s ?t WHERE { GRAPH ?g { ?s <http://ex/p>/^<http://ex/p> ?t } }")
                                                 .ApplyToStoreAsync(BuildNamedGraphsStore())).SelectResults;

        Assert.AreEqual(5, results.Rows.Count);
        Assert.IsTrue(results.AsEnumerable().All(row => (row.Field<string>("?S") == "http://ex/s3") == (row.Field<string>("?T") == "http://ex/s3")));
        Assert.IsTrue(results.AsEnumerable().All(row => (row.Field<string>("?S") == "http://ex/s3") == (row.Field<string>("?G") == "http://ex/g2")));
    }

    [TestMethod]
    public async Task ShouldApplySubQueryModifiersWithinEachNamedGraph()
    {
        //OFFSET 1 LIMIT 1 over 1, 2, 3 gives 2 once per named graph
        DataTable results = (await RDFSelectQuery.FromString(
            "SELECT ?g ?x WHERE { GRAPH ?g { SELECT ?x { VALUES ?x { \"1\" \"2\" \"3\" } } ORDER BY ?x OFFSET 1 LIMIT 1 } }")
            .ApplyToStoreAsync(BuildNamedGraphsStore())).SelectResults;

        CollectionAssert.AreEqual(new[] { "http://ex/g1|2", "http://ex/g2|2" }, PairsOf(results, "?G", "?X"));
    }

    [TestMethod]
    public async Task ShouldExposeGraphVariableOfGraphScopeToFollowingBind()
    {
        //The graph variable bound by the scope is in scope of the BIND that follows it
        DataTable results = (await RDFSelectQuery.FromString("SELECT ?g ?name WHERE { GRAPH ?g { } BIND(STR(?g) AS ?name) }")
                                                 .ApplyToStoreAsync(BuildNamedGraphsStore())).SelectResults;

        CollectionAssert.AreEqual(new[] { "http://ex/g1|http://ex/g1", "http://ex/g2|http://ex/g2" }, PairsOf(results, "?G", "?NAME"));
    }

    [TestMethod]
    public async Task ShouldIgnoreGraphScopeOnPlainGraph()
    {
        //A lone graph has no named graphs: the GRAPH clause is ignored, as it is for the patterns that carry it
        RDFGraph graph = new RDFGraph();
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("http://ex/s1"), new RDFResource("http://ex/p"), new RDFResource("http://ex/o")));

        DataTable results = (await RDFSelectQuery.FromString("SELECT ?x WHERE { GRAPH ?g { VALUES ?x { \"a\" } } }")
                                                 .ApplyToGraphAsync(graph)).SelectResults;

        Assert.AreEqual(1, results.Rows.Count);
    }

    [TestMethod]
    public async Task ShouldEvaluateNestedGraphOverEveryNamedGraph()
    {
        //Graph(?g, Graph(?h, P)) keeps all the named graphs while ?g changes: every pair of graphs, s1/s2 under h=g1 and s3 under h=g2
        DataTable results = (await RDFSelectQuery.FromString("SELECT ?g ?h ?s WHERE { GRAPH ?g { GRAPH ?h { ?s <http://ex/p> ?o } } }")
                                                 .ApplyToStoreAsync(BuildNamedGraphsStore())).SelectResults;

        string[] solutions = results.AsEnumerable()
                                    .Select(row => row["?G"] + "|" + row["?H"] + "|" + row["?S"])
                                    .OrderBy(solution => solution, System.StringComparer.Ordinal).ToArray();
        CollectionAssert.AreEqual(new[] {
            "http://ex/g1|http://ex/g1|http://ex/s1", "http://ex/g1|http://ex/g1|http://ex/s2", "http://ex/g1|http://ex/g2|http://ex/s3",
            "http://ex/g2|http://ex/g1|http://ex/s1", "http://ex/g2|http://ex/g1|http://ex/s2", "http://ex/g2|http://ex/g2|http://ex/s3" }, solutions);
    }

    [TestMethod]
    [DataRow("SELECT ?g ?h WHERE { GRAPH ?g { GRAPH ?h { } } }", 4)]
    [DataRow("SELECT ?h WHERE { GRAPH <http://ex/g1> { GRAPH ?h { } } }", 2)]
    public async Task ShouldEnumerateNamedGraphsInsideGraphScope(string sparqlQuery, int expectedRows)
    {
        //The inner GRAPH clause enumerates all the named graphs of the store, whichever graph the outer clause made active
        DataTable results = (await RDFSelectQuery.FromString(sparqlQuery).ApplyToStoreAsync(BuildNamedGraphsStore())).SelectResults;

        Assert.AreEqual(expectedRows, results.Rows.Count);
        Assert.AreEqual(2, results.AsEnumerable().Select(row => row["?H"].ToString()).Distinct().Count());
    }

    [TestMethod]
    public async Task ShouldEvaluatePathNextToPatternsWithinEachNamedGraph()
    {
        //g1 { a p b } and g2 { b p c }: within each graph p+ follows only the statements of that graph, so a never reaches c
        RDFResource predicate = new RDFResource("http://ex/p");
        RDFMemoryStore store = new RDFMemoryStore();
        await store.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("http://ex/g1"), new RDFResource("http://ex/a"), predicate, new RDFResource("http://ex/b")));
        await store.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("http://ex/g2"), new RDFResource("http://ex/b"), predicate, new RDFResource("http://ex/c")));

        DataTable results = (await RDFSelectQuery.FromString("SELECT ?g ?z WHERE { GRAPH ?g { ?s <http://ex/p> ?o . ?s <http://ex/p>+ ?z } }")
                                                 .ApplyToStoreAsync(store)).SelectResults;

        CollectionAssert.AreEqual(new[] { "http://ex/g1|http://ex/b", "http://ex/g2|http://ex/c" }, PairsOf(results, "?G", "?Z"));
    }

    [TestMethod]
    public async Task ShouldEvaluateSubSelectOnActiveGraphWithItsOwnVariables()
    {
        //The ?g of the SubSelect is not the graph name: its pattern matches every statement of the active graph (W3C subquery03)
        DataTable results = (await RDFSelectQuery.FromString("SELECT ?g ?x WHERE { GRAPH ?g { { SELECT ?x WHERE { ?x <http://ex/p> ?g } } } }")
                                                 .ApplyToStoreAsync(BuildNamedGraphsStore())).SelectResults;

        CollectionAssert.AreEqual(new[] { "http://ex/g1|http://ex/s1", "http://ex/g1|http://ex/s2", "http://ex/g2|http://ex/s3" }, PairsOf(results, "?G", "?X"));
    }

    [TestMethod]
    public async Task ShouldEvaluateSubSelectNextToPatternsWithinEachNamedGraph()
    {
        //The SubSelect sees the active graph only: s1 and s2 pair within g1, s3 alone within g2, never across graphs
        DataTable results = (await RDFSelectQuery.FromString(
            "SELECT ?g ?s ?t WHERE { GRAPH ?g { ?s <http://ex/p> ?o { SELECT ?t { ?t <http://ex/p> ?u } } } }")
            .ApplyToStoreAsync(BuildNamedGraphsStore())).SelectResults;

        Assert.AreEqual(5, results.Rows.Count);
        Assert.IsTrue(results.AsEnumerable().All(row => (row["?S"].ToString() == "http://ex/s3") == (row["?T"].ToString() == "http://ex/s3")));
    }

    [TestMethod]
    public async Task ShouldEvaluateGraphScopeOnTheStoresOfFederation()
    {
        //The named graphs of a federation are the contexts of its stores, nested federations included
        RDFMemoryStore firstStore = new RDFMemoryStore();
        RDFMemoryStore secondStore = new RDFMemoryStore();
        foreach (RDFQuadruple quadruple in BuildNamedGraphsStore())
            await (quadruple.Context.ToString() == "http://ex/g1" ? firstStore : secondStore).AddQuadrupleAsync(quadruple);
        RDFFederation federation = new RDFFederation().AddStore(firstStore).AddFederation(new RDFFederation().AddStore(secondStore));

        DataTable results = (await RDFSelectQuery.FromString("SELECT ?g ?x WHERE { GRAPH ?g { VALUES ?x { \"a\" } } }")
                                                 .ApplyToFederationAsync(federation)).SelectResults;

        CollectionAssert.AreEqual(new[] { "http://ex/g1|a", "http://ex/g2|a" }, PairsOf(results, "?G", "?X"));
    }

    [TestMethod]
    public async Task ShouldEvaluateNestedGraphOnFederation()
    {
        //Inside the scope of ?g the patterns of the inner GRAPH clause look for ?h among the named graphs of the federation
        RDFFederation federation = new RDFFederation().AddStore(BuildNamedGraphsStore());

        DataTable results = (await RDFSelectQuery.FromString("SELECT ?g ?h ?s WHERE { GRAPH ?g { GRAPH ?h { ?s <http://ex/p> ?o } } }")
                                                 .ApplyToFederationAsync(federation)).SelectResults;

        Assert.AreEqual(6, results.Rows.Count);
    }

    [TestMethod]
    public async Task ShouldFindNoNamedGraphInFederationOfGraphs()
    {
        //A federation of graphs holds no named graph: Graph(?g, P) has no solution there
        RDFGraph graph = new RDFGraph();
        await graph.AddTripleAsync(new RDFTriple(new RDFResource("http://ex/s1"), new RDFResource("http://ex/p"), new RDFResource("http://ex/o")));

        DataTable results = (await RDFSelectQuery.FromString("SELECT ?g ?x WHERE { GRAPH ?g { VALUES ?x { \"a\" } } }")
                                                 .ApplyToFederationAsync(new RDFFederation().AddGraph(graph))).SelectResults;

        Assert.AreEqual(0, results.Rows.Count);
    }
    #endregion
}
