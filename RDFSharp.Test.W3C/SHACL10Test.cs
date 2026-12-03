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
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RDFSharp.Model;
using RDFSharp.Query;

namespace RDFSharp.Test.W3C;

/// <summary>
/// Runs the W3C SHACL 1.0 Core and SHACL-SPARQL suites against RDFSharp.
/// </summary>
[TestClass]
public class SHACL10Test
{
    private const string PublishedBase = "https://w3c.github.io/data-shapes/data-shapes-test-suite/tests/";
    private const string FailureUrl = "http://www.w3.org/ns/shacl-test#Failure";

    private static readonly string SuiteDirectory = Path.Combine(AppContext.BaseDirectory, "Suites", "shacl");
    private static readonly W3CBaseline Baseline = new W3CBaseline(Path.Combine(AppContext.BaseDirectory, "Baselines", "shacl10.txt"));

    // The W3C compares only these statements of the report and of its results: the other ones (sh:details and so on) are left to the implementation
    private static readonly string TypePredicate = Iri(RDFVocabulary.RDF.TYPE);
    private static readonly string ResultPredicate = Iri(RDFVocabulary.SHACL.RESULT);
    private static readonly string ResultPathPredicate = Iri(RDFVocabulary.SHACL.RESULT_PATH);
    private static readonly string ResultMessagePredicate = Iri(RDFVocabulary.SHACL.RESULT_MESSAGE);
    private static readonly string ReportType = Iri(RDFVocabulary.SHACL.VALIDATION_REPORT);
    private static readonly string ResultType = Iri(RDFVocabulary.SHACL.VALIDATION_RESULT);
    private static readonly string ManifestResultPredicate = Iri(new RDFResource("http://www.w3.org/2001/sw/DataAccess/tests/test-manifest#result"));
    private static readonly HashSet<string> ReportPredicates = new HashSet<string>(new[] { RDFVocabulary.SHACL.CONFORMS, RDFVocabulary.SHACL.RESULT }.Select(Iri));
    private static readonly HashSet<string> ResultPredicates = new HashSet<string>(new[]
    {
        RDFVocabulary.SHACL.FOCUS_NODE, RDFVocabulary.SHACL.RESULT_PATH, RDFVocabulary.SHACL.RESULT_SEVERITY, RDFVocabulary.SHACL.SOURCE_CONSTRAINT,
        RDFVocabulary.SHACL.SOURCE_CONSTRAINT_COMPONENT, RDFVocabulary.SHACL.SOURCE_SHAPE, RDFVocabulary.SHACL.VALUE
    }.Select(Iri));

    #region Cases
    public static IEnumerable<TestDataRow<W3CTestCase>> CoreCases => LoadCases("core/manifest.ttl");
    public static IEnumerable<TestDataRow<W3CTestCase>> SparqlCases => LoadCases("sparql/manifest.ttl");
    #endregion

    #region Tests
    [TestMethod]
    [DynamicData(nameof(CoreCases))]
    public async Task Core(W3CTestCase testCase) => Baseline.Settle(testCase.Id, await Execute(testCase));

    [TestMethod]
    [DynamicData(nameof(SparqlCases))]
    public async Task Sparql(W3CTestCase testCase) => Baseline.Settle(testCase.Id, await Execute(testCase));

    [TestMethod]
    public void ShouldHaveNoStaleBaselineEntries()
        => Baseline.AssertNoStaleEntries(LoadCases("core/manifest.ttl").Concat(LoadCases("sparql/manifest.ttl")).Select(row => row.Value));
    #endregion

    #region Utilities
    /// <summary>
    /// Loads the entries of a manifest of the suite as data rows labelled for --filter with their IRI relative to the published base.
    /// </summary>
    private static List<TestDataRow<W3CTestCase>> LoadCases(string manifestPath)
        // The last path segments of the tests repeat across the folders of the suite: the folder path is what tells them apart
        => W3CManifest.Load(SuiteDirectory, PublishedBase, manifestPath)
                      .Select(testCase => new TestDataRow<W3CTestCase>(testCase) { DisplayName = testCase.Id.Substring(PublishedBase.Length) })
                      .ToList();

    /// <summary>
    /// Runs the test case and gives the failure message or null when the test passed.
    /// </summary>
    private static async Task<string> Execute(W3CTestCase testCase)
    {
        // The suite has validation tests only: a type that it does not use is surfaced instead of passing silently
        if (testCase.Type != "Validate")
            return $"Unsupported test type {testCase.Type}.";

        // The result sht:Failure means that the shapes or the data cannot be validated: no report is expected
        bool expectsFailure = testCase.ResultUrl == FailureUrl;
        try
        {
            // The data graph and the shapes graph are most often the same file: it is parsed once so that both sides see the same graph
            RDFGraph dataGraph = ReadGraph(testCase.ActionPath, testCase.ActionUrl);
            W3CGraphFile shapesFile = testCase.ActionGraphs.Single(file => file.GraphName == W3CManifest.ShapesGraphRole);
            RDFGraph shapesGraph = shapesFile.Path == testCase.ActionPath ? dataGraph : ReadGraph(shapesFile.Path, shapesFile.Url);

            RDFShapesGraph shapes = await RDFShapesGraph.FromRDFGraphAsync(shapesGraph);
            RDFValidationReport report = await shapes.ValidateAsync(dataGraph);

            // A report where the test expects a failure means that RDFSharp validated what it should have refused
            if (expectsFailure)
                return "Validation succeeded but the test expects a failure.";

            return await CompareReport(testCase, report);
        }
        // The failure that the suite expects is the one that RDFSharp signals for shapes or data it cannot process
        catch (Exception ex) when (expectsFailure && (ex is RDFModelException || ex is RDFQueryException))
        {
            return null;
        }
        // Any other exception is a crash: it fails a test that expects a failure just as one that expects a report
        catch (Exception ex)
        {
            return expectsFailure
                ? $"Validation crashed with {ex.GetType().Name} instead of reporting a failure: {ex.Message}"
                : $"{ex.GetType().Name}: {ex.Message}";
        }
    }

    /// <summary>
    /// Compares the report that RDFSharp produced with the one that the test declares and gives the difference or null when they agree.
    /// </summary>
    private static async Task<string> CompareReport(W3CTestCase testCase, RDFValidationReport report)
    {
        // The expected report lives in the file of the entry: its mf:result is the node that roots the statements to compare
        List<W3CQuad> expectedFileQuads = W3CGraphComparer.ToQuads(ReadGraph(testCase.ResultPath, testCase.ResultUrl));
        string expectedReportNode = expectedFileQuads.Single(quad => quad.Subject == Iri(new RDFResource(testCase.Id)) && quad.Predicate == ManifestResultPredicate).Object;
        List<W3CQuad> expectedQuads = CollectReport(expectedFileQuads, expectedReportNode);

        // The message texts are free for an implementation: they are compared only where the test declares that very text
        HashSet<string> expectedMessages = expectedQuads.Where(quad => quad.Predicate == ResultMessagePredicate).Select(quad => quad.Object).ToHashSet();

        // The report of RDFSharp is read as a graph so that it goes through the same extraction as the expected one
        List<W3CQuad> actualFileQuads = W3CGraphComparer.ToQuads(await report.ToRDFGraphAsync());
        string actualReportNode = actualFileQuads.Single(quad => quad.Predicate == TypePredicate && quad.Object == ReportType).Subject;
        HashSet<string> actualResultNodes = actualFileQuads.Where(quad => quad.Subject == actualReportNode && quad.Predicate == ResultPredicate).Select(quad => quad.Object).ToHashSet();

        // The statements that the W3C does not compare are dropped from the actual report: RDFSharp may state more than the suite expects
        List<W3CQuad> actualComparedQuads = new List<W3CQuad>();
        foreach (W3CQuad quad in actualFileQuads)
        {
            bool isReportStatement = quad.Subject == actualReportNode;
            bool isResultStatement = actualResultNodes.Contains(quad.Subject);

            // The statements on the blank nodes of the result paths are kept: they are the structure of the sh:resultPath value
            if (!isReportStatement && !isResultStatement)
                actualComparedQuads.Add(quad);
            // The types are compared by value because a node can have more than one
            else if (quad.Predicate == TypePredicate)
            {
                if (quad.Object == (isReportStatement ? ReportType : ResultType))
                    actualComparedQuads.Add(quad);
            }
            // A message of a result is compared only when the expected report states the same text
            else if (isResultStatement && quad.Predicate == ResultMessagePredicate)
            {
                if (expectedMessages.Contains(quad.Object))
                    actualComparedQuads.Add(quad);
            }
            // The other predicates are compared when the W3C lists them for the report or for the result
            else if ((isReportStatement ? ReportPredicates : ResultPredicates).Contains(quad.Predicate))
                actualComparedQuads.Add(quad);
        }

        return W3CGraphComparer.FindDifference(expectedQuads, CollectReport(actualComparedQuads, actualReportNode));

        #region Utilities
        // Gives the statements of the report node and of its result nodes with the nodes renamed as blank nodes and every result path copied apart
        List<W3CQuad> CollectReport(List<W3CQuad> quads, string reportNode)
        {
            ILookup<string, W3CQuad> quadsBySubject = quads.ToLookup(quad => quad.Subject);
            List<string> resultNodes = quadsBySubject[reportNode].Where(quad => quad.Predicate == ResultPredicate).Select(quad => quad.Object).Distinct().ToList();

            // The W3C wants the report and its results as blank nodes while RDFSharp can name them with IRIs: both sides are encoded as blank nodes
            Dictionary<string, string> blankNames = new Dictionary<string, string> { [reportNode] = "_:report" };
            foreach (string resultNode in resultNodes)
                blankNames[resultNode] = "_:result" + blankNames.Count;

            List<W3CQuad> collectedQuads = new List<W3CQuad>();
            int pathCopies = 0;
            foreach (string node in blankNames.Keys)
            {
                foreach (W3CQuad quad in quadsBySubject[node])
                {
                    // Results that share a path blank node would be tied together by the isomorphism: each result gets a copy of its path of its own
                    if (quad.Predicate == ResultPathPredicate && W3CQuad.IsBlankNode(quad.Object))
                    {
                        string copySuffix = "~" + ++pathCopies;
                        Queue<string> pendingPathNodes = new Queue<string>(new[] { quad.Object });
                        HashSet<string> reachedPathNodes = new HashSet<string> { quad.Object };

                        // A path is a closure of blank nodes (lists and inverse or alternative paths): every statement that starts in one of them belongs to it
                        while (pendingPathNodes.Count > 0)
                        {
                            foreach (W3CQuad pathQuad in quadsBySubject[pendingPathNodes.Dequeue()])
                            {
                                bool reachesPathNode = W3CQuad.IsBlankNode(pathQuad.Object);
                                collectedQuads.Add(new W3CQuad(pathQuad.Subject + copySuffix, pathQuad.Predicate, reachesPathNode ? pathQuad.Object + copySuffix : pathQuad.Object, pathQuad.Graph));
                                if (reachesPathNode && reachedPathNodes.Add(pathQuad.Object))
                                    pendingPathNodes.Enqueue(pathQuad.Object);
                            }
                        }
                        collectedQuads.Add(new W3CQuad(blankNames[node], quad.Predicate, quad.Object + copySuffix, quad.Graph));
                    }
                    // Any other statement keeps its terms: only the references to the report and result nodes are renamed
                    else
                        collectedQuads.Add(new W3CQuad(blankNames[node], quad.Predicate, blankNames.GetValueOrDefault(quad.Object, quad.Object), quad.Graph));
                }
            }
            return collectedQuads;
        }
        #endregion
    }

    /// <summary>
    /// Reads a Turtle file into a graph that resolves its relative IRIs against the published URL of the file.
    /// </summary>
    private static RDFGraph ReadGraph(string path, string documentUrl)
    {
        using FileStream stream = File.OpenRead(path);
        return RDFGraph.FromStream(RDFModelEnums.RDFFormats.Turtle, stream, new Uri(documentUrl));
    }

    /// <summary>
    /// Encodes an IRI as the comparer encodes the terms of the statements.
    /// </summary>
    private static string Iri(RDFResource resource) => "<" + resource + ">";
    #endregion
}
