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
using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace RDFSharp.Test.Model;

[TestClass]
public class RDFValidationEngineTest
{
    #region Tests
    [TestMethod]
    public void ShouldConformNodeShape()
    {
        //DataGraph
        RDFGraph dataGraph = new RDFGraph().SetContext(new Uri("ex:DataGraph"));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Person"), RDFVocabulary.RDFS.SUB_CLASS_OF, new RDFResource("ex:Human")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Human")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Bob"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Person")));

        //ShapesGraph
        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:ShapesGraph"));
        RDFNodeShape nodeShape = new RDFNodeShape(new RDFResource("ex:NodeShape"));
        nodeShape.AddTarget(new RDFTargetClass(new RDFResource("ex:Human")));
        nodeShape.AddConstraint(new RDFClassConstraint(new RDFResource("ex:Human")));
        shapesGraph.AddShape(nodeShape);

        //Validate
        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.IsNotNull(validationReport);
        Assert.IsTrue(validationReport.Conforms);
    }

    [TestMethod]
    public async Task ShouldConformNodeShapeAsync()
    {
        //DataGraph
        RDFGraph dataGraph = new RDFGraph().SetContext(new Uri("ex:DataGraph"));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Person"), RDFVocabulary.RDFS.SUB_CLASS_OF, new RDFResource("ex:Human")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Human")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Bob"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Person")));

        //ShapesGraph
        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:ShapesGraph"));
        RDFNodeShape nodeShape = new RDFNodeShape(new RDFResource("ex:NodeShape"));
        nodeShape.AddTarget(new RDFTargetClass(new RDFResource("ex:Human")));
        nodeShape.AddConstraint(new RDFClassConstraint(new RDFResource("ex:Human")));
        shapesGraph.AddShape(nodeShape);

        //Validate
        RDFValidationReport validationReport = await shapesGraph.ValidateAsync(dataGraph);

        Assert.IsNotNull(validationReport);
        Assert.IsTrue(validationReport.Conforms);
    }

    [TestMethod]
    public void ShouldNotConformNodeShape()
    {
        //DataGraph
        RDFGraph dataGraph = new RDFGraph().SetContext(new Uri("ex:DataGraph"));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Person"), RDFVocabulary.RDFS.SUB_CLASS_OF, new RDFResource("ex:Human")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Human")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Bob"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Person")));

        //ShapesGraph
        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:ShapesGraph"));
        RDFNodeShape nodeShape = new RDFNodeShape(new RDFResource("ex:NodeShape"));
        nodeShape.AddMessage(new RDFPlainLiteral("ErrorMessage"));
        nodeShape.AddTarget(new RDFTargetClass(new RDFResource("ex:Human")));
        nodeShape.AddConstraint(new RDFClassConstraint(new RDFResource("ex:Person"))); //Alice will violate this
        shapesGraph.AddShape(nodeShape);

        //Validate
        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.IsNotNull(validationReport);
        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.AreEqual(RDFValidationEnums.RDFShapeSeverity.Violation, validationReport.Results[0].Severity);
        Assert.IsTrue(validationReport.Results[0].ResultMessages[0].Equals(new RDFPlainLiteral("ErrorMessage")));
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("ex:Alice")));
        Assert.IsTrue(validationReport.Results[0].ResultValue.Equals(new RDFResource("ex:Alice")));
        Assert.IsNull(validationReport.Results[0].ResultPath);
        Assert.IsTrue(validationReport.Results[0].SourceConstraintComponent.Equals(RDFVocabulary.SHACL.CLASS_CONSTRAINT_COMPONENT));
        Assert.IsTrue(validationReport.Results[0].SourceShape.Equals(new RDFResource("ex:NodeShape")));
    }

    [TestMethod]
    public void ShouldNotConformNodeShapeWithSPARQLTarget()
    {
        //DataGraph
        RDFGraph dataGraph = new RDFGraph().SetContext(new Uri("ex:DataGraph"));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Human")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Bob"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Person")));

        //ShapesGraph: focus nodes are computed by SPARQL (sh:SPARQLTarget) instead of sh:targetClass
        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:ShapesGraph"));
        RDFNodeShape nodeShape = new RDFNodeShape(new RDFResource("ex:NodeShape"));
        nodeShape.AddMessage(new RDFPlainLiteral("ErrorMessage"));
        nodeShape.AddTarget(new RDFTargetSPARQL(RDFSelectQuery.FromString(
            "SELECT ?THIS WHERE { ?THIS <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <ex:Human> }")));
        nodeShape.AddConstraint(new RDFClassConstraint(new RDFResource("ex:Person"))); //Alice will violate this
        shapesGraph.AddShape(nodeShape);

        //Validate
        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.IsNotNull(validationReport);
        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("ex:Alice")));
        Assert.IsTrue(validationReport.Results[0].SourceConstraintComponent.Equals(RDFVocabulary.SHACL.CLASS_CONSTRAINT_COMPONENT));
        Assert.IsTrue(validationReport.Results[0].SourceShape.Equals(new RDFResource("ex:NodeShape")));
    }

    [TestMethod]
    public void ShouldConformPropertyShape()
    {
        //DataGraph
        RDFGraph dataGraph = new RDFGraph().SetContext(new Uri("ex:DataGraph"));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Person"), RDFVocabulary.RDFS.SUB_CLASS_OF, new RDFResource("ex:Human")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Human")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("20", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Bob"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Person")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Bob"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("21", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));

        //ShapesGraph
        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:ShapesGraph"));
        RDFPropertyShape propertyShape = new RDFPropertyShape(new RDFResource("ex:PropertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.AGE));
        propertyShape.AddTarget(new RDFTargetClass(new RDFResource("ex:Human")));
        propertyShape.AddConstraint(new RDFMaxInclusiveConstraint(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        shapesGraph.AddShape(propertyShape);

        //Validate
        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.IsNotNull(validationReport);
        Assert.IsTrue(validationReport.Conforms);
    }

    [TestMethod]
    public async Task ShouldConformPropertyShapeAsync()
    {
        //DataGraph
        RDFGraph dataGraph = new RDFGraph().SetContext(new Uri("ex:DataGraph"));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Person"), RDFVocabulary.RDFS.SUB_CLASS_OF, new RDFResource("ex:Human")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Human")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("20", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Bob"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Person")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Bob"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("21", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));

        //ShapesGraph
        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:ShapesGraph"));
        RDFPropertyShape propertyShape = new RDFPropertyShape(new RDFResource("ex:PropertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.AGE));
        propertyShape.AddTarget(new RDFTargetClass(new RDFResource("ex:Human")));
        propertyShape.AddConstraint(new RDFMaxInclusiveConstraint(new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        shapesGraph.AddShape(propertyShape);

        //Validate
        RDFValidationReport validationReport = await shapesGraph.ValidateAsync(dataGraph);

        Assert.IsNotNull(validationReport);
        Assert.IsTrue(validationReport.Conforms);
    }

    [TestMethod]
    public void ShouldNotConformPropertyShape()
    {
        //DataGraph
        RDFGraph dataGraph = new RDFGraph().SetContext(new Uri("ex:DataGraph"));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Person"), RDFVocabulary.RDFS.SUB_CLASS_OF, new RDFResource("ex:Human")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Human")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("20", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Bob"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Person")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Bob"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("21", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));

        //ShapesGraph
        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:ShapesGraph"));
        RDFPropertyShape propertyShape = new RDFPropertyShape(new RDFResource("ex:PropertyShape"), RDFTestUtilities.ShaclPath(RDFVocabulary.FOAF.AGE));
        propertyShape.AddTarget(new RDFTargetClass(new RDFResource("ex:Human")));
        propertyShape.AddConstraint(new RDFMaxInclusiveConstraint(new RDFTypedLiteral("20", RDFModelEnums.RDFDatatypes.XSD_INTEGER))); //Bob will violate this
        shapesGraph.AddShape(propertyShape);

        //Validate
        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.IsNotNull(validationReport);
        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.AreEqual(RDFValidationEnums.RDFShapeSeverity.Violation, validationReport.Results[0].Severity);
        Assert.HasCount(1, validationReport.Results[0].ResultMessages);
        Assert.IsTrue(validationReport.Results[0].ResultMessages[0].Equals(new RDFPlainLiteral("Must have values lower or equal than <20^^http://www.w3.org/2001/XMLSchema#integer>")));
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("ex:Bob")));
        Assert.IsTrue(validationReport.Results[0].ResultValue.Equals(new RDFTypedLiteral("21", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        Assert.IsTrue(validationReport.Results[0].ResultPath.AsSinglePredicate().Equals(RDFVocabulary.FOAF.AGE));
        Assert.IsTrue(validationReport.Results[0].SourceConstraintComponent.Equals(RDFVocabulary.SHACL.MAX_INCLUSIVE_CONSTRAINT_COMPONENT));
        Assert.IsTrue(validationReport.Results[0].SourceShape.Equals(new RDFResource("ex:PropertyShape")));
    }

    //E2E: BUG#302
    [TestMethod]
    public void ShouldWorkWithInversePath()
    {
        //ShapesGraph
        const string shapesData =
            """
            @prefix exns:    <http://ex.com/ns#> .
            @prefix rdf:     <http://www.w3.org/1999/02/22-rdf-syntax-ns#> .
            @prefix sh:      <http://www.w3.org/ns/shacl#> .

            exns:Parent  rdf:type  sh:NodeShape ;
                    sh:property     exns:Parent.Child-cardinality ;
                    sh:targetClass  exns:Parent .


            exns:Child  rdf:type  sh:NodeShape ;
                    sh:property     exns:Child.Parent-cardinality ;
                    sh:targetClass  exns:Child .

            exns:Parent.Child-cardinality
                    rdf:type        sh:PropertyShape ;
                    sh:description  "This constraint validates the cardinality of the association at the inverse direction." ;
                    sh:group        exns:CardinalityGroup ;
                    sh:message      "Cardinality violation. Lower bound shall be 1. exns:Parent.Child-cardinality" ;
                    sh:minCount     1 ;
                    sh:name         "Parent.Child-cardinality" ;
                    sh:order        0 ;
                    sh:path         [ sh:inversePath  exns:Child.Parent ] ;
                    sh:severity     sh:Violation .

            exns:Child.Parent-cardinality
                    rdf:type        sh:PropertyShape ;
                    sh:description  "This constraint validates the cardinality of the association at the inverse direction." ;
                    sh:group        exns:CardinalityGroup ;
                    sh:message      "Cardinality violation. A child should have at least one parent. exns:Child.Parent-cardinality" ;
                    sh:minCount     1 ;
                    sh:name         "Child.Parent-cardinality" ;
                    sh:order        0 ;
                    sh:path         exns:Child.Parent ;
                    sh:severity     sh:Violation .
            """;
        MemoryStream shapeStream = new MemoryStream();
        using (StreamWriter shapeStreamWriter = new StreamWriter(shapeStream))
            shapeStreamWriter.WriteLine(shapesData);
        RDFGraph shapesGraphObject = RDFTurtle.Deserialize(new MemoryStream(shapeStream.ToArray()), null);
        RDFShapesGraph shapesGraph = RDFShapesGraph.FromRDFGraph(shapesGraphObject);

        //DataGraph
        const string graphData =
            """
            <?xml version="1.0" encoding="utf-8"?>
            <rdf:RDF
                xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#"
                xmlns:exns="http://ex.com/ns#">
            
                <exns:Child rdf:about="http://ex.com/ns#child">
                    <exns:Child.Parent rdf:resource="http://ex.com/ns#parent0" />
                </exns:Child>
            
                <exns:Parent rdf:about="http://ex.com/ns#parent0" />
                <exns:Parent rdf:about="http://ex.com/ns#parent1" />
            </rdf:RDF>
            """;
        MemoryStream dataStream = new MemoryStream();
        using (StreamWriter dataStreamWriter = new StreamWriter(dataStream))
            dataStreamWriter.WriteLine(graphData);
        RDFGraph dataGraph = RDFXml.Deserialize(new MemoryStream(dataStream.ToArray()), null);

        //Validate
        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.AreEqual(RDFValidationEnums.RDFShapeSeverity.Violation, validationReport.Results[0].Severity);
        Assert.HasCount(1, validationReport.Results[0].ResultMessages);
        Assert.IsTrue(validationReport.Results[0].ResultMessages[0].Equals(new RDFPlainLiteral("Cardinality violation. Lower bound shall be 1. exns:Parent.Child-cardinality")));
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("http://ex.com/ns#parent1")));
        Assert.IsNull(validationReport.Results[0].ResultValue);
        //An inverse path is not a bare predicate: its sh:resultPath is the inverse SHACL path expression
        Assert.IsNull(validationReport.Results[0].ResultPath.AsSinglePredicate());
        //An inverse path serializes its sh:resultPath as a blank node carrying sh:inversePath -> predicate
        Assert.AreEqual(1, validationReport.Results[0].ToRDFGraph().SelectTriples(p: RDFVocabulary.SHACL.INVERSE_PATH, o: new RDFResource("http://ex.com/ns#Child.Parent")).Count);
        Assert.IsTrue(validationReport.Results[0].SourceConstraintComponent.Equals(RDFVocabulary.SHACL.MIN_COUNT_CONSTRAINT_COMPONENT));
        Assert.IsTrue(validationReport.Results[0].SourceShape.Equals(new RDFResource("http://ex.com/ns#Parent.Child-cardinality")));
    }

    //E2E: BUG#304
    [TestMethod]
    public void ShouldWorkWithAlternativePath()
    {
        //ShapesGraph
        const string shapesData =
            """

            @prefix exns:   <http://ex.com/ns#> .
            @prefix rdf:    <http://www.w3.org/1999/02/22-rdf-syntax-ns#> .
            @prefix sh:     <http://www.w3.org/ns/shacl#> .

            exns:Person  rdf:type  sh:NodeShape ;
                    sh:property     exns:Person.mobile-landline-cardinality ;
                    sh:targetClass  exns:Person .

            exns:Person.mobile-landline-cardinality
                    rdf:type        sh:PropertyShape ;
                    sh:description  "This constraint validates that a Person has either mobileNumber or landLine set." ;
                    sh:minCount     1 ;
                    sh:message      "Either mobileNumber or landLine should be present" ;
                    sh:name         "Person.mobileNumber-landLine-cardinality" ;
                    sh:order        0 ;
                    sh:path         [ sh:alternativePath ( exns:Person.mobilePhone exns:Person.landLine ) ] ;
                    sh:severity     sh:Violation .
            """;

        MemoryStream shapeStream = new MemoryStream();
        using (StreamWriter shapeStreamWriter = new StreamWriter(shapeStream))
            shapeStreamWriter.WriteLine(shapesData);
        RDFGraph shapesGraphObject = RDFTurtle.Deserialize(new MemoryStream(shapeStream.ToArray()), null);
        RDFShapesGraph shapesGraph = RDFShapesGraph.FromRDFGraph(shapesGraphObject);

        //DataGraph
        const string graphData =
            """
            <?xml version="1.0" encoding="utf-8"?>
            <rdf:RDF
                xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#"
                xmlns:exns="http://ex.com/ns#">
            
                <exns:Person rdf:about="http://ex.com/ns#person0">
                    <exns:Person.mobilePhone>0123456789</exns:Person.mobilePhone>
                </exns:Person>
            
                <exns:Person rdf:about="http://ex.com/ns#person1">
                    <exns:Person.landLine>0123456789</exns:Person.landLine>
                </exns:Person>
            
                <exns:Person rdf:about="http://ex.com/ns#person2">
                    <exns:Person.mobilePhone>0123456789</exns:Person.mobilePhone>
                    <exns:Person.landLine>0123456789</exns:Person.landLine>
                </exns:Person>
            
                <exns:Person rdf:about="http://ex.com/ns#person3"/>
            </rdf:RDF>
            """;
        MemoryStream dataStream = new MemoryStream();
        using (StreamWriter dataStreamWriter = new StreamWriter(dataStream))
            dataStreamWriter.WriteLine(graphData);
        RDFGraph dataGraph = RDFXml.Deserialize(new MemoryStream(dataStream.ToArray()), null);

        //Validate
        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.AreEqual(RDFValidationEnums.RDFShapeSeverity.Violation, validationReport.Results[0].Severity);
        Assert.HasCount(1, validationReport.Results[0].ResultMessages);
        Assert.IsTrue(validationReport.Results[0].ResultMessages[0].Equals(new RDFPlainLiteral("Either mobileNumber or landLine should be present")));
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("http://ex.com/ns#person3")));
        Assert.IsNull(validationReport.Results[0].ResultValue);
        //An alternative path is not a bare predicate: its bare-IRI projection is null
        Assert.IsNull(validationReport.Results[0].ResultPath.AsSinglePredicate());
        Assert.IsTrue(validationReport.Results[0].SourceConstraintComponent.Equals(RDFVocabulary.SHACL.MIN_COUNT_CONSTRAINT_COMPONENT));
        Assert.IsTrue(validationReport.Results[0].SourceShape.Equals(new RDFResource("http://ex.com/ns#Person.mobile-landline-cardinality")));
    }

    //E2E: TASK#306
    [TestMethod]
    public void ShouldWorkWithSequencePath()
    {
        //ShapesGraph
        const string shapesData =
            """

            @prefix exns:   <http://ex.com/ns#> .
            @prefix rdf:    <http://www.w3.org/1999/02/22-rdf-syntax-ns#> .
            @prefix sh:     <http://www.w3.org/ns/shacl#> .

            exns:Person  rdf:type  sh:NodeShape ;
                    sh:property     exns:Person.Uncle-cardinality ;
                    sh:targetClass  exns:Person .

            exns:Person.Uncle-cardinality
                    rdf:type        sh:PropertyShape ;
                    sh:description  "This constraint validates that a Person has at least one uncle." ;
                    sh:minCount     1 ;
                    sh:message      "Person should have at least one Uncle defined as: Person.Father/Person.Brother" ;
                    sh:name         "Person.Uncle-cardinality" ;
                    sh:order        0 ;
                    sh:path         ( exns:Person.Father exns:Person.Brother ) ;
                    sh:severity     sh:Violation .
            """;

        MemoryStream shapeStream = new MemoryStream();
        using (StreamWriter shapeStreamWriter = new StreamWriter(shapeStream))
            shapeStreamWriter.WriteLine(shapesData);
        RDFGraph shapesGraphObject = RDFTurtle.Deserialize(new MemoryStream(shapeStream.ToArray()), null);
        RDFShapesGraph shapesGraph = RDFShapesGraph.FromRDFGraph(shapesGraphObject);

        //DataGraph
        const string graphData =
            """
            <?xml version="1.0" encoding="utf-8"?>
            <rdf:RDF
                xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#"
                xmlns:exns="http://ex.com/ns#">
            
                <exns:Person rdf:about="http://ex.com/ns#person0">
                    <exns:Person.Father rdf:resource="http://ex.com/ns#person1"/>
                </exns:Person>
            
                <exns:Person rdf:about="http://ex.com/ns#person1">
                    <exns:Person.Father rdf:resource="http://ex.com/ns#person2"/>
                    <exns:Person.Brother rdf:resource="http://ex.com/ns#person3"/>
                </exns:Person>
            
                <exns:Person rdf:about="http://ex.com/ns#person2">
                    <exns:Person.Father rdf:resource="http://ex.com/ns#person4"/>
                    <exns:Person.Brother rdf:resource="http://ex.com/ns#person3"/>
                </exns:Person>
            
                <exns:Person rdf:about="http://ex.com/ns#person3"/>
            
                <exns:Person rdf:about="http://ex.com/ns#person4">
                    <exns:Person.Father rdf:resource="http://ex.com/ns#person1"/>
                    <exns:Person.Brother rdf:resource="http://ex.com/ns#person3"/>
                </exns:Person>
            </rdf:RDF>
            """;
        MemoryStream dataStream = new MemoryStream();
        using (StreamWriter dataStreamWriter = new StreamWriter(dataStream))
            dataStreamWriter.WriteLine(graphData);
        RDFGraph dataGraph = RDFXml.Deserialize(new MemoryStream(dataStream.ToArray()), null);

        //Validate
        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.AreEqual(RDFValidationEnums.RDFShapeSeverity.Violation, validationReport.Results[0].Severity);
        Assert.HasCount(1, validationReport.Results[0].ResultMessages);
        Assert.IsTrue(validationReport.Results[0].ResultMessages[0].Equals(new RDFPlainLiteral("Person should have at least one Uncle defined as: Person.Father/Person.Brother")));
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("http://ex.com/ns#person3")));
        Assert.IsNull(validationReport.Results[0].ResultValue);
        //A sequence path is not a bare predicate: its bare-IRI projection is null
        Assert.IsNull(validationReport.Results[0].ResultPath.AsSinglePredicate());
        Assert.IsTrue(validationReport.Results[0].SourceConstraintComponent.Equals(RDFVocabulary.SHACL.MIN_COUNT_CONSTRAINT_COMPONENT));
        Assert.IsTrue(validationReport.Results[0].SourceShape.Equals(new RDFResource("http://ex.com/ns#Person.Uncle-cardinality")));
    }

    //E2E: BUG#307
    [TestMethod]
    public void ShouldWorkWithRDFXMLDeserializationOfID()
    {
        //ShapesGraph
        const string shapesData =
            """

            @prefix rdf:     <http://www.w3.org/1999/02/22-rdf-syntax-ns#> .
            @prefix sh:      <http://www.w3.org/ns/shacl#> .
            @prefix exns:    <http://ex.com/ns#> .

            exns:Parent  rdf:type  sh:NodeShape ;
                    sh:property     exns:Parent.Child-cardinality ;
                    sh:targetClass  exns:Parent .

            exns:Child  rdf:type  sh:NodeShape ;
                    sh:property     exns:Child.Parent-cardinality ;
                    sh:targetClass  exns:Child .

            exns:Parent.Child-cardinality
                    rdf:type        sh:PropertyShape ;
                    sh:description  "This constraint validates the cardinality of the association at the inverse direction." ;
                    sh:group        exns:CardinalityGroup ;
                    sh:message      "Cardinality violation. Lower bound shall be 1. exns:Parent.Child-cardinality" ;
                    sh:minCount     1 ;
                    sh:name         "Parent.Child-cardinality" ;
                    sh:order        0 ;
                    sh:path         [ sh:inversePath exns:Child.Parent ] ;
                    sh:severity     sh:Violation .

            exns:Child.Parent-cardinality
                    rdf:type        sh:PropertyShape ;
                    sh:description  "This constraint validates the cardinality of the association at the inverse direction." ;
                    sh:group        exns:CardinalityGroup ;
                    sh:message      "Cardinality violation. A child should have at least one parent. exns:Parent.Child-cardinality" ;
                    sh:minCount     1 ;
                    sh:name         "Parent.Child-cardinality" ;
                    sh:order        0 ;
                    sh:path         exns:Child.Parent ;
                    sh:severity     sh:Violation .
            """;
        MemoryStream shapeStream = new MemoryStream();
        using (StreamWriter shapeStreamWriter = new StreamWriter(shapeStream))
            shapeStreamWriter.WriteLine(shapesData);
        RDFGraph shapesGraphObject = RDFTurtle.Deserialize(new MemoryStream(shapeStream.ToArray()), null);
        RDFShapesGraph shapesGraph = RDFShapesGraph.FromRDFGraph(shapesGraphObject);

        //DataGraph
        const string graphData =
            """
            <?xml version="1.0" encoding="utf-8"?>
            <rdf:RDF
                xml:base="http://test.com/"
                xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#"
                xmlns:exns="http://ex.com/ns#"
                >
            
                <exns:Child rdf:ID="child">
                    <exns:Child.Parent rdf:resource="#parent0" />
                </exns:Child>
            
                <exns:Parent rdf:ID="parent0" />
                <exns:Parent rdf:ID="#parent1" />
            </rdf:RDF>
            """;
        MemoryStream dataStream = new MemoryStream();
        using (StreamWriter dataStreamWriter = new StreamWriter(dataStream))
            dataStreamWriter.WriteLine(graphData);
        RDFGraph dataGraph = RDFXml.Deserialize(new MemoryStream(dataStream.ToArray()), null);

        //Validate
        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.AreEqual(RDFValidationEnums.RDFShapeSeverity.Violation, validationReport.Results[0].Severity);
        Assert.HasCount(1, validationReport.Results[0].ResultMessages);
        Assert.IsTrue(validationReport.Results[0].ResultMessages[0].Equals(new RDFPlainLiteral("Cardinality violation. Lower bound shall be 1. exns:Parent.Child-cardinality")));
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("http://test.com/#parent1")));
        Assert.IsNull(validationReport.Results[0].ResultValue);
        //An inverse path is not a bare predicate: its sh:resultPath is the inverse SHACL path expression
        Assert.IsNull(validationReport.Results[0].ResultPath.AsSinglePredicate());
        //An inverse path serializes its sh:resultPath as a blank node carrying sh:inversePath -> predicate
        Assert.AreEqual(1, validationReport.Results[0].ToRDFGraph().SelectTriples(p: RDFVocabulary.SHACL.INVERSE_PATH, o: new RDFResource("http://ex.com/ns#Child.Parent")).Count);
        Assert.IsTrue(validationReport.Results[0].SourceConstraintComponent.Equals(RDFVocabulary.SHACL.MIN_COUNT_CONSTRAINT_COMPONENT));
        Assert.IsTrue(validationReport.Results[0].SourceShape.Equals(new RDFResource("http://ex.com/ns#Parent.Child-cardinality")));
    }
    [TestMethod]
    public void ShouldWorkWithRDFXMLDeserializationOfID2()
    {
        //ShapesGraph
        const string shapesData =
            """

            @prefix rdf:     <http://www.w3.org/1999/02/22-rdf-syntax-ns#> .
            @prefix sh:      <http://www.w3.org/ns/shacl#> .
            @prefix exns:    <http://ex.com/ns#> .

            exns:Parent  rdf:type  sh:NodeShape ;
                    sh:property     exns:Parent.Child-cardinality ;
                    sh:targetClass  exns:Parent .

            exns:Child  rdf:type  sh:NodeShape ;
                    sh:property     exns:Child.Parent-cardinality ;
                    sh:targetClass  exns:Child .

            exns:Parent.Child-cardinality
                    rdf:type        sh:PropertyShape ;
                    sh:description  "This constraint validates the cardinality of the association at the inverse direction." ;
                    sh:group        exns:CardinalityGroup ;
                    sh:message      "Cardinality violation. Lower bound shall be 1. exns:Parent.Child-cardinality" ;
                    sh:minCount     1 ;
                    sh:name         "Parent.Child-cardinality" ;
                    sh:order        0 ;
                    sh:path         [ sh:inversePath exns:Child.Parent ] ;
                    sh:severity     sh:Violation .

            exns:Child.Parent-cardinality
                    rdf:type        sh:PropertyShape ;
                    sh:description  "This constraint validates the cardinality of the association at the inverse direction." ;
                    sh:group        exns:CardinalityGroup ;
                    sh:message      "Cardinality violation. A child should have at least one parent. exns:Parent.Child-cardinality" ;
                    sh:minCount     1 ;
                    sh:name         "Parent.Child-cardinality" ;
                    sh:order        0 ;
                    sh:path         exns:Child.Parent ;
                    sh:severity     sh:Violation .
            """;
        MemoryStream shapeStream = new MemoryStream();
        using (StreamWriter shapeStreamWriter = new StreamWriter(shapeStream))
            shapeStreamWriter.WriteLine(shapesData);
        RDFGraph shapesGraphObject = RDFTurtle.Deserialize(new MemoryStream(shapeStream.ToArray()), null);
        RDFShapesGraph shapesGraph = RDFShapesGraph.FromRDFGraph(shapesGraphObject);

        //DataGraph
        const string graphData =
            """
            <?xml version="1.0" encoding="utf-8"?>
            <rdf:RDF
                xml:base="http://test.com/#"
                xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#"
                xmlns:exns="http://ex.com/ns#"
                >
            
                <exns:Child rdf:ID="child">
                    <exns:Child.Parent rdf:resource="#parent0" />
                </exns:Child>
            
                <exns:Parent rdf:ID="parent0" />
                <exns:Parent rdf:ID="#parent1" />
            </rdf:RDF>
            """;
        MemoryStream dataStream = new MemoryStream();
        using (StreamWriter dataStreamWriter = new StreamWriter(dataStream))
            dataStreamWriter.WriteLine(graphData);
        RDFGraph dataGraph = RDFXml.Deserialize(new MemoryStream(dataStream.ToArray()), null);

        //Validate
        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.AreEqual(RDFValidationEnums.RDFShapeSeverity.Violation, validationReport.Results[0].Severity);
        Assert.HasCount(1, validationReport.Results[0].ResultMessages);
        Assert.IsTrue(validationReport.Results[0].ResultMessages[0].Equals(new RDFPlainLiteral("Cardinality violation. Lower bound shall be 1. exns:Parent.Child-cardinality")));
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("http://test.com/#parent1")));
        Assert.IsNull(validationReport.Results[0].ResultValue);
        //An inverse path is not a bare predicate: its sh:resultPath is the inverse SHACL path expression
        Assert.IsNull(validationReport.Results[0].ResultPath.AsSinglePredicate());
        //An inverse path serializes its sh:resultPath as a blank node carrying sh:inversePath -> predicate
        Assert.AreEqual(1, validationReport.Results[0].ToRDFGraph().SelectTriples(p: RDFVocabulary.SHACL.INVERSE_PATH, o: new RDFResource("http://ex.com/ns#Child.Parent")).Count);
        Assert.IsTrue(validationReport.Results[0].SourceConstraintComponent.Equals(RDFVocabulary.SHACL.MIN_COUNT_CONSTRAINT_COMPONENT));
        Assert.IsTrue(validationReport.Results[0].SourceShape.Equals(new RDFResource("http://ex.com/ns#Parent.Child-cardinality")));
    }

    //E2E: recursive SHACL path "knows+" (sh:oneOrMorePath) evaluated as transitive closure of the value nodes
    [TestMethod]
    public void ShouldWorkWithRecursivePathOneOrMore()
    {
        //DataGraph: a knows-chain Alice -> Bob -> Carol; the transitive closure of Alice is {Bob, Carol}
        RDFGraph dataGraph = new RDFGraph().SetContext(new Uri("ex:DataGraph"));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Alice"), RDFVocabulary.FOAF.KNOWS, new RDFResource("ex:Bob")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Bob"), RDFVocabulary.FOAF.KNOWS, new RDFResource("ex:Carol")));

        //ShapesGraph: every transitively-known node must be a Person (Carol violates it)
        dataGraph.AddTriple(new RDFTriple(new RDFResource("ex:Bob"), RDFVocabulary.RDF.TYPE, new RDFResource("ex:Person")));

        RDFShapesGraph shapesGraph = new RDFShapesGraph(new RDFResource("ex:ShapesGraph"));
        RDFPropertyPath recursivePath = new RDFPropertyPath(new RDFVariable("?START"), new RDFVariable("?END"))
            .AddStep(RDFPropertyPathStep.Link(RDFVocabulary.FOAF.KNOWS).OneOrMore());
        RDFPropertyShape propertyShape = new RDFPropertyShape(new RDFResource("ex:PropertyShape"), recursivePath);
        propertyShape.AddTarget(new RDFTargetNode(new RDFResource("ex:Alice")));
        propertyShape.AddConstraint(new RDFClassConstraint(new RDFResource("ex:Person")));
        shapesGraph.AddShape(propertyShape);

        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.IsNotNull(validationReport);
        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        //Carol is reached transitively (Alice knows Bob knows Carol) and is not a Person
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("ex:Alice")));
        Assert.IsTrue(validationReport.Results[0].ResultValue.Equals(new RDFResource("ex:Carol")));
        Assert.IsTrue(validationReport.Results[0].SourceConstraintComponent.Equals(RDFVocabulary.SHACL.CLASS_CONSTRAINT_COMPONENT));
    }

    //E2E: recursive SHACL path (sh:oneOrMorePath) parsed from Turtle, then applied producing a violation
    [TestMethod]
    public void ShouldWorkWithRecursivePathParsedFromTurtle()
    {
        //ShapesGraph (Turtle): the property shape path is a recursive "knows+"
        const string shapesData =
            """

            @prefix rdf:  <http://www.w3.org/1999/02/22-rdf-syntax-ns#> .
            @prefix sh:   <http://www.w3.org/ns/shacl#> .
            @prefix foaf: <http://xmlns.com/foaf/0.1/> .
            @prefix exns: <http://ex.com/ns#> .

            exns:PropertyShape  rdf:type   sh:PropertyShape ;
                    sh:path     [ sh:oneOrMorePath foaf:knows ] ;
                    sh:targetNode  exns:Alice ;
                    sh:class    exns:Person .
            """;
        MemoryStream shapeStream = new MemoryStream();
        using (StreamWriter shapeStreamWriter = new StreamWriter(shapeStream))
            shapeStreamWriter.WriteLine(shapesData);
        RDFGraph shapesGraphObject = RDFTurtle.Deserialize(new MemoryStream(shapeStream.ToArray()), null);
        RDFShapesGraph shapesGraph = RDFShapesGraph.FromRDFGraph(shapesGraphObject);

        //Sanity: the recursive path survived deserialization
        RDFPropertyShape propertyShape = shapesGraph.SelectShape("http://ex.com/ns#PropertyShape") as RDFPropertyShape;
        Assert.IsNotNull(propertyShape);
        Assert.AreEqual(RDFQueryEnums.RDFPropertyPathStepCardinalities.OneOrMore, propertyShape.Path.StepThree.Cardinality);

        //DataGraph: Alice -> Bob -> Carol; Carol is not a Person (will violate)
        RDFGraph dataGraph = new RDFGraph().SetContext(new Uri("ex:DataGraph"));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://ex.com/ns#Alice"), RDFVocabulary.FOAF.KNOWS, new RDFResource("http://ex.com/ns#Bob")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://ex.com/ns#Bob"), RDFVocabulary.FOAF.KNOWS, new RDFResource("http://ex.com/ns#Carol")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://ex.com/ns#Bob"), RDFVocabulary.RDF.TYPE, new RDFResource("http://ex.com/ns#Person")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://ex.com/ns#Carol"), RDFVocabulary.RDF.TYPE, new RDFResource("http://ex.com/ns#Animal")));

        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.IsNotNull(validationReport);
        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("http://ex.com/ns#Alice")));
        Assert.IsTrue(validationReport.Results[0].ResultValue.Equals(new RDFResource("http://ex.com/ns#Carol")));
    }

    //E2E: SHACL-SPARQL target (sh:SPARQLTarget) parsed from Turtle, then applied producing a violation
    [TestMethod]
    public void ShouldWorkWithSPARQLTargetParsedFromTurtle()
    {
        //ShapesGraph (Turtle): focus nodes computed by sh:select instead of sh:targetClass
        const string shapesData =
            """

            @prefix rdf:  <http://www.w3.org/1999/02/22-rdf-syntax-ns#> .
            @prefix sh:   <http://www.w3.org/ns/shacl#> .
            @prefix exns: <http://ex.com/ns#> .

            exns:HumanShape  rdf:type   sh:NodeShape ;
                    sh:class    exns:Person ;
                    sh:message  "Focus node must be a Person" ;
                    sh:target   [ rdf:type   sh:SPARQLTarget ;
                                  sh:select  "PREFIX exns: <http://ex.com/ns#> SELECT ?this WHERE { ?this a exns:Human }" ] .
            """;
        MemoryStream shapeStream = new MemoryStream();
        using (StreamWriter shapeStreamWriter = new StreamWriter(shapeStream))
            shapeStreamWriter.WriteLine(shapesData);
        RDFGraph shapesGraphObject = RDFTurtle.Deserialize(new MemoryStream(shapeStream.ToArray()), null);
        RDFShapesGraph shapesGraph = RDFShapesGraph.FromRDFGraph(shapesGraphObject);

        //Sanity: the SPARQL target survived deserialization
        RDFNodeShape humanShape = shapesGraph.SelectShape("http://ex.com/ns#HumanShape") as RDFNodeShape;
        Assert.IsNotNull(humanShape);
        Assert.AreEqual(1, humanShape.TargetsCount);
        Assert.IsTrue(humanShape.Targets[0] is RDFTargetSPARQL);

        //DataGraph: Alice is a Human but not a Person (will violate sh:class), Bob is both (conforms)
        RDFGraph dataGraph = new RDFGraph().SetContext(new Uri("ex:DataGraph"));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://ex.com/ns#Alice"), RDFVocabulary.RDF.TYPE, new RDFResource("http://ex.com/ns#Human")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://ex.com/ns#Bob"), RDFVocabulary.RDF.TYPE, new RDFResource("http://ex.com/ns#Human")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://ex.com/ns#Bob"), RDFVocabulary.RDF.TYPE, new RDFResource("http://ex.com/ns#Person")));

        //Validate
        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.IsNotNull(validationReport);
        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("http://ex.com/ns#Alice")));
        Assert.IsTrue(validationReport.Results[0].ResultMessages[0].Equals(new RDFPlainLiteral("Focus node must be a Person")));
        Assert.IsTrue(validationReport.Results[0].SourceConstraintComponent.Equals(RDFVocabulary.SHACL.CLASS_CONSTRAINT_COMPONENT));
        Assert.IsTrue(validationReport.Results[0].SourceShape.Equals(new RDFResource("http://ex.com/ns#HumanShape")));
    }

    //E2E: SHACL-SPARQL target (sh:SPARQLTarget) parsed from RDF/XML, then applied producing a violation
    [TestMethod]
    public void ShouldWorkWithSPARQLTargetParsedFromRDFXml()
    {
        //ShapesGraph (RDF/XML): the sh:target points to a nested sh:SPARQLTarget blank node carrying sh:select
        const string shapesData =
            """
            <?xml version="1.0" encoding="utf-8"?>
            <rdf:RDF
                xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#"
                xmlns:sh="http://www.w3.org/ns/shacl#"
                xmlns:exns="http://ex.com/ns#">
                <sh:NodeShape rdf:about="http://ex.com/ns#HumanShape">
                    <sh:class rdf:resource="http://ex.com/ns#Person" />
                    <sh:message>Focus node must be a Person</sh:message>
                    <sh:target>
                        <sh:SPARQLTarget>
                            <sh:select>PREFIX exns: &lt;http://ex.com/ns#&gt; SELECT ?this WHERE { ?this a exns:Human }</sh:select>
                        </sh:SPARQLTarget>
                    </sh:target>
                </sh:NodeShape>
            </rdf:RDF>
            """;
        MemoryStream shapeStream = new MemoryStream();
        using (StreamWriter shapeStreamWriter = new StreamWriter(shapeStream))
            shapeStreamWriter.WriteLine(shapesData);
        RDFGraph shapesGraphObject = RDFXml.Deserialize(new MemoryStream(shapeStream.ToArray()), null);
        RDFShapesGraph shapesGraph = RDFShapesGraph.FromRDFGraph(shapesGraphObject);

        //Sanity: the SPARQL target survived deserialization
        RDFNodeShape humanShape = shapesGraph.SelectShape("http://ex.com/ns#HumanShape") as RDFNodeShape;
        Assert.IsNotNull(humanShape);
        Assert.AreEqual(1, humanShape.TargetsCount);
        Assert.IsTrue(humanShape.Targets[0] is RDFTargetSPARQL);

        //DataGraph: Alice is a Human but not a Person (will violate sh:class), Bob is both (conforms)
        RDFGraph dataGraph = new RDFGraph().SetContext(new Uri("ex:DataGraph"));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://ex.com/ns#Alice"), RDFVocabulary.RDF.TYPE, new RDFResource("http://ex.com/ns#Human")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://ex.com/ns#Bob"), RDFVocabulary.RDF.TYPE, new RDFResource("http://ex.com/ns#Human")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://ex.com/ns#Bob"), RDFVocabulary.RDF.TYPE, new RDFResource("http://ex.com/ns#Person")));

        //Validate
        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.IsNotNull(validationReport);
        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("http://ex.com/ns#Alice")));
        Assert.IsTrue(validationReport.Results[0].ResultMessages[0].Equals(new RDFPlainLiteral("Focus node must be a Person")));
        Assert.IsTrue(validationReport.Results[0].SourceConstraintComponent.Equals(RDFVocabulary.SHACL.CLASS_CONSTRAINT_COMPONENT));
        Assert.IsTrue(validationReport.Results[0].SourceShape.Equals(new RDFResource("http://ex.com/ns#HumanShape")));
    }

    //E2E: SHACL-SPARQL constraint (sh:SPARQLConstraint) parsed from Turtle, then applied producing a violation
    [TestMethod]
    public void ShouldWorkWithSPARQLConstraintParsedFromTurtle()
    {
        //ShapesGraph (Turtle): the sh:sparql constraint flags underage persons via a SELECT projecting ?this/?value
        const string shapesData =
            """

            @prefix rdf:  <http://www.w3.org/1999/02/22-rdf-syntax-ns#> .
            @prefix sh:   <http://www.w3.org/ns/shacl#> .
            @prefix exns: <http://ex.com/ns#> .

            exns:PersonShape  rdf:type      sh:NodeShape ;
                    sh:targetClass  exns:Person ;
                    sh:sparql       [ rdf:type   sh:SPARQLConstraint ;
                                      sh:select  "PREFIX foaf: <http://xmlns.com/foaf/0.1/> SELECT ?this ?value WHERE { ?this foaf:age ?value . FILTER(?value < 18) }" ] .
            """;
        MemoryStream shapeStream = new MemoryStream();
        using (StreamWriter shapeStreamWriter = new StreamWriter(shapeStream))
            shapeStreamWriter.WriteLine(shapesData);
        RDFGraph shapesGraphObject = RDFTurtle.Deserialize(new MemoryStream(shapeStream.ToArray()), null);
        RDFShapesGraph shapesGraph = RDFShapesGraph.FromRDFGraph(shapesGraphObject);

        //Sanity: the SPARQL constraint survived deserialization
        RDFNodeShape personShape = shapesGraph.SelectShape("http://ex.com/ns#PersonShape") as RDFNodeShape;
        Assert.IsNotNull(personShape);
        Assert.AreEqual(1, personShape.ConstraintsCount);
        Assert.IsTrue(personShape.Constraints[0] is RDFSPARQLConstraint);

        //DataGraph: Alice is underage (violation), Bob is an adult (conforms)
        RDFGraph dataGraph = new RDFGraph().SetContext(new Uri("ex:DataGraph"));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://ex.com/ns#Alice"), RDFVocabulary.RDF.TYPE, new RDFResource("http://ex.com/ns#Person")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://ex.com/ns#Alice"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("14", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://ex.com/ns#Bob"), RDFVocabulary.RDF.TYPE, new RDFResource("http://ex.com/ns#Person")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://ex.com/ns#Bob"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("30", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));

        //Validate
        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.IsNotNull(validationReport);
        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("http://ex.com/ns#Alice")));
        Assert.IsTrue(validationReport.Results[0].ResultValue.Equals(new RDFTypedLiteral("14", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        Assert.IsTrue(validationReport.Results[0].SourceConstraintComponent.Equals(RDFVocabulary.SHACL.SPARQL_CONSTRAINT_COMPONENT));
        Assert.IsTrue(validationReport.Results[0].SourceShape.Equals(new RDFResource("http://ex.com/ns#PersonShape")));
    }

    //E2E: SHACL-SPARQL constraint (sh:SPARQLConstraint) parsed from RDF/XML, then applied producing a violation
    [TestMethod]
    public void ShouldWorkWithSPARQLConstraintParsedFromRDFXml()
    {
        //ShapesGraph (RDF/XML): the sh:sparql points to a nested sh:SPARQLConstraint blank node carrying sh:select
        const string shapesData =
            """
            <?xml version="1.0" encoding="utf-8"?>
            <rdf:RDF
                xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#"
                xmlns:sh="http://www.w3.org/ns/shacl#"
                xmlns:exns="http://ex.com/ns#">
                <sh:NodeShape rdf:about="http://ex.com/ns#PersonShape">
                    <sh:targetClass rdf:resource="http://ex.com/ns#Person" />
                    <sh:sparql>
                        <sh:SPARQLConstraint>
                            <sh:select>PREFIX foaf: &lt;http://xmlns.com/foaf/0.1/&gt; SELECT ?this ?value WHERE { ?this foaf:age ?value . FILTER(?value &lt; 18) }</sh:select>
                        </sh:SPARQLConstraint>
                    </sh:sparql>
                </sh:NodeShape>
            </rdf:RDF>
            """;
        MemoryStream shapeStream = new MemoryStream();
        using (StreamWriter shapeStreamWriter = new StreamWriter(shapeStream))
            shapeStreamWriter.WriteLine(shapesData);
        RDFGraph shapesGraphObject = RDFXml.Deserialize(new MemoryStream(shapeStream.ToArray()), null);
        RDFShapesGraph shapesGraph = RDFShapesGraph.FromRDFGraph(shapesGraphObject);

        //Sanity: the SPARQL constraint survived deserialization
        RDFNodeShape personShape = shapesGraph.SelectShape("http://ex.com/ns#PersonShape") as RDFNodeShape;
        Assert.IsNotNull(personShape);
        Assert.AreEqual(1, personShape.ConstraintsCount);
        Assert.IsTrue(personShape.Constraints[0] is RDFSPARQLConstraint);

        //DataGraph: Alice is underage (violation), Bob is an adult (conforms)
        RDFGraph dataGraph = new RDFGraph().SetContext(new Uri("ex:DataGraph"));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://ex.com/ns#Alice"), RDFVocabulary.RDF.TYPE, new RDFResource("http://ex.com/ns#Person")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://ex.com/ns#Alice"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("14", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://ex.com/ns#Bob"), RDFVocabulary.RDF.TYPE, new RDFResource("http://ex.com/ns#Person")));
        dataGraph.AddTriple(new RDFTriple(new RDFResource("http://ex.com/ns#Bob"), RDFVocabulary.FOAF.AGE, new RDFTypedLiteral("30", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));

        //Validate
        RDFValidationReport validationReport = shapesGraph.Validate(dataGraph);

        Assert.IsNotNull(validationReport);
        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("http://ex.com/ns#Alice")));
        Assert.IsTrue(validationReport.Results[0].ResultValue.Equals(new RDFTypedLiteral("14", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        Assert.IsTrue(validationReport.Results[0].SourceConstraintComponent.Equals(RDFVocabulary.SHACL.SPARQL_CONSTRAINT_COMPONENT));
        Assert.IsTrue(validationReport.Results[0].SourceShape.Equals(new RDFResource("http://ex.com/ns#PersonShape")));
    }
    #endregion

    #region Untyped shapes (SHACL 2.1) and untyped sh:sparql constraints
    private const string TurtlePrefixes = "@prefix sh: <http://www.w3.org/ns/shacl#> . @prefix xsd: <http://www.w3.org/2001/XMLSchema#> . @prefix ex: <http://example.com/> . ";

    //Parses both Turtle texts and validates the data graph against the shapes graph that the helper detects
    private static RDFValidationReport ValidateTurtle(string shapesTurtle, string dataTurtle)
    {
        RDFGraph shapesDefinition = RDFGraph.FromStream(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(Encoding.UTF8.GetBytes(TurtlePrefixes + shapesTurtle)));
        RDFGraph dataGraph = RDFGraph.FromStream(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(Encoding.UTF8.GetBytes(TurtlePrefixes + dataTurtle)));
        return RDFShapesGraph.FromRDFGraph(shapesDefinition).Validate(dataGraph);
    }

    [TestMethod]
    public void ShouldViolateUntypedPropertyShapeReferencedByIRI()
    {
        RDFValidationReport validationReport = ValidateTurtle(
            "ex:S a sh:NodeShape ; sh:targetNode ex:n ; sh:property ex:P . ex:P sh:path ex:value ; sh:minCount 2 .",
            "ex:n ex:value \"x\" .");

        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
    }

    [TestMethod]
    public void ShouldViolateUntypedShapeAsValueOfNot()
    {
        RDFValidationReport validationReport = ValidateTurtle(
            "ex:S a sh:NodeShape ; sh:targetNode ex:n ; sh:not [ sh:class ex:Bad ] .",
            "ex:n a ex:Bad .");

        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
    }

    [TestMethod]
    public void ShouldConformUntypedShapeAsValueOfNot()
    {
        RDFValidationReport validationReport = ValidateTurtle(
            "ex:S a sh:NodeShape ; sh:targetNode ex:n ; sh:not [ sh:class ex:Bad ] .",
            "ex:n a ex:Good .");

        Assert.IsTrue(validationReport.Conforms);
        Assert.AreEqual(0, validationReport.ResultsCount);
    }

    [TestMethod]
    public void ShouldViolateUntypedShapeAsValueOfNode()
    {
        RDFValidationReport validationReport = ValidateTurtle(
            "ex:S a sh:NodeShape ; sh:targetNode ex:n ; sh:property [ sh:path ex:knows ; sh:node [ sh:class ex:Person ] ] .",
            "ex:n ex:knows ex:m .");

        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].SourceConstraintComponent.Equals(RDFVocabulary.SHACL.NODE_CONSTRAINT_COMPONENT));
    }

    [TestMethod]
    public void ShouldConformUntypedShapesAsMembersOfOrList()
    {
        RDFValidationReport validationReport = ValidateTurtle(
            "ex:S a sh:NodeShape ; sh:targetNode ex:n ; sh:property [ sh:path ex:value ; sh:or ( [ sh:datatype xsd:string ] [ sh:datatype xsd:boolean ] ) ] .",
            "ex:n ex:value \"ok\" .");

        Assert.IsTrue(validationReport.Conforms);
        Assert.AreEqual(0, validationReport.ResultsCount);
    }

    [TestMethod]
    public void ShouldViolateUntypedShapesAsMembersOfOrList()
    {
        RDFValidationReport validationReport = ValidateTurtle(
            "ex:S a sh:NodeShape ; sh:targetNode ex:n ; sh:property [ sh:path ex:value ; sh:or ( [ sh:datatype xsd:string ] [ sh:datatype xsd:boolean ] ) ] .",
            "ex:n ex:value 42 .");

        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
    }

    [TestMethod]
    public void ShouldViolateUntypedShapeAsValueOfQualifiedValueShape()
    {
        RDFValidationReport validationReport = ValidateTurtle(
            "ex:S a sh:PropertyShape ; sh:targetNode ex:n ; sh:path ex:digit ; sh:qualifiedValueShape [ sh:class ex:Finger ] ; sh:qualifiedMinCount 3 .",
            "ex:n ex:digit ex:d1 , ex:d2 , ex:d3 . ex:d1 a ex:Finger . ex:d2 a ex:Finger .");

        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
    }

    [TestMethod]
    public void ShouldConformUntypedShapeAsValueOfQualifiedValueShape()
    {
        RDFValidationReport validationReport = ValidateTurtle(
            "ex:S a sh:PropertyShape ; sh:targetNode ex:n ; sh:path ex:digit ; sh:qualifiedValueShape [ sh:class ex:Finger ] ; sh:qualifiedMinCount 3 .",
            "ex:n ex:digit ex:d1 , ex:d2 , ex:d3 . ex:d1 a ex:Finger . ex:d2 a ex:Finger . ex:d3 a ex:Finger .");

        Assert.IsTrue(validationReport.Conforms);
        Assert.AreEqual(0, validationReport.ResultsCount);
    }

    [TestMethod]
    public void ShouldViolateSPARQLConstraintWithoutType()
    {
        RDFValidationReport validationReport = ValidateTurtle(
            "ex:S a sh:NodeShape ; sh:targetNode ex:n ; sh:sparql [ sh:select \"SELECT $this WHERE { $this a <http://example.com/Item> }\" ] .",
            "ex:n a ex:Item .");

        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
    }

    [TestMethod]
    public void ShouldViolateImplicitClassTargetShape()
    {
        RDFValidationReport validationReport = ValidateTurtle(
            "@prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> . ex:Person a rdfs:Class , sh:NodeShape ; sh:property ex:NameShape . ex:NameShape a sh:PropertyShape ; sh:path ex:name ; sh:minCount 1 .",
            "ex:alice a ex:Person .");

        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
    }

    [TestMethod]
    public void ShouldConformImplicitClassTargetShape()
    {
        RDFValidationReport validationReport = ValidateTurtle(
            "@prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> . ex:Person a rdfs:Class , sh:NodeShape ; sh:property ex:NameShape . ex:NameShape a sh:PropertyShape ; sh:path ex:name ; sh:minCount 1 .",
            "ex:alice a ex:Person ; ex:name \"Alice\" .");

        Assert.IsTrue(validationReport.Conforms);
        Assert.AreEqual(0, validationReport.ResultsCount);
    }

    [TestMethod]
    public void ShouldReportOnlyNodeResultWhenValueViolatesNestedShape()
    {
        RDFValidationReport validationReport = ValidateTurtle(
            "ex:IssueShape a sh:NodeShape ; sh:targetNode ex:Issue1 ; sh:property [ sh:path ex:assignedTo ; sh:node [ sh:property [ sh:path ex:email ; sh:minCount 1 ] ] ] .",
            "ex:Issue1 ex:assignedTo ex:Anon .");

        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].SourceConstraintComponent.Equals(RDFVocabulary.SHACL.NODE_CONSTRAINT_COMPONENT));
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFResource("http://example.com/Issue1")));
        Assert.IsTrue(validationReport.Results[0].ResultValue.Equals(new RDFResource("http://example.com/Anon")));
    }

    [TestMethod]
    public void ShouldWalkRepeatedStepOfSequencePathTwice()
    {
        const string shapesTurtle = "ex:GrandparentShape a sh:PropertyShape ; sh:targetNode ex:Kid ; sh:path ( ex:parent ex:parent ) ; sh:class ex:Elder .";
        const string dataTurtle = "ex:Kid ex:parent ex:Mom . ex:Mom ex:parent ex:Granny .";
        RDFShapesGraph shapesGraph = RDFShapesGraph.FromRDFGraph(RDFGraph.FromStream(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(Encoding.UTF8.GetBytes(TurtlePrefixes + shapesTurtle))));
        RDFGraph dataGraph = RDFGraph.FromStream(RDFModelEnums.RDFFormats.Turtle, new MemoryStream(Encoding.UTF8.GetBytes(TurtlePrefixes + dataTurtle)));

        //The path must also survive the shapes graph being written back to RDF and read again
        RDFShapesGraph reloadedShapesGraph = RDFShapesGraph.FromRDFGraph(shapesGraph.ToRDFGraph());

        foreach (RDFShapesGraph validatingShapesGraph in new[] { shapesGraph, reloadedShapesGraph })
        {
            RDFValidationReport validationReport = validatingShapesGraph.Validate(dataGraph);
            Assert.AreEqual(1, validationReport.ResultsCount);
            Assert.IsTrue(validationReport.Results[0].ResultValue.Equals(new RDFResource("http://example.com/Granny")));
            Assert.IsNull(validationReport.Results[0].ResultPath.AsSinglePredicate());
        }
    }

    [TestMethod]
    public void ShouldValidateLiteralObjectsOfTargetProperty()
    {
        RDFValidationReport validationReport = ValidateTurtle(
            "ex:BirthDateShape a sh:NodeShape ; sh:targetObjectsOf ex:birthDate ; sh:datatype xsd:date .",
            "ex:alice ex:birthDate \"yesterday\" . ex:bob ex:birthDate \"1980-01-01\"^^xsd:date .");

        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].SourceConstraintComponent.Equals(RDFVocabulary.SHACL.DATATYPE_CONSTRAINT_COMPONENT));
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFPlainLiteral("yesterday")));
        Assert.IsTrue(validationReport.Results[0].ResultValue.Equals(new RDFPlainLiteral("yesterday")));
        Assert.IsTrue(validationReport.ToRDFGraph().ContainsTriple(new RDFTriple(validationReport.Results[0], RDFVocabulary.SHACL.FOCUS_NODE, new RDFPlainLiteral("yesterday"))));
    }

    [TestMethod]
    public void ShouldValidateLiteralNamedByNodeTarget()
    {
        RDFValidationReport validationReport = ValidateTurtle(
            "ex:YearShape a sh:NodeShape ; sh:targetNode \"1980\", 1980 ; sh:datatype xsd:integer .",
            "ex:alice ex:name \"Alice\" .");

        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFPlainLiteral("1980")));
    }

    [TestMethod]
    public void ShouldValidateLiteralsSelectedBySPARQLTarget()
    {
        RDFValidationReport validationReport = ValidateTurtle(
            "ex:NameShape a sh:NodeShape ; sh:target [ a sh:SPARQLTarget ; sh:select \"SELECT ?this WHERE { ?person <http://example.com/name> ?this }\" ] ; sh:minLength 4 .",
            "ex:alice ex:name \"Alice\" . ex:bo ex:name \"Bo\" .");

        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFPlainLiteral("Bo")));
    }

    [TestMethod]
    public void ShouldWalkInversePathFromLiteralFocusNode()
    {
        RDFValidationReport validationReport = ValidateTurtle(
            "ex:SharedEmailShape a sh:NodeShape ; sh:targetObjectsOf ex:email ; sh:property [ sh:path [ sh:inversePath ex:email ] ; sh:maxCount 1 ] .",
            "ex:alice ex:email \"info@example.com\" . ex:bob ex:email \"info@example.com\" . ex:carol ex:email \"carol@example.com\" .");

        Assert.IsFalse(validationReport.Conforms);
        Assert.AreEqual(1, validationReport.ResultsCount);
        Assert.IsTrue(validationReport.Results[0].SourceConstraintComponent.Equals(RDFVocabulary.SHACL.MAX_COUNT_CONSTRAINT_COMPONENT));
        Assert.IsTrue(validationReport.Results[0].FocusNode.Equals(new RDFPlainLiteral("info@example.com")));
    }
    #endregion
}