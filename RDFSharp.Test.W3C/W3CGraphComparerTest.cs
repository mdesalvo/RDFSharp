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

using System.IO;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RDFSharp.Model;

namespace RDFSharp.Test.W3C;

[TestClass]
public class W3CGraphComparerTest
{
    #region Tests
    [TestMethod]
    public void ShouldMatchGraphsWithRenamedBlankNodes()
    {
        string expected = "_:a <http://ex/p> _:b .\n_:b <http://ex/p> \"x\" .\n<http://ex/s> <http://ex/q> _:a .";
        string actual = "_:y <http://ex/p> \"x\" .\n<http://ex/s> <http://ex/q> _:z .\n_:z <http://ex/p> _:y .";

        Assert.IsNull(W3CGraphComparer.FindDifference(Quads(expected), Quads(actual)));
    }

    [TestMethod]
    public void ShouldDistinguishGraphsDifferingOnlyInBlankNodeStructure()
    {
        string cycle = "_:a <http://ex/p> _:b .\n_:b <http://ex/p> _:a .";
        string chain = "_:a <http://ex/p> _:b .\n_:b <http://ex/p> _:c .";

        Assert.IsNotNull(W3CGraphComparer.FindDifference(Quads(cycle), Quads(chain)));
        Assert.IsNotNull(W3CGraphComparer.FindDifference(Quads(chain), Quads(cycle)));
    }

    [TestMethod]
    public void ShouldReportGroundDifference()
    {
        string expected = "<http://ex/s> <http://ex/p> \"x\" .";
        string actual = "<http://ex/s> <http://ex/p> \"y\" .";

        string difference = W3CGraphComparer.FindDifference(Quads(expected), Quads(actual));

        StringAssert.Contains(difference, "missing");
        StringAssert.Contains(difference, "unexpected");
    }

    [TestMethod]
    public void ShouldMatchDatasetsWithBlankGraphName()
    {
        W3CQuad[] expected =
        {
            new W3CQuad("_:g", "<http://ex/p>", "_:o", "_:g"),
            new W3CQuad("_:o", "<http://ex/p>", "\"x\"", "_:g")
        };
        W3CQuad[] actual =
        {
            new W3CQuad("_:graph", "<http://ex/p>", "_:node", "_:graph"),
            new W3CQuad("_:node", "<http://ex/p>", "\"x\"", "_:graph")
        };

        Assert.IsNull(W3CGraphComparer.FindDifference(expected, actual));
    }

    [TestMethod]
    public void ShouldDistinguishDatasetsDifferingInGraphName()
    {
        W3CQuad[] expected = { new W3CQuad("<http://ex/s>", "<http://ex/p>", "<http://ex/o>", "_:g") };
        W3CQuad[] actual = { new W3CQuad("<http://ex/s>", "<http://ex/p>", "<http://ex/o>", "<http://ex/g>") };

        Assert.IsNotNull(W3CGraphComparer.FindDifference(expected, actual));
    }
    #endregion

    #region Utilities
    /// <summary>
    /// Parses N-Triples text with RDFSharp and gives its statements.
    /// </summary>
    private static System.Collections.Generic.List<W3CQuad> Quads(string nTriples)
    {
        using MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(nTriples));
        return W3CGraphComparer.ToQuads(RDFGraph.FromStream(RDFModelEnums.RDFFormats.NTriples, stream));
    }
    #endregion
}
