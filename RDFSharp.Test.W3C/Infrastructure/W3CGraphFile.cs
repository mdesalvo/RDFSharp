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

namespace RDFSharp.Test.W3C;

/// <summary>
/// One RDF file of a test dataset: the graph it feeds (null for the default graph) with its local path and published URL.
/// </summary>
/// <remarks>Url is the base IRI that relative IRIs inside the file resolve against.</remarks>
public sealed record W3CGraphFile(string GraphName, string Path, string Url);
