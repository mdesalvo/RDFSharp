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
using System.IO;
using System.Linq;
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

    [TestMethod]
    [Timeout(10000)]
    public void ShouldRejectQuicklyReportsDifferingInHowResultsShareValues()
    {
        // Two results exchange their blank node values: the nodes keep alike statements so only the colours of their neighbours tell the graphs apart
        List<W3CQuad> expected = ReportWithSharedValues("_:e", false);
        List<W3CQuad> actual = ReportWithSharedValues("_:a", true);

        Assert.IsNotNull(W3CGraphComparer.FindDifference(expected, actual));
    }

    [TestMethod]
    [Timeout(10000)]
    public void ShouldMatchReportsWithSharedValuesAndRenamedBlankNodes()
    {
        // The same size as the rejected pair: the refinement must not turn the symmetric results into a reason to refuse an isomorphic graph
        List<W3CQuad> expected = ReportWithSharedValues("_:e", false);
        List<W3CQuad> actual = ReportWithSharedValues("_:a", false);
        actual.Reverse();

        Assert.IsNull(W3CGraphComparer.FindDifference(expected, actual));
    }
    #endregion

    #region Utilities
    /// <summary>
    /// Builds a report of twenty results that look alike: five shapes each seen by four results and four blank node values each shared by five results.
    /// </summary>
    private static List<W3CQuad> ReportWithSharedValues(string prefix, bool exchangeValues)
    {
        List<W3CQuad> quads = new List<W3CQuad>();

        // The statements of the results come before the ones of the values: a search that binds nodes in order of appearance reaches the values last
        for (int resultIndex = 0; resultIndex < 20; resultIndex++)
        {
            string result = $"{prefix}result{resultIndex}";
            quads.Add(new W3CQuad($"{prefix}report", "<http://ex/result>", result, string.Empty));
            quads.Add(new W3CQuad(result, "<http://ex/focusNode>", "<http://ex/focus>", string.Empty));
            quads.Add(new W3CQuad(result, "<http://ex/sourceShape>", $"<http://ex/shape{resultIndex % 5}>", string.Empty));
        }
        for (int resultIndex = 0; resultIndex < 20; resultIndex++)
        {
            // The values are shared by the results of the same block of five: the shape repeats in every block
            int valueIndex = resultIndex / 5;

            // The first result of the first block and the second result of the second block take each other's value
            if (exchangeValues && resultIndex == 0)
                valueIndex = 1;
            else if (exchangeValues && resultIndex == 6)
                valueIndex = 0;

            quads.Add(new W3CQuad($"{prefix}result{resultIndex}", "<http://ex/value>", $"{prefix}value{valueIndex}", string.Empty));
        }
        return quads;
    }

    /// <summary>
    /// Parses N-Triples text with RDFSharp and gives its statements.
    /// </summary>
    private static List<W3CQuad> Quads(string nTriples)
    {
        using MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(nTriples));
        return W3CGraphComparer.ToQuads(RDFGraph.FromStream(RDFModelEnums.RDFFormats.NTriples, stream));
    }
    #endregion
}
