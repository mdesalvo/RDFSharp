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
/// <remarks>ResultPath and ResultUrl are null when the entry declares no mf:result or a dataset of files as result.</remarks>
public sealed record W3CTestCase(string Id, string Type, string Name, string ActionPath, string ActionUrl, string ResultPath, string ResultUrl,
                                 IReadOnlyList<W3CGraphFile> ActionGraphs, IReadOnlyList<W3CGraphFile> ResultGraphs)
{
    /// <summary>
    /// Label that the test runner shows: the fragment of the test IRI followed by its mf:name when the two differ.
    /// </summary>
    public string DisplayName
    {
        get
        {
            // The fragment is what a W3C report cites, so it is the handle to pass to --filter
            string fragment = Id.Substring(Id.IndexOf('#') + 1);
            return fragment == Name ? fragment : $"{fragment} ({Name})";
        }
    }
}
