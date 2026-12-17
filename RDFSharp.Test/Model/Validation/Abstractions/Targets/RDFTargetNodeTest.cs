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

using Microsoft.VisualStudio.TestTools.UnitTesting;
using RDFSharp.Model;

namespace RDFSharp.Test.Model;

[TestClass]
public class RDFTargetNodeTest
{
    #region Test
    [TestMethod]
    public void ShouldCreateTargetNode()
    {
        RDFTargetNode targetNode = new RDFTargetNode(new RDFResource("ex:targetNode"));

        Assert.IsNotNull(targetNode);
        Assert.IsTrue(targetNode.TargetValue.Equals(new RDFResource("ex:targetNode")));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingTargetNodeBecauseNullValue()
        => Assert.ThrowsExactly<RDFModelException>(() => _ = new RDFTargetNode(null as RDFResource));

    [TestMethod]
    public void ShouldCreateTargetNodeOnLiteral()
    {
        RDFTargetNode targetNode = new RDFTargetNode(new RDFTypedLiteral("42", RDFModelEnums.RDFDatatypes.XSD_INTEGER));

        Assert.IsTrue(targetNode.TargetLiteral.Equals(new RDFTypedLiteral("42", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        Assert.IsNull(targetNode.TargetValue);
    }

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingTargetNodeBecauseNullLiteral()
        => Assert.ThrowsExactly<RDFModelException>(() => _ = new RDFTargetNode(null as RDFLiteral));

    [TestMethod]
    public void ShouldExportTargetNodeOnLiteral()
    {
        RDFTargetNode targetNode = new RDFTargetNode(new RDFPlainLiteral("yesterday"));
        RDFGraph graph = targetNode.ToRDFGraph(new RDFNodeShape(new RDFResource("ex:nodeShape")));

        Assert.AreEqual(1, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.SHACL.TARGET_NODE, new RDFPlainLiteral("yesterday"))));
    }

    [TestMethod]
    public void ShouldExportTargetNode()
    {
        RDFTargetNode targetNode = new RDFTargetNode(new RDFResource("ex:targetNode"));
        RDFGraph graph = targetNode.ToRDFGraph(new RDFNodeShape(new RDFResource("ex:nodeShape")));

        Assert.IsNotNull(graph);
        Assert.AreEqual(1, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.SHACL.TARGET_NODE, targetNode.TargetValue)));
    }
    #endregion
}