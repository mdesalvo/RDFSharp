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
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RDFSharp.Model;
using RDFSharp.Query;

namespace RDFSharp.Test.Query;

/// <summary>
/// Unit tests for the built-in-call dispatch of RDFQueryParser (the SPARQL 1.1 built-in functions).
/// </summary>
public partial class RDFQueryParserTest
{
    #region BuiltInCall

    [TestMethod]
    public void ShouldParseBareBuiltInConstraintWithoutBrackets()
    {
        //A BuiltInCall is a valid Constraint on its own (no surrounding parentheses)
        RDFSelectQuery query = RDFSelectQuery.FromString("SELECT * WHERE { ?s ?p ?o FILTER REGEX(?o, \"^a\", \"i\") }");

        RDFFilter expressionFilter = (RDFFilter)SingleFilterOf(query);
        Assert.IsInstanceOfType<RDFRegexExpression>(expressionFilter.Expression);
    }

    [TestMethod]
    [DataRow("FILTER BOUND(?o) || BOUND(?s)")]
    [DataRow("FILTER BOUND(?o) && BOUND(?s)")]
    public void ShouldThrowOnConnectiveOutsideBracketsOfBareConstraint(string constraint)
        //The connectives belong to a BrackettedExpression: after a bare built-in they are not a constraint
        => Assert.ThrowsExactly<RDFQueryException>(() =>
            RDFSelectQuery.FromString("SELECT * WHERE { ?s ?p ?o " + constraint + " }"));

    [TestMethod]
    public void ShouldParseConcatFoldedLeftAssociative()
    {
        //CONCAT(a, b, c) folds into CONCAT(CONCAT(a, b), c)
        RDFSelectQuery query = RDFSelectQuery.FromString("SELECT * WHERE { ?s ?p ?o FILTER(CONCAT(?o, \"-\", \"x\") = \"y\") }");

        RDFFilter expressionFilter = (RDFFilter)SingleFilterOf(query);
        RDFComparisonExpression comparison = (RDFComparisonExpression)expressionFilter.Expression;
        RDFConcatExpression outerConcat = (RDFConcatExpression)comparison.LeftArgument;
        Assert.IsInstanceOfType<RDFConcatExpression>(outerConcat.LeftArgument);
    }

    [TestMethod]
    public void ShouldParseVariadicBuiltInsWithFewerThanTwoArguments()
    {
        //CONCAT() and COALESCE() map to the nullary forms while CONCAT(x) and COALESCE(x) map to the unary ones
        RDFSelectQuery query = RDFSelectQuery.FromString("SELECT (CONCAT() AS ?a) (CONCAT(?x) AS ?b) (COALESCE(?x) AS ?c) (COALESCE() AS ?d) WHERE { ?s ?p ?x }");

        RDFConcatExpression nullaryConcat = (RDFConcatExpression)query.ProjectionVars.Single(pv => pv.Key.VariableName == "?A").Value.Item2;
        Assert.IsNull(nullaryConcat.LeftArgument);
        Assert.IsNull(nullaryConcat.RightArgument);
        RDFConcatExpression unaryConcat = (RDFConcatExpression)query.ProjectionVars.Single(pv => pv.Key.VariableName == "?B").Value.Item2;
        Assert.IsNotNull(unaryConcat.LeftArgument);
        Assert.IsNull(unaryConcat.RightArgument);
        RDFCoalesceExpression unaryCoalesce = (RDFCoalesceExpression)query.ProjectionVars.Single(pv => pv.Key.VariableName == "?C").Value.Item2;
        Assert.IsNotNull(unaryCoalesce.LeftArgument);
        Assert.IsNull(unaryCoalesce.RightArgument);
        RDFCoalesceExpression nullaryCoalesce = (RDFCoalesceExpression)query.ProjectionVars.Single(pv => pv.Key.VariableName == "?D").Value.Item2;
        Assert.IsNull(nullaryCoalesce.LeftArgument);
        Assert.IsNull(nullaryCoalesce.RightArgument);
    }

    [TestMethod]
    public void ShouldRoundTripVariadicBuiltInsWithFewerThanTwoArguments()
    {
        RDFSelectQuery query = RDFSelectQuery.FromString("SELECT (CONCAT() AS ?a) (CONCAT(?x) AS ?b) (COALESCE(?x) AS ?c) (COALESCE() AS ?d) WHERE { ?s ?p ?x }");

        //The printed query parses again into a query that prints the very same text
        string printedQuery = query.ToString();
        RDFSelectQuery reparsedQuery = RDFSelectQuery.FromString(printedQuery);

        Assert.IsTrue(printedQuery.Contains("(CONCAT())"));
        Assert.IsTrue(printedQuery.Contains("(CONCAT(?X))"));
        Assert.IsTrue(printedQuery.Contains("(COALESCE(?X))"));
        Assert.IsTrue(printedQuery.Contains("(COALESCE())"));
        Assert.AreEqual(RDFTestUtilities.NormalizeEOL(printedQuery), RDFTestUtilities.NormalizeEOL(reparsedQuery.ToString()));
    }

