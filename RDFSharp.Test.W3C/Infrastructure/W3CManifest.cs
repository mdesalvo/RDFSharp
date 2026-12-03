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
    private const string ShaclTestNamespace = "http://www.w3.org/ns/shacl-test#";

    /// <summary>
    /// Graph name that a SHACL test case gives to the file with its shapes graph in ActionGraphs.
    /// </summary>
    internal const string ShapesGraphRole = ShaclTestNamespace + "shapesGraph";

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
    private static readonly RDFResource Status = new RDFResource(ManifestNamespace + "status");
    private static readonly RDFResource ApprovedStatus = new RDFResource(ShaclTestNamespace + "approved");
    private static readonly RDFResource ShaclDataGraph = new RDFResource(ShaclTestNamespace + "dataGraph");
    private static readonly RDFResource ShaclShapesGraph = new RDFResource(ShapesGraphRole);

    /// <summary>
    /// Loads the test cases of the given manifest (path relative to the suite folder) in the order the manifest lists them.
    /// </summary>
    internal static List<W3CTestCase> Load(string suiteDirectory, string publishedBase, string manifestPath = "manifest.ttl", bool isIncluded = false)
    {
        List<W3CTestCase> testCases = new List<W3CTestCase>();

        // The published URL is the base IRI of the manifest: every relative IRI in it then comes out as the published URL of the entry or file
        string manifestUrl = publishedBase + manifestPath;
        RDFGraph graph;
        try
        {
            using FileStream manifestStream = File.OpenRead(LocalPath(manifestUrl));
            graph = RDFGraph.FromStream(RDFModelEnums.RDFFormats.Turtle, manifestStream, new Uri(manifestUrl));
        }
        // A test whose file RDFSharp cannot read must still be counted and fail with the message of the reader (so the baseline lists it) instead of disappearing or breaking the whole data source
        catch (RDFModelException) when (isIncluded)
        {
            // The SHACL tests are files that are manifests of themselves: the entry is named after the file and the file is its data graph and shapes graph and expected result
            string unreadableUrl = manifestUrl.Substring(0, manifestUrl.Length - Path.GetExtension(manifestUrl).Length);
            return new List<W3CTestCase>
            {
                new W3CTestCase(unreadableUrl, "Validate", Path.GetFileNameWithoutExtension(manifestUrl), LocalPath(manifestUrl), manifestUrl, LocalPath(manifestUrl), manifestUrl,
                                new[] { new W3CGraphFile(ShapesGraphRole, LocalPath(manifestUrl), manifestUrl) }, new List<W3CGraphFile>())
            };
        }

        // RDFSharp takes a default prefix declaration for the base IRI: the manifest is then the resource typed mf:Manifest instead of <>
        RDFResource manifest = (RDFResource)graph.SelectTriples(p: RDFVocabulary.RDF.TYPE, o: ManifestType).First().Subject;

        // The directory that the relative IRIs of the manifest have resolved against: it is the published one unless a default prefix declaration moved it
        string resolvedDirectory = new Uri(graph.Context, ".").AbsoluteUri;
        string manifestDirectory = new Uri(new Uri(manifestUrl), ".").AbsoluteUri;

        // Included manifests come first because they are the sub-suites that the entries of this manifest add to
        foreach (RDFTriple includeTriple in graph.SelectTriples(s: manifest, p: Include))
        {
            // The RDF and SPARQL suites list the manifests in one RDF list: the SHACL suite has one mf:include triple per manifest
            IEnumerable<RDFPatternMember> includedManifests = includeTriple.Object is RDFResource { IsBlank: true } includeHead
                ? RDFModelUtilities.DeserializeCollectionFromGraph(graph, includeHead, RDFModelEnums.RDFTripleFlavors.SPO)
                : new[] { includeTriple.Object };
            foreach (RDFPatternMember includedManifest in includedManifests)
                testCases.AddRange(Load(suiteDirectory, publishedBase, includedManifest.ToString().Substring(publishedBase.Length), true));
        }

        // A manifest without mf:entries (only includes) contributes no test of its own
        RDFResource entriesHead = graph.SelectTriples(s: manifest, p: Entries).FirstOrDefault()?.Object as RDFResource;
        if (entriesHead != null)
        {
            foreach (RDFResource entry in RDFModelUtilities.DeserializeCollectionFromGraph(graph, entriesHead, RDFModelEnums.RDFTripleFlavors.SPO))
            {
                // Only the approved SHACL tests count for conformance: the suites of RDF and SPARQL declare no status
                RDFTriple statusTriple = graph.SelectTriples(s: entry, p: Status).FirstOrDefault();
                if (statusTriple != null && statusTriple.Object.ToString() != ApprovedStatus.ToString())
                    continue;

                // The rdft: type (TestTurtleEval and so on) decides how the runner executes the entry
                string type = graph.SelectTriples(s: entry, p: RDFVocabulary.RDF.TYPE).First().Object.ToString();

                // The SHACL entries have no mf:name: the rdfs:label is their name
                string name = ((RDFLiteral)(graph.SelectTriples(s: entry, p: Name).FirstOrDefault() ?? graph.SelectTriples(s: entry, p: RDFVocabulary.RDFS.LABEL).First()).Object).Value;
                RDFResource action = (RDFResource)graph.SelectTriples(s: entry, p: Action).First().Object;
                string actionUrl = PublishedUrl(action.ToString());
                List<W3CGraphFile> actionGraphs = new List<W3CGraphFile>();

                // A SHACL test wraps its data graph and its shapes graph in a blank node: the data graph is the action and the shapes graph takes the role of a graph file
                RDFTriple dataGraphTriple = action.IsBlank ? graph.SelectTriples(s: action, p: ShaclDataGraph).FirstOrDefault() : null;
                bool isShaclEntry = dataGraphTriple != null;
                if (isShaclEntry)
                {
                    actionUrl = PublishedUrl(dataGraphTriple.Object.ToString());
                    string shapesGraphUrl = PublishedUrl(graph.SelectTriples(s: action, p: ShaclShapesGraph).First().Object.ToString());
                    actionGraphs.Add(new W3CGraphFile(ShapesGraphRole, LocalPath(shapesGraphUrl), shapesGraphUrl));
                }

                // SPARQL evaluation tests wrap the request and its dataset in a blank node: RDF 1.1 and syntax tests point straight at the file
                else if (action.IsBlank)
                {
                    actionUrl = PublishedUrl((graph.SelectTriples(s: action, p: QueryRequest).FirstOrDefault() ?? graph.SelectTriples(s: action, p: UpdateRequest).First()).Object.ToString());
                    actionGraphs = ReadDataset(action);
                }

                // Syntax tests have no expected result: SPARQL update tests expect a dataset instead of a file
                RDFPatternMember result = graph.SelectTriples(s: entry, p: Result).FirstOrDefault()?.Object;
                string resultUrl = result is RDFResource { IsBlank: false } && !isShaclEntry ? PublishedUrl(result.ToString()) : null;
                List<W3CGraphFile> resultGraphs = result is RDFResource { IsBlank: true } resultDataset && !isShaclEntry ? ReadDataset(resultDataset) : new List<W3CGraphFile>();
                string resultPath = resultUrl == null ? null : LocalPath(resultUrl);

                // The expected report of a SHACL test is written inside the file that declares the entry
                if (isShaclEntry && result is RDFResource { IsBlank: true })
                {
                    resultUrl = manifestUrl;
                    resultPath = LocalPath(manifestUrl);
                }
                // The result sht:Failure is a vocabulary IRI instead of a file: the entry expects that the validation cannot run
                else if (isShaclEntry)
                    resultUrl = result.ToString();

                testCases.Add(new W3CTestCase(entry.ToString(), type.Substring(type.LastIndexOfAny(new[] { '#', '/' }) + 1), name, LocalPath(actionUrl), actionUrl,
                                              resultPath, resultUrl, actionGraphs, resultGraphs));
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
