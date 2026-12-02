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

namespace RDFSharp.Test.W3C;

/// <summary>
/// Reads the test cases of a W3C manifest and of the manifests that it includes.
/// </summary>
internal static class W3CManifest
{
    private const string ManifestNamespace = "http://www.w3.org/2001/sw/DataAccess/tests/test-manifest#";

    private static readonly RDFResource Entries = new RDFResource(ManifestNamespace + "entries");
    private static readonly RDFResource Include = new RDFResource(ManifestNamespace + "include");
    private static readonly RDFResource Name = new RDFResource(ManifestNamespace + "name");
    private static readonly RDFResource Action = new RDFResource(ManifestNamespace + "action");
    private static readonly RDFResource Result = new RDFResource(ManifestNamespace + "result");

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
        RDFResource manifest = new RDFResource(manifestUrl);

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
                string actionUrl = graph.SelectTriples(s: entry, p: Action).First().Object.ToString();

                // Syntax tests have no expected result
                string resultUrl = graph.SelectTriples(s: entry, p: Result).FirstOrDefault()?.Object.ToString();

                testCases.Add(new W3CTestCase(entry.ToString(), type.Substring(type.LastIndexOfAny(new[] { '#', '/' }) + 1), name, LocalPath(actionUrl), actionUrl, resultUrl == null ? null : LocalPath(resultUrl)));
            }
        }

        return testCases;

        #region Utilities
        // The suite is read from disk: the published URL only tells which file of the copy is meant
        string LocalPath(string publishedUrl)
            => Path.Combine(suiteDirectory, Uri.UnescapeDataString(publishedUrl.Substring(publishedBase.Length)));
        #endregion
    }
}
