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

namespace RDFSharp.Test.W3C;

/// <summary>
/// One entry of a W3C manifest, with the published IRIs of its files and the local paths they are read from.
/// </summary>
/// <remarks>ResultPath and ResultUrl are null when the entry declares no mf:result or a dataset of files as result; a SHACL entry has the data graph as action and its shapes graph as the only ActionGraphs file named W3CManifest.ShapesGraphRole with the expected report inside the file at ResultPath (null when ResultUrl is sht:Failure).</remarks>
public sealed record W3CTestCase(string Id, string Type, string Name, string ActionPath, string ActionUrl, string ResultPath, string ResultUrl,
                                 IReadOnlyList<W3CGraphFile> ActionGraphs, IReadOnlyList<W3CGraphFile> ResultGraphs)
{
    /// <summary>
    /// Label that the test runner shows: the fragment of the test IRI (its last path segment without one) followed by its name when the two differ.
    /// </summary>
    public string DisplayName
    {
        get
        {
            // The fragment is what a W3C report cites so it is the handle to pass to --filter: a test IRI without one is told by its last path segment
            string fragment = Id.Contains('#') ? Id.Substring(Id.IndexOf('#') + 1) : Id.Substring(Id.LastIndexOf('/') + 1);
            return fragment == Name ? fragment : $"{fragment} ({Name})";
        }
    }
}
