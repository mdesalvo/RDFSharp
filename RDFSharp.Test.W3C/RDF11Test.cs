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
using RDFSharp.Model;
using RDFSharp.Store;

namespace RDFSharp.Test.W3C;

/// <summary>
/// Runs the W3C RDF 1.1 syntax suites (N-Triples, N-Quads, Turtle, TriG and RDF/XML) against RDFSharp.
/// </summary>
[TestClass]
public class RDF11Test
{
    private const string PublishedBase = "https://w3c.github.io/rdf-tests/rdf/rdf11/";

    private static readonly string SuiteDirectory = Path.Combine(AppContext.BaseDirectory, "Suites", "rdf11");
    private static readonly W3CBaseline Baseline = new W3CBaseline(Path.Combine(AppContext.BaseDirectory, "Baselines", "rdf11.txt"));

    #region Cases
    public static IEnumerable<TestDataRow<W3CTestCase>> NTriplesCases => LoadCases("rdf-n-triples");
    public static IEnumerable<TestDataRow<W3CTestCase>> NQuadsCases => LoadCases("rdf-n-quads");
    public static IEnumerable<TestDataRow<W3CTestCase>> TurtleCases => LoadCases("rdf-turtle");
    public static IEnumerable<TestDataRow<W3CTestCase>> TriGCases => LoadCases("rdf-trig");
    public static IEnumerable<TestDataRow<W3CTestCase>> RdfXmlCases => LoadCases("rdf-xml");
    #endregion

    #region Tests
    [TestMethod]
    [DynamicData(nameof(NTriplesCases))]
    public void NTriples(W3CTestCase testCase) => Baseline.Settle(testCase.Id, Execute(testCase));

    [TestMethod]
    [DynamicData(nameof(NQuadsCases))]
    public void NQuads(W3CTestCase testCase) => Baseline.Settle(testCase.Id, Execute(testCase));

    [TestMethod]
    [DynamicData(nameof(TurtleCases))]
    public void Turtle(W3CTestCase testCase) => Baseline.Settle(testCase.Id, Execute(testCase));

    [TestMethod]
    [DynamicData(nameof(TriGCases))]
    public void TriG(W3CTestCase testCase) => Baseline.Settle(testCase.Id, Execute(testCase));

    [TestMethod]
    [DynamicData(nameof(RdfXmlCases))]
    public void RdfXml(W3CTestCase testCase) => Baseline.Settle(testCase.Id, Execute(testCase));

    [TestMethod]
    public void ShouldHaveNoStaleBaselineEntries()
        => Baseline.AssertNoStaleEntries(new[] { "rdf-n-triples", "rdf-n-quads", "rdf-turtle", "rdf-trig", "rdf-xml" }.SelectMany(folder => LoadCases(folder).Select(row => row.Value)));
    #endregion

    #region Utilities
    /// <summary>
    /// Loads the entries of the manifest of a suite folder as data rows labelled for --filter.
    /// </summary>
    private static List<TestDataRow<W3CTestCase>> LoadCases(string folder)
        => W3CManifest.Load(Path.Combine(SuiteDirectory, folder), PublishedBase + folder + "/")
                      .Select(testCase => new TestDataRow<W3CTestCase>(testCase) { DisplayName = testCase.DisplayName })
                      .ToList();

    /// <summary>
    /// Runs the test case as its rdft: type prescribes and gives the failure message or null when the test passed.
    /// </summary>
    private static string Execute(W3CTestCase testCase)
    {
        // The negative tests are about the exception that signals a syntax error: any other exception is a crash of the parser
        if (testCase.Type.Contains("Negative", StringComparison.Ordinal))
        {
            try
            {
                Parse(testCase.ActionPath, testCase.ActionUrl);
                return "Parsing succeeded but the document is not valid.";
            }
            catch (Exception ex) when (IsSyntaxError(ex, testCase.ActionPath))
            {
                return null;
            }
            catch (Exception ex)
            {
                return $"Parser crashed with {ex.GetType().Name} instead of a syntax error: {ex.Message}";
            }
        }

        try
        {
            List<W3CQuad> actualQuads = Parse(testCase.ActionPath, testCase.ActionUrl);

            // Syntax tests only require the document to parse
            if (testCase.Type.EndsWith("PositiveSyntax", StringComparison.Ordinal))
                return null;

            // The expected result is an absolute-IRI document: it is read with RDFSharp's own N-Triples or N-Quads reader
            List<W3CQuad> expectedQuads = Parse(testCase.ResultPath, testCase.ResultPath);
            return W3CGraphComparer.FindDifference(expectedQuads, actualQuads);
        }
        catch (Exception ex)
        {
            return $"{ex.GetType().Name}: {ex.Message}";
        }
    }

    /// <summary>
    /// Parses a document with the reader that its extension designates and gives its statements.
    /// </summary>
    private static List<W3CQuad> Parse(string path, string documentUrl)
    {
        using FileStream stream = File.OpenRead(path);

        // The published URL is the base IRI of the document: relative IRIs resolve as the W3C expects. The store readers take none yet
        return Path.GetExtension(path) switch
        {
            ".nt" => W3CGraphComparer.ToQuads(RDFGraph.FromStream(RDFModelEnums.RDFFormats.NTriples, stream, new Uri(documentUrl))),
            ".ttl" => W3CGraphComparer.ToQuads(RDFGraph.FromStream(RDFModelEnums.RDFFormats.Turtle, stream, new Uri(documentUrl))),
            ".rdf" => W3CGraphComparer.ToQuads(RDFGraph.FromStream(RDFModelEnums.RDFFormats.RdfXml, stream, new Uri(documentUrl))),
            ".nq" => W3CGraphComparer.ToQuads(RDFMemoryStore.FromStream(RDFStoreEnums.RDFFormats.NQuads, stream)),
            ".trig" => W3CGraphComparer.ToQuads(RDFMemoryStore.FromStream(RDFStoreEnums.RDFFormats.TriG, stream)),
            _ => throw new NotSupportedException($"No reader for the extension of {path}.")
        };
    }

    /// <summary>
    /// Tells if the exception is the one that the reader of the file raises for a syntax error.
    /// </summary>
    private static bool IsSyntaxError(Exception exception, string path)
        => Path.GetExtension(path) is ".nq" or ".trig" ? exception is RDFStoreException : exception is RDFModelException;
    #endregion
}
