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
using RDFSharp.Model;
using RDFSharp.Query;

namespace RDFSharp.Test.W3C;

/// <summary>
/// Reads the test cases of a W3C manifest and of the manifests that it includes.
/// </summary>
internal static class W3CManifest
{
    private const string ManifestNamespace = "http://www.w3.org/2001/sw/DataAccess/tests/test-manifest#";
    private const string QueryNamespace = "http://www.w3.org/2001/sw/DataAccess/tests/test-query#";
    private const string UpdateNamespace = "http://www.w3.org/2009/sparql/tests/test-update#";

    private static readonly RDFResource ManifestType = new RDFResource(ManifestNamespace + "Manifest");
    private static readonly RDFResource Entries = new RDFResource(ManifestNamespace + "entries");
    private static readonly RDFResource Include = new RDFResource(ManifestNamespace + "include");
    private static readonly RDFResource Name = new RDFResource(ManifestNamespace + "name");
    private static readonly RDFResource Action = new RDFResource(ManifestNamespace + "action");
    private static readonly RDFResource Result = new RDFResource(ManifestNamespace + "result");
    private static readonly RDFResource QueryRequest = new RDFResource(QueryNamespace + "query");
    private static readonly RDFResource QueryData = new RDFResource(QueryNamespace + "data");
    private static readonly RDFResource QueryGraphData = new RDFResource(QueryNamespace + "graphData");
    private static readonly RDFResource UpdateRequest = new RDFResource(UpdateNamespace + "request");
    private static readonly RDFResource UpdateData = new RDFResource(UpdateNamespace + "data");
    private static readonly RDFResource UpdateGraphData = new RDFResource(UpdateNamespace + "graphData");
    private static readonly RDFResource UpdateGraph = new RDFResource(UpdateNamespace + "graph");