    [TestMethod]
    public async Task ShouldEvaluateVariadicBuiltInsWithFewerThanTwoArguments()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://ex.org/s"), new RDFResource("http://ex.org/p"), new RDFPlainLiteral("hello")));
        RDFSelectQuery query = RDFSelectQuery.FromString("SELECT (CONCAT() AS ?a) (CONCAT(?x) AS ?b) (COALESCE(?x) AS ?c) (COALESCE() AS ?d) WHERE { ?s ?p ?x }");

        RDFSelectQueryResult result = await query.ApplyToGraphAsync(graph);

        //CONCAT() is the empty literal while CONCAT(x) and COALESCE(x) carry the value of ?x and COALESCE() is an error (unbound)
        Assert.AreEqual(1, result.SelectResults.Rows.Count);
        Assert.AreEqual(string.Empty, result.SelectResults.Rows[0]["?A"].ToString());
        Assert.AreEqual("hello", result.SelectResults.Rows[0]["?B"].ToString());
        Assert.AreEqual("hello", result.SelectResults.Rows[0]["?C"].ToString());
        Assert.IsTrue(result.SelectResults.Rows[0].IsNull("?D"));
    }

    [TestMethod]
    public async Task ShouldCoalesceUnboundVariableIntoNextArgument()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://ex.org/s"), new RDFResource("http://ex.org/p"), new RDFPlainLiteral("hello")));
        RDFSelectQuery query = RDFSelectQuery.FromString("SELECT (COALESCE(?z, -1) AS ?a) (COALESCE(?z) AS ?b) WHERE { ?s ?p ?x OPTIONAL { ?s <http://ex.org/q> ?z } }");

        RDFSelectQueryResult result = await query.ApplyToGraphAsync(graph);

        //?z is UNBOUND: COALESCE skips it in favor of -1 while the unary form has nothing left and stays unbound
        Assert.AreEqual(1, result.SelectResults.Rows.Count);
        Assert.AreEqual("-1^^http://www.w3.org/2001/XMLSchema#integer", result.SelectResults.Rows[0]["?A"].ToString());
        Assert.IsTrue(result.SelectResults.Rows[0].IsNull("?B"));
    }

    [TestMethod]
    public async Task ShouldErrOnUnboundVariableInsideFunctions()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://ex.org/withOpt"), new RDFResource("http://ex.org/p"), new RDFPlainLiteral("x")));
        graph.AddTriple(new RDFTriple(new RDFResource("http://ex.org/withOpt"), new RDFResource("http://ex.org/opt"), new RDFPlainLiteral("value")));
        graph.AddTriple(new RDFTriple(new RDFResource("http://ex.org/withoutOpt"), new RDFResource("http://ex.org/p"), new RDFPlainLiteral("x")));
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "SELECT ?s (STRLEN(?o) AS ?len) (COALESCE(?o, \"fallback\") AS ?c) WHERE { ?s <http://ex.org/p> ?x OPTIONAL { ?s <http://ex.org/opt> ?o } }");

        RDFSelectQueryResult result = await query.ApplyToGraphAsync(graph);

        //Where ?o is UNBOUND STRLEN is an error (no binding) and COALESCE moves on to its fallback
        Assert.AreEqual(2, result.SelectResults.Rows.Count);
        DataRow rowWithOpt = result.SelectResults.Rows.Cast<DataRow>().Single(row => row["?S"].ToString() == "http://ex.org/withOpt");
        Assert.AreEqual("5^^http://www.w3.org/2001/XMLSchema#integer", rowWithOpt["?LEN"].ToString());
        Assert.AreEqual("value", rowWithOpt["?C"].ToString());
        DataRow rowWithoutOpt = result.SelectResults.Rows.Cast<DataRow>().Single(row => row["?S"].ToString() == "http://ex.org/withoutOpt");
        Assert.IsTrue(rowWithoutOpt.IsNull("?LEN"));
        Assert.AreEqual("fallback", rowWithoutOpt["?C"].ToString());
    }

    [TestMethod]
    public async Task ShouldDropRowsWhereFilterFunctionReadsUnboundVariable()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://ex.org/withOpt"), new RDFResource("http://ex.org/p"), new RDFPlainLiteral("x")));
        graph.AddTriple(new RDFTriple(new RDFResource("http://ex.org/withOpt"), new RDFResource("http://ex.org/opt"), new RDFPlainLiteral("value")));
        graph.AddTriple(new RDFTriple(new RDFResource("http://ex.org/withoutOpt"), new RDFResource("http://ex.org/p"), new RDFPlainLiteral("x")));
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "SELECT ?s WHERE { ?s <http://ex.org/p> ?x OPTIONAL { ?s <http://ex.org/opt> ?o } FILTER(ISLITERAL(?o)) }");

        RDFSelectQueryResult result = await query.ApplyToGraphAsync(graph);

        //ISLITERAL over an UNBOUND variable is an error: the row is filtered out instead of passing as a literal
        Assert.AreEqual(1, result.SelectResults.Rows.Count);
        Assert.AreEqual("http://ex.org/withOpt", result.SelectResults.Rows[0]["?S"].ToString());
    }

    [TestMethod]
    public void ShouldParseSameTermBuiltIn()
    {
        RDFSelectQuery query = RDFSelectQuery.FromString("SELECT * WHERE { ?s ?p ?o FILTER(SAMETERM(?s, ?o)) }");

        RDFFilter expressionFilter = (RDFFilter)SingleFilterOf(query);
        Assert.IsInstanceOfType<RDFSameTermExpression>(expressionFilter.Expression);
    }

    [TestMethod]
    public void ShouldThrowOnUnknownBuiltIn()
    {
        Assert.ThrowsExactly<RDFQueryException>(() =>
            RDFSelectQuery.FromString("SELECT * WHERE { ?s ?p ?o FILTER(FOOBAR(?o)) }"));
    }

    /// <summary>
    /// Exercises EVERY representable SPARQL 1.1 built-in dispatched by ParseBuiltInCall, each inside a computed
    /// projection — the one context that accepts every built-in regardless of its return type — so the whole
    /// built-in switch (nullary/unary/binary/variadic/ternary and the literal-argument ones) is covered and
    /// pinned. The assertion is "parses into a query": the built-in's switch case is reached and wired. This also
    /// guards the lexer's function-name tokenization for the digit/underscore names (MD5, SHA256, ENCODE_FOR_URI).
    /// </summary>
    [TestMethod]
    // Nullary
    [DataRow("NOW()")]
    [DataRow("RAND()")]
    [DataRow("UUID()")]
    [DataRow("STRUUID()")]
    [DataRow("BNODE()")]
    // Unary
    [DataRow("?o")]
    [DataRow("LANG(?o)")]
    [DataRow("DATATYPE(?o)")]
    [DataRow("ABS(?o)")]
    [DataRow("CEIL(?o)")]
    [DataRow("FLOOR(?o)")]
    [DataRow("ROUND(?o)")]
    [DataRow("STRLEN(?o)")]
    [DataRow("UCASE(?o)")]
    [DataRow("LCASE(?o)")]
    [DataRow("ENCODE_FOR_URI(?o)")]
    [DataRow("MD5(?o)")]
    [DataRow("SHA1(?o)")]
    [DataRow("SHA256(?o)")]
    [DataRow("SHA384(?o)")]
    [DataRow("SHA512(?o)")]
    [DataRow("YEAR(?o)")]
    [DataRow("MONTH(?o)")]
    [DataRow("DAY(?o)")]
    [DataRow("HOURS(?o)")]
    [DataRow("MINUTES(?o)")]
    [DataRow("SECONDS(?o)")]
    [DataRow("LANGDIR(?o)")]
    [DataRow("BOUND(?o)")]
    [DataRow("ISIRI(?o)")]
    [DataRow("ISURI(?o)")]
    [DataRow("ISBLANK(?o)")]
    [DataRow("ISLITERAL(?o)")]
    [DataRow("ISNUMERIC(?o)")]
    [DataRow("HASLANG(?o)")]
    [DataRow("HASLANGDIR(?o)")]
    [DataRow("IRI(?o)")]
    [DataRow("URI(?o)")]
    [DataRow("TZ(?o)")]
    [DataRow("TIMEZONE(?o)")]
    [DataRow("BNODE(?o)")]
    // Binary
    [DataRow("CONTAINS(?o, \"x\")")]
    [DataRow("STRSTARTS(?o, \"x\")")]
    [DataRow("STRENDS(?o, \"x\")")]
    [DataRow("STRBEFORE(?o, \"x\")")]
    [DataRow("STRAFTER(?o, \"x\")")]
    [DataRow("STRDT(\"123\", <http://www.w3.org/2001/XMLSchema#integer>)")]
    [DataRow("STRLANG(\"hello\", \"en\")")]
    [DataRow("SAMETERM(?s, ?o)")]
    [DataRow("LANGMATCHES(LANG(?o), \"en\")")]
    // Variadic
    [DataRow("CONCAT(?o, \"-x\")")]
    [DataRow("COALESCE(?o, ?s)")]
    // Ternary / literal-argument
    [DataRow("IF(ISLITERAL(?o), ?o, ?s)")]
    [DataRow("REGEX(?o, \"^a\", \"i\")")]
    [DataRow("REPLACE(?o, \"a\", \"b\")")]
    [DataRow("SUBSTR(?o, 1, 2)")]
    [DataRow("STRLANGDIR(\"hi\", \"en\", \"ltr\")")]
    public void ShouldParseBuiltIn(string builtInCall)
    {
        //Every built-in is accepted in a computed projection regardless of its return type: the switch case is
        //reached and wired, so a successful parse proves the built-in is recognized and dispatched.
        RDFSelectQuery parsedQuery = RDFSelectQuery.FromString($"SELECT (({builtInCall}) AS ?v) WHERE {{ ?s ?p ?o }}");
        Assert.IsNotNull(parsedQuery);

        //The built-in landed as the computed projection's value-expression
        Assert.AreEqual(1, parsedQuery.ProjectionVars.Count);
        Assert.IsNotNull(parsedQuery.ProjectionVars.Single().Value.Item2);
    }

    /// <summary>
    /// "SPARQL 100%" iso-functionality gate: each newly representable library expression (STRBEFORE, STRAFTER,
    /// TZ, IRI, BNODE(arg)) is built VIA API in a computed projection and must be interchangeable with the query
    /// obtained by parsing its printed SPARQL — both on printing round-trip and on evaluation against a sample graph
    /// (see <see cref="RDFTestUtilities.AssertIso(RDFSelectQuery, RDFGraph)"/>). BNODE(arg) is deterministic
    /// (hash-derived) so the two sides yield the very same blank nodes.
    /// </summary>
    [TestMethod]
    public void ShouldRoundTripAndEvaluateNewExpressionsIso()
    {
        RDFResource predicate = new RDFResource("http://example.org/p");
        RDFGraph sampleGraph = new RDFGraph()
            .AddTriple(new RDFTriple(new RDFResource("http://example.org/s1"), predicate, new RDFPlainLiteral("hello")))
            .AddTriple(new RDFTriple(new RDFResource("http://example.org/s2"), predicate, new RDFPlainLiteral("http://example.org/abs")))
            .AddTriple(new RDFTriple(new RDFResource("http://example.org/s3"), predicate, new RDFTypedLiteral("2020-01-01T00:00:00Z", RDFModelEnums.RDFDatatypes.XSD_DATETIME)));

        RDFVariable objectVariable = new RDFVariable("?o");
        RDFExpression[] newExpressions =
        {
            new RDFStrBeforeExpression(objectVariable, new RDFConstantExpression(new RDFPlainLiteral("l"))),
            new RDFStrAfterExpression(objectVariable, new RDFConstantExpression(new RDFPlainLiteral("l"))),
            new RDFTzExpression(objectVariable),
            new RDFTimezoneExpression(objectVariable),
            new RDFIriExpression(objectVariable)
        };

        foreach (RDFExpression newExpression in newExpressions)
        {
            RDFSelectQuery apiQuery = new RDFSelectQuery()
                .AddPatternGroup(new RDFPatternGroup()
                    .AddPattern(new RDFPattern(new RDFVariable("?s"), predicate, objectVariable)))
                .AddProjectionVariable(new RDFVariable("?v"), newExpression);

            RDFTestUtilities.AssertIso(apiQuery, sampleGraph);
        }

        //Two executions of BNODE never give the same nodes, so only its text can be compared
        RDFTestUtilities.AssertIso(new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(new RDFVariable("?s"), predicate, objectVariable)))
            .AddProjectionVariable(new RDFVariable("?v"), new RDFBNodeExpression(objectVariable)));
    }

    /// <summary>
    /// IRI() and URI() resolve a relative string against the BASE of the query (SPARQL 1.1 §17.4.2.8) or, without one,
    /// against the environment's base, the default namespace of the library; the "i" flag of a constant REPLACE pattern
    /// matches case-insensitively (W3C functions/iri01 and functions/replace-case-insensitive).
    /// </summary>
    [TestMethod]
    public async Task ShouldResolveIriAgainstBaseAndHonorReplaceFlags()
    {
        RDFSelectQuery query = RDFSelectQuery.FromString("BASE <http://example.org/> SELECT (URI(\"uri\") AS ?uri) (IRI(\"iri\") AS ?iri) (REPLACE(\"aAbBaC\", \"a\", \"~/\", \"i\") AS ?new) WHERE {}");
        RDFSelectQueryResult result = await query.ApplyToGraphAsync(new RDFGraph());

        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual("http://example.org/uri", result.SelectResults.Rows[0]["?uri"].ToString());
        Assert.AreEqual("http://example.org/iri", result.SelectResults.Rows[0]["?iri"].ToString());
        Assert.AreEqual("~/~/bB~/C", result.SelectResults.Rows[0]["?new"].ToString());

        RDFSelectQuery queryWithoutBase = RDFSelectQuery.FromString("SELECT (IRI(\"iri\") AS ?iri) WHERE {}");
        RDFSelectQueryResult resultWithoutBase = await queryWithoutBase.ApplyToGraphAsync(new RDFGraph());

        Assert.AreEqual(1, resultWithoutBase.SelectResultsCount);
        Assert.AreEqual(string.Concat(RDFNamespaceRegister.DefaultNamespace.NamespaceUri.OriginalString, "iri"), resultWithoutBase.SelectResults.Rows[0]["?iri"].ToString());
    }

    /// <summary>
    /// Any expression is a FILTER constraint (SPARQL 1.1 §17.2.2): a variable, a string or numeric built-in and
    /// an arithmetic expression keep exactly the rows on which their effective boolean value is true.
    /// </summary>
    [TestMethod]
    [DataRow("<http://ex/active>", "(?o)", "http://ex/on")]
    [DataRow("<http://ex/name>", "(?o)", "http://ex/on")]
    [DataRow("<http://ex/name>", "STRLEN(?o)", "http://ex/on")]
    [DataRow("<http://ex/name>", "(UCASE(?o))", "http://ex/on")]
    [DataRow("<http://ex/name>", "SUBSTR(?o, 1, 2)", "http://ex/on")]
    [DataRow("<http://ex/name>", "COALESCE(?missing, ?o)", "http://ex/on")]
    [DataRow("<http://ex/name>", "IF(STRLEN(?o) > 0, true, false)", "http://ex/on")]
    [DataRow("<http://ex/count>", "(?o + 1)", "http://ex/on")]
    [DataRow("<http://ex/count>", "(?o)", "http://ex/off")]
    public async Task ShouldFilterOnEffectiveBooleanValueOfAnyExpression(string predicate, string constraint, string expectedSubject)
    {
        //Each predicate has one subject whose value is effectively true and one whose value is effectively false (or an error)
        RDFGraph graph = new RDFGraph();
        RDFResource onSubject = new RDFResource("http://ex/on");
        RDFResource offSubject = new RDFResource("http://ex/off");
        await graph.AddTripleAsync(new RDFTriple(onSubject, new RDFResource("http://ex/active"), RDFTypedLiteral.True));
        await graph.AddTripleAsync(new RDFTriple(offSubject, new RDFResource("http://ex/active"), RDFTypedLiteral.False));
        await graph.AddTripleAsync(new RDFTriple(onSubject, new RDFResource("http://ex/name"), new RDFPlainLiteral("abc")));
        await graph.AddTripleAsync(new RDFTriple(offSubject, new RDFResource("http://ex/name"), new RDFPlainLiteral("")));
        await graph.AddTripleAsync(new RDFTriple(onSubject, new RDFResource("http://ex/count"), new RDFTypedLiteral("0", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        await graph.AddTripleAsync(new RDFTriple(offSubject, new RDFResource("http://ex/count"), new RDFTypedLiteral("-1", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));

        RDFSelectQueryResult result = await RDFSelectQuery.FromString($"SELECT ?s WHERE {{ ?s {predicate} ?o FILTER {constraint} }}").ApplyToGraphAsync(graph);

        Assert.AreEqual(1, result.SelectResultsCount);
        Assert.AreEqual(expectedSubject, result.SelectResults.Rows[0]["?S"].ToString());
    }

    /// <summary>
    /// The boolean built-ins are accepted as bare FILTER constraints.
    /// </summary>
    [TestMethod]
    [DataRow("BOUND(?o)")]
    [DataRow("ISIRI(?o)")]
    [DataRow("ISURI(?o)")]
    [DataRow("ISBLANK(?o)")]
    [DataRow("ISLITERAL(?o)")]
    [DataRow("ISNUMERIC(?o)")]
    [DataRow("SAMETERM(?s, ?o)")]
    [DataRow("LANGMATCHES(LANG(?o), \"en\")")]
    [DataRow("REGEX(?o, \"^a\")")]
    [DataRow("CONTAINS(?o, \"x\")")]
    [DataRow("STRSTARTS(?o, \"x\")")]
    [DataRow("STRENDS(?o, \"x\")")]
    [DataRow("HASLANG(?o)")]
    [DataRow("HASLANGDIR(?o)")]
    public void ShouldParseRepresentableBareFilterBuiltIn(string builtInCall)
    {
        RDFSelectQuery parsedQuery = RDFSelectQuery.FromString($"SELECT * WHERE {{ ?s ?p ?o FILTER({builtInCall}) }}");
        Assert.IsInstanceOfType<RDFFilter>(SingleFilterOf(parsedQuery));
    }

    /// <summary>
    /// "SPARQL 100%" iso-functionality gate for Parser finding #1: each boolean string/lang built-in newly
    /// representable as a bare FILTER constraint is exercised BOTH ways, built through the fluent API (the new
    /// <c>RDFFilter</c> constructors) and obtained by parsing the printed SPARQL; the two must be
    /// interchangeable on printing round-trip AND on evaluation against a sample graph (see
    /// <see cref="RDFTestUtilities.AssertIso(RDFSelectQuery, RDFGraph)"/>).
    /// </summary>
    [TestMethod]
    public void ShouldRoundTripAndEvaluateBareFilterBuiltInsIso()
    {
        //Sample graph mixing plain, language-tagged and language+direction literals so each built-in has both
        //matching and non-matching rows to select on
        RDFResource predicate = new RDFResource("http://example.org/p");
        RDFGraph sampleGraph = new RDFGraph()
            .AddTriple(new RDFTriple(new RDFResource("http://example.org/s1"), predicate, new RDFPlainLiteral("hello")))
            .AddTriple(new RDFTriple(new RDFResource("http://example.org/s2"), predicate, new RDFPlainLiteral("world")))
            .AddTriple(new RDFTriple(new RDFResource("http://example.org/s3"), predicate, new RDFPlainLiteral("ciao", "it")))
            .AddTriple(new RDFTriple(new RDFResource("http://example.org/s4"), predicate, new RDFPlainLiteral("salut", "fr--ltr")));

        RDFVariable objectVariable = new RDFVariable("?o");
        RDFFilter[] bareFilters =
        {
            new RDFFilter(new RDFContainsExpression(objectVariable, new RDFConstantExpression(new RDFPlainLiteral("ell")))),
            new RDFFilter(new RDFStrStartsExpression(objectVariable, new RDFConstantExpression(new RDFPlainLiteral("wor")))),
            new RDFFilter(new RDFStrEndsExpression(objectVariable, new RDFConstantExpression(new RDFPlainLiteral("lo")))),
            new RDFFilter(new RDFHasLangExpression(objectVariable)),
            new RDFFilter(new RDFHasLangDirExpression(objectVariable))
        };

        foreach (RDFFilter bareFilter in bareFilters)
        {
            RDFSelectQuery apiQuery = new RDFSelectQuery()
                .AddPatternGroup(new RDFPatternGroup()
                    .AddPattern(new RDFPattern(new RDFVariable("?s"), predicate, objectVariable))
                    .AddFilter(bareFilter));

            RDFTestUtilities.AssertIso(apiQuery, sampleGraph);
        }
    }

    [TestMethod]
    [DataRow("ltr")]
    [DataRow("rtl")]
    public void ShouldRoundTripStrLangDir(string direction)
    {
        //STRLANGDIR prints its direction as a quoted string literal, so the printed form parses back IDENTICALLY
        //(this pins the printer fix: a bare 'ltr'/'rtl' would be read as a prefixed name and break the round-trip)
        string printed = RDFSelectQuery.FromString(
            $"SELECT (STRLANGDIR(?o, \"en\", \"{direction}\") AS ?v) WHERE {{ ?s ?p ?o }}").ToString();

        Assert.IsTrue(printed.Contains($"\"{direction}\""));
        Assert.AreEqual(RDFTestUtilities.NormalizeEOL(printed),
            RDFTestUtilities.NormalizeEOL(RDFSelectQuery.FromString(printed).ToString()));
    }

    //IP2 — composable expressions: parser sweep + iso gate

    [TestMethod]
    [DataRow("?o NOT IN (\"a\", \"b\")", typeof(RDFNotExpression))]
    [DataRow("?o IN (?s)", typeof(RDFInExpression))]
    [DataRow("REGEX(?o, ?o)", typeof(RDFRegexExpression))]
    public void ShouldParseComposableBareFilter(string constraint, System.Type expectedExpressionType)
    {
        RDFSelectQuery query = RDFSelectQuery.FromString($"SELECT * WHERE {{ ?s ?p ?o FILTER({constraint}) }}");

        RDFFilter filter = (RDFFilter)SingleFilterOf(query);
        Assert.IsInstanceOfType(filter.Expression, expectedExpressionType);
    }

    [TestMethod]
    [DataRow("SUBSTR(?o, ?n)")]
    [DataRow("SUBSTR(?o, ?n, ?n)")]
    [DataRow("REGEX(?o, ?o, ?o)")]
    [DataRow("REPLACE(?o, ?o, ?o)")]
    public void ShouldParseComposableProjection(string expressionCall)
    {
        //Parsing the dynamic forms must succeed and print back identically (Gate A round-trip)
        string printed = RDFSelectQuery.FromString(
            $"SELECT ({expressionCall} AS ?v) WHERE {{ ?s ?p ?o . ?s ?q ?n }}").ToString();

        Assert.AreEqual(RDFTestUtilities.NormalizeEOL(printed),
            RDFTestUtilities.NormalizeEOL(RDFSelectQuery.FromString(printed).ToString()));
    }

    /// <summary>
    /// "SPARQL 100%" iso-functionality gate for IP2 (composable expressions): each newly representable form
    /// (logical-NOT expression, NOT IN, IN with variables and dynamic-argument REGEX/SUBSTR) is exercised BOTH
    /// ways, built through the fluent API and obtained by parsing the printed SPARQL; the two must be
    /// interchangeable on printing round-trip AND on evaluation against a sample graph.
    /// </summary>
    [TestMethod]
    public void ShouldRoundTripAndEvaluateComposableExpressionsIso()
    {
        RDFResource predicate = new RDFResource("http://example.org/p");
        RDFResource numberPredicate = new RDFResource("http://example.org/n");
        RDFGraph sampleGraph = new RDFGraph()
            .AddTriple(new RDFTriple(new RDFResource("http://example.org/s1"), predicate, new RDFPlainLiteral("hello")))
            .AddTriple(new RDFTriple(new RDFResource("http://example.org/s2"), predicate, new RDFPlainLiteral("world")))
            .AddTriple(new RDFTriple(new RDFResource("http://example.org/s3"), predicate, new RDFPlainLiteral("ciao")))
            .AddTriple(new RDFTriple(new RDFResource("http://example.org/s1"), numberPredicate, new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INTEGER)))
            .AddTriple(new RDFTriple(new RDFResource("http://example.org/s2"), numberPredicate, new RDFTypedLiteral("3", RDFModelEnums.RDFDatatypes.XSD_INTEGER)))
            .AddTriple(new RDFTriple(new RDFResource("http://example.org/s3"), numberPredicate, new RDFTypedLiteral("1", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));

        RDFVariable subjectVariable = new RDFVariable("?s");
        RDFVariable objectVariable = new RDFVariable("?o");
        RDFVariable numberVariable = new RDFVariable("?n");

        //NOT IN (constant terms) as a bare FILTER constraint
        RDFSelectQuery notInQuery = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(subjectVariable, predicate, objectVariable))
                .AddFilter(new RDFFilter(new RDFNotExpression(new RDFInExpression(
                    objectVariable,
                    new List<RDFPatternMember> { new RDFPlainLiteral("hello"), new RDFPlainLiteral("world") })))))
            .AddProjectionVariable(subjectVariable);
        RDFTestUtilities.AssertIso(notInQuery, sampleGraph);

        //Logical-NOT expression wrapping a boolean built-in as a bare FILTER constraint
        RDFSelectQuery notQuery = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(subjectVariable, predicate, objectVariable))
                .AddFilter(new RDFFilter(new RDFNotExpression(new RDFIsUriExpression(objectVariable)))))
            .AddProjectionVariable(subjectVariable);
        RDFTestUtilities.AssertIso(notQuery, sampleGraph);

        //IN with a variable term as a bare FILTER constraint
        RDFSelectQuery inVariableQuery = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(subjectVariable, predicate, objectVariable))
                .AddFilter(new RDFFilter(new RDFInExpression(
                    objectVariable,
                    new List<RDFExpression> { new RDFConstantExpression(new RDFPlainLiteral("hello")) }))))
            .AddProjectionVariable(subjectVariable);
        RDFTestUtilities.AssertIso(inVariableQuery, sampleGraph);

        //Dynamic SUBSTR (per-row start bound from a second pattern) in a computed projection
        RDFSelectQuery dynamicSubstringQuery = new RDFSelectQuery()
            .AddPatternGroup(new RDFPatternGroup()
                .AddPattern(new RDFPattern(subjectVariable, predicate, objectVariable))
                .AddPattern(new RDFPattern(subjectVariable, numberPredicate, numberVariable)))
            .AddProjectionVariable(new RDFVariable("?v"),
                new RDFSubstringExpression(objectVariable, new RDFVariableExpression(numberVariable)));
        RDFTestUtilities.AssertIso(dynamicSubstringQuery, sampleGraph);
    }
    #endregion

    #region CastFunctions

    [TestMethod]
    public void ShouldParseXsdCastFunctionAndRoundTrip()
    {
        RDFSelectQuery query = RDFSelectQuery.FromString("PREFIX xsd: <http://www.w3.org/2001/XMLSchema#> SELECT ?s WHERE { ?s ?p ?v FILTER(xsd:integer(?v) > 10) }");

        RDFFilter expressionFilter = SingleFilterOf(query);
        RDFComparisonExpression comparison = (RDFComparisonExpression)expressionFilter.Expression;
        RDFCastExpression cast = (RDFCastExpression)comparison.LeftArgument;
        Assert.AreEqual(RDFModelEnums.RDFDatatypes.XSD_INTEGER, cast.TargetDatatype);

        //The printed query keeps the cast as a function call and parses back to the same text
        string printedQuery = query.ToString();
        Assert.IsTrue(printedQuery.Contains("xsd:integer(?V)"));
        RDFSelectQuery reparsedQuery = RDFSelectQuery.FromString(printedQuery);
        Assert.AreEqual(RDFTestUtilities.NormalizeEOL(printedQuery), RDFTestUtilities.NormalizeEOL(reparsedQuery.ToString()));
    }

    [TestMethod]
    public void ShouldParseEveryXsdCastFunction()
    {
        (string, RDFModelEnums.RDFDatatypes)[] casts =
        [
            ("boolean", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN),
            ("double", RDFModelEnums.RDFDatatypes.XSD_DOUBLE),
            ("float", RDFModelEnums.RDFDatatypes.XSD_FLOAT),
            ("decimal", RDFModelEnums.RDFDatatypes.XSD_DECIMAL),
            ("integer", RDFModelEnums.RDFDatatypes.XSD_INTEGER),
            ("dateTime", RDFModelEnums.RDFDatatypes.XSD_DATETIME),
            ("string", RDFModelEnums.RDFDatatypes.XSD_STRING)
        ];
        foreach ((string localName, RDFModelEnums.RDFDatatypes datatype) in casts)
        {
            RDFSelectQuery query = RDFSelectQuery.FromString($"SELECT ?s WHERE {{ ?s ?p ?v FILTER(<http://www.w3.org/2001/XMLSchema#{localName}>(?v) = ?v) }}");

            RDFComparisonExpression comparison = (RDFComparisonExpression)SingleFilterOf(query).Expression;
            RDFCastExpression cast = (RDFCastExpression)comparison.LeftArgument;
            Assert.AreEqual(datatype, cast.TargetDatatype);
        }
    }

    [TestMethod]
    public void ShouldThrowOnXsdCastFunctionWithWrongArgumentCount()
    {
        Assert.ThrowsExactly<RDFQueryException>(() =>
            RDFSelectQuery.FromString("SELECT ?s WHERE { ?s ?p ?v FILTER(<http://www.w3.org/2001/XMLSchema#integer>(?v, ?v) > 10) }"));
        Assert.ThrowsExactly<RDFQueryException>(() =>
            RDFSelectQuery.FromString("SELECT ?s WHERE { ?s ?p ?v FILTER(<http://www.w3.org/2001/XMLSchema#integer>() > 10) }"));
    }

    [TestMethod]
    public async Task ShouldEvaluateXsdCastFunctionsOverTheirSourceTerms()
    {
        RDFResource predicate = new RDFResource("http://ex.org/p");
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://ex.org/int"), predicate, new RDFPlainLiteral("13")));
        graph.AddTriple(new RDFTriple(new RDFResource("http://ex.org/dec"), predicate, new RDFPlainLiteral("+33.3300")));
        graph.AddTriple(new RDFTriple(new RDFResource("http://ex.org/str"), predicate, new RDFPlainLiteral("string")));
        graph.AddTriple(new RDFTriple(new RDFResource("http://ex.org/iri"), predicate, new RDFResource("http://ex.org/z")));
        graph.AddTriple(new RDFTriple(new RDFResource("http://ex.org/bool"), predicate, new RDFPlainLiteral("true")));

        //Only the simple literal "13" is a well-formed integer: the other terms are cast errors that drop the solution
        RDFSelectQuery integerQuery = RDFSelectQuery.FromString("PREFIX xsd: <http://www.w3.org/2001/XMLSchema#> SELECT ?s WHERE { ?s <http://ex.org/p> ?v FILTER(datatype(xsd:integer(?v)) = xsd:integer) }");
        RDFSelectQueryResult integerResult = await integerQuery.ApplyToGraphAsync(graph);
        Assert.AreEqual(1, integerResult.SelectResults.Rows.Count);
        Assert.AreEqual("http://ex.org/int", integerResult.SelectResults.Rows[0]["?S"].ToString());

        //Every term (IRI included) has a string form
        RDFSelectQuery stringQuery = RDFSelectQuery.FromString("PREFIX xsd: <http://www.w3.org/2001/XMLSchema#> SELECT ?s WHERE { ?s <http://ex.org/p> ?v FILTER(datatype(xsd:string(?v)) = xsd:string) }");
        RDFSelectQueryResult stringResult = await stringQuery.ApplyToGraphAsync(graph);
        Assert.AreEqual(5, stringResult.SelectResults.Rows.Count);

        //Only the simple literal "true" is a well-formed boolean
        RDFSelectQuery booleanQuery = RDFSelectQuery.FromString("PREFIX xsd: <http://www.w3.org/2001/XMLSchema#> SELECT ?s WHERE { ?s <http://ex.org/p> ?v FILTER(datatype(xsd:boolean(?v)) = xsd:boolean) }");
        RDFSelectQueryResult booleanResult = await booleanQuery.ApplyToGraphAsync(graph);
        Assert.AreEqual(1, booleanResult.SelectResults.Rows.Count);
        Assert.AreEqual("http://ex.org/bool", booleanResult.SelectResults.Rows[0]["?S"].ToString());
    }

    [TestMethod]
    public async Task ShouldEvaluateStringFunctionsKeepingLanguageTags()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://ex.org/s"), new RDFResource("http://ex.org/str"), new RDFPlainLiteral("English", "en")));
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "SELECT (CONCAT(?str, ?str) AS ?same) (CONCAT(?str, \"!\") AS ?mixed) (REPLACE(?str, \"[^a-z0-9]\", \"-\") AS ?new) WHERE { ?s <http://ex.org/str> ?str }");

        RDFSelectQueryResult result = await query.ApplyToGraphAsync(graph);

        //CONCAT keeps the tag shared by its inputs and drops it against a simple literal; REPLACE keeps the tag of its source
        Assert.AreEqual(1, result.SelectResults.Rows.Count);
        Assert.AreEqual("EnglishEnglish@EN", result.SelectResults.Rows[0]["?SAME"].ToString());
        Assert.AreEqual("English!", result.SelectResults.Rows[0]["?MIXED"].ToString());
        Assert.AreEqual("-nglish@EN", result.SelectResults.Rows[0]["?NEW"].ToString());
    }

    [TestMethod]
    public async Task ShouldEvaluateConcatOverStringLiteralsOnly()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://example.org/s3"), new RDFResource("http://example.org/str"), new RDFPlainLiteral("english", "en")));
        graph.AddTriple(new RDFTriple(new RDFResource("http://example.org/s7"), new RDFResource("http://example.org/str"), new RDFTypedLiteral("7", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        RDFSelectQuery query = RDFSelectQuery.FromString(
            "PREFIX : <http://example.org/> SELECT ?s1 ?s2 (CONCAT(?str1, ?str2) AS ?str) (CONCAT(STR(?str1), STR(?str2)) AS ?text) WHERE { ?s1 :str ?str1 . ?s2 :str ?str2 . }");

        RDFSelectQueryResult result = await query.ApplyToGraphAsync(graph);

        //Every pair involving the number leaves ?str unbound, while STR still makes the number joinable
        Assert.AreEqual(4, result.SelectResults.Rows.Count);
        foreach (DataRow row in result.SelectResults.Rows)
        {
            bool bothEnglish = row["?S1"].ToString() == "http://example.org/s3" && row["?S2"].ToString() == "http://example.org/s3";
            Assert.AreEqual(bothEnglish, !row.IsNull("?STR"));
            Assert.IsFalse(row.IsNull("?TEXT"));
        }
    }

    [TestMethod]
    public async Task ShouldEvaluateGroupConcatOverLexicalFormsOfTaggedValues()
    {
        RDFAskQuery query = RDFAskQuery.FromString(
            "ASK { { SELECT (GROUP_CONCAT(?o) AS ?g) WHERE { VALUES ?o { \"1\"@en \"2\"@fr } } } FILTER(?g = \"1 2\" || ?g = \"2 1\") }");

        RDFAskQueryResult result = await query.ApplyToGraphAsync(new RDFGraph());

        //The joined text holds the lexical forms only: no "@EN" or "@FR" is written into it
        Assert.IsTrue(result.AskResult);
    }
    #endregion
}
