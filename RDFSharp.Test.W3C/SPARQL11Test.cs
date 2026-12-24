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
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RDFSharp.Model;
using RDFSharp.Query;
using RDFSharp.Store;

namespace RDFSharp.Test.W3C;

/// <summary>
/// Runs the W3C SPARQL 1.1 query and update suites against RDFSharp.
/// </summary>
[TestClass]
public class SPARQL11Test
{
    private const string PublishedBase = "https://w3c.github.io/rdf-tests/sparql/sparql11/";

    private static readonly string SuiteDirectory = Path.Combine(AppContext.BaseDirectory, "Suites", "sparql11");
    private static readonly W3CBaseline Baseline = new W3CBaseline(Path.Combine(AppContext.BaseDirectory, "Baselines", "sparql11.txt"));

    // The suites on HTTP servers, remote endpoints and entailment regimes are left out: they test the infrastructure around a SPARQL engine
    private static readonly string[] QueryFolders =
    {
        "aggregates", "bind", "bindings", "cast", "construct", "exists", "functions", "grouping", "negation", "project-expression",
        "property-path", "subquery", "syntax-query", "syntax-fed", "json-res", "csv-tsv-res"
    };
    private static readonly string[] UpdateFolders =
    {
        "add", "basic-update", "clear", "copy", "delete-data", "delete-insert", "delete-where", "delete", "drop", "move",
        "syntax-update-1", "syntax-update-2", "update-silent"
    };

    #region Cases
    public static IEnumerable<TestDataRow<W3CTestCase>> QueryCases => LoadCases(QueryFolders);
    public static IEnumerable<TestDataRow<W3CTestCase>> UpdateCases => LoadCases(UpdateFolders);
    #endregion

    #region Tests
    [TestMethod]
    [DynamicData(nameof(QueryCases))]
    public async Task Query(W3CTestCase testCase) => Baseline.Settle(testCase.Id, await Execute(testCase));

    [TestMethod]
    [DynamicData(nameof(UpdateCases))]
    public async Task Update(W3CTestCase testCase) => Baseline.Settle(testCase.Id, await Execute(testCase));

    [TestMethod]
    public void ShouldHaveNoStaleBaselineEntries()
        => Baseline.AssertNoStaleEntries(LoadCases(QueryFolders.Concat(UpdateFolders)).Select(row => row.Value));
    #endregion

    #region Utilities
    /// <summary>
    /// Loads the entries of the manifests of the suite folders as data rows labelled for --filter.
    /// </summary>
    private static List<TestDataRow<W3CTestCase>> LoadCases(IEnumerable<string> folders)
        => folders.SelectMany(folder => W3CManifest.Load(Path.Combine(SuiteDirectory, folder), PublishedBase + folder + "/"))
                  .Select(testCase => new TestDataRow<W3CTestCase>(testCase) { DisplayName = testCase.DisplayName })
                  .ToList();

    /// <summary>
    /// Runs the test case as its mf: type prescribes and gives the failure message or null when the test passed.
    /// </summary>
    private static async Task<string> Execute(W3CTestCase testCase)
    {
        // RDFSharp writes SPARQL results in XML only: these tests would compare text that it cannot produce
        if (testCase.Type == "CSVResultFormatTest")
            return "RDFSharp has no CSV or TSV results writer.";

        // The negative tests are about the exception that signals a syntax error: any other exception is a crash of the parser
        if (testCase.Type is "NegativeSyntaxTest11" or "NegativeUpdateSyntaxTest11")
        {
            try
            {
                if (testCase.Type == "NegativeSyntaxTest11")
                    await ParseQuery(testCase);
                else
                    await ParseOperationSet(testCase);
                return "Parsing succeeded but the request is not valid.";
            }
            catch (RDFQueryException)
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
            switch (testCase.Type)
            {
                // A positive syntax test only requires the query to parse
                case "PositiveSyntaxTest11":
                    await ParseQuery(testCase);
                    return null;
                // A positive syntax test only requires the update request to parse
                case "PositiveUpdateSyntaxTest11":
                    await ParseOperationSet(testCase);
                    return null;
                // The query is evaluated on the dataset of the test and its answer is compared with the expected one
                case "QueryEvaluationTest":
                    return await EvaluateQuery(testCase);
                // The update request is applied to the dataset of the test and the outcome is compared with the expected dataset
                case "UpdateEvaluationTest":
                    return await EvaluateUpdate(testCase);
                // A type that no suite folder in scope uses is surfaced instead of passing silently
                default:
                    return $"Unsupported test type {testCase.Type}.";
            }
        }
        catch (Exception ex)
        {
            return $"{ex.GetType().Name}: {ex.Message}";
        }
    }