    /// <summary>
    /// Loads the test cases of the given manifest (path relative to the suite folder) in the order the manifest lists them.
    /// </summary>
    internal static List<W3CTestCase> Load(string suiteDirectory, string publishedBase, string manifestPath = "manifest.ttl")
    {
        List<W3CTestCase> testCases = new List<W3CTestCase>();

        // The published URL is the base IRI of the manifest: every relative IRI in it then comes out as the published URL of the entry or file
        string manifestUrl = publishedBase + manifestPath;
        RDFGraph graph;
        using (FileStream manifestStream = File.OpenRead(LocalPath(manifestUrl)))
            graph = RDFGraph.FromStream(RDFModelEnums.RDFFormats.Turtle, manifestStream, new Uri(manifestUrl));

        // RDFSharp takes a default prefix declaration for the base IRI: the manifest is then the resource typed mf:Manifest instead of <>
        RDFResource manifest = (RDFResource)graph.SelectTriples(p: RDFVocabulary.RDF.TYPE, o: ManifestType).First().Subject;

        // The directory that the relative IRIs of the manifest have resolved against: it is the published one unless a default prefix declaration moved it
        string resolvedDirectory = new Uri(graph.Context, ".").AbsoluteUri;
        string manifestDirectory = new Uri(new Uri(manifestUrl), ".").AbsoluteUri;

        // Included manifests come first because they are the sub-suites that the entries of this manifest add to
        RDFResource includeHead = graph.SelectTriples(s: manifest, p: Include).FirstOrDefault()?.Object as RDFResource;
        if (includeHead != null)
        {
            foreach (RDFResource includedManifest in RDFModelUtilities.DeserializeCollectionFromGraph(graph, includeHead, RDFModelEnums.RDFTripleFlavors.SPO))
                testCases.AddRange(Load(suiteDirectory, publishedBase, includedManifest.ToString().Substring(publishedBase.Length)));
        }

        // A manifest without mf:entries (only includes) contributes no test of its own
        RDFResource entriesHead = graph.SelectTriples(s: manifest, p: Entries).FirstOrDefault()?.Object as RDFResource;
        if (entriesHead != null)
        {
            foreach (RDFResource entry in RDFModelUtilities.DeserializeCollectionFromGraph(graph, entriesHead, RDFModelEnums.RDFTripleFlavors.SPO))
            {
                // The rdft: type (TestTurtleEval and so on) decides how the runner executes the entry
                string type = graph.SelectTriples(s: entry, p: RDFVocabulary.RDF.TYPE).First().Object.ToString();
                string name = ((RDFLiteral)graph.SelectTriples(s: entry, p: Name).First().Object).Value;
                RDFResource action = (RDFResource)graph.SelectTriples(s: entry, p: Action).First().Object;
                string actionUrl = PublishedUrl(action.ToString());
                List<W3CGraphFile> actionGraphs = new List<W3CGraphFile>();

                // SPARQL evaluation tests wrap the request and its dataset in a blank node: RDF 1.1 and syntax tests point straight at the file
                if (action.IsBlank)
                {
                    actionUrl = PublishedUrl((graph.SelectTriples(s: action, p: QueryRequest).FirstOrDefault() ?? graph.SelectTriples(s: action, p: UpdateRequest).First()).Object.ToString());
                    actionGraphs = ReadDataset(action);
                }

                // Syntax tests have no expected result: SPARQL update tests expect a dataset instead of a file
                RDFPatternMember result = graph.SelectTriples(s: entry, p: Result).FirstOrDefault()?.Object;
                string resultUrl = result is RDFResource { IsBlank: false } ? PublishedUrl(result.ToString()) : null;
                List<W3CGraphFile> resultGraphs = result is RDFResource { IsBlank: true } resultDataset ? ReadDataset(resultDataset) : new List<W3CGraphFile>();

                testCases.Add(new W3CTestCase(entry.ToString(), type.Substring(type.LastIndexOfAny(new[] { '#', '/' }) + 1), name, LocalPath(actionUrl), actionUrl,
                                              resultUrl == null ? null : LocalPath(resultUrl), resultUrl, actionGraphs, resultGraphs));
            }
        }

        return testCases;

        #region Utilities
        // The suite is read from disk: the published URL only tells which file of the copy is meant
        string LocalPath(string publishedUrl)
            => Path.Combine(suiteDirectory, Uri.UnescapeDataString(publishedUrl.Substring(publishedBase.Length)));

        // The files that the manifest names are read from the copy of the suite and take the published URL as base IRI whatever the base that RDFSharp resolved against
        string PublishedUrl(string resolvedUrl)
            => resolvedUrl.StartsWith(resolvedDirectory, StringComparison.Ordinal) ? manifestDirectory + resolvedUrl.Substring(resolvedDirectory.Length) : resolvedUrl;

        // A dataset lists its files in three shapes: plain data for the default graph and graph data named by the file itself or by an explicit label
        List<W3CGraphFile> ReadDataset(RDFResource dataset)
        {
            List<W3CGraphFile> graphFiles = new List<W3CGraphFile>();

            // Query tests and update tests both name their default graph files with a data property
            foreach (RDFTriple dataTriple in graph.SelectTriples(s: dataset, p: QueryData).Concat(graph.SelectTriples(s: dataset, p: UpdateData)))
            {
                string dataUrl = PublishedUrl(dataTriple.Object.ToString());
                graphFiles.Add(new W3CGraphFile(null, LocalPath(dataUrl), dataUrl));
            }

            // A query test names a graph after the published URL of the file that holds it
            foreach (RDFTriple graphDataTriple in graph.SelectTriples(s: dataset, p: QueryGraphData))
            {
                string graphDataUrl = PublishedUrl(graphDataTriple.Object.ToString());
                graphFiles.Add(new W3CGraphFile(graphDataUrl, LocalPath(graphDataUrl), graphDataUrl));
            }

            // An update test names the graph with a label because the same file can fill graphs of different names
            foreach (RDFTriple graphDataTriple in graph.SelectTriples(s: dataset, p: UpdateGraphData))
            {
                RDFResource graphDescription = (RDFResource)graphDataTriple.Object;
                string graphUrl = PublishedUrl(graph.SelectTriples(s: graphDescription, p: UpdateGraph).First().Object.ToString());
                string graphName = ((RDFLiteral)graph.SelectTriples(s: graphDescription, p: RDFVocabulary.RDFS.LABEL).First().Object).Value;
                graphFiles.Add(new W3CGraphFile(graphName, LocalPath(graphUrl), graphUrl));
            }

            return graphFiles;
        }
        #endregion
    }
}
