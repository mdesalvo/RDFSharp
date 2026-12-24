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
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RDFSharp.Query;

namespace RDFSharp.Test.Query;

/// <summary>
/// Unit tests for the prologue half of RDFQueryParser: the BASE/PREFIX declarations parsing.
/// </summary>
public partial class RDFQueryParserTest
{
    #region Prologue
    [TestMethod]
    [DataRow("1")]
    [DataRow("1ex")]
    [DataRow("_ex")]
    [DataRow("-ex")]
    [DataRow("ex.")]
    [DataRow("e$x")]
    public void ShouldThrowOnInvalidPrefixLabel(string prefixLabel)
        => Assert.ThrowsExactly<RDFQueryException>(() => RDFQueryParserFactory.ParseQuery($"PREFIX {prefixLabel}: <http://example.org/> ASK {{}}"));

    [TestMethod]
    [DataRow("")]
    [DataRow("e")]
    [DataRow("ex-1_a.b")]
    [DataRow("\u00E9t\u00E9")]
    [DataRow("\U00010400x")]
    public void ShouldParseValidPrefixLabel(string prefixLabel)
        => Assert.IsNotNull(RDFQueryParserFactory.ParseQuery($"PREFIX {prefixLabel}: <http://example.org/> ASK {{}}"));

    [TestMethod]
    public void ShouldParseEmptyPrologueAndLeaveQueryFormUntouched()
    {
        RDFQueryParser.RDFQueryParserContext parserContext = RDFQueryParser.CreateContext("SELECT * WHERE { ?s ?p ?o }");
        RDFQueryParser.ParsePrologue(parserContext);

        //No BASE/PREFIX were present: the resolver stays empty and the query form keyword is left to be read
        Assert.AreEqual(string.Empty, parserContext.Resolver.BaseUri);
        Assert.AreEqual("SELECT", RDFQueryLexer.ReadKeyword(parserContext));
    }

    [TestMethod]
    public void ShouldParseBaseDeclaration()
    {
        RDFQueryParser.RDFQueryParserContext parserContext = RDFQueryParser.CreateContext("BASE <http://example.org/base/> SELECT");
        RDFQueryParser.ParsePrologue(parserContext);

        Assert.AreEqual("http://example.org/base/", parserContext.Resolver.BaseUri);
        Assert.AreEqual("SELECT", RDFQueryLexer.ReadKeyword(parserContext));
    }

    [TestMethod]
    public void ShouldParsePrefixDeclaration()
    {
        RDFQueryParser.RDFQueryParserContext parserContext = RDFQueryParser.CreateContext("PREFIX foaf: <http://xmlns.com/foaf/0.1/> SELECT");
        RDFQueryParser.ParsePrologue(parserContext);

        Assert.AreEqual("http://xmlns.com/foaf/0.1/", parserContext.Resolver.ResolveNamespace("foaf"));
        Assert.AreEqual("SELECT", RDFQueryLexer.ReadKeyword(parserContext));
    }

    [TestMethod]
    public void ShouldParseDefaultNamespaceDeclaration()
    {
        RDFQueryParser.RDFQueryParserContext parserContext = RDFQueryParser.CreateContext("PREFIX : <http://example.org/> SELECT");
        RDFQueryParser.ParsePrologue(parserContext);

        Assert.AreEqual("http://example.org/", parserContext.Resolver.ResolveNamespace(string.Empty));
        Assert.AreEqual("SELECT", RDFQueryLexer.ReadKeyword(parserContext));
    }

    [TestMethod]
    public void ShouldParseMultiplePrologueDeclarations()
    {
        RDFQueryParser.RDFQueryParserContext parserContext = RDFQueryParser.CreateContext(
            "BASE <http://example.org/base/> PREFIX foaf: <http://xmlns.com/foaf/0.1/> PREFIX ex: <http://example.org/ns#> ASK");
        RDFQueryParser.ParsePrologue(parserContext);

        Assert.AreEqual("http://example.org/base/", parserContext.Resolver.BaseUri);
        Assert.AreEqual("http://xmlns.com/foaf/0.1/", parserContext.Resolver.ResolveNamespace("foaf"));
        Assert.AreEqual("http://example.org/ns#", parserContext.Resolver.ResolveNamespace("ex"));
        Assert.AreEqual("ASK", RDFQueryLexer.ReadKeyword(parserContext));
    }

    [TestMethod]
    public void ShouldParsePrologueKeywordsCaseInsensitively()
    {
        RDFQueryParser.RDFQueryParserContext parserContext = RDFQueryParser.CreateContext(
            "base <http://example.org/base/> prefix ex: <http://example.org/ns#> SELECT");
        RDFQueryParser.ParsePrologue(parserContext);

        Assert.AreEqual("http://example.org/base/", parserContext.Resolver.BaseUri);
        Assert.AreEqual("http://example.org/ns#", parserContext.Resolver.ResolveNamespace("ex"));
        Assert.AreEqual("SELECT", RDFQueryLexer.ReadKeyword(parserContext));
    }

    [TestMethod]
    public void ShouldThrowOnPrefixDeclarationWithoutColon()
    {
        RDFQueryParser.RDFQueryParserContext parserContext = RDFQueryParser.CreateContext("PREFIX foaf <http://xmlns.com/foaf/0.1/> SELECT");

        Assert.ThrowsExactly<RDFQueryException>(() => RDFQueryParser.ParsePrologue(parserContext));
    }

    [TestMethod]
    public void ShouldReportCoordinatesOnceOnMalformedBaseDeclaration()
    {
        RDFQueryParser.RDFQueryParserContext parserContext = RDFQueryParser.CreateContext("BASE <http://ex ample/> SELECT");

        RDFQueryException exception = Assert.ThrowsExactly<RDFQueryException>(() => RDFQueryParser.ParsePrologue(parserContext));

        //The Turtle reader already writes the position into its message: the parser must report it once, at the end
        Assert.AreEqual(1, System.Text.RegularExpressions.Regex.Matches(exception.Message, @"\[LINE:").Count);
        Assert.EndsWith("]", exception.Message);
    }

    [TestMethod]
    public void ShouldReportCoordinatesOnceWhenBaseIriIsNotBracketed()
    {
        RDFQueryParser.RDFQueryParserContext parserContext = RDFQueryParser.CreateContext("BASE foo SELECT");

        RDFQueryException exception = Assert.ThrowsExactly<RDFQueryException>(() => RDFQueryParser.ParsePrologue(parserContext));

        //This Turtle message carries the position in the middle: it is moved to the end instead of being repeated
        Assert.AreEqual("Cannot parse SPARQL BASE declaration: Unexpected character found: expected '<', found 'f' [LINE:1,COL:6]", exception.Message);
    }

    [TestMethod]
    public void ShouldReportCoordinatesOnceOnMalformedPrefixDeclaration()
    {
        RDFQueryParser.RDFQueryParserContext parserContext = RDFQueryParser.CreateContext("PREFIX ex: <http://ex ample/> SELECT");

        RDFQueryException exception = Assert.ThrowsExactly<RDFQueryException>(() => RDFQueryParser.ParsePrologue(parserContext));

        Assert.AreEqual(1, System.Text.RegularExpressions.Regex.Matches(exception.Message, @"\[LINE:").Count);
        Assert.EndsWith("]", exception.Message);
    }
    [TestMethod]
    public void ShouldPrintDeclaredBaseOfParsedQuery()
    {
        RDFSelectQuery query = RDFSelectQuery.FromString("BASE <http://example.org/> SELECT (IRI(\"iri\") AS ?iri) WHERE { }");
        string printedQuery = query.ToString();

        //The BASE opens the prologue again, so that the printed IRI("iri") still resolves against it
        Assert.IsTrue(printedQuery.StartsWith("BASE <http://example.org/>", StringComparison.Ordinal));
        Assert.AreEqual(RDFTestUtilities.NormalizeEOL(printedQuery), RDFTestUtilities.NormalizeEOL(RDFSelectQuery.FromString(printedQuery).ToString()));
    }

    [TestMethod]
    public void ShouldPrintDeclaredBaseBeforePrefixesOfParsedQuery()
    {
        RDFAskQuery query = RDFAskQuery.FromString("PREFIX ex: <http://example.org/ns#> BASE <http://example.org/> ASK WHERE { ?s ex:p ?o FILTER(?o = IRI(\"x\")) }");
        string printedQuery = query.ToString();

        Assert.IsTrue(RDFTestUtilities.NormalizeEOL(printedQuery).StartsWith("BASE <http://example.org/>\nPREFIX ex: <http://example.org/ns#>\n\nASK", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldNotPrintBaseOfParsedQueryWithoutDeclaredBase()
    {
        RDFSelectQuery query = RDFSelectQuery.FromString("SELECT (IRI(\"iri\") AS ?iri) WHERE { }");

        //The environment's base is not declared by the query: it applies again wherever the query is run
        Assert.IsFalse(query.ToString().Contains("BASE", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldPrintDeclaredBaseOfParsedOperation()
    {
        RDFInsertWhereOperation operation = RDFInsertWhereOperation.FromString("BASE <http://example.org/> INSERT { ?s <http://example.org/p> ?v } WHERE { ?s ?p ?o BIND(IRI(\"x\") AS ?v) }");
        string printedOperation = operation.ToString();

        Assert.IsTrue(printedOperation.StartsWith("BASE <http://example.org/>", StringComparison.Ordinal));
        Assert.AreEqual(RDFTestUtilities.NormalizeEOL(printedOperation), RDFTestUtilities.NormalizeEOL(RDFInsertWhereOperation.FromString(printedOperation).ToString()));
    }
    #endregion
}