    /// <summary>
    /// Reads the solutions of an SRX file with their literals as the file writes them.
    /// </summary>
    private static DataTable ReadSolutionsAsWritten(string resultPath)
    {
        // The reader of RDFSharp normalizes typed literals ("2.0E0" becomes "2"), which would hide the values that RDFSharp writes differently from the suite
        XDocument resultDocument = XDocument.Load(resultPath, LoadOptions.PreserveWhitespace);
        XNamespace srx = "http://www.w3.org/2005/sparql-results#";

        // The columns take the names that RDFSharp gives to the variables of its own results
        DataTable solutions = new DataTable();
        foreach (XElement variable in resultDocument.Descendants(srx + "variable"))
            solutions.Columns.Add($"?{variable.Attribute("name").Value.ToUpperInvariant()}", typeof(string));

        foreach (XElement result in resultDocument.Descendants(srx + "result"))
        {
            // A variable without a binding stays unbound in the row
            DataRow solution = solutions.NewRow();
            foreach (XElement binding in result.Elements(srx + "binding"))
            {
                XElement term = binding.Elements().Single();
                string datatype = term.Attribute("datatype")?.Value;
                string language = term.Attribute(XNamespace.Xml + "lang")?.Value;

                // The text of a term follows the notation of RDFSharp, which marks blank nodes with a prefix and literals with a suffix
                solution[$"?{binding.Attribute("name").Value.ToUpperInvariant()}"] =
                    (term.Name.LocalName == "bnode" ? "bnode:" : string.Empty) + term.Value
                    + (datatype != null ? $"^^{datatype}" : language != null ? $"@{language}" : string.Empty);
            }
            solutions.Rows.Add(solution);
        }
        return solutions;
    }

    /// <summary>
    /// Evaluates the query of the test case on its dataset and gives the difference with the expected answer or null when they agree.
    /// </summary>
    private static async Task<string> EvaluateQuery(W3CTestCase testCase)
    {
        // The expected answer comes in the formats that the readers of RDFSharp cover: any other is reported before any work is done
        string expectedExtension = Path.GetExtension(testCase.ResultPath);
        if (expectedExtension is not (".srx" or ".ttl" or ".nt" or ".rdf"))
            return $"RDFSharp has no reader for expected results in {expectedExtension}.";

        RDFQuery query = await ParseQuery(testCase);

        // The expected answer is read with RDFSharp's own readers: a failure of the reader is a failure of the test
        RDFSelectQueryResult expectedSelect = null;
        RDFAskQueryResult expectedAsk = null;
        RDFGraph expectedGraph = null;
        if (expectedExtension == ".srx")
        {
            // The same XML format carries the boolean of an ASK and the table of a SELECT: the query tells which one is expected
            using FileStream resultStream = File.OpenRead(testCase.ResultPath);
            if (query is RDFAskQuery)
                expectedAsk = await RDFAskQueryResult.FromSparqlXmlResultAsync(resultStream);
            else
                expectedSelect = await RDFSelectQueryResult.FromSparqlXmlResultAsync(resultStream);
        }
        else
        {
            // A graph is the expected answer of CONSTRUCT and DESCRIBE: its relative IRIs resolve against the published URL
            expectedGraph = ReadGraph(testCase.ResultPath, testCase.ResultUrl);
        }

        // Without named graphs the dataset is a plain graph: a store is needed only when the test names graphs or ships a TriG file
        RDFGraph graph = null;
        RDFMemoryStore store = null;
        if (testCase.ActionGraphs.Any(file => file.GraphName != null || Path.GetExtension(file.Path) == ".trig"))
            store = await LoadStore(testCase.ActionGraphs);
        else
        {
            // The default graph files all feed the same graph
            graph = new RDFGraph();
            foreach (W3CGraphFile file in testCase.ActionGraphs)
            {
                foreach (RDFTriple triple in ReadGraph(file.Path, file.Url))
                    await graph.AddTripleAsync(triple);
            }
        }

        // The kind of the query must agree with the kind of the expected answer: the other combinations cannot be compared
        switch (query)
        {
            // ASK answers with a boolean
            case RDFAskQuery askQuery when expectedAsk != null:
                RDFAskQueryResult actualAsk = graph != null ? await askQuery.ApplyToGraphAsync(graph) : await askQuery.ApplyToStoreAsync(store);
                return expectedAsk.AskResult == actualAsk.AskResult ? null : $"ASK expected {expectedAsk.AskResult} but got {actualAsk.AskResult}";
            // SELECT answers with a table of solutions: only an ORDER BY makes their order significant
            case RDFSelectQuery selectQuery when expectedSelect != null:
                RDFSelectQueryResult actualSelect = graph != null ? await selectQuery.ApplyToGraphAsync(graph) : await selectQuery.ApplyToStoreAsync(store);
                return W3CResultComparer.FindDifference(ReadSolutionsAsWritten(testCase.ResultPath), actualSelect.SelectResults, selectQuery.GetModifiers().OfType<RDFOrderByModifier>().Any());
            // CONSTRUCT answers with a graph
            case RDFConstructQuery constructQuery when expectedGraph != null:
                RDFConstructQueryResult actualConstruct = graph != null ? await constructQuery.ApplyToGraphAsync(graph) : await constructQuery.ApplyToStoreAsync(store);
                return W3CGraphComparer.FindDifference(W3CGraphComparer.ToQuads(expectedGraph), W3CGraphComparer.ToQuads(await actualConstruct.ToRDFGraphAsync()));
            // DESCRIBE answers with a graph
            case RDFDescribeQuery describeQuery when expectedGraph != null:
                RDFDescribeQueryResult actualDescribe = graph != null ? await describeQuery.ApplyToGraphAsync(graph) : await describeQuery.ApplyToStoreAsync(store);
                return W3CGraphComparer.FindDifference(W3CGraphComparer.ToQuads(expectedGraph), W3CGraphComparer.ToQuads(await actualDescribe.ToRDFGraphAsync()));
            // The query and the expected answer are of different kinds: both are named so that the test is triaged from the message
            default:
                string expectedKind = expectedAsk != null ? "an ASK result" : expectedSelect != null ? "a SELECT result" : "a graph";
                return $"{query.GetType().Name} cannot be compared with {expectedKind}.";
        }
    }

    /// <summary>
    /// Applies the update request of the test case to its dataset and gives the difference with the expected dataset or null when they agree.
    /// </summary>
    private static async Task<string> EvaluateUpdate(W3CTestCase testCase)
    {
        // An update always works on a store because its dataset can hold named graphs
        RDFMemoryStore actualStore = await LoadStore(testCase.ActionGraphs);
        RDFOperationSet operationSet = await ParseOperationSet(testCase);
        await operationSet.ApplyToStoreAsync(actualStore);

        // A test without expected files expects the dataset to end up empty
        RDFMemoryStore expectedStore = await LoadStore(testCase.ResultGraphs);
        return W3CGraphComparer.FindDifference(W3CGraphComparer.ToQuads(expectedStore), W3CGraphComparer.ToQuads(actualStore));
    }

    /// <summary>
    /// Loads the files of a dataset into one store: the default graph files fill the default context and the others the context named after them.
    /// </summary>
    private static async Task<RDFMemoryStore> LoadStore(IReadOnlyList<W3CGraphFile> files)
    {
        RDFMemoryStore store = new RDFMemoryStore();
        foreach (W3CGraphFile file in files)
        {
            if (Path.GetExtension(file.Path) == ".trig")
            {
                // A TriG file already says which graph each statement belongs to: its statements are added as they are
                using FileStream trigStream = File.OpenRead(file.Path);
                RDFMemoryStore trigStore = await RDFMemoryStore.FromStreamAsync(RDFStoreEnums.RDFFormats.TriG, trigStream);
                foreach (RDFQuadruple quadruple in trigStore)
                    await store.AddQuadrupleAsync(quadruple);
            }
            else
            {
                // RDFSharp gives its default graph a context of its own: it is what a statement without a graph name must land in
                RDFContext context = file.GraphName == null ? new RDFContext() : new RDFContext(file.GraphName);
                foreach (RDFTriple triple in ReadGraph(file.Path, file.Url))
                    await store.AddQuadrupleAsync(new RDFQuadruple(context, triple));
            }
        }
        return store;
    }

    /// <summary>
    /// Reads a Turtle, N-Triples or RDF/XML file into a graph that resolves its relative IRIs against the published URL of the file.
    /// </summary>
    private static RDFGraph ReadGraph(string path, string documentUrl)
    {
        using FileStream stream = File.OpenRead(path);

        // The reader is picked by extension: an extension that no suite file uses must not be read as something else
        RDFModelEnums.RDFFormats format = Path.GetExtension(path) switch
        {
            ".ttl" => RDFModelEnums.RDFFormats.Turtle,
            ".nt" => RDFModelEnums.RDFFormats.NTriples,
            ".rdf" => RDFModelEnums.RDFFormats.RdfXml,
            _ => throw new NotSupportedException($"No reader for the extension of {path}.")
        };
        return RDFGraph.FromStream(format, stream, new Uri(documentUrl));
    }

    /// <summary>
    /// Parses the query file of the test case with the published URL of the file as base IRI.
    /// </summary>
    private static async Task<RDFQuery> ParseQuery(W3CTestCase testCase)
        => RDFQueryParserFactory.ParseQuery(await File.ReadAllTextAsync(testCase.ActionPath, Encoding.UTF8), new RDFQueryOptions { FallbackBaseUri = new Uri(testCase.ActionUrl) });

    /// <summary>
    /// Parses the update request file of the test case with the published URL of the file as base IRI.
    /// </summary>
    private static async Task<RDFOperationSet> ParseOperationSet(W3CTestCase testCase)
        => RDFOperationParserFactory.ParseOperationSet(await File.ReadAllTextAsync(testCase.ActionPath, Encoding.UTF8), new RDFQueryOptions { FallbackBaseUri = new Uri(testCase.ActionUrl) });
    #endregion
}
