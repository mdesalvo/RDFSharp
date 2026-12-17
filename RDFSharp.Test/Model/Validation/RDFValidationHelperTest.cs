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
using RDFSharp.Query;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace RDFSharp.Test.Model;

[TestClass]
public class RDFValidationHelperTest
{
    #region Properties
    private RDFGraph dataGraph;
    #endregion

    #region Ctors
    [TestInitialize]
    public void Initialize()
    {
        dataGraph = new RDFGraph();
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Person")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.FOAF.NAME, new RDFPlainLiteral("Alice")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("14", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.FOAF.KNOWS, new RDFResource("ex:Bob")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Bob"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Person")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Bob"), RDFVocabulary.FOAF.NAME, new RDFPlainLiteral("Bob", "en")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Bob"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("17", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Bob"), RDFVocabulary.FOAF.KNOWS, new RDFResource("ex:Jane")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Jane"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Person")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Jane"), RDFVocabulary.FOAF.NAME, new RDFTypedLiteral("Jane", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Jane"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("11", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Jane"), RDFVocabulary.FOAF.KNOWS, new RDFResource("ex:Steve")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Steve"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Human")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Steve"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("12", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Steve"), RDFVocabulary.FOAF.KNOWS, new RDFResource("ex:Alice")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Steve"), RDFVocabulary.FOAF.KNOWS, new RDFResource("ex:Bob")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Steve"), RDFVocabulary.FOAF.AGENT, new RDFResource("ex:Carl")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Carl"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Man")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Carl"), RDFVocabulary.FOAF.NAME, new RDFPlainLiteral("Carl", "en-us")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Carl"), RDFVocabulary.FOAF.NICK, new RDFPlainLiteral("Carl", "en")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Carl"), RDFVocabulary.FOAF.OPEN_ID, new RDFPlainLiteral("Carl")));

        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Person"), RDFVocabulary.RDFS.SUB_CLASS_OF, new RDFResource("ex:Human")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Guy"), RDFVocabulary.RDFS.SUB_CLASS_OF, new RDFResource("ex:Person")));
    }
    #endregion

    #region Tests
    [TestMethod]
    public void ShouldGetFocusNodesOfNodeShapeWithoutTargets()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);

        Assert.IsNotNull(focusNodes);
        Assert.IsEmpty(focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfPropertyShapeWithoutTargets()
    {
        RDFShape pShape = new RDFPropertyShape(new RDFResource("ex:propertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.AGE));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(pShape);

        Assert.IsNotNull(focusNodes);
        Assert.IsEmpty(focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfNodeShapeWithTargetClass()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"))
            .AddTarget(new RDFTargetClass(new RDFResource("ex:Person")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);

        Assert.IsNotNull(focusNodes);
        Assert.HasCount(3, focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfPropertyShapeWithTargetClass()
    {
        RDFShape pShape = new RDFPropertyShape(new RDFResource("ex:propertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.KNOWS))
            .AddTarget(new RDFTargetClass(new RDFResource("ex:Person")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(pShape);

        Assert.IsNotNull(focusNodes);
        Assert.HasCount(3, focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfNodeShapeWithTargetClassAndReasoning()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"))
            .AddTarget(new RDFTargetClass(new RDFResource("ex:Human")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);

        Assert.IsNotNull(focusNodes);
        Assert.HasCount(4, focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfPropertyShapeWithTargetClassAndReasoning()
    {
        RDFShape pShape = new RDFPropertyShape(new RDFResource("ex:propertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.KNOWS))
            .AddTarget(new RDFTargetClass(new RDFResource("ex:Human")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(pShape);

        Assert.IsNotNull(focusNodes);
        Assert.HasCount(4, focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfNodeShapeWithTargetClassNoInstances()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"))
            .AddTarget(new RDFTargetClass(new RDFResource("ex:Guy")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);

        Assert.IsNotNull(focusNodes);
        Assert.IsEmpty(focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfPropertyShapeWithTargetClassNoInstances()
    {
        RDFShape pShape = new RDFPropertyShape(new RDFResource("ex:propertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.KNOWS))
            .AddTarget(new RDFTargetClass(new RDFResource("ex:Guy")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(pShape);

        Assert.IsNotNull(focusNodes);
        Assert.IsEmpty(focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfNodeShapeWithTargetClassUnexisting()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"))
            .AddTarget(new RDFTargetClass(new RDFResource("ex:People")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);

        Assert.IsNotNull(focusNodes);
        Assert.IsEmpty(focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfPropertyShapeWithTargetClassUnexisting()
    {
        RDFShape pShape = new RDFPropertyShape(new RDFResource("ex:propertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.KNOWS))
            .AddTarget(new RDFTargetClass(new RDFResource("ex:People")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(pShape);

        Assert.IsNotNull(focusNodes);
        Assert.IsEmpty(focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfNodeShapeWithTargetNode()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"))
            .AddTarget(new RDFTargetNode(new RDFResource("ex:Alice")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);

        Assert.IsNotNull(focusNodes);
        Assert.HasCount(1, focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfPropertyShapeWithTargetNode()
    {
        RDFShape pShape = new RDFPropertyShape(new RDFResource("ex:propertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.KNOWS))
            .AddTarget(new RDFTargetNode(new RDFResource("ex:Alice")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(pShape);

        Assert.IsNotNull(focusNodes);
        Assert.HasCount(1, focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfNodeShapeWithTargetSubjectsOf()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"))
            .AddTarget(new RDFTargetSubjectsOf(RDFVocabulary.FOAF.AGE));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);

        Assert.IsNotNull(focusNodes);
        Assert.HasCount(4, focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfPropertyShapeWithTargetSubjectsOf()
    {
        RDFShape pShape = new RDFPropertyShape(new RDFResource("ex:propertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.KNOWS))
            .AddTarget(new RDFTargetSubjectsOf(RDFVocabulary.FOAF.AGE));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(pShape);

        Assert.IsNotNull(focusNodes);
        Assert.HasCount(4, focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfNodeShapeWithTargetSubjectsOfUnexisting()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"))
            .AddTarget(new RDFTargetSubjectsOf(RDFVocabulary.FOAF.BASED_NEAR));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);

        Assert.IsNotNull(focusNodes);
        Assert.IsEmpty(focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfPropertyShapeWithTargetSubjectsOfUnexisting()
    {
        RDFShape pShape = new RDFPropertyShape(new RDFResource("ex:propertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.KNOWS))
            .AddTarget(new RDFTargetSubjectsOf(RDFVocabulary.FOAF.BASED_NEAR));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(pShape);

        Assert.IsNotNull(focusNodes);
        Assert.IsEmpty(focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfNodeShapeWithTargetObjectsOf()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"))
            .AddTarget(new RDFTargetObjectsOf(RDFVocabulary.FOAF.KNOWS));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);

        Assert.IsNotNull(focusNodes);
        Assert.HasCount(4, focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfPropertyShapeWithTargetObjectsOf()
    {
        RDFShape pShape = new RDFPropertyShape(new RDFResource("ex:propertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.AGE))
            .AddTarget(new RDFTargetObjectsOf(RDFVocabulary.FOAF.KNOWS));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(pShape);

        Assert.IsNotNull(focusNodes);
        Assert.HasCount(4, focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfNodeShapeWithTargetObjectsOfUnexisting()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"))
            .AddTarget(new RDFTargetObjectsOf(RDFVocabulary.FOAF.MBOX));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);

        Assert.IsNotNull(focusNodes);
        Assert.IsEmpty(focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfPropertyShapeWithTargetObjectsOfUnexisting()
    {
        RDFShape pShape = new RDFPropertyShape(new RDFResource("ex:propertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.KNOWS))
            .AddTarget(new RDFTargetObjectsOf(RDFVocabulary.FOAF.MBOX));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(pShape);

        Assert.IsNotNull(focusNodes);
        Assert.IsEmpty(focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfNodeShapeWithTargetSPARQL()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"))
            .AddTarget(new RDFTargetSPARQL(RDFSelectQuery.FromString(
                "SELECT ?THIS WHERE { ?THIS <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <ex:Person> }")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);

        Assert.IsNotNull(focusNodes);
        Assert.HasCount(3, focusNodes);
        Assert.IsTrue(focusNodes.Contains(new RDFResource("ex:Alice")));
        Assert.IsTrue(focusNodes.Contains(new RDFResource("ex:Bob")));
        Assert.IsTrue(focusNodes.Contains(new RDFResource("ex:Jane")));
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfNodeShapeWithTargetSPARQLKeepingLiterals()
    {
        //The "?this" binding may legally hit a literal (foaf:name), which is a focus node like any other term (SHACL 2.1)
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"))
            .AddTarget(new RDFTargetSPARQL(RDFSelectQuery.FromString(
                "SELECT ?THIS WHERE { ?S <http://xmlns.com/foaf/0.1/name> ?THIS }")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);

        Assert.IsNotNull(focusNodes);
        Assert.HasCount(4, focusNodes);
        Assert.IsTrue(focusNodes.TrueForAll(focusNode => focusNode is RDFLiteral));
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfNodeShapeWithTargetSPARQLNoMatches()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"))
            .AddTarget(new RDFTargetSPARQL(RDFSelectQuery.FromString(
                "SELECT ?THIS WHERE { ?THIS <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <ex:Alien> }")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);

        Assert.IsNotNull(focusNodes);
        Assert.IsEmpty(focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfNullShape()
    {
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(null);

        Assert.IsNotNull(focusNodes);
        Assert.IsEmpty(focusNodes);
    }

    [TestMethod]
    public void ShouldGetFocusNodesOfNullDataGraph()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"));
        List<RDFPatternMember> focusNodes = RDFValidationHelper.GetFocusNodesOf(null, nShape);

        Assert.IsNotNull(focusNodes);
        Assert.IsEmpty(focusNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfNodeShapeWithoutTargets()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);
        List<RDFPatternMember> valueNodes = [];
        focusNodes.ForEach(focusNode => valueNodes.AddRange(dataGraph.GetValueNodesOf(nShape, focusNode)));

        Assert.IsNotNull(valueNodes);
        Assert.IsEmpty(valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfPropertyShapeWithoutTargets()
    {
        RDFShape pShape = new RDFPropertyShape(new RDFResource("ex:propertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.AGE));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(pShape);
        List<RDFPatternMember> valueNodes = [];
        focusNodes.ForEach(focusNode => valueNodes.AddRange(dataGraph.GetValueNodesOf(pShape, focusNode)));

        Assert.IsNotNull(valueNodes);
        Assert.IsEmpty(valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfNodeShapeWithTargetClass()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"))
            .AddTarget(new RDFTargetClass(new RDFResource("ex:Person")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);
        List<RDFPatternMember> valueNodes = [];
        focusNodes.ForEach(focusNode => valueNodes.AddRange(dataGraph.GetValueNodesOf(nShape, focusNode)));

        Assert.IsNotNull(valueNodes);
        Assert.HasCount(3, valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfPropertyShapeWithTargetClass()
    {
        RDFShape pShape = new RDFPropertyShape(new RDFResource("ex:propertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.KNOWS))
            .AddTarget(new RDFTargetClass(new RDFResource("ex:Person")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(pShape);
        List<RDFPatternMember> valueNodes = [];
        focusNodes.ForEach(focusNode => valueNodes.AddRange(dataGraph.GetValueNodesOf(pShape, focusNode)));

        Assert.IsNotNull(valueNodes);
        Assert.HasCount(3, valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfNodeShapeWithTargetClassAndReasoning()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"))
            .AddTarget(new RDFTargetClass(new RDFResource("ex:Human")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);
        List<RDFPatternMember> valueNodes = [];
        focusNodes.ForEach(focusNode => valueNodes.AddRange(dataGraph.GetValueNodesOf(nShape, focusNode)));

        Assert.IsNotNull(valueNodes);
        Assert.HasCount(4, valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfPropertyShapeWithTargetClassAndReasoning()
    {
        RDFShape pShape = new RDFPropertyShape(new RDFResource("ex:propertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.KNOWS))
            .AddTarget(new RDFTargetClass(new RDFResource("ex:Human")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(pShape);
        List<RDFPatternMember> valueNodes = [];
        focusNodes.ForEach(focusNode => valueNodes.AddRange(dataGraph.GetValueNodesOf(pShape, focusNode)));

        Assert.IsNotNull(valueNodes);
        Assert.HasCount(5, valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfNodeShapeWithTargetClassNoInstances()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"))
            .AddTarget(new RDFTargetClass(new RDFResource("ex:Guy")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);
        List<RDFPatternMember> valueNodes = [];
        focusNodes.ForEach(focusNode => valueNodes.AddRange(dataGraph.GetValueNodesOf(nShape, focusNode)));

        Assert.IsNotNull(valueNodes);
        Assert.IsEmpty(valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfPropertyShapeWithTargetClassNoInstances()
    {
        RDFShape pShape = new RDFPropertyShape(new RDFResource("ex:propertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.KNOWS))
            .AddTarget(new RDFTargetClass(new RDFResource("ex:Guy")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(pShape);
        List<RDFPatternMember> valueNodes = [];
        focusNodes.ForEach(focusNode => valueNodes.AddRange(dataGraph.GetValueNodesOf(pShape, focusNode)));

        Assert.IsNotNull(valueNodes);
        Assert.IsEmpty(valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfNodeShapeWithTargetClassUnexisting()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"))
            .AddTarget(new RDFTargetClass(new RDFResource("ex:People")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);
        List<RDFPatternMember> valueNodes = [];
        focusNodes.ForEach(focusNode => valueNodes.AddRange(dataGraph.GetValueNodesOf(nShape, focusNode)));

        Assert.IsNotNull(valueNodes);
        Assert.IsEmpty(valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfPropertyShapeWithTargetClassUnexisting()
    {
        RDFShape pShape = new RDFPropertyShape(new RDFResource("ex:propertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.KNOWS))
            .AddTarget(new RDFTargetClass(new RDFResource("ex:People")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(pShape);
        List<RDFPatternMember> valueNodes = [];
        focusNodes.ForEach(focusNode => valueNodes.AddRange(dataGraph.GetValueNodesOf(pShape, focusNode)));

        Assert.IsNotNull(valueNodes);
        Assert.IsEmpty(valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfNodeShapeWithTargetNode()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"))
            .AddTarget(new RDFTargetNode(new RDFResource("ex:Alice")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);
        List<RDFPatternMember> valueNodes = [];
        focusNodes.ForEach(focusNode => valueNodes.AddRange(dataGraph.GetValueNodesOf(nShape, focusNode)));

        Assert.IsNotNull(valueNodes);
        Assert.HasCount(1, valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfPropertyShapeWithTargetNode()
    {
        RDFShape pShape = new RDFPropertyShape(new RDFResource("ex:propertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.KNOWS))
            .AddTarget(new RDFTargetNode(new RDFResource("ex:Alice")));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(pShape);
        List<RDFPatternMember> valueNodes = [];
        focusNodes.ForEach(focusNode => valueNodes.AddRange(dataGraph.GetValueNodesOf(pShape, focusNode)));

        Assert.IsNotNull(valueNodes);
        Assert.HasCount(1, valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfNodeShapeWithTargetSubjectsOf()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"))
            .AddTarget(new RDFTargetSubjectsOf(RDFVocabulary.FOAF.AGE));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);
        List<RDFPatternMember> valueNodes = [];
        focusNodes.ForEach(focusNode => valueNodes.AddRange(dataGraph.GetValueNodesOf(nShape, focusNode)));

        Assert.IsNotNull(valueNodes);
        Assert.HasCount(4, valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfPropertyShapeWithTargetSubjectsOf()
    {
        RDFShape pShape = new RDFPropertyShape(new RDFResource("ex:propertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.KNOWS))
            .AddTarget(new RDFTargetSubjectsOf(RDFVocabulary.FOAF.AGE));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(pShape);
        List<RDFPatternMember> valueNodes = [];
        focusNodes.ForEach(focusNode => valueNodes.AddRange(dataGraph.GetValueNodesOf(pShape, focusNode)));

        Assert.IsNotNull(valueNodes);
        Assert.HasCount(5, valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfNodeShapeWithTargetSubjectsOfUnexisting()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"))
            .AddTarget(new RDFTargetSubjectsOf(RDFVocabulary.FOAF.BASED_NEAR));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);
        List<RDFPatternMember> valueNodes = [];
        focusNodes.ForEach(focusNode => valueNodes.AddRange(dataGraph.GetValueNodesOf(nShape, focusNode)));

        Assert.IsNotNull(valueNodes);
        Assert.IsEmpty(valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfPropertyShapeWithTargetSubjectsOfUnexisting()
    {
        RDFShape pShape = new RDFPropertyShape(new RDFResource("ex:propertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.KNOWS))
            .AddTarget(new RDFTargetSubjectsOf(RDFVocabulary.FOAF.BASED_NEAR));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(pShape);
        List<RDFPatternMember> valueNodes = [];
        focusNodes.ForEach(focusNode => valueNodes.AddRange(dataGraph.GetValueNodesOf(pShape, focusNode)));

        Assert.IsNotNull(valueNodes);
        Assert.IsEmpty(valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfNodeShapeWithTargetObjectsOf()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"))
            .AddTarget(new RDFTargetObjectsOf(RDFVocabulary.FOAF.KNOWS));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);
        List<RDFPatternMember> valueNodes = [];
        focusNodes.ForEach(focusNode => valueNodes.AddRange(dataGraph.GetValueNodesOf(nShape, focusNode)));

        Assert.IsNotNull(valueNodes);
        Assert.HasCount(4, valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfPropertyShapeWithTargetObjectsOf()
    {
        RDFShape pShape = new RDFPropertyShape(new RDFResource("ex:propertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.AGE))
            .AddTarget(new RDFTargetObjectsOf(RDFVocabulary.FOAF.KNOWS));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(pShape);
        List<RDFPatternMember> valueNodes = [];
        focusNodes.ForEach(focusNode => valueNodes.AddRange(dataGraph.GetValueNodesOf(pShape, focusNode)));

        Assert.IsNotNull(valueNodes);
        Assert.HasCount(4, valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfNodeShapeWithTargetObjectsOfUnexisting()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"))
            .AddTarget(new RDFTargetObjectsOf(RDFVocabulary.FOAF.MBOX));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(nShape);
        List<RDFPatternMember> valueNodes = [];
        focusNodes.ForEach(focusNode => valueNodes.AddRange(dataGraph.GetValueNodesOf(nShape, focusNode)));

        Assert.IsNotNull(valueNodes);
        Assert.IsEmpty(valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfPropertyShapeWithTargetObjectsOfUnexisting()
    {
        RDFShape pShape = new RDFPropertyShape(new RDFResource("ex:propertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.KNOWS))
            .AddTarget(new RDFTargetObjectsOf(RDFVocabulary.FOAF.MBOX));
        List<RDFPatternMember> focusNodes = dataGraph.GetFocusNodesOf(pShape);
        List<RDFPatternMember> valueNodes = [];
        focusNodes.ForEach(focusNode => valueNodes.AddRange(dataGraph.GetValueNodesOf(pShape, focusNode)));

        Assert.IsNotNull(valueNodes);
        Assert.IsEmpty(valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfNullShape()
    {
        List<RDFPatternMember> valueNodes = dataGraph.GetValueNodesOf(null, new RDFResource("ex:Alice"));

        Assert.IsNotNull(valueNodes);
        Assert.IsEmpty(valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfNullDataGraph()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"));
        List<RDFPatternMember> valueNodes = RDFValidationHelper.GetValueNodesOf(null, nShape, new RDFResource("ex:Alice"));

        Assert.IsNotNull(valueNodes);
        Assert.IsEmpty(valueNodes);
    }

    [TestMethod]
    public void ShouldGetValueNodesOfNullFocusNode()
    {
        RDFShape nShape = new RDFNodeShape(new RDFResource("ex:nodeShape"));
        List<RDFPatternMember> valueNodes = dataGraph.GetValueNodesOf(nShape, null);

        Assert.IsNotNull(valueNodes);
        Assert.IsEmpty(valueNodes);
    }

    [TestMethod]
    public void ShouldGetInstancesOfClass()
    {
        List<RDFPatternMember> persons = dataGraph.GetInstancesOfClass(new RDFResource("ex:Person"));

        Assert.IsNotNull(persons);
        Assert.HasCount(3, persons);
    }

    [TestMethod]
    public void ShouldGetInstancesOfClassWithReasoning()
    {
        List<RDFPatternMember> persons = dataGraph.GetInstancesOfClass(new RDFResource("ex:Human"));

        Assert.IsNotNull(persons);
        Assert.HasCount(4, persons);
    }

    [TestMethod]
    public void ShouldGetInstancesOfUnreferencedClass()
    {
        List<RDFPatternMember> persons = dataGraph.GetInstancesOfClass(new RDFResource("ex:Guy"));

        Assert.IsNotNull(persons);
        Assert.IsEmpty(persons);
    }

    [TestMethod]
    public void ShouldGetInstancesOfUnexistingClass()
    {
        List<RDFPatternMember> persons = dataGraph.GetInstancesOfClass(new RDFResource("ex:People"));

        Assert.IsNotNull(persons);
        Assert.IsEmpty(persons);
    }

    [TestMethod]
    public void ShouldGetInstancesOfNullClass()
    {
        List<RDFPatternMember> persons = dataGraph.GetInstancesOfClass(null);

        Assert.IsNotNull(persons);
        Assert.IsEmpty(persons);
    }

    [TestMethod]
    public void ShouldGetInstancesOfClassFromNullDataGraph()
    {
        List<RDFPatternMember> persons = RDFValidationHelper.GetInstancesOfClass(null, new RDFResource("ex:Person"));

        Assert.IsNotNull(persons);
        Assert.IsEmpty(persons);
    }

    [TestMethod]
    public void ShouldParseFromNullGraph()
    {
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(null);

        Assert.IsNull(shapesGraph);
    }

    [TestMethod]
    [DataRow(RDFValidationEnums.RDFShapeSeverity.Violation, RDFValidationEnums.RDFNodeKinds.BlankNode)]
    [DataRow(RDFValidationEnums.RDFShapeSeverity.Warning, RDFValidationEnums.RDFNodeKinds.BlankNodeOrIRI)]
    [DataRow(RDFValidationEnums.RDFShapeSeverity.Info, RDFValidationEnums.RDFNodeKinds.BlankNodeOrLiteral)]
    [DataRow(RDFValidationEnums.RDFShapeSeverity.Violation, RDFValidationEnums.RDFNodeKinds.IRI)]
    [DataRow(RDFValidationEnums.RDFShapeSeverity.Warning, RDFValidationEnums.RDFNodeKinds.IRIOrLiteral)]
    [DataRow(RDFValidationEnums.RDFShapeSeverity.Info, RDFValidationEnums.RDFNodeKinds.Literal)]
    public void ShouldParseNodeShapeFromGraph(RDFValidationEnums.RDFShapeSeverity severity, RDFValidationEnums.RDFNodeKinds nodeKind)
    {
        RDFNodeShape shape = new RDFNodeShape(new RDFResource("ex:nodeShape"));

        //Attributes
        shape.SetSeverity(severity);
        shape.AddMessage(new RDFPlainLiteral("message", "en-US"));

        //Targets
        shape.AddTarget(new RDFTargetClass(new RDFResource("ex:Person")));
        shape.AddTarget(new RDFTargetNode(new RDFResource("ex:Alice")));
        shape.AddTarget(new RDFTargetSubjectsOf(RDFVocabulary.FOAF.KNOWS));
        shape.AddTarget(new RDFTargetObjectsOf(RDFVocabulary.FOAF.KNOWS));

        //Constraints
        shape.AddConstraint(new RDFClassConstraint(new RDFResource("ex:Human")));
        shape.AddConstraint(new RDFAndConstraint().AddShape(shape));
        shape.AddConstraint(new RDFClosedConstraint(true).AddIgnoredProperty(RDFVocabulary.FOAF.KNOWS));
        shape.AddConstraint(new RDFDatatypeConstraint(RDFModelEnums.RDFDatatypes.XSD_INTEGER));
        shape.AddConstraint(new RDFDisjointConstraint(RDFVocabulary.FOAF.KNOWS));
        shape.AddConstraint(new RDFEqualsConstraint(RDFVocabulary.FOAF.KNOWS));
        shape.AddConstraint(new RDFHasValueConstraint(new RDFResource("ex:Alice")));
        shape.AddConstraint(new RDFHasValueConstraint(new RDFPlainLiteral("Alice")));
        shape.AddConstraint(new RDFInConstraint(RDFModelEnums.RDFItemTypes.Resource).AddValue(new RDFResource("ex:Alice")));
        shape.AddConstraint(new RDFInConstraint(RDFModelEnums.RDFItemTypes.Literal).AddValue(new RDFPlainLiteral("Alice")));
        shape.AddConstraint(new RDFLanguageInConstraint(["en-US"]));
        shape.AddConstraint(new RDFLessThanConstraint(new RDFResource("ex:prop")));
        shape.AddConstraint(new RDFLessThanOrEqualsConstraint(new RDFResource("ex:prop")));
        shape.AddConstraint(new RDFMaxCountConstraint(2));
        shape.AddConstraint(new RDFMaxExclusiveConstraint(new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        shape.AddConstraint(new RDFMaxInclusiveConstraint(new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        shape.AddConstraint(new RDFMaxLengthConstraint(2));
        shape.AddConstraint(new RDFMinCountConstraint(2));
        shape.AddConstraint(new RDFMinExclusiveConstraint(new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        shape.AddConstraint(new RDFMinInclusiveConstraint(new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        shape.AddConstraint(new RDFMinLengthConstraint(2));
        shape.AddConstraint(new RDFNodeConstraint(new RDFResource("ex:nodeShape")));
        shape.AddConstraint(new RDFNodeKindConstraint(nodeKind));
        shape.AddConstraint(new RDFNotConstraint(new RDFResource("ex:notShape")));
        shape.AddConstraint(new RDFOrConstraint().AddShape(shape));
        shape.AddConstraint(new RDFPatternConstraint(new Regex("^hello$", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Multiline | RegexOptions.IgnorePatternWhitespace)));
        shape.AddConstraint(new RDFPropertyConstraint(new RDFResource("ex:propertyShape")));
        shape.AddConstraint(new RDFQualifiedValueShapeConstraint(new RDFResource("ex:qvShape"), 2, 3));
        shape.AddConstraint(new RDFUniqueLangConstraint(true));
        shape.AddConstraint(new RDFXoneConstraint().AddShape(shape));

        //ShapesGraph
        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:shapesGraph"));
        shapesGraph.AddShape(shape);
        RDFGraph graph = shapesGraph.ToRDFGraph();
        RDFShapesGraph shapesGraph2 = RDFValidationHelper.FromRDFGraph(graph);

        #region Asserts
        Assert.IsNotNull(shapesGraph2);
        Assert.IsTrue(shapesGraph2.Equals(new RDFResource("ex:shapesGraph")));
        //The serialized shape plus the shapes referenced by sh:not and sh:qualifiedValueShape (SHACL 2.1 rule 4); ex:propertyShape lacks sh:path and is skipped
        Assert.AreEqual(3, shapesGraph2.ShapesCount);
        RDFNodeShape shape2 = shapesGraph2.SelectShape("ex:nodeShape") as RDFNodeShape;
        Assert.IsNotNull(shape2);

        //Attributes
        Assert.IsFalse(shape2.Deactivated);
        Assert.AreEqual(severity, shape2.Severity);
        Assert.AreEqual(1, shape2.MessagesCount);
        RDFPlainLiteral shape2Message = shape2.Messages[0] as RDFPlainLiteral;
        Assert.IsNotNull(shape2Message);
        Assert.IsTrue(shape2Message.Equals(new RDFPlainLiteral("message", "en-US")));

        //Targets
        Assert.AreEqual(4, shape2.TargetsCount);
        RDFTargetClass shape2TargetClass = shape2.Targets.First(x => x is RDFTargetClass) as RDFTargetClass;
        Assert.IsNotNull(shape2TargetClass);
        Assert.IsTrue(shape2TargetClass.TargetValue.Equals(new RDFResource("ex:Person")));
        RDFTargetNode shape2TargetNode = shape2.Targets.First(x => x is RDFTargetNode) as RDFTargetNode;
        Assert.IsNotNull(shape2TargetNode);
        Assert.IsTrue(shape2TargetNode.TargetValue.Equals(new RDFResource("ex:Alice")));
        RDFTargetSubjectsOf shape2TargetSubjectsOf = shape2.Targets.First(x => x is RDFTargetSubjectsOf) as RDFTargetSubjectsOf;
        Assert.IsNotNull(shape2TargetSubjectsOf);
        Assert.IsTrue(shape2TargetSubjectsOf.TargetValue.Equals(RDFVocabulary.FOAF.KNOWS));
        RDFTargetObjectsOf shape2TargetObjectsOf = shape2.Targets.First(x => x is RDFTargetObjectsOf) as RDFTargetObjectsOf;
        Assert.IsNotNull(shape2TargetObjectsOf);
        Assert.IsTrue(shape2TargetObjectsOf.TargetValue.Equals(RDFVocabulary.FOAF.KNOWS));

        //Constraints
        Assert.AreEqual(30, shape2.ConstraintsCount);
        RDFClassConstraint shape2ClassConstraint = shape2.Constraints.First(x => x is RDFClassConstraint) as RDFClassConstraint;
        Assert.IsNotNull(shape2ClassConstraint);
        Assert.IsTrue(shape2ClassConstraint.ClassType.Equals(new RDFResource("ex:Human")));
        RDFAndConstraint shape2AndConstraint = shape2.Constraints.First(x => x is RDFAndConstraint) as RDFAndConstraint;
        Assert.IsNotNull(shape2AndConstraint);
        Assert.IsTrue(shape2AndConstraint.AndShapes.ContainsKey(shape2.PatternMemberID));
        RDFClosedConstraint shape2ClosedConstraint = shape2.Constraints.First(x => x is RDFClosedConstraint) as RDFClosedConstraint;
        Assert.IsNotNull(shape2ClosedConstraint);
        Assert.IsTrue(shape2ClosedConstraint.Closed);
        Assert.IsTrue(shape2ClosedConstraint.IgnoredProperties.ContainsKey(RDFVocabulary.FOAF.KNOWS.PatternMemberID));
        RDFDatatypeConstraint shape2DatatypeConstraint = shape2.Constraints.First(x => x is RDFDatatypeConstraint) as RDFDatatypeConstraint;
        Assert.IsNotNull(shape2DatatypeConstraint);
        Assert.AreEqual(RDFModelEnums.RDFDatatypes.XSD_INTEGER.GetDatatypeFromEnum(), shape2DatatypeConstraint.Datatype.ToString());
        RDFDisjointConstraint shape2DisjointConstraint = shape2.Constraints.First(x => x is RDFDisjointConstraint) as RDFDisjointConstraint;
        Assert.IsNotNull(shape2DisjointConstraint);
        Assert.IsTrue(shape2DisjointConstraint.DisjointPredicate.Equals(RDFVocabulary.FOAF.KNOWS));
        RDFEqualsConstraint shape2EqualsConstraint = shape2.Constraints.First(x => x is RDFEqualsConstraint) as RDFEqualsConstraint;
        Assert.IsNotNull(shape2EqualsConstraint);
        Assert.IsTrue(shape2EqualsConstraint.EqualsPredicate.Equals(RDFVocabulary.FOAF.KNOWS));
        RDFHasValueConstraint shape2HasValueConstraintRes = shape2.Constraints.First(x => x is RDFHasValueConstraint
        {
            Value: RDFResource
        }) as RDFHasValueConstraint;
        Assert.IsNotNull(shape2HasValueConstraintRes);
        Assert.IsTrue(shape2HasValueConstraintRes.Value.Equals(new RDFResource("ex:Alice")));
        RDFHasValueConstraint shape2HasValueConstraintLit = shape2.Constraints.First(x => x is RDFHasValueConstraint
        {
            Value: RDFLiteral
        }) as RDFHasValueConstraint;
        Assert.IsNotNull(shape2HasValueConstraintLit);
        Assert.IsTrue(shape2HasValueConstraintLit.Value.Equals(new RDFPlainLiteral("Alice")));
        RDFInConstraint shape2InConstraintRes = shape2.Constraints.First(x => x is RDFInConstraint { ItemType: RDFModelEnums.RDFItemTypes.Resource }) as RDFInConstraint;
        Assert.IsNotNull(shape2InConstraintRes);
        Assert.IsTrue(shape2InConstraintRes.InValues.ContainsKey(new RDFResource("ex:Alice").PatternMemberID));
        RDFInConstraint shape2InConstraintLit = shape2.Constraints.First(x => x is RDFInConstraint { ItemType: RDFModelEnums.RDFItemTypes.Literal }) as RDFInConstraint;
        Assert.IsNotNull(shape2InConstraintLit);
        Assert.IsTrue(shape2InConstraintLit.InValues.ContainsKey(new RDFPlainLiteral("Alice").PatternMemberID));
        RDFLanguageInConstraint shape2LanguageInConstraint = shape2.Constraints.First(x => x is RDFLanguageInConstraint) as RDFLanguageInConstraint;
        Assert.IsNotNull(shape2LanguageInConstraint);
        Assert.Contains("EN-US", shape2LanguageInConstraint.LanguageTags);
        RDFLessThanConstraint shape2LessThanConstraint = shape2.Constraints.First(x => x is RDFLessThanConstraint) as RDFLessThanConstraint;
        Assert.IsNotNull(shape2LessThanConstraint);
        Assert.IsTrue(shape2LessThanConstraint.LessThanPredicate.Equals(new RDFResource("ex:prop")));
        RDFLessThanOrEqualsConstraint shape2LessThanOrEqualsConstraint = shape2.Constraints.First(x => x is RDFLessThanOrEqualsConstraint) as RDFLessThanOrEqualsConstraint;
        Assert.IsNotNull(shape2LessThanOrEqualsConstraint);
        Assert.IsTrue(shape2LessThanOrEqualsConstraint.LessThanOrEqualsPredicate.Equals(new RDFResource("ex:prop")));
        RDFMaxCountConstraint shape2MaxCountConstraint = shape2.Constraints.First(x => x is RDFMaxCountConstraint) as RDFMaxCountConstraint;
        Assert.IsNotNull(shape2MaxCountConstraint);
        Assert.AreEqual(2, shape2MaxCountConstraint.MaxCount);
        RDFMaxExclusiveConstraint shape2MaxExclusiveConstraint = shape2.Constraints.First(x => x is RDFMaxExclusiveConstraint) as RDFMaxExclusiveConstraint;
        Assert.IsNotNull(shape2MaxExclusiveConstraint);
        Assert.IsTrue(shape2MaxExclusiveConstraint.Value.Equals(new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        RDFMaxInclusiveConstraint shape2MaxInclusiveConstraint = shape2.Constraints.First(x => x is RDFMaxInclusiveConstraint) as RDFMaxInclusiveConstraint;
        Assert.IsNotNull(shape2MaxInclusiveConstraint);
        Assert.IsTrue(shape2MaxInclusiveConstraint.Value.Equals(new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        RDFMaxLengthConstraint shape2MaxLengthConstraint = shape2.Constraints.First(x => x is RDFMaxLengthConstraint) as RDFMaxLengthConstraint;
        Assert.IsNotNull(shape2MaxLengthConstraint);
        Assert.AreEqual(2, shape2MaxLengthConstraint.MaxLength);
        RDFMinCountConstraint shape2MinCountConstraint = shape2.Constraints.First(x => x is RDFMinCountConstraint) as RDFMinCountConstraint;
        Assert.IsNotNull(shape2MinCountConstraint);
        Assert.AreEqual(2, shape2MinCountConstraint.MinCount);
        RDFMinExclusiveConstraint shape2MinExclusiveConstraint = shape2.Constraints.First(x => x is RDFMinExclusiveConstraint) as RDFMinExclusiveConstraint;
        Assert.IsNotNull(shape2MinExclusiveConstraint);
        Assert.IsTrue(shape2MinExclusiveConstraint.Value.Equals(new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        RDFMinInclusiveConstraint shape2MinInclusiveConstraint = shape2.Constraints.First(x => x is RDFMinInclusiveConstraint) as RDFMinInclusiveConstraint;
        Assert.IsNotNull(shape2MinInclusiveConstraint);
        Assert.IsTrue(shape2MinInclusiveConstraint.Value.Equals(new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        RDFMinLengthConstraint shape2MinLengthConstraint = shape2.Constraints.First(x => x is RDFMinLengthConstraint) as RDFMinLengthConstraint;
        Assert.IsNotNull(shape2MinLengthConstraint);
        Assert.AreEqual(2, shape2MinLengthConstraint.MinLength);
        RDFNodeConstraint shape2NodeConstraint = shape2.Constraints.First(x => x is RDFNodeConstraint) as RDFNodeConstraint;
        Assert.IsNotNull(shape2NodeConstraint);
        Assert.IsTrue(shape2NodeConstraint.NodeShapeUri.Equals(new RDFResource("ex:nodeShape")));
        RDFNodeKindConstraint shape2NodeKindConstraint = shape2.Constraints.First(x => x is RDFNodeKindConstraint) as RDFNodeKindConstraint;
        Assert.IsNotNull(shape2NodeKindConstraint);
        Assert.AreEqual(nodeKind, shape2NodeKindConstraint.NodeKind);
        RDFNotConstraint shape2NotConstraint = shape2.Constraints.First(x => x is RDFNotConstraint) as RDFNotConstraint;
        Assert.IsNotNull(shape2NotConstraint);
        Assert.IsTrue(shape2NotConstraint.NotShape.Equals(new RDFResource("ex:notShape")));
        RDFOrConstraint shape2OrConstraint = shape2.Constraints.First(x => x is RDFOrConstraint) as RDFOrConstraint;
        Assert.IsNotNull(shape2OrConstraint);
        Assert.IsTrue(shape2OrConstraint.OrShapes.ContainsKey(shape2.PatternMemberID));
        RDFPatternConstraint shape2PatternConstraint = shape2.Constraints.First(x => x is RDFPatternConstraint) as RDFPatternConstraint;
        Assert.IsNotNull(shape2PatternConstraint);
        Assert.IsTrue(shape2PatternConstraint.RegEx.ToString().Equals("^hello$", System.StringComparison.Ordinal));
        Assert.IsTrue(shape2PatternConstraint.RegEx.Options.HasFlag(RegexOptions.IgnoreCase));
        Assert.IsTrue(shape2PatternConstraint.RegEx.Options.HasFlag(RegexOptions.Singleline));
        Assert.IsTrue(shape2PatternConstraint.RegEx.Options.HasFlag(RegexOptions.Multiline));
        Assert.IsTrue(shape2PatternConstraint.RegEx.Options.HasFlag(RegexOptions.IgnorePatternWhitespace));
        RDFPropertyConstraint shape2PropertyConstraint = shape2.Constraints.First(x => x is RDFPropertyConstraint) as RDFPropertyConstraint;
        Assert.IsNotNull(shape2PropertyConstraint);
        Assert.IsTrue(shape2PropertyConstraint.PropertyShapeUri.Equals(new RDFResource("ex:propertyShape")));
        RDFQualifiedValueShapeConstraint shape2QualifiedValueShapeConstraint = shape2.Constraints.First(x => x is RDFQualifiedValueShapeConstraint) as RDFQualifiedValueShapeConstraint;
        Assert.IsNotNull(shape2QualifiedValueShapeConstraint);
        Assert.IsTrue(shape2QualifiedValueShapeConstraint.QualifiedValueShapeUri.Equals(new RDFResource("ex:qvShape")));
        Assert.AreEqual(2, shape2QualifiedValueShapeConstraint.QualifiedValueMinCount);
        Assert.AreEqual(3, shape2QualifiedValueShapeConstraint.QualifiedValueMaxCount);
        RDFUniqueLangConstraint shape2UniqueLangConstraint = shape2.Constraints.First(x => x is RDFUniqueLangConstraint) as RDFUniqueLangConstraint;
        Assert.IsNotNull(shape2UniqueLangConstraint);
        Assert.IsTrue(shape2UniqueLangConstraint.UniqueLang);
        RDFXoneConstraint shape2XoneConstraint = shape2.Constraints.First(x => x is RDFXoneConstraint) as RDFXoneConstraint;
        Assert.IsNotNull(shape2XoneConstraint);
        Assert.IsTrue(shape2XoneConstraint.XoneShapes.Contains(shape2));
        #endregion
    }

    [TestMethod]
    [DataRow(RDFValidationEnums.RDFShapeSeverity.Violation, RDFValidationEnums.RDFNodeKinds.BlankNode)]
    [DataRow(RDFValidationEnums.RDFShapeSeverity.Warning, RDFValidationEnums.RDFNodeKinds.BlankNodeOrIRI)]
    [DataRow(RDFValidationEnums.RDFShapeSeverity.Info, RDFValidationEnums.RDFNodeKinds.BlankNodeOrLiteral)]
    [DataRow(RDFValidationEnums.RDFShapeSeverity.Violation, RDFValidationEnums.RDFNodeKinds.IRI)]
    [DataRow(RDFValidationEnums.RDFShapeSeverity.Warning, RDFValidationEnums.RDFNodeKinds.IRIOrLiteral)]
    [DataRow(RDFValidationEnums.RDFShapeSeverity.Info, RDFValidationEnums.RDFNodeKinds.Literal)]
    public void ShouldParsePropertyShapeFromGraph(RDFValidationEnums.RDFShapeSeverity severity, RDFValidationEnums.RDFNodeKinds nodeKind)
    {
        RDFPropertyShape shape = new RDFPropertyShape(new RDFResource("ex:propertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.KNOWS));

        //Attributes
        shape.SetSeverity(severity);
        shape.AddMessage(new RDFPlainLiteral("message", "en-US"));

        //NonValidating
        shape.AddDescription(new RDFPlainLiteral("description", "en-US"));
        shape.AddName(new RDFPlainLiteral("name", "en-US"));
        shape.SetOrder(1);
        shape.SetGroup(new RDFResource("ex:shapeGroup"));

        //Targets
        shape.AddTarget(new RDFTargetClass(new RDFResource("ex:Person")));
        shape.AddTarget(new RDFTargetNode(new RDFResource("ex:Alice")));
        shape.AddTarget(new RDFTargetSubjectsOf(RDFVocabulary.FOAF.KNOWS));
        shape.AddTarget(new RDFTargetObjectsOf(RDFVocabulary.FOAF.KNOWS));

        //Constraints
        shape.AddConstraint(new RDFClassConstraint(new RDFResource("ex:Human")));
        shape.AddConstraint(new RDFAndConstraint().AddShape(shape));
        shape.AddConstraint(new RDFClosedConstraint(true).AddIgnoredProperty(RDFVocabulary.FOAF.KNOWS));
        shape.AddConstraint(new RDFDatatypeConstraint(RDFDatatypeRegister.GetDatatype(RDFModelEnums.RDFDatatypes.XSD_INTEGER.GetDatatypeFromEnum())));
        shape.AddConstraint(new RDFDisjointConstraint(RDFVocabulary.FOAF.KNOWS));
        shape.AddConstraint(new RDFEqualsConstraint(RDFVocabulary.FOAF.KNOWS));
        shape.AddConstraint(new RDFHasValueConstraint(new RDFResource("ex:Alice")));
        shape.AddConstraint(new RDFHasValueConstraint(new RDFPlainLiteral("Alice")));
        shape.AddConstraint(new RDFInConstraint(RDFModelEnums.RDFItemTypes.Resource).AddValue(new RDFResource("ex:Alice")));
        shape.AddConstraint(new RDFInConstraint(RDFModelEnums.RDFItemTypes.Literal).AddValue(new RDFPlainLiteral("Alice")));
        shape.AddConstraint(new RDFLanguageInConstraint(["en-US"]));
        shape.AddConstraint(new RDFLessThanConstraint(new RDFResource("ex:prop")));
        shape.AddConstraint(new RDFLessThanOrEqualsConstraint(new RDFResource("ex:prop")));
        shape.AddConstraint(new RDFMaxCountConstraint(2));
        shape.AddConstraint(new RDFMaxExclusiveConstraint(new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        shape.AddConstraint(new RDFMaxInclusiveConstraint(new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        shape.AddConstraint(new RDFMaxLengthConstraint(2));
        shape.AddConstraint(new RDFMinCountConstraint(2));
        shape.AddConstraint(new RDFMinExclusiveConstraint(new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        shape.AddConstraint(new RDFMinInclusiveConstraint(new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        shape.AddConstraint(new RDFMinLengthConstraint(2));
        shape.AddConstraint(new RDFNodeConstraint(new RDFResource("ex:nodeShape")));
        shape.AddConstraint(new RDFNodeKindConstraint(nodeKind));
        shape.AddConstraint(new RDFNotConstraint(new RDFResource("ex:notShape")));
        shape.AddConstraint(new RDFOrConstraint().AddShape(shape));
        shape.AddConstraint(new RDFPatternConstraint(new Regex("^hello$", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Multiline | RegexOptions.IgnorePatternWhitespace)));
        shape.AddConstraint(new RDFPropertyConstraint(new RDFResource("ex:propertyShape")));
        shape.AddConstraint(new RDFQualifiedValueShapeConstraint(new RDFResource("ex:qvShape"), 2, 3));
        shape.AddConstraint(new RDFUniqueLangConstraint(true));
        shape.AddConstraint(new RDFXoneConstraint().AddShape(shape));

        //ShapesGraph
        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:shapesGraph"));
        shapesGraph.AddShape(shape);
        RDFGraph graph = shapesGraph.ToRDFGraph();
        RDFShapesGraph shapesGraph2 = RDFValidationHelper.FromRDFGraph(graph);

        #region Asserts
        Assert.IsNotNull(shapesGraph2);
        //The serialized shape plus the shapes referenced by sh:node, sh:not and sh:qualifiedValueShape (SHACL 2.1 rule 4)
        Assert.AreEqual(4, shapesGraph2.ShapesCount);
        Assert.IsTrue(shapesGraph2.Equals(new RDFResource("ex:shapesGraph")));
        RDFPropertyShape shape2 = shapesGraph2.SelectShape("ex:propertyShape") as RDFPropertyShape;
        Assert.IsNotNull(shape2);

        //Attributes
        Assert.IsFalse(shape2.Deactivated);
        Assert.AreEqual(severity, shape2.Severity);
        Assert.AreEqual(1, shape2.MessagesCount);
        RDFPlainLiteral shape2Message = shape2.Messages[0] as RDFPlainLiteral;
        Assert.IsNotNull(shape2Message);
        Assert.IsTrue(shape2Message.Equals(new RDFPlainLiteral("message", "en-US")));

        //NonValidating
        Assert.HasCount(1, shape2.Descriptions);
        Assert.IsTrue(shape2.Descriptions[0].Equals(new RDFPlainLiteral("description", "en-US")));
        Assert.HasCount(1, shape2.Names);
        Assert.IsTrue(shape2.Names[0].Equals(new RDFPlainLiteral("name", "en-US")));
        Assert.IsNotNull(shape2.Order);
        Assert.IsTrue(shape2.Order.Equals(RDFTypedLiteral.One));
        Assert.IsNotNull(shape2.Group);
        Assert.IsTrue(shape2.Group.Equals(new RDFResource("ex:shapeGroup")));

        //Targets
        Assert.AreEqual(4, shape2.TargetsCount);
        RDFTargetClass shape2TargetClass = shape2.Targets.First(x => x is RDFTargetClass) as RDFTargetClass;
        Assert.IsNotNull(shape2TargetClass);
        Assert.IsTrue(shape2TargetClass.TargetValue.Equals(new RDFResource("ex:Person")));
        RDFTargetNode shape2TargetNode = shape2.Targets.First(x => x is RDFTargetNode) as RDFTargetNode;
        Assert.IsNotNull(shape2TargetNode);
        Assert.IsTrue(shape2TargetNode.TargetValue.Equals(new RDFResource("ex:Alice")));
        RDFTargetSubjectsOf shape2TargetSubjectsOf = shape2.Targets.First(x => x is RDFTargetSubjectsOf) as RDFTargetSubjectsOf;
        Assert.IsNotNull(shape2TargetSubjectsOf);
        Assert.IsTrue(shape2TargetSubjectsOf.TargetValue.Equals(RDFVocabulary.FOAF.KNOWS));
        RDFTargetObjectsOf shape2TargetObjectsOf = shape2.Targets.First(x => x is RDFTargetObjectsOf) as RDFTargetObjectsOf;
        Assert.IsNotNull(shape2TargetObjectsOf);
        Assert.IsTrue(shape2TargetObjectsOf.TargetValue.Equals(RDFVocabulary.FOAF.KNOWS));

        //Constraints
        Assert.AreEqual(30, shape2.ConstraintsCount);
        RDFClassConstraint shape2ClassConstraint = shape2.Constraints.First(x => x is RDFClassConstraint) as RDFClassConstraint;
        Assert.IsNotNull(shape2ClassConstraint);
        Assert.IsTrue(shape2ClassConstraint.ClassType.Equals(new RDFResource("ex:Human")));
        RDFAndConstraint shape2AndConstraint = shape2.Constraints.First(x => x is RDFAndConstraint) as RDFAndConstraint;
        Assert.IsNotNull(shape2AndConstraint);
        Assert.IsTrue(shape2AndConstraint.AndShapes.ContainsKey(shape2.PatternMemberID));
        RDFClosedConstraint shape2ClosedConstraint = shape2.Constraints.First(x => x is RDFClosedConstraint) as RDFClosedConstraint;
        Assert.IsNotNull(shape2ClosedConstraint);
        Assert.IsTrue(shape2ClosedConstraint.Closed);
        Assert.IsTrue(shape2ClosedConstraint.IgnoredProperties.ContainsKey(RDFVocabulary.FOAF.KNOWS.PatternMemberID));
        RDFDatatypeConstraint shape2DatatypeConstraint = shape2.Constraints.First(x => x is RDFDatatypeConstraint) as RDFDatatypeConstraint;
        Assert.IsNotNull(shape2DatatypeConstraint);
        Assert.AreEqual(RDFModelEnums.RDFDatatypes.XSD_INTEGER.GetDatatypeFromEnum(), shape2DatatypeConstraint.Datatype.ToString());
        RDFDisjointConstraint shape2DisjointConstraint = shape2.Constraints.First(x => x is RDFDisjointConstraint) as RDFDisjointConstraint;
        Assert.IsNotNull(shape2DisjointConstraint);
        Assert.IsTrue(shape2DisjointConstraint.DisjointPredicate.Equals(RDFVocabulary.FOAF.KNOWS));
        RDFEqualsConstraint shape2EqualsConstraint = shape2.Constraints.First(x => x is RDFEqualsConstraint) as RDFEqualsConstraint;
        Assert.IsNotNull(shape2EqualsConstraint);
        Assert.IsTrue(shape2EqualsConstraint.EqualsPredicate.Equals(RDFVocabulary.FOAF.KNOWS));
        RDFHasValueConstraint shape2HasValueConstraintRes = shape2.Constraints.First(x => x is RDFHasValueConstraint
        {
            Value: RDFResource
        }) as RDFHasValueConstraint;
        Assert.IsNotNull(shape2HasValueConstraintRes);
        Assert.IsTrue(shape2HasValueConstraintRes.Value.Equals(new RDFResource("ex:Alice")));
        RDFHasValueConstraint shape2HasValueConstraintLit = shape2.Constraints.First(x => x is RDFHasValueConstraint
        {
            Value: RDFLiteral
        }) as RDFHasValueConstraint;
        Assert.IsNotNull(shape2HasValueConstraintLit);
        Assert.IsTrue(shape2HasValueConstraintLit.Value.Equals(new RDFPlainLiteral("Alice")));
        RDFInConstraint shape2InConstraintRes = shape2.Constraints.First(x => x is RDFInConstraint { ItemType: RDFModelEnums.RDFItemTypes.Resource }) as RDFInConstraint;
        Assert.IsNotNull(shape2InConstraintRes);
        Assert.IsTrue(shape2InConstraintRes.InValues.ContainsKey(new RDFResource("ex:Alice").PatternMemberID));
        RDFInConstraint shape2InConstraintLit = shape2.Constraints.First(x => x is RDFInConstraint { ItemType: RDFModelEnums.RDFItemTypes.Literal }) as RDFInConstraint;
        Assert.IsNotNull(shape2InConstraintLit);
        Assert.IsTrue(shape2InConstraintLit.InValues.ContainsKey(new RDFPlainLiteral("Alice").PatternMemberID));
        RDFLanguageInConstraint shape2LanguageInConstraint = shape2.Constraints.First(x => x is RDFLanguageInConstraint) as RDFLanguageInConstraint;
        Assert.IsNotNull(shape2LanguageInConstraint);
        Assert.Contains("EN-US", shape2LanguageInConstraint.LanguageTags);
        RDFLessThanConstraint shape2LessThanConstraint = shape2.Constraints.First(x => x is RDFLessThanConstraint) as RDFLessThanConstraint;
        Assert.IsNotNull(shape2LessThanConstraint);
        Assert.IsTrue(shape2LessThanConstraint.LessThanPredicate.Equals(new RDFResource("ex:prop")));
        RDFLessThanOrEqualsConstraint shape2LessThanOrEqualsConstraint = shape2.Constraints.First(x => x is RDFLessThanOrEqualsConstraint) as RDFLessThanOrEqualsConstraint;
        Assert.IsNotNull(shape2LessThanOrEqualsConstraint);
        Assert.IsTrue(shape2LessThanOrEqualsConstraint.LessThanOrEqualsPredicate.Equals(new RDFResource("ex:prop")));
        RDFMaxCountConstraint shape2MaxCountConstraint = shape2.Constraints.First(x => x is RDFMaxCountConstraint) as RDFMaxCountConstraint;
        Assert.IsNotNull(shape2MaxCountConstraint);
        Assert.AreEqual(2, shape2MaxCountConstraint.MaxCount);
        RDFMaxExclusiveConstraint shape2MaxExclusiveConstraint = shape2.Constraints.First(x => x is RDFMaxExclusiveConstraint) as RDFMaxExclusiveConstraint;
        Assert.IsNotNull(shape2MaxExclusiveConstraint);
        Assert.IsTrue(shape2MaxExclusiveConstraint.Value.Equals(new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        RDFMaxInclusiveConstraint shape2MaxInclusiveConstraint = shape2.Constraints.First(x => x is RDFMaxInclusiveConstraint) as RDFMaxInclusiveConstraint;
        Assert.IsNotNull(shape2MaxInclusiveConstraint);
        Assert.IsTrue(shape2MaxInclusiveConstraint.Value.Equals(new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        RDFMaxLengthConstraint shape2MaxLengthConstraint = shape2.Constraints.First(x => x is RDFMaxLengthConstraint) as RDFMaxLengthConstraint;
        Assert.IsNotNull(shape2MaxLengthConstraint);
        Assert.AreEqual(2, shape2MaxLengthConstraint.MaxLength);
        RDFMinCountConstraint shape2MinCountConstraint = shape2.Constraints.First(x => x is RDFMinCountConstraint) as RDFMinCountConstraint;
        Assert.IsNotNull(shape2MinCountConstraint);
        Assert.AreEqual(2, shape2MinCountConstraint.MinCount);
        RDFMinExclusiveConstraint shape2MinExclusiveConstraint = shape2.Constraints.First(x => x is RDFMinExclusiveConstraint) as RDFMinExclusiveConstraint;
        Assert.IsNotNull(shape2MinExclusiveConstraint);
        Assert.IsTrue(shape2MinExclusiveConstraint.Value.Equals(new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        RDFMinInclusiveConstraint shape2MinInclusiveConstraint = shape2.Constraints.First(x => x is RDFMinInclusiveConstraint) as RDFMinInclusiveConstraint;
        Assert.IsNotNull(shape2MinInclusiveConstraint);
        Assert.IsTrue(shape2MinInclusiveConstraint.Value.Equals(new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        RDFMinLengthConstraint shape2MinLengthConstraint = shape2.Constraints.First(x => x is RDFMinLengthConstraint) as RDFMinLengthConstraint;
        Assert.IsNotNull(shape2MinLengthConstraint);
        Assert.AreEqual(2, shape2MinLengthConstraint.MinLength);
        RDFNodeConstraint shape2NodeConstraint = shape2.Constraints.First(x => x is RDFNodeConstraint) as RDFNodeConstraint;
        Assert.IsNotNull(shape2NodeConstraint);
        Assert.IsTrue(shape2NodeConstraint.NodeShapeUri.Equals(new RDFResource("ex:nodeShape")));
        RDFNodeKindConstraint shape2NodeKindConstraint = shape2.Constraints.First(x => x is RDFNodeKindConstraint) as RDFNodeKindConstraint;
        Assert.IsNotNull(shape2NodeKindConstraint);
        Assert.AreEqual(nodeKind, shape2NodeKindConstraint.NodeKind);
        RDFNotConstraint shape2NotConstraint = shape2.Constraints.First(x => x is RDFNotConstraint) as RDFNotConstraint;
        Assert.IsNotNull(shape2NotConstraint);
        Assert.IsTrue(shape2NotConstraint.NotShape.Equals(new RDFResource("ex:notShape")));
        RDFOrConstraint shape2OrConstraint = shape2.Constraints.First(x => x is RDFOrConstraint) as RDFOrConstraint;
        Assert.IsNotNull(shape2OrConstraint);
        Assert.IsTrue(shape2OrConstraint.OrShapes.ContainsKey(shape2.PatternMemberID));
        RDFPatternConstraint shape2PatternConstraint = shape2.Constraints.First(x => x is RDFPatternConstraint) as RDFPatternConstraint;
        Assert.IsNotNull(shape2PatternConstraint);
        Assert.IsTrue(shape2PatternConstraint.RegEx.ToString().Equals("^hello$", System.StringComparison.Ordinal));
        Assert.IsTrue(shape2PatternConstraint.RegEx.Options.HasFlag(RegexOptions.IgnoreCase));
        Assert.IsTrue(shape2PatternConstraint.RegEx.Options.HasFlag(RegexOptions.Singleline));
        Assert.IsTrue(shape2PatternConstraint.RegEx.Options.HasFlag(RegexOptions.Multiline));
        Assert.IsTrue(shape2PatternConstraint.RegEx.Options.HasFlag(RegexOptions.IgnorePatternWhitespace));
        RDFPropertyConstraint shape2PropertyConstraint = shape2.Constraints.First(x => x is RDFPropertyConstraint) as RDFPropertyConstraint;
        Assert.IsNotNull(shape2PropertyConstraint);
        Assert.IsTrue(shape2PropertyConstraint.PropertyShapeUri.Equals(new RDFResource("ex:propertyShape")));
        RDFQualifiedValueShapeConstraint shape2QualifiedValueShapeConstraint = shape2.Constraints.First(x => x is RDFQualifiedValueShapeConstraint) as RDFQualifiedValueShapeConstraint;
        Assert.IsNotNull(shape2QualifiedValueShapeConstraint);
        Assert.IsTrue(shape2QualifiedValueShapeConstraint.QualifiedValueShapeUri.Equals(new RDFResource("ex:qvShape")));
        Assert.AreEqual(2, shape2QualifiedValueShapeConstraint.QualifiedValueMinCount);
        Assert.AreEqual(3, shape2QualifiedValueShapeConstraint.QualifiedValueMaxCount);
        RDFUniqueLangConstraint shape2UniqueLangConstraint = shape2.Constraints.First(x => x is RDFUniqueLangConstraint) as RDFUniqueLangConstraint;
        Assert.IsNotNull(shape2UniqueLangConstraint);
        Assert.IsTrue(shape2UniqueLangConstraint.UniqueLang);
        RDFXoneConstraint shape2XoneConstraint = shape2.Constraints.First(x => x is RDFXoneConstraint) as RDFXoneConstraint;
        Assert.IsNotNull(shape2XoneConstraint);
        Assert.IsTrue(shape2XoneConstraint.XoneShapes.Contains(shape2));
        #endregion
    }

    [TestMethod]
    public void ShouldDetectInlinePropertyShapes()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:propertyShape"), RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.PROPERTY_SHAPE));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:propertyShape"), RDFVocabulary.SHACL.PATH, RDFVocabulary.FOAF.KNOWS));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:propertyShape"), RDFVocabulary.SHACL.PROPERTY, new RDFResource("bnode:inlinePropertyShape")));
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:inlinePropertyShape"), RDFVocabulary.SHACL.PATH, RDFVocabulary.FOAF.AGE));
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:inlinePropertyShape"), RDFVocabulary.SHACL.CLASS, new RDFResource("ex:Class")));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(graph);

        Assert.IsNotNull(shapesGraph);
        Assert.AreEqual(2, shapesGraph.ShapesCount);

        RDFPropertyShape propertyShape = shapesGraph.SelectShape("ex:propertyShape") as RDFPropertyShape;
        Assert.IsNotNull(propertyShape);
        Assert.IsTrue(propertyShape.Path.AsSinglePredicate().Equals(RDFVocabulary.FOAF.KNOWS));
        Assert.AreEqual(1, propertyShape.ConstraintsCount);
        Assert.IsTrue(propertyShape.Constraints[0] is RDFPropertyConstraint propertyShapeConstraint
                      && propertyShapeConstraint.PropertyShapeUri.Equals(new RDFResource("bnode:inlinePropertyShape")));

        RDFPropertyShape inlinePropertyShape = shapesGraph.SelectShape("bnode:inlinePropertyShape") as RDFPropertyShape;
        Assert.IsNotNull(inlinePropertyShape);
        Assert.IsTrue(inlinePropertyShape.Path.AsSinglePredicate().Equals(RDFVocabulary.FOAF.AGE));
        Assert.AreEqual(1, inlinePropertyShape.ConstraintsCount);
        Assert.IsTrue(inlinePropertyShape.Constraints[0] is RDFClassConstraint classConstraint
                      && classConstraint.ClassType.Equals(new RDFResource("ex:Class")));
    }

    [TestMethod]
    public void ShouldDetectSPARQLTarget()
    {
        RDFSelectQuery selectQuery = RDFSelectQuery.FromString(
            "SELECT ?THIS WHERE { ?THIS <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <ex:Person> }");
        RDFNodeShape nodeShape = new RDFNodeShape(new RDFResource("ex:nodeShape"));
        nodeShape.AddTarget(new RDFTargetSPARQL(selectQuery));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(nodeShape.ToRDFGraph());

        Assert.IsNotNull(shapesGraph);
        Assert.AreEqual(1, shapesGraph.ShapesCount);

        RDFNodeShape detectedShape = shapesGraph.SelectShape("ex:nodeShape") as RDFNodeShape;
        Assert.IsNotNull(detectedShape);
        Assert.AreEqual(1, detectedShape.TargetsCount);
        RDFTargetSPARQL detectedTarget = detectedShape.Targets[0] as RDFTargetSPARQL;
        Assert.IsNotNull(detectedTarget);
        //Round-trip: the parsed query must re-stringify identically to the original
        Assert.AreEqual(selectQuery.ToString(), detectedTarget.SelectQuery.ToString());
    }

    [TestMethod]
    public void ShouldNotDetectSPARQLTargetBecauseMissingType()
    {
        //sh:target object without "a sh:SPARQLTarget" must be ignored (no focus-node contribution)
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.NODE_SHAPE));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.SHACL.TARGET, new RDFResource("bnode:t")));
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:t"), RDFVocabulary.SHACL.SELECT, new RDFTypedLiteral("SELECT ?THIS WHERE { ?THIS ?P ?O }", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(graph);

        Assert.IsNotNull(shapesGraph);
        RDFNodeShape detectedShape = shapesGraph.SelectShape("ex:nodeShape") as RDFNodeShape;
        Assert.IsNotNull(detectedShape);
        Assert.AreEqual(0, detectedShape.TargetsCount);
    }

    [TestMethod]
    public void ShouldDetectSPARQLConstraint()
    {
        RDFSelectQuery selectQuery = RDFSelectQuery.FromString(
            "PREFIX foaf: <http://xmlns.com/foaf/0.1/> SELECT ?this ?value WHERE { ?this foaf:age ?value . FILTER(?value < 18) }");
        RDFNodeShape nodeShape = new RDFNodeShape(new RDFResource("ex:nodeShape"));
        nodeShape.AddConstraint(new RDFSPARQLConstraint(selectQuery));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(nodeShape.ToRDFGraph());

        Assert.IsNotNull(shapesGraph);
        Assert.AreEqual(1, shapesGraph.ShapesCount);

        RDFNodeShape detectedShape = shapesGraph.SelectShape("ex:nodeShape") as RDFNodeShape;
        Assert.IsNotNull(detectedShape);
        Assert.AreEqual(1, detectedShape.ConstraintsCount);
        RDFSPARQLConstraint detectedConstraint = detectedShape.Constraints[0] as RDFSPARQLConstraint;
        Assert.IsNotNull(detectedConstraint);
        //Round-trip: the parsed query must re-stringify identically to the original
        Assert.AreEqual(selectQuery.ToString(), detectedConstraint.SelectQuery.ToString());
    }

    [TestMethod]
    public void ShouldDetectSPARQLConstraintWithoutType()
    {
        //sh:sparql object without "a sh:SPARQLConstraint" is still a constraint (SHACL 5.2: the type is optional)
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.NODE_SHAPE));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.SHACL.SPARQL, new RDFResource("bnode:c")));
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:c"), RDFVocabulary.SHACL.SELECT, new RDFTypedLiteral("SELECT ?THIS WHERE { ?THIS ?P ?O }", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(graph);

        Assert.IsNotNull(shapesGraph);
        RDFNodeShape detectedShape = shapesGraph.SelectShape("ex:nodeShape") as RDFNodeShape;
        Assert.IsNotNull(detectedShape);
        Assert.AreEqual(1, detectedShape.ConstraintsCount);
        Assert.IsTrue(detectedShape.Constraints[0] is RDFSPARQLConstraint);
    }

    [TestMethod]
    public void ShouldNotDetectSPARQLConstraintBecauseMissingSelect()
    {
        //An sh:sparql node carrying only sh:prefixes has no query to run, so it gives no constraint
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.NODE_SHAPE));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.SHACL.SPARQL, new RDFResource("bnode:c")));
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:c"), RDFVocabulary.SHACL.PREFIXES, new RDFResource("ex:prefixes")));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(graph);

        RDFNodeShape detectedShape = shapesGraph.SelectShape("ex:nodeShape") as RDFNodeShape;
        Assert.IsNotNull(detectedShape);
        Assert.AreEqual(0, detectedShape.ConstraintsCount);
    }

    [TestMethod]
    public async Task ShouldDetectSPARQLConstraintWithDeclaredPrefixes()
    {
        //The repro of #482: the query uses ex: without PREFIX, the shapes graph declares it via sh:prefixes/sh:declare
        const string shapesTurtle = """
            @prefix ex: <http://example.org/> .
            @prefix sh: <http://www.w3.org/ns/shacl#> .
            @prefix xsd: <http://www.w3.org/2001/XMLSchema#> .

            ex: sh:declare [ sh:prefix "ex" ; sh:namespace "http://example.org/"^^xsd:anyURI ] .

            ex:PersonShape a sh:NodeShape ;
              sh:targetClass ex:Person ;
              sh:sparql [
                sh:prefixes ex: ;
                sh:select "SELECT $this ?value WHERE { $this ex:age ?value . FILTER (?value < 0) }" ] .
            """;
        const string dataTurtle = """
            @prefix ex: <http://example.org/> .

            ex:Alice a ex:Person ; ex:age -3 .
            ex:Bob a ex:Person ; ex:age 40 .
            """;
        RDFGraph shapesData = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(Encoding.UTF8.GetBytes(shapesTurtle)));
        RDFGraph dataGraph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(Encoding.UTF8.GetBytes(dataTurtle)));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(shapesData);
        RDFValidationReport validationReport = await shapesGraph.ValidateAsync(dataGraph);

        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("http://example.org/Alice")));

        //The declared prefix stays on the query, so the shape written back to RDF loads again without any sh:prefixes
        RDFShapesGraph reloadedShapesGraph = RDFValidationHelper.FromRDFGraph(shapesGraph.ToRDFGraph());
        RDFValidationReport reloadedValidationReport = await reloadedShapesGraph.ValidateAsync(dataGraph);
        Assert.AreEqual(1, reloadedValidationReport.ResultsCount);
    }

    [TestMethod]
    public async Task ShouldKeepSPARQLConstraintNodeAsSourceConstraint()
    {
        //The loaded constraint keeps the IRI of its sh:sparql node: results and the exported shape both name it
        const string shapesTurtle = """
            @prefix ex: <http://example.org/> .
            @prefix sh: <http://www.w3.org/ns/shacl#> .

            ex:PersonShape a sh:NodeShape ;
              sh:targetNode ex:Alice ;
              sh:sparql ex:NegativeAgeCheck .
            ex:NegativeAgeCheck sh:select "SELECT $this WHERE { $this <http://example.org/age> ?age . FILTER (?age < 0) }" .
            """;
        const string dataTurtle = """
            @prefix ex: <http://example.org/> .

            ex:Alice ex:age -3 .
            """;
        RDFGraph shapesData = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(Encoding.UTF8.GetBytes(shapesTurtle)));
        RDFGraph dataGraph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(Encoding.UTF8.GetBytes(dataTurtle)));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(shapesData);
        RDFValidationReport validationReport = await shapesGraph.ValidateAsync(dataGraph);

        RDFResource checkNode = new RDFResource("http://example.org/NegativeAgeCheck");
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].SourceConstraint.Equals(checkNode));
        Assert.AreEqual(1, shapesGraph.ToRDFGraph().SelectTriples(p: RDFVocabulary.SHACL.SPARQL, o: checkNode).Count);
    }

    [TestMethod]
    public async Task ShouldDetectSPARQLTargetWithDeclaredPrefixes()
    {
        //A SPARQL target reads its prefixes the same way: here two sh:prefixes values each declare one of the two prefixes used
        const string shapesTurtle = """
            @prefix ex: <http://example.org/> .
            @prefix sh: <http://www.w3.org/ns/shacl#> .
            @prefix xsd: <http://www.w3.org/2001/XMLSchema#> .

            ex:exPrefixes sh:declare [ sh:prefix "ex" ; sh:namespace "http://example.org/"^^xsd:anyURI ] .
            ex:kindPrefixes sh:declare [ sh:prefix "kind" ; sh:namespace "http://example.org/kind#"^^xsd:anyURI ] .

            ex:PetShape a sh:NodeShape ;
              sh:target [
                a sh:SPARQLTarget ;
                sh:prefixes ex:exPrefixes, ex:kindPrefixes ;
                sh:select "SELECT ?this WHERE { ?this ex:kind kind:Pet }" ] ;
              sh:property [ sh:path ex:name ; sh:minCount 1 ] .
            """;
        const string dataTurtle = """
            @prefix ex: <http://example.org/> .
            @prefix kind: <http://example.org/kind#> .

            ex:Rex ex:kind kind:Pet .
            ex:Tom ex:kind kind:Pet ; ex:name "Tom" .
            ex:Car ex:kind kind:Thing .
            """;
        RDFGraph shapesData = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(Encoding.UTF8.GetBytes(shapesTurtle)));
        RDFGraph dataGraph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(Encoding.UTF8.GetBytes(dataTurtle)));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(shapesData);
        RDFValidationReport validationReport = await shapesGraph.ValidateAsync(dataGraph);

        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("http://example.org/Rex")));
    }

    [TestMethod]
    public async Task ShouldLetQueryPrefixWinOverDeclaredPrefix()
    {
        //The shapes graph binds ex: to a wrong namespace, the query rebinds it: the binding written in the query wins
        const string shapesTurtle = """
            @prefix ex: <http://example.org/> .
            @prefix sh: <http://www.w3.org/ns/shacl#> .

            ex:prefixes sh:declare [ sh:prefix "ex" ; sh:namespace "http://wrong.example.org/" ] .

            ex:PersonShape a sh:NodeShape ;
              sh:targetNode ex:Alice ;
              sh:sparql [
                sh:prefixes ex:prefixes ;
                sh:select "PREFIX ex: <http://example.org/> SELECT $this ?value WHERE { $this ex:age ?value . FILTER (?value < 0) }" ] .
            """;
        const string dataTurtle = """
            @prefix ex: <http://example.org/> .

            ex:Alice ex:age -3 .
            """;
        RDFGraph shapesData = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(Encoding.UTF8.GetBytes(shapesTurtle)));
        RDFGraph dataGraph = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(Encoding.UTF8.GetBytes(dataTurtle)));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(shapesData);
        RDFValidationReport validationReport = await shapesGraph.ValidateAsync(dataGraph);

        Assert.AreEqual(1, validationReport.ResultsCount);
    }

    [TestMethod]
    public async Task ShouldSkipIncompletePrefixDeclarations()
    {
        //Declarations without a label, without a namespace, or with an IRI where literals are due bind nothing;
        //literal values of sh:prefixes and sh:declare are not declaration nodes, so they are passed over
        const string shapesTurtle = """
            @prefix ex: <http://example.org/> .
            @prefix sh: <http://www.w3.org/ns/shacl#> .

            ex:prefixes sh:declare
                [ sh:prefix "ex" ; sh:namespace "http://example.org/" ] ,
                [ sh:namespace "http://example.org/nolabel#" ] ,
                [ sh:prefix "nons" ] ,
                [ sh:prefix "iri" ; sh:namespace <http://example.org/iri#> ] ,
                "not a declaration" .

            ex:PersonShape a sh:NodeShape ;
              sh:sparql [
                sh:prefixes ex:prefixes, "not a prefixes node" ;
                sh:select "SELECT $this WHERE { $this ex:age ?value }" ] .
            """;
        RDFGraph shapesData = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(Encoding.UTF8.GetBytes(shapesTurtle)));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(shapesData);

        RDFSPARQLConstraint detectedConstraint = shapesGraph.SelectShape("http://example.org/PersonShape").Constraints[0] as RDFSPARQLConstraint;
        Assert.IsNotNull(detectedConstraint);
        Assert.AreEqual(1, detectedConstraint.SelectQuery.Prefixes.Count);
        Assert.AreEqual("ex", detectedConstraint.SelectQuery.Prefixes[0].NamespacePrefix);
    }

    [TestMethod]
    public async Task ShouldThrowOnSPARQLConstraintWithUndeclaredPrefix()
    {
        //A prefix declared on a node that sh:prefixes does not point to stays unknown to the query
        const string shapesTurtle = """
            @prefix ex: <http://example.org/> .
            @prefix sh: <http://www.w3.org/ns/shacl#> .

            ex:otherPrefixes sh:declare [ sh:prefix "zz" ; sh:namespace "http://example.org/zz#" ] .

            ex:PersonShape a sh:NodeShape ;
              sh:sparql [
                sh:prefixes ex:prefixes ;
                sh:select "SELECT $this WHERE { $this zz:age ?value }" ] .
            """;
        RDFGraph shapesData = await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(Encoding.UTF8.GetBytes(shapesTurtle)));

        Assert.ThrowsExactly<RDFQueryException>(() => RDFValidationHelper.FromRDFGraph(shapesData));
    }

    [TestMethod]
    public void ShouldDetectUntypedPropertyShapeReferencedByIRI()
    {
        //ex:propertyShape is an IRI without rdf:type: it is a shape because it is a value of sh:property (SHACL 2.1)
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.NODE_SHAPE));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.SHACL.PROPERTY, new RDFResource("ex:propertyShape")));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:propertyShape"), RDFVocabulary.SHACL.PATH, RDFVocabulary.FOAF.KNOWS));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:propertyShape"), RDFVocabulary.SHACL.MIN_COUNT, new RDFTypedLiteral("2", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(graph);

        Assert.IsNotNull(shapesGraph);
        Assert.AreEqual(2, shapesGraph.ShapesCount);
        RDFPropertyShape propertyShape = shapesGraph.SelectShape("ex:propertyShape") as RDFPropertyShape;
        Assert.IsNotNull(propertyShape);
        Assert.IsTrue(propertyShape.Path.AsSinglePredicate().Equals(RDFVocabulary.FOAF.KNOWS));
        Assert.AreEqual(1, propertyShape.ConstraintsCount);
        Assert.IsTrue(propertyShape.Constraints[0] is RDFMinCountConstraint);
    }

    [TestMethod]
    public void ShouldDetectUntypedShapeAsValueOfNot()
    {
        //bnode:negated has no rdf:type: it is a shape because it is the value of sh:not (SHACL 2.1)
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.NODE_SHAPE));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.SHACL.NOT, new RDFResource("bnode:negated")));
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:negated"), RDFVocabulary.SHACL.CLASS, new RDFResource("ex:Bad")));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(graph);

        Assert.IsNotNull(shapesGraph);
        Assert.AreEqual(2, shapesGraph.ShapesCount);
        RDFNodeShape negatedShape = shapesGraph.SelectShape("bnode:negated") as RDFNodeShape;
        Assert.IsNotNull(negatedShape);
        Assert.AreEqual(1, negatedShape.ConstraintsCount);
        Assert.IsTrue(negatedShape.Constraints[0] is RDFClassConstraint);
    }

    [TestMethod]
    public void ShouldDetectUntypedShapesAsMembersOfOrList()
    {
        //The members of the sh:or list have no rdf:type: they are shapes because they are list members of sh:or (SHACL 2.1)
        RDFCollection alternatives = new RDFCollection(RDFModelEnums.RDFItemTypes.Resource)
            .AddItem(new RDFResource("bnode:alternative1"))
            .AddItem(new RDFResource("bnode:alternative2"));
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.NODE_SHAPE));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.SHACL.OR, alternatives.ReificationSubject));
        graph.AddCollection(alternatives);
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:alternative1"), RDFVocabulary.SHACL.DATATYPE, RDFVocabulary.XSD.STRING));
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:alternative2"), RDFVocabulary.SHACL.DATATYPE, RDFVocabulary.XSD.BOOLEAN));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(graph);

        Assert.IsNotNull(shapesGraph);
        Assert.AreEqual(3, shapesGraph.ShapesCount);
        foreach (string alternativeName in new[] { "bnode:alternative1", "bnode:alternative2" })
        {
            RDFNodeShape alternativeShape = shapesGraph.SelectShape(alternativeName) as RDFNodeShape;
            Assert.IsNotNull(alternativeShape);
            Assert.AreEqual(1, alternativeShape.ConstraintsCount);
            Assert.IsTrue(alternativeShape.Constraints[0] is RDFDatatypeConstraint);
        }
    }

    [TestMethod]
    public void ShouldDetectUntypedShapeAsValueOfQualifiedValueShape()
    {
        //bnode:qualified has no rdf:type: it is a shape because it is the value of sh:qualifiedValueShape (SHACL 2.1)
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:propertyShape"), RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.PROPERTY_SHAPE));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:propertyShape"), RDFVocabulary.SHACL.PATH, new RDFResource("ex:digit")));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:propertyShape"), RDFVocabulary.SHACL.QUALIFIED_VALUE_SHAPE, new RDFResource("bnode:qualified")));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:propertyShape"), RDFVocabulary.SHACL.QUALIFIED_MIN_COUNT, new RDFTypedLiteral("3", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:qualified"), RDFVocabulary.SHACL.CLASS, new RDFResource("ex:Finger")));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(graph);

        Assert.IsNotNull(shapesGraph);
        Assert.AreEqual(2, shapesGraph.ShapesCount);
        RDFNodeShape qualifiedShape = shapesGraph.SelectShape("bnode:qualified") as RDFNodeShape;
        Assert.IsNotNull(qualifiedShape);
        Assert.AreEqual(1, qualifiedShape.ConstraintsCount);
        Assert.IsTrue(qualifiedShape.Constraints[0] is RDFClassConstraint);
    }

    [TestMethod]
    public void ShouldDetectUntypedShapeBecauseOfTarget()
    {
        //ex:targetedShape has no rdf:type and is referenced by nobody: it is a shape because it is the subject of sh:targetNode (SHACL 2.1)
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:targetedShape"), RDFVocabulary.SHACL.TARGET_NODE, new RDFResource("ex:node")));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(graph);

        Assert.IsNotNull(shapesGraph);
        Assert.AreEqual(1, shapesGraph.ShapesCount);
        RDFNodeShape targetedShape = shapesGraph.SelectShape("ex:targetedShape") as RDFNodeShape;
        Assert.IsNotNull(targetedShape);
        Assert.AreEqual(1, targetedShape.TargetsCount);
        Assert.AreEqual(0, targetedShape.ConstraintsCount);
    }

    [TestMethod]
    public void ShouldDetectUntypedShapeBecauseOfConstraintParameter()
    {
        //ex:constrainedShape has no rdf:type and is referenced by nobody: it is a shape because it is the subject of sh:datatype (SHACL 2.1)
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:constrainedShape"), RDFVocabulary.SHACL.DATATYPE, RDFVocabulary.XSD.STRING));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(graph);

        Assert.IsNotNull(shapesGraph);
        Assert.AreEqual(1, shapesGraph.ShapesCount);
        RDFNodeShape constrainedShape = shapesGraph.SelectShape("ex:constrainedShape") as RDFNodeShape;
        Assert.IsNotNull(constrainedShape);
        Assert.AreEqual(1, constrainedShape.ConstraintsCount);
        Assert.IsTrue(constrainedShape.Constraints[0] is RDFDatatypeConstraint);
    }

    [TestMethod]
    public void ShouldSkipObjectOfSHPropertyWithoutPath()
    {
        //bnode:pathless is a value of sh:property without sh:path: it is an ill-formed property shape and is skipped
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.NODE_SHAPE));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.SHACL.PROPERTY, new RDFResource("bnode:pathless")));
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:pathless"), RDFVocabulary.SHACL.MIN_COUNT, new RDFTypedLiteral("1", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(graph);

        Assert.IsNotNull(shapesGraph);
        Assert.AreEqual(1, shapesGraph.ShapesCount);
        Assert.IsNotNull(shapesGraph.SelectShape("ex:nodeShape") as RDFNodeShape);
        Assert.IsNull(shapesGraph.SelectShape("bnode:pathless"));
    }

    [TestMethod]
    public void ShouldAddOnceShapeReachedByMoreThanOneRule()
    {
        //ex:propertyShape is typed sh:PropertyShape and also a value of sh:property and the subject of sh:minCount: it is added once
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.NODE_SHAPE));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.SHACL.PROPERTY, new RDFResource("ex:propertyShape")));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:propertyShape"), RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.PROPERTY_SHAPE));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:propertyShape"), RDFVocabulary.SHACL.PATH, RDFVocabulary.FOAF.KNOWS));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:propertyShape"), RDFVocabulary.SHACL.MIN_COUNT, new RDFTypedLiteral("1", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(graph);

        Assert.IsNotNull(shapesGraph);
        Assert.AreEqual(2, shapesGraph.ShapesCount);
        RDFPropertyShape propertyShape = shapesGraph.SelectShape("ex:propertyShape") as RDFPropertyShape;
        Assert.IsNotNull(propertyShape);
        Assert.AreEqual(1, propertyShape.ConstraintsCount);
    }

    [TestMethod]
    public void ShouldDetectPatternConstraintFromSimpleLiteral()
    {
        //A simple literal is an xsd:string literal in RDF 1.1: this is how Turtle writes sh:pattern "^ok$"
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.NODE_SHAPE));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.SHACL.PATTERN, new RDFPlainLiteral("^ok$")));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(graph);

        //The shape carries exactly the pattern constraint built from the simple literal
        RDFNodeShape nodeShape = shapesGraph.SelectShape("ex:nodeShape") as RDFNodeShape;
        Assert.IsNotNull(nodeShape);
        Assert.AreEqual(1, nodeShape.ConstraintsCount);
        RDFPatternConstraint patternConstraint = nodeShape.Constraints[0] as RDFPatternConstraint;
        Assert.IsNotNull(patternConstraint);
        Assert.AreEqual("^ok$", patternConstraint.RegEx.ToString());
        Assert.AreEqual(RegexOptions.None, patternConstraint.RegEx.Options);
    }

    [TestMethod]
    public void ShouldDetectPatternConstraintWithFlagsFromSimpleLiterals()
    {
        //Both sh:pattern and sh:flags are simple literals as Turtle writes them
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.NODE_SHAPE));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.SHACL.PATTERN, new RDFPlainLiteral("^ok$")));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.SHACL.FLAGS, new RDFPlainLiteral("i")));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(graph);

        //The case-insensitive flag from the simple literal reaches the regular expression
        RDFNodeShape nodeShape = shapesGraph.SelectShape("ex:nodeShape") as RDFNodeShape;
        Assert.IsNotNull(nodeShape);
        Assert.AreEqual(1, nodeShape.ConstraintsCount);
        RDFPatternConstraint patternConstraint = nodeShape.Constraints[0] as RDFPatternConstraint;
        Assert.IsNotNull(patternConstraint);
        Assert.AreEqual("^ok$", patternConstraint.RegEx.ToString());
        Assert.IsTrue(patternConstraint.RegEx.Options.HasFlag(RegexOptions.IgnoreCase));
    }

    [TestMethod]
    public void ShouldNotDetectPatternConstraintFromLanguageTaggedLiteral()
    {
        //A language-tagged literal is rdf:langString and not xsd:string: it cannot be a regular expression
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.NODE_SHAPE));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:nodeShape"), RDFVocabulary.SHACL.PATTERN, new RDFPlainLiteral("^ok$", "en")));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(graph);

        //The shape is detected but no pattern constraint is attached to it
        RDFNodeShape nodeShape = shapesGraph.SelectShape("ex:nodeShape") as RDFNodeShape;
        Assert.IsNotNull(nodeShape);
        Assert.AreEqual(0, nodeShape.ConstraintsCount);
    }

    [TestMethod]
    public void ShouldDetectQualifiedValueShapesDisjoint()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:propShape"), RDFVocabulary.SHACL.PATH, new RDFResource("ex:digit")));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:propShape"), RDFVocabulary.SHACL.QUALIFIED_VALUE_SHAPE, new RDFResource("ex:qvShape")));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:propShape"), RDFVocabulary.SHACL.QUALIFIED_MIN_COUNT, new RDFTypedLiteral("1", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:propShape"), RDFVocabulary.SHACL.QUALIFIED_VALUE_SHAPES_DISJOINT, new RDFTypedLiteral("true", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN)));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(graph);

        RDFShape propShape = shapesGraph.SelectShape("ex:propShape");
        Assert.IsNotNull(propShape);
        RDFQualifiedValueShapeConstraint qualifiedConstraint = propShape.Constraints.OfType<RDFQualifiedValueShapeConstraint>().Single();
        Assert.IsTrue(qualifiedConstraint.QualifiedValueShapesDisjoint);
    }

    [TestMethod]
    public void ShouldDetectImplicitClassTarget()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:Person"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:Person"), RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.NODE_SHAPE));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(graph);

        //The shape that is also a class targets the instances of itself
        RDFShape personShape = shapesGraph.SelectShape("ex:Person");
        Assert.IsNotNull(personShape);
        Assert.AreEqual(1, personShape.TargetsCount);
        RDFTargetClass classTarget = personShape.Targets.OfType<RDFTargetClass>().Single();
        Assert.IsTrue(classTarget.TargetValue.Equals(new RDFResource("ex:Person")));
    }

    [TestMethod]
    public void ShouldNotDetectImplicitClassTargetForUntypedShape()
    {
        //A node typed only as rdfs:Class is a shape by its constraints but it is not declared as sh:NodeShape or sh:PropertyShape
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:Person"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:Person"), RDFVocabulary.SHACL.MIN_COUNT, new RDFTypedLiteral("1", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(graph);

        RDFShape personShape = shapesGraph.SelectShape("ex:Person");
        Assert.IsNotNull(personShape);
        Assert.AreEqual(0, personShape.TargetsCount);
    }

    [TestMethod]
    public void ShouldNotDuplicateImplicitClassTargetWhenExplicitOneExists()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("ex:Person"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDFS.CLASS));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:Person"), RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.NODE_SHAPE));
        graph.AddTriple(new RDFTriple(new RDFResource("ex:Person"), RDFVocabulary.SHACL.TARGET_CLASS, new RDFResource("ex:Person")));
        RDFShapesGraph shapesGraph = RDFValidationHelper.FromRDFGraph(graph);

        RDFShape personShape = shapesGraph.SelectShape("ex:Person");
        Assert.IsNotNull(personShape);
        Assert.AreEqual(1, personShape.TargetsCount);
    }
    #endregion
}