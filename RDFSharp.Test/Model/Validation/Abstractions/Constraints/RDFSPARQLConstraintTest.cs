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
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RDFSharp.Model;
using RDFSharp.Query;

namespace RDFSharp.Test.Model;

[TestClass]
public class RDFSPARQLConstraintTest
{
    #region Tests
    [TestMethod]
    public void ShouldCreateSPARQLConstraint()
    {
        RDFSelectQuery selectQuery = RDFSelectQuery.FromString("SELECT ?THIS WHERE { ?THIS ?P ?O }");
        RDFSPARQLConstraint sparqlConstraint = new RDFSPARQLConstraint(selectQuery);

        Assert.IsNotNull(sparqlConstraint);
        Assert.IsNotNull(sparqlConstraint.SelectQuery);
        Assert.IsTrue(sparqlConstraint.SelectQuery.Equals(selectQuery));
        Assert.IsTrue(sparqlConstraint.IsBlank);
    }

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingSPARQLConstraintBecauseNullValue()
        => Assert.ThrowsExactly<RDFModelException>(() => _ = new RDFSPARQLConstraint(null));

    [TestMethod]
    public void ShouldExportSPARQLConstraint()
    {
        RDFSelectQuery selectQuery = RDFSelectQuery.FromString("SELECT ?THIS WHERE { ?THIS ?P ?O }");
        RDFSPARQLConstraint sparqlConstraint = new RDFSPARQLConstraint(selectQuery);
        RDFGraph graph = sparqlConstraint.ToRDFGraph(new RDFNodeShape(new RDFResource("ex:NodeShape")));

        Assert.IsNotNull(graph);
        Assert.AreEqual(3, graph.TriplesCount);
        //shape sh:sparql _:c
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("ex:NodeShape"), RDFVocabulary.SHACL.SPARQL, sparqlConstraint)));
        //_:c rdf:type sh:SPARQLConstraint
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(sparqlConstraint, RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.SPARQL_CONSTRAINT)));
        //_:c sh:select "<query>"^^xsd:string
        Assert.IsTrue(graph.SelectTriples(s: sparqlConstraint, p: RDFVocabulary.SHACL.SELECT).Single()
                           .Object is RDFTypedLiteral selectLiteral
                      && selectLiteral.Datatype.ToString().Equals(RDFVocabulary.XSD.STRING.ToString())
                      && selectLiteral.Value.Equals(selectQuery.ToString()));
    }

    [TestMethod]
    public void ShouldExportSPARQLConstraintWithNullShape()
    {
        RDFSPARQLConstraint sparqlConstraint = new RDFSPARQLConstraint(RDFSelectQuery.FromString("SELECT ?THIS WHERE { ?THIS ?P ?O }"));
        RDFGraph graph = sparqlConstraint.ToRDFGraph(null);

        Assert.IsNotNull(graph);
        Assert.AreEqual(0, graph.TriplesCount);
    }

    //E2E

    [TestMethod]
    public void ShouldConformWithSPARQLConstraint()
    {
        //DataGraph: both persons are adults => no violations
        RDFGraph dataGraph = new RDFGraph().SetContext(new Uri("ex:DataGraph"));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Person")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("20", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Bob"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Person")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Bob"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("30", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));

        //ShapesGraph: a SPARQL constraint flags underage persons
        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:ShapesGraph"));
        RDFNodeShape nodeShape = new RDFNodeShape(new RDFResource("ex:NodeShape"));
        nodeShape.AddTarget(new RDFTargetClass(new RDFResource("ex:Person")));
        nodeShape.AddConstraint(new RDFSPARQLConstraint(RDFSelectQuery.FromString(
            "PREFIX foaf: <http://xmlns.com/foaf/0.1/> SELECT ?this ?value WHERE { ?this foaf:age ?value . FILTER(?value < 18) }")));
        shapesGraph.AddShape(nodeShape);

        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.IsNotNull(validationReport);
        Assert.IsTrue(validationReport.Conforms);
    }

    [TestMethod]
    public void ShouldNotConformWithSPARQLConstraintMappingValue()
    {
        //DataGraph: Alice is underage (violation carrying her age as ?value), Bob is an adult
        RDFGraph dataGraph = new RDFGraph().SetContext(new Uri("ex:DataGraph"));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Person")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("14", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Bob"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Person")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Bob"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("30", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));

        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:ShapesGraph"));
        RDFNodeShape nodeShape = new RDFNodeShape(new RDFResource("ex:NodeShape"));
        nodeShape.AddTarget(new RDFTargetClass(new RDFResource("ex:Person")));
        nodeShape.AddConstraint(new RDFSPARQLConstraint(RDFSelectQuery.FromString(
            "PREFIX foaf: <http://xmlns.com/foaf/0.1/> SELECT ?this ?value WHERE { ?this foaf:age ?value . FILTER(?value < 18) }")));
        shapesGraph.AddShape(nodeShape);

        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.IsNotNull(validationReport);
        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("ex:Alice")));
        Assert.IsTrue(validationReport.Results[0].ResultValue.Equals(new RDFTypedLiteral("14", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        Assert.IsNull(validationReport.Results[0].ResultPath);
        Assert.IsTrue(validationReport.Results[0].SourceConstraintComponent.Equals(RDFVocabulary.SHACL.SPARQL_CONSTRAINT_COMPONENT));
        Assert.IsTrue(validationReport.Results[0].SourceShape.Equals(new RDFResource("ex:NodeShape")));
    }

    [TestMethod]
    public void ShouldNotConformWithSPARQLConstraintMappingPathAndMessage()
    {
        //DataGraph: Alice is underage
        RDFGraph dataGraph = new RDFGraph().SetContext(new Uri("ex:DataGraph"));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Person")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("14", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));

        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:ShapesGraph"));
        RDFNodeShape nodeShape = new RDFNodeShape(new RDFResource("ex:NodeShape"));
        nodeShape.AddTarget(new RDFTargetClass(new RDFResource("ex:Person")));
        //The query projects ?path and ?message, which must surface on the validation result
        nodeShape.AddConstraint(new RDFSPARQLConstraint(RDFSelectQuery.FromString(
            "PREFIX foaf: <http://xmlns.com/foaf/0.1/> " +
            "SELECT ?this ?value ?path ?message WHERE { " +
            "  ?this foaf:age ?value . FILTER(?value < 18) " +
            "  BIND(foaf:age AS ?path) " +
            "  BIND(\"Person is underage\" AS ?message) }")));
        shapesGraph.AddShape(nodeShape);

        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.IsNotNull(validationReport);
        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("ex:Alice")));
        Assert.IsTrue(validationReport.Results[0].ResultValue.Equals(new RDFTypedLiteral("14", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        Assert.IsTrue(validationReport.Results[0].ResultPath.AsSinglePredicate().Equals(RDFVocabulary.FOAF.AGE));
        Assert.IsTrue(validationReport.Results[0].ResultMessages[0].Equals(new RDFPlainLiteral("Person is underage")));
    }

    [TestMethod]
    public void ShouldUseShapeMessageWhenSPARQLConstraintHasNoMessageProjection()
    {
        RDFGraph dataGraph = new RDFGraph().SetContext(new Uri("ex:DataGraph"));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Person")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("14", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));

        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:ShapesGraph"));
        RDFNodeShape nodeShape = new RDFNodeShape(new RDFResource("ex:NodeShape"));
        nodeShape.AddMessage(new RDFPlainLiteral("ShapeMessage"));
        nodeShape.AddTarget(new RDFTargetClass(new RDFResource("ex:Person")));
        nodeShape.AddConstraint(new RDFSPARQLConstraint(RDFSelectQuery.FromString(
            "PREFIX foaf: <http://xmlns.com/foaf/0.1/> SELECT ?this WHERE { ?this foaf:age ?age . FILTER(?age < 18) }")));
        shapesGraph.AddShape(nodeShape);

        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].ResultMessages[0].Equals(new RDFPlainLiteral("ShapeMessage")));
    }

    [TestMethod]
    public void ShouldScopeSPARQLConstraintToEachFocusNodeViaPreBinding()
    {
        //Two underage persons: the "?this" pre-binding must keep each violation scoped to its own focus node
        //(without it, the unbound "?this" would cross-join, producing one violation per (focus,person) pair)
        RDFGraph dataGraph = new RDFGraph().SetContext(new Uri("ex:DataGraph"));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Person")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("14", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Carol"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Person")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Carol"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("11", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));

        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:ShapesGraph"));
        RDFNodeShape nodeShape = new RDFNodeShape(new RDFResource("ex:NodeShape"));
        nodeShape.AddTarget(new RDFTargetClass(new RDFResource("ex:Person")));
        nodeShape.AddConstraint(new RDFSPARQLConstraint(RDFSelectQuery.FromString(
            "PREFIX foaf: <http://xmlns.com/foaf/0.1/> SELECT ?this ?value WHERE { ?this foaf:age ?value . FILTER(?value < 18) }")));
        shapesGraph.AddShape(nodeShape);

        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(2, validationReport.ResultsCount);
        //Each violation pairs the focus node with its own age (no cross-join)
        Assert.IsTrue(validationReport.Results.Any(r => r.FocusNode.Equals(new RDFResource("ex:Alice")) && r.ResultValue.Equals(new RDFTypedLiteral("14", RDFModelEnums.RDFDatatypes.XSD_INTEGER))));
        Assert.IsTrue(validationReport.Results.Any(r => r.FocusNode.Equals(new RDFResource("ex:Carol")) && r.ResultValue.Equals(new RDFTypedLiteral("11", RDFModelEnums.RDFDatatypes.XSD_INTEGER))));
    }

    [TestMethod]
    public void ShouldPreBindThisInFilterOnlySPARQLConstraint()
    {
        //"?this" appears only in the FILTER: the pre-binding must reach it for the focus node to be matched
        RDFGraph dataGraph = new RDFGraph();
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://example.com/n"), RDFVocabulary.RDF.TYPE, new RDFResource("http://example.com/Item")));

        RDFSPARQLConstraint sparqlConstraint = new RDFSPARQLConstraint(RDFSelectQuery.FromString(
            "SELECT $this WHERE { FILTER ($this = <http://example.com/n>) }"));
        RDFValidationReport validationReport = ValidateWithNodeTargets(sparqlConstraint, dataGraph, "http://example.com/n");

        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("http://example.com/n")));
    }

    [TestMethod]
    public void ShouldPreBindThisPerFocusNodeInFilterOnlySPARQLConstraint()
    {
        //Only the focus node equal to the FILTER constant violates: the other focus node must not leak a result
        RDFGraph dataGraph = new RDFGraph();
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://example.com/n"), RDFVocabulary.RDF.TYPE, new RDFResource("http://example.com/Item")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://example.com/m"), RDFVocabulary.RDF.TYPE, new RDFResource("http://example.com/Item")));

        RDFSPARQLConstraint sparqlConstraint = new RDFSPARQLConstraint(RDFSelectQuery.FromString(
            "SELECT $this WHERE { FILTER ($this = <http://example.com/n>) }"));
        RDFValidationReport validationReport = ValidateWithNodeTargets(sparqlConstraint, dataGraph, "http://example.com/n", "http://example.com/m");

        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("http://example.com/n")));
    }

    [TestMethod]
    public void ShouldPreBindThisInsideFilterNotExistsOfSPARQLConstraint()
    {
        //Only the focus node without a label violates: "?this" must be visible inside the NOT EXISTS body
        RDFGraph dataGraph = new RDFGraph();
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://example.com/n"), new RDFResource("http://example.com/label"), new RDFPlainLiteral("x")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://example.com/m"), RDFVocabulary.RDF.TYPE, new RDFResource("http://example.com/Item")));

        RDFSPARQLConstraint sparqlConstraint = new RDFSPARQLConstraint(RDFSelectQuery.FromString(
            "SELECT $this WHERE { FILTER NOT EXISTS { $this <http://example.com/label> ?l } }"));
        RDFValidationReport validationReport = ValidateWithNodeTargets(sparqlConstraint, dataGraph, "http://example.com/n", "http://example.com/m");

        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("http://example.com/m")));
    }

    [TestMethod]
    public void ShouldKeepPatternBoundThisWorkingInSPARQLConstraint()
    {
        //Regression guard: "?this" used by a triple pattern keeps matching every focus node
        RDFGraph dataGraph = new RDFGraph();
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://example.com/n"), RDFVocabulary.RDF.TYPE, new RDFResource("http://example.com/Item")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://example.com/m"), RDFVocabulary.RDF.TYPE, new RDFResource("http://example.com/Item")));

        RDFSPARQLConstraint sparqlConstraint = new RDFSPARQLConstraint(RDFSelectQuery.FromString(
            "SELECT $this WHERE { $this a <http://example.com/Item> }"));
        RDFValidationReport validationReport = ValidateWithNodeTargets(sparqlConstraint, dataGraph, "http://example.com/n", "http://example.com/m");

        Assert.AreEqual(2, validationReport.ResultsCount);
    }

    [TestMethod]
    public void ShouldNotMutateSelectQueryOfSPARQLConstraintDuringValidation()
    {
        RDFGraph dataGraph = new RDFGraph();
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://example.com/n"), RDFVocabulary.RDF.TYPE, new RDFResource("http://example.com/Item")));

        RDFSPARQLConstraint sparqlConstraint = new RDFSPARQLConstraint(RDFSelectQuery.FromString(
            "SELECT $this WHERE { $this a <http://example.com/Item> }"));
        string selectQueryBeforeValidation = sparqlConstraint.SelectQuery.ToString();
        ValidateWithNodeTargets(sparqlConstraint, dataGraph, "http://example.com/n");

        Assert.AreEqual(selectQueryBeforeValidation, sparqlConstraint.SelectQuery.ToString());
    }

    [TestMethod]
    public async Task ShouldReportFocusNodeAsValueWhenNodeShapeQueryDoesNotProjectValue()
    {
        //SHACL 5.3.2: without a ?value binding the result value is the value node, which in a node shape is the focus node
        RDFGraph dataGraph = new RDFGraph();
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://example.com/n"), new RDFResource("http://example.com/label"), new RDFPlainLiteral("x")));

        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:ShapesGraph"));
        RDFNodeShape nodeShape = new RDFNodeShape(new RDFResource("ex:NodeShape"));
        nodeShape.AddTarget(new RDFTargetNode(new RDFResource("http://example.com/n")));
        nodeShape.AddTarget(new RDFTargetNode(new RDFResource("http://example.com/m")));
        nodeShape.AddConstraint(new RDFSPARQLConstraint(RDFSelectQuery.FromString(
            "SELECT $this WHERE { FILTER NOT EXISTS { $this <http://example.com/label> ?l } }")));
        shapesGraph.AddShape(nodeShape);
        RDFValidationReport validationReport = await shapesGraph.ValidateAsync(dataGraph);

        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].ResultValue.Equals(new RDFResource("http://example.com/m")));
        //The value reaches the report graph too
        RDFGraph reportGraph = validationReport.ToRDFGraph();
        Assert.AreEqual(1, reportGraph.SelectTriples(p: RDFVocabulary.SHACL.VALUE, o: new RDFResource("http://example.com/m")).Count);
    }

    [TestMethod]
    public async Task ShouldReportFocusNodeAsValueWhenNodeShapeQueryLeavesValueUnbound()
    {
        //?value is projected but the OPTIONAL finds no nickname: an unbound ?value falls back to the focus node as well
        RDFGraph dataGraph = new RDFGraph();
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://example.com/n"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("14", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));

        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:ShapesGraph"));
        RDFNodeShape nodeShape = new RDFNodeShape(new RDFResource("ex:NodeShape"));
        nodeShape.AddTarget(new RDFTargetNode(new RDFResource("http://example.com/n")));
        nodeShape.AddConstraint(new RDFSPARQLConstraint(RDFSelectQuery.FromString(
            "PREFIX foaf: <http://xmlns.com/foaf/0.1/> SELECT $this ?value WHERE { $this foaf:age ?age . OPTIONAL { $this foaf:nick ?value } FILTER(?age < 18) }")));
        shapesGraph.AddShape(nodeShape);
        RDFValidationReport validationReport = await shapesGraph.ValidateAsync(dataGraph);

        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].ResultValue.Equals(new RDFResource("http://example.com/n")));
    }

    [TestMethod]
    public async Task ShouldReportNoValueWhenPropertyShapeQueryDoesNotProjectValue()
    {
        //A property shape has one value node per path value, so without ?value no single one can stand for the result
        RDFGraph dataGraph = new RDFGraph();
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://example.com/n"), RDFVocabulary.FOAF.NICK, new RDFPlainLiteral("a")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://example.com/n"), RDFVocabulary.FOAF.NICK, new RDFPlainLiteral("b")));

        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:ShapesGraph"));
        RDFPropertyShape propertyShape = new RDFPropertyShape(new RDFResource("ex:PropertyShape"), RDFValidationHelper.SinglePredicatePath(RDFVocabulary.FOAF.NICK));
        propertyShape.AddTarget(new RDFTargetNode(new RDFResource("http://example.com/n")));
        propertyShape.AddConstraint(new RDFSPARQLConstraint(RDFSelectQuery.FromString(
            "PREFIX foaf: <http://xmlns.com/foaf/0.1/> SELECT $this WHERE { FILTER NOT EXISTS { $this foaf:name ?name } }")));
        shapesGraph.AddShape(propertyShape);
        RDFValidationReport validationReport = await shapesGraph.ValidateAsync(dataGraph);

        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsNull(validationReport.Results[0].ResultValue);
    }

    [TestMethod]
    public async Task ShouldReportSourceConstraintOfEachSPARQLConstraint()
    {
        //Two sh:sparql checks on one shape: each result names the check that produced it (SHACL 5.3.2 sh:sourceConstraint)
        RDFGraph dataGraph = new RDFGraph();
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://example.com/n"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("14", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));

        RDFSPARQLConstraint underageCheck = new RDFSPARQLConstraint(RDFSelectQuery.FromString(
            "PREFIX foaf: <http://xmlns.com/foaf/0.1/> SELECT $this WHERE { $this foaf:age ?age . FILTER(?age < 18) }"));
        RDFSPARQLConstraint namelessCheck = new RDFSPARQLConstraint(RDFSelectQuery.FromString(
            "PREFIX foaf: <http://xmlns.com/foaf/0.1/> SELECT $this WHERE { FILTER NOT EXISTS { $this foaf:name ?name } }"));
        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:ShapesGraph"));
        RDFNodeShape nodeShape = new RDFNodeShape(new RDFResource("ex:NodeShape"));
        nodeShape.AddTarget(new RDFTargetNode(new RDFResource("http://example.com/n")));
        nodeShape.AddConstraint(underageCheck);
        nodeShape.AddConstraint(namelessCheck);
        shapesGraph.AddShape(nodeShape);
        RDFValidationReport validationReport = await shapesGraph.ValidateAsync(dataGraph);

        Assert.AreEqual(2, validationReport.ResultsCount);
        Assert.AreEqual(1, validationReport.Results.Count(r => r.SourceConstraint.Equals(underageCheck)));
        Assert.AreEqual(1, validationReport.Results.Count(r => r.SourceConstraint.Equals(namelessCheck)));
        //The report graph carries one sh:sourceConstraint per result
        RDFGraph reportGraph = validationReport.ToRDFGraph();
        Assert.AreEqual(1, reportGraph.SelectTriples(p: RDFVocabulary.SHACL.SOURCE_CONSTRAINT, o: underageCheck).Count);
        Assert.AreEqual(1, reportGraph.SelectTriples(p: RDFVocabulary.SHACL.SOURCE_CONSTRAINT, o: namelessCheck).Count);
    }

    [TestMethod]
    public async Task ShouldReportPropertyShapePathWhenQueryDoesNotBindPath()
    {
        //The query walks $PATH without binding ?path: the result path falls back to the path of the property shape
        RDFGraph dataGraph = new RDFGraph();
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://example.com/Spain"), new RDFResource("http://example.com/germanLabel"), new RDFPlainLiteral("Spain", "en")));

        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:ShapesGraph"));
        RDFPropertyShape propertyShape = new RDFPropertyShape(new RDFResource("ex:PropertyShape"), RDFValidationHelper.SinglePredicatePath(new RDFResource("http://example.com/germanLabel")));
        propertyShape.AddTarget(new RDFTargetNode(new RDFResource("http://example.com/Spain")));
        propertyShape.AddConstraint(new RDFSPARQLConstraint(RDFSelectQuery.FromString(
            "SELECT $this ?value WHERE { $this $PATH ?value . FILTER (!langMatches(lang(?value), \"de\")) }")));
        shapesGraph.AddShape(propertyShape);
        RDFValidationReport validationReport = await shapesGraph.ValidateAsync(dataGraph);

        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].ResultPath.AsSinglePredicate().Equals(new RDFResource("http://example.com/germanLabel")));
    }

    [TestMethod]
    public async Task ShouldPreferBoundPathOverPropertyShapePath()
    {
        //A ?path binding names the offending path even on a property shape, whose own path is only the fallback
        RDFGraph dataGraph = new RDFGraph();
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://example.com/Spain"), new RDFResource("http://example.com/germanLabel"), new RDFPlainLiteral("Spain", "en")));

        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:ShapesGraph"));
        RDFPropertyShape propertyShape = new RDFPropertyShape(new RDFResource("ex:PropertyShape"), RDFValidationHelper.SinglePredicatePath(new RDFResource("http://example.com/germanLabel")));
        propertyShape.AddTarget(new RDFTargetNode(new RDFResource("http://example.com/Spain")));
        propertyShape.AddConstraint(new RDFSPARQLConstraint(RDFSelectQuery.FromString(
            "SELECT $this ?value ?path WHERE { $this <http://example.com/germanLabel> ?value . BIND(<http://example.com/label> AS ?path) }")));
        shapesGraph.AddShape(propertyShape);
        RDFValidationReport validationReport = await shapesGraph.ValidateAsync(dataGraph);

        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].ResultPath.AsSinglePredicate().Equals(new RDFResource("http://example.com/label")));
    }
    [TestMethod]
    public void ShouldReportMessagesOfConstraintRatherThanOfShape()
    {
        RDFGraph dataGraph = new RDFGraph();
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://example.com/Barolo"), RDFVocabulary.RDF.TYPE, new RDFResource("http://example.com/Wine")));
        RDFSPARQLConstraint sparqlConstraint = new RDFSPARQLConstraint(RDFSelectQuery.FromString("SELECT $this WHERE { $this a <http://example.com/Wine> }"))
            .AddMessage(new RDFPlainLiteral("Wine must declare its vintage", "en"))
            .AddMessage(new RDFTypedLiteral("Il vino deve dichiarare l'annata", RDFModelEnums.RDFDatatypes.XSD_STRING))
            .AddMessage(new RDFTypedLiteral("2019", RDFModelEnums.RDFDatatypes.XSD_GYEAR)) //Not text: discarded
            .AddMessage(null); //Discarded

        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:ShapesGraph"));
        RDFNodeShape nodeShape = new RDFNodeShape(new RDFResource("ex:NodeShape"));
        nodeShape.AddTarget(new RDFTargetNode(new RDFResource("http://example.com/Barolo")));
        nodeShape.AddMessage(new RDFPlainLiteral("ShapeMessage"));
        nodeShape.AddConstraint(sparqlConstraint);
        shapesGraph.AddShape(nodeShape);
        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.HasCount(2, validationReport.Results[0].ResultMessages);
        Assert.IsTrue(validationReport.Results[0].ResultMessages[0].Equals(new RDFPlainLiteral("Wine must declare its vintage", "en")));
        Assert.IsTrue(validationReport.Results[0].ResultMessages[1].Equals(new RDFTypedLiteral("Il vino deve dichiarare l'annata", RDFModelEnums.RDFDatatypes.XSD_STRING)));
    }

    [TestMethod]
    public void ShouldPreferBoundMessageOverMessagesOfConstraint()
    {
        RDFGraph dataGraph = new RDFGraph();
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://example.com/Barolo"), RDFVocabulary.RDF.TYPE, new RDFResource("http://example.com/Wine")));
        RDFSPARQLConstraint sparqlConstraint = new RDFSPARQLConstraint(RDFSelectQuery.FromString("SELECT $this ?message WHERE { $this a <http://example.com/Wine> . BIND(\"Barolo lacks its vintage\" AS ?message) }"))
            .AddMessage(new RDFPlainLiteral("Wine must declare its vintage"));

        RDFValidationReport validationReport = ValidateWithNodeTargets(sparqlConstraint, dataGraph, "http://example.com/Barolo");

        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.HasCount(1, validationReport.Results[0].ResultMessages);
        Assert.IsTrue(validationReport.Results[0].ResultMessages[0].Equals(new RDFPlainLiteral("Barolo lacks its vintage")));
    }

    [TestMethod]
    public void ShouldReadAndWriteMessagesOfConstraint()
    {
        const string shapesTurtle = "@prefix sh: <http://www.w3.org/ns/shacl#> . @prefix ex: <http://example.com/> . "
                                    + "ex:WineShape a sh:NodeShape ; sh:targetNode ex:Barolo ; sh:message \"ShapeMessage\" ; "
                                    + "sh:sparql ex:VintageCheck . "
                                    + "ex:VintageCheck sh:message \"Wine must declare its vintage\" ; "
                                    + "sh:select \"SELECT $this WHERE { FILTER ($this = <http://example.com/Barolo>) }\" .";
        RDFGraph shapesDefinition = RDFGraph.FromStream(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(Encoding.UTF8.GetBytes(shapesTurtle)));
        RDFShapesGraph shapesGraph = RDFShapesGraph.FromRDFGraph(shapesDefinition);

        RDFValidationReport validationReport = shapesGraph.Validate(new RDFGraph());
        RDFGraph exportedGraph = shapesGraph.ToRDFGraph();

        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.HasCount(1, validationReport.Results[0].ResultMessages);
        Assert.IsTrue(validationReport.Results[0].ResultMessages[0].Equals(new RDFPlainLiteral("Wine must declare its vintage")));
        Assert.IsTrue(exportedGraph.ContainsTriple(new RDFTriple(new RDFResource("http://example.com/VintageCheck"), RDFVocabulary.SHACL.MESSAGE, new RDFPlainLiteral("Wine must declare its vintage"))));
    }
    [TestMethod]
    public void ShouldReplacePathVariableWithPathOfPropertyShape()
    {
        RDFValidationReport validationReport = ValidateTurtleShapes(
            "ex:GermanLabelShape a sh:PropertyShape ; sh:targetNode ex:Spain ; sh:path ex:germanLabel ; "
            + "sh:sparql [ sh:select \"SELECT $this ?value WHERE { $this $PATH ?value . FILTER (!langMatches(lang(?value), 'de')) }\" ] .",
            "ex:Spain ex:germanLabel \"Spanien\"@de ; ex:englishLabel \"Spain\"@en .");

        Assert.IsTrue(validationReport.Conforms);
    }

    [TestMethod]
    public void ShouldReplacePathVariableWithSequencePathOfPropertyShape()
    {
        RDFValidationReport validationReport = ValidateTurtleShapes(
            "ex:GrandparentShape a sh:PropertyShape ; sh:targetNode ex:Kid ; sh:path ( ex:parent ex:parent ) ; "
            + "sh:sparql [ sh:select \"SELECT $this ?value WHERE { $this $PATH ?value . FILTER NOT EXISTS { ?value a <http://example.com/Elder> } }\" ] .",
            "ex:Kid ex:parent ex:Mom . ex:Mom ex:parent ex:Granny . ex:Granny a ex:Elder . ex:Kid ex:parent ex:Dad . ex:Dad ex:parent ex:Grandpa .");

        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].ResultValue.Equals(new RDFResource("http://example.com/Grandpa")));
    }

    [TestMethod]
    public void ShouldReplacePathVariableNextToBoundResultPath()
    {
        //Without the replacement $PATH and ?path would be the same variable, bound twice in the same query
        RDFValidationReport validationReport = ValidateTurtleShapes(
            "ex:LabelShape a sh:PropertyShape ; sh:targetNode ex:Spain ; sh:path ex:germanLabel ; "
            + "sh:sparql [ sh:select \"SELECT $this ?value ?path WHERE { $this $PATH ?value . BIND(<http://example.com/label> AS ?path) }\" ] .",
            "ex:Spain ex:germanLabel \"Spanien\"@de .");

        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].ResultPath.AsSinglePredicate().Equals(new RDFResource("http://example.com/label")));
    }
    [TestMethod]
    [DataRow("SELECT $this WHERE { FILTER bound($shapesGraph) }")]
    [DataRow("SELECT $this WHERE { $currentShape <http://example.com/property> 42 }")]
    public void ShouldThrowExceptionOnCreatingSPARQLConstraintUsingOptionalPreBoundVariables(string selectQuery)
        => Assert.ThrowsExactly<RDFModelException>(() => _ = new RDFSPARQLConstraint(RDFSelectQuery.FromString(selectQuery)));

    [TestMethod]
    public void ShouldThrowExceptionOnReadingSPARQLConstraintUsingOptionalPreBoundVariables()
        => Assert.ThrowsExactly<RDFModelException>(() => _ = ValidateTurtleShapes(
            "ex:TestShape a sh:NodeShape ; sh:targetNode ex:Item ; "
            + "sh:sparql [ sh:select \"SELECT $this WHERE { FILTER bound($currentShape) . FILTER bound($shapesGraph) }\" ] .",
            "ex:Item ex:property 42 ."));
    #endregion

    #region Utilities
    private static RDFValidationReport ValidateTurtleShapes(string shapesTurtle, string dataTurtle)
    {
        const string prefixes = "@prefix sh: <http://www.w3.org/ns/shacl#> . @prefix ex: <http://example.com/> . ";
        RDFGraph shapesDefinition = RDFGraph.FromStream(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(Encoding.UTF8.GetBytes(prefixes + shapesTurtle)));
        RDFGraph dataGraph = RDFGraph.FromStream(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(Encoding.UTF8.GetBytes(prefixes + dataTurtle)));
        return RDFShapesGraph.FromRDFGraph(shapesDefinition).Validate(dataGraph);
    }
    private static RDFValidationReport ValidateWithNodeTargets(RDFSPARQLConstraint sparqlConstraint, RDFGraph dataGraph, params string[] targetNodes)
    {
        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:ShapesGraph"));
        RDFNodeShape nodeShape = new RDFNodeShape(new RDFResource("ex:NodeShape"));
        foreach (string targetNode in targetNodes)
            nodeShape.AddTarget(new RDFTargetNode(new RDFResource(targetNode)));
        nodeShape.AddConstraint(sparqlConstraint);
        shapesGraph.AddShape(nodeShape);
        return shapesGraph.Validate(dataGraph);
    }
    #endregion
}