﻿/*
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
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace RDFSharp.Test.Model;

[TestClass]
public class RDFXmlTest
{
    private const string XmlHeader = "<?xml version=\"1.0\" encoding=\"utf-8\"?>";
    private const string XmlBaseDefault = "xml:base=\"https://rdfsharp.codeplex.com/\"";
    private const string XmlBaseExample = "xml:base=\"http://example.com/\"";
    private const string XmlNsDefault = "xmlns=\"https://rdfsharp.codeplex.com/\"";
    private const string XmlNsRDF = "xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\"";
    private const string XmlNsXSD = "xmlns:xsd=\"http://www.w3.org/2001/XMLSchema#\"";

    #region Tests
    [TestMethod]
    public void ShouldSerializeEmptyGraph()
    {
        RDFGraph graph = new RDFGraph();
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeEmptyGraph.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeEmptyGraph.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeEmptyGraph.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlBaseDefault} {XmlNsRDF} />", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeEmptyNamedGraph()
    {
        RDFGraph graph = new RDFGraph().SetContext(new Uri("http://example.com/"));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeEmptyNamedGraph.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeEmptyNamedGraph.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeEmptyNamedGraph.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlBaseExample} {XmlNsRDF} />", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithSPOTripleHavingUnregisteredPredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred/"), new RDFResource("http://obj/")));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPOTripleHavingUnregisteredPredicate.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPOTripleHavingUnregisteredPredicate.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPOTripleHavingUnregisteredPredicate.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:resource=\"http://obj/\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithSPOTripleHavingRegisteredPredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), RDFVocabulary.RDF.ALT, new RDFResource("http://obj/")));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPOTripleHavingRegisteredPredicate.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPOTripleHavingRegisteredPredicate.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPOTripleHavingRegisteredPredicate.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<rdf:Alt rdf:resource=\"http://obj/\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnSerializingGraphWithSPOTripleBecauseUnreduceablePredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/"), new RDFResource("http://obj/")));
        Assert.ThrowsExactly<RDFModelException>(() => RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldThrowExceptionOnSerializingGraphWithSPOTripleBecauseUnreduceablePredicate.rdf")));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnSerializingGraphWithSPOTripleBecauseInvalidQNameWhenReducedPredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://www.w3.org/1999/02/22-rdf-syntax-ns#1Alt"), new RDFResource("http://obj/")));
        Assert.ThrowsExactly<RDFModelException>(() => RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldThrowExceptionOnSerializingGraphWithSPOTripleBecauseInvalidQNameWhenReducedPredicate.rdf")));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithSPBTripleHavingUnregisteredPredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred/"), new RDFResource("bnode:12345")));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingUnregisteredPredicate.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingUnregisteredPredicate.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingUnregisteredPredicate.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:nodeID=\"12345\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithSPBTripleHavingRegisteredPredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), RDFVocabulary.RDF.ALT, new RDFResource("bnode:12345")));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingRegisteredPredicate.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingRegisteredPredicate.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingRegisteredPredicate.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<rdf:Alt rdf:nodeID=\"12345\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithSPBTripleHavingAltContainerOfResourcesAsObject()
    {
        RDFContainer cont = new RDFContainer(RDFModelEnums.RDFContainerTypes.Alt, RDFModelEnums.RDFItemTypes.Resource);
        cont.AddItem(new RDFResource("http://item1/"));
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred/"), cont.ReificationSubject));
        graph.AddContainer(cont);
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingAltContainerOfResourcesAsObject.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingAltContainerOfResourcesAsObject.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingAltContainerOfResourcesAsObject.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<rdf:Alt>{Environment.NewLine}{" ",8}<rdf:_1 rdf:resource=\"http://item1/\" />{Environment.NewLine}{" ",6}</rdf:Alt>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithSPBTripleHavingBagContainerOfResourcesAsObject()
    {
        RDFContainer cont = new RDFContainer(RDFModelEnums.RDFContainerTypes.Bag, RDFModelEnums.RDFItemTypes.Resource);
        cont.AddItem(new RDFResource("http://item1/"));
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred/"), cont.ReificationSubject));
        graph.AddContainer(cont);
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingBagContainerOfResourcesAsObject.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingBagContainerOfResourcesAsObject.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingBagContainerOfResourcesAsObject.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<rdf:Bag>{Environment.NewLine}{" ",8}<rdf:_1 rdf:resource=\"http://item1/\" />{Environment.NewLine}{" ",6}</rdf:Bag>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithSPBTripleHavingSeqContainerOfResourcesAsObject()
    {
        RDFContainer cont = new RDFContainer(RDFModelEnums.RDFContainerTypes.Seq, RDFModelEnums.RDFItemTypes.Resource);
        cont.AddItem(new RDFResource("http://item1/"));
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred/"), cont.ReificationSubject));
        graph.AddContainer(cont);
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingSeqContainerOfResourcesAsObject.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingSeqContainerOfResourcesAsObject.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingSeqContainerOfResourcesAsObject.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<rdf:Seq>{Environment.NewLine}{" ",8}<rdf:_1 rdf:resource=\"http://item1/\" />{Environment.NewLine}{" ",6}</rdf:Seq>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithSPBTripleHavingAltContainerOfLiteralsAsObject()
    {
        RDFContainer cont = new RDFContainer(RDFModelEnums.RDFContainerTypes.Alt, RDFModelEnums.RDFItemTypes.Literal);
        cont.AddItem(new RDFPlainLiteral("lit1"));
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred/"), cont.ReificationSubject));
        graph.AddContainer(cont);
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingAltContainerOfLiteralsAsObject.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingAltContainerOfLiteralsAsObject.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingAltContainerOfLiteralsAsObject.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<rdf:Alt>{Environment.NewLine}{" ",8}<rdf:_1>lit1</rdf:_1>{Environment.NewLine}{" ",6}</rdf:Alt>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithSPBTripleHavingBagContainerOfLiteralsAsObject()
    {
        RDFContainer cont = new RDFContainer(RDFModelEnums.RDFContainerTypes.Bag, RDFModelEnums.RDFItemTypes.Literal);
        cont.AddItem(new RDFPlainLiteral("lit1"));
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred/"), cont.ReificationSubject));
        graph.AddContainer(cont);
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingBagContainerOfLiteralsAsObject.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingBagContainerOfLiteralsAsObject.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingBagContainerOfLiteralsAsObject.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<rdf:Bag>{Environment.NewLine}{" ",8}<rdf:_1>lit1</rdf:_1>{Environment.NewLine}{" ",6}</rdf:Bag>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithSPBTripleHavingSeqContainerOfLiteralsAsObject()
    {
        RDFContainer cont = new RDFContainer(RDFModelEnums.RDFContainerTypes.Seq, RDFModelEnums.RDFItemTypes.Literal);
        cont.AddItem(new RDFPlainLiteral("lit1"));
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred/"), cont.ReificationSubject));
        graph.AddContainer(cont);
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingSeqContainerOfLiteralsAsObject.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingSeqContainerOfLiteralsAsObject.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingSeqContainerOfLiteralsAsObject.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<rdf:Seq>{Environment.NewLine}{" ",8}<rdf:_1>lit1</rdf:_1>{Environment.NewLine}{" ",6}</rdf:Seq>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithSPBTripleHavingCollectionOfResourcesAsObject()
    {
        RDFCollection coll = new RDFCollection(RDFModelEnums.RDFItemTypes.Resource);
        coll.AddItem(new RDFResource("http://item1/"));
        coll.AddItem(new RDFResource("bnode:item2"));
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred/"), coll.ReificationSubject));
        graph.AddCollection(coll);
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingCollectionOfResourcesAsObject.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingCollectionOfResourcesAsObject.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingCollectionOfResourcesAsObject.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:parseType=\"Collection\">{Environment.NewLine}{" ",6}<rdf:Description rdf:about=\"http://item1/\" />{Environment.NewLine}{" ",6}<rdf:Description rdf:nodeID=\"item2\" />{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithSPBTripleHavingCollectionOfLiteralsAsObject()
    {
        RDFCollection coll = new RDFCollection(RDFModelEnums.RDFItemTypes.Literal);
        coll.AddItem(new RDFPlainLiteral("lit1"));
        coll.ReificationSubject = new RDFResource("http://coll/");
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred/"), coll.ReificationSubject));
        graph.AddCollection(coll);
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingCollectionOfLiteralsAsObject.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingCollectionOfLiteralsAsObject.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingCollectionOfLiteralsAsObject.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:resource=\"http://coll/\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://coll/\">{Environment.NewLine}{" ",4}<rdf:type rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#List\" />{Environment.NewLine}{" ",4}<rdf:first>lit1</rdf:first>{Environment.NewLine}{" ",4}<rdf:rest rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#nil\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithSPBTripleHavingCollectionOfLanguagedLiteralsAsObject()
    {
        RDFCollection coll = new RDFCollection(RDFModelEnums.RDFItemTypes.Literal);
        coll.AddItem(new RDFPlainLiteral("lit1","en-us--ltr"));
        coll.ReificationSubject = new RDFResource("http://coll/");
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred/"), coll.ReificationSubject));
        graph.AddCollection(coll);
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingCollectionOfLanguagedLiteralsAsObject.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingCollectionOfLanguagedLiteralsAsObject.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingCollectionOfLanguagedLiteralsAsObject.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:resource=\"http://coll/\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://coll/\">{Environment.NewLine}{" ",4}<rdf:type rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#List\" />{Environment.NewLine}{" ",4}<rdf:first xml:lang=\"EN-US--LTR\">lit1</rdf:first>{Environment.NewLine}{" ",4}<rdf:rest rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#nil\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnSerializingGraphWithSPOTripleBecauseBadFormedCollectionAsObject()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred"), new RDFResource("bnode:12345")));
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:12345"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDF.LIST));
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:12345"), RDFVocabulary.RDF.FIRST, new RDFResource("http://item1/")));
        Assert.ThrowsExactly<RDFModelException>(() => RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldThrowExceptionOnSerializingGraphWithSPOTripleBecauseBadFormedCollectionAsObject.rdf")));
    }

    [TestMethod]
    [DataRow("_:c a rdf:List ; rdf:first <http://ex/a> ; rdf:rest _:c .")]
    [DataRow("_:c a rdf:List ; rdf:first <http://ex/a> ; rdf:rest _:d . _:d a rdf:List ; rdf:first <http://ex/b> ; rdf:rest _:c .")]
    [DataRow("_:c a rdf:List ; rdf:first <http://ex/a> ; rdf:rest _:d . _:d a rdf:List ; rdf:first <http://ex/b> ; rdf:rest _:d .")]
    [DataRow("_:c a rdf:List ; rdf:first <http://ex/a> ; rdf:rest _:c . <http://ex/s> <http://ex/other> (<http://ex/a> <http://ex/b> <http://ex/c>) .")]
    public void ShouldThrowExceptionOnSerializingGraphWithCyclicCollectionAsObject(string cyclicCollection)
    {
        string turtle = $"@prefix rdf: <{RDFVocabulary.RDF.BASE_URI}> . <http://ex/s> <http://ex/list> _:c . {cyclicCollection}";
        RDFGraph graph = RDFTurtle.Deserialize(new MemoryStream(Encoding.UTF8.GetBytes(turtle)), null);

        RDFModelException exception = Assert.ThrowsExactly<RDFModelException>(() => RDFXml.Serialize(graph, new MemoryStream()));
        Assert.Contains("is not well-formed", exception.Message);
    }

    [TestMethod]
    [DataRow("(<http://ex/a>)", 1)]
    [DataRow("(<http://ex/a> <http://ex/b> <http://ex/c>)", 3)]
    [DataRow("(<http://ex/a> <http://ex/a> <http://ex/a>)", 3)]
    public void ShouldSerializeGraphWithCollectionUsingAllTheCellsOfTheGraph(string collection, int expectedItems)
    {
        RDFGraph graph = RDFTurtle.Deserialize(new MemoryStream(Encoding.UTF8.GetBytes($"<http://ex/s> <http://ex/list> {collection} .")), null);
        MemoryStream stream = new MemoryStream();
        RDFXml.Serialize(graph, stream);
        RDFGraph reloadedGraph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.Contains("rdf:parseType=\"Collection\"", Encoding.UTF8.GetString(stream.ToArray()));
        Assert.AreEqual(graph.TriplesCount, reloadedGraph.TriplesCount);
        Assert.AreEqual(expectedItems, reloadedGraph[p: RDFVocabulary.RDF.FIRST].TriplesCount);
    }

    [TestMethod]
    public void ShouldSerializeGraphWithSPBTripleHavingMixedCollectionAsObject()
    {
        RDFCollection coll = new RDFCollection(RDFModelEnums.RDFItemTypes.Resource);
        coll.AddItemInternal(new RDFResource("urn:swrl:var#V"));
        coll.AddItemInternal(new RDFPlainLiteral("item1"));
        coll.AddItemInternal(new RDFResource("http://item2/"));
        coll.ReificationSubject = new RDFResource("http://coll/");
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred/"), coll.ReificationSubject));
        graph.AddCollection(coll);
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingMixedCollectionAsObject.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingMixedCollectionAsObject.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPBTripleHavingMixedCollectionAsObject.rdf"));
        Assert.IsNotNull(fileContent);

        string adjustedFileContent = Regex.Replace(fileContent, "rdf:nodeID=\"(.)+\"", "rdf:nodeID=\"12345\"");
        Assert.IsNotNull(adjustedFileContent);
        Assert.IsTrue(adjustedFileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:resource=\"http://coll/\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://coll/\">{Environment.NewLine}{" ",4}<rdf:type rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#List\" />{Environment.NewLine}{" ",4}<rdf:first rdf:resource=\"urn:swrl:var#V\" />{Environment.NewLine}{" ",4}<rdf:rest rdf:nodeID=\"12345\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<rdf:type rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#List\" />{Environment.NewLine}{" ",4}<rdf:first>item1</rdf:first>{Environment.NewLine}{" ",4}<rdf:rest rdf:parseType=\"Collection\">{Environment.NewLine}{" ",6}<rdf:Description rdf:about=\"http://item2/\" />{Environment.NewLine}{" ",4}</rdf:rest>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithBPOTripleHavingUnregisteredPredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:12345"), new RDFResource("http://pred/pred/"), new RDFResource("http://obj/")));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPOTripleHavingUnregisteredPredicate.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPOTripleHavingUnregisteredPredicate.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPOTripleHavingUnregisteredPredicate.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:resource=\"http://obj/\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithBPOTripleHavingRegisteredPredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:12345"), RDFVocabulary.RDF.ALT, new RDFResource("http://obj/")));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPOTripleHavingRegisteredPredicate.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPOTripleHavingRegisteredPredicate.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPOTripleHavingRegisteredPredicate.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<rdf:Alt rdf:resource=\"http://obj/\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithBPBTripleHavingUnregisteredPredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:12345"), new RDFResource("http://pred/pred/"), new RDFResource("bnode:12345")));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPBTripleHavingUnregisteredPredicate.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPBTripleHavingUnregisteredPredicate.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPBTripleHavingUnregisteredPredicate.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:nodeID=\"12345\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithBPBTripleHavingRegisteredPredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:12345"), RDFVocabulary.RDF.ALT, new RDFResource("bnode:12345")));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPBTripleHavingRegisteredPredicate.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPBTripleHavingRegisteredPredicate.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPBTripleHavingRegisteredPredicate.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<rdf:Alt rdf:nodeID=\"12345\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithCustomDatatypeSPLTTriple()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:datatype=\"http://www.w3.org/2001/XMLSchema#testdt\">25</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred"), new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.RDFS_LITERAL))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithRegisteredCustomDatatypeSPLTTriple()
    {
        RDFDatatypeRegister.AddDatatype(new RDFDatatype(new Uri("http://test.dt/"), RDFModelEnums.RDFDatatypes.XSD_INTEGER, null));
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:datatype=\"http://test.dt/\">25</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred"), new RDFTypedLiteral("25", new RDFDatatype(new Uri("http://test.dt/"), RDFModelEnums.RDFDatatypes.XSD_INTEGER, null)))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithSPLTripleHavingDTDEntityAsLiteral()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<!DOCTYPE foo [ <!ENTITY ent \"test\"> ]>{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred>&ent;</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred"), new RDFPlainLiteral("test")))); //DTD entity will be resolved
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithSPLTripleHavingXXEEntityAsLiteralNotExploited()
    {
        string filePath = Path.Combine(Environment.CurrentDirectory, "rdfxmlxxe.txt");
        using (StreamWriter fileWriter = File.CreateText(filePath))
            fileWriter.Write("test");

        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<!DOCTYPE foo [ <!ENTITY ent SYSTEM \"file://{filePath}\"> ]>{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred>&ent;</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);
        File.Delete(filePath);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred"), RDFPlainLiteral.Empty))); //XXE entity will NOT be accessed, leading to an empty parsed value
    }

    [TestMethod]
    public void ShouldSerializeGraphWithSPLTripleHavingUnregisteredPredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred/"), new RDFPlainLiteral("lit")));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPLTripleHavingUnregisteredPredicate.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPLTripleHavingUnregisteredPredicate.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPLTripleHavingUnregisteredPredicate.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred>lit</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithSPLTripleHavingRegisteredPredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), RDFVocabulary.RDF.ALT, new RDFPlainLiteral("lit")));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPLTripleHavingRegisteredPredicate.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPLTripleHavingRegisteredPredicate.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPLTripleHavingRegisteredPredicate.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<rdf:Alt>lit</rdf:Alt>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithSPLLTripleHavingUnregisteredPredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred/"), new RDFPlainLiteral("lit", "en-US")));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPLLTripleHavingUnregisteredPredicate.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPLLTripleHavingUnregisteredPredicate.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPLLTripleHavingUnregisteredPredicate.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred xml:lang=\"EN-US\">lit</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithSPLLTripleHavingRegisteredPredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), RDFVocabulary.RDF.ALT, new RDFPlainLiteral("lit", "en-US")));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPLLTripleHavingRegisteredPredicate.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPLLTripleHavingRegisteredPredicate.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPLLTripleHavingRegisteredPredicate.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<rdf:Alt xml:lang=\"EN-US\">lit</rdf:Alt>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithSPLLTripleHavingDirection()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred/"), new RDFPlainLiteral("lit", "en-US--ltr")));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPLLTripleHavingDirection.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPLLTripleHavingDirection.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPLLTripleHavingDirection.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred xml:lang=\"EN-US--LTR\">lit</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithSPLTTripleHavingUnregisteredPredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred/"), new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPLTTripleHavingUnregisteredPredicate.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPLTTripleHavingUnregisteredPredicate.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPLTTripleHavingUnregisteredPredicate.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlNsXSD} xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:datatype=\"http://www.w3.org/2001/XMLSchema#integer\">25</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithSPLTTripleHavingRegisteredPredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), RDFVocabulary.RDF.ALT, new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPLTTripleHavingRegisteredPredicate.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPLTTripleHavingRegisteredPredicate.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithSPLTTripleHavingRegisteredPredicate.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlNsXSD} {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<rdf:Alt rdf:datatype=\"http://www.w3.org/2001/XMLSchema#integer\">25</rdf:Alt>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithBPLTripleHavingUnregisteredPredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:12345"), new RDFResource("http://pred/pred/"), new RDFPlainLiteral("lit")));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPLTripleHavingUnregisteredPredicate.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPLTripleHavingUnregisteredPredicate.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPLTripleHavingUnregisteredPredicate.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<autoNS1:pred>lit</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithBPLTripleHavingRegisteredPredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:12345"), RDFVocabulary.RDF.ALT, new RDFPlainLiteral("lit")));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPLTripleHavingRegisteredPredicate.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPLTripleHavingRegisteredPredicate.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPLTripleHavingRegisteredPredicate.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<rdf:Alt>lit</rdf:Alt>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithBPLLTripleHavingUnregisteredPredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:12345"), new RDFResource("http://pred/pred/"), new RDFPlainLiteral("lit", "en-US")));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPLLTripleHavingUnregisteredPredicate.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPLLTripleHavingUnregisteredPredicate.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPLLTripleHavingUnregisteredPredicate.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<autoNS1:pred xml:lang=\"EN-US\">lit</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithBPLLTripleHavingRegisteredPredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:12345"), RDFVocabulary.RDF.ALT, new RDFPlainLiteral("lit", "en-US")));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPLLTripleHavingRegisteredPredicate.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPLLTripleHavingRegisteredPredicate.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPLLTripleHavingRegisteredPredicate.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<rdf:Alt xml:lang=\"EN-US\">lit</rdf:Alt>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithBPLLTripleHavingDirection()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:12345"), RDFVocabulary.RDF.ALT, new RDFPlainLiteral("lit", "en--rtl")));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPLLTripleHavingDirection.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPLLTripleHavingDirection.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPLLTripleHavingDirection.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<rdf:Alt xml:lang=\"EN--RTL\">lit</rdf:Alt>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithBPLTTripleHavingUnregisteredPredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:12345"), new RDFResource("http://pred/pred/"), new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPLTTripleHavingUnregisteredPredicate.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPLTTripleHavingUnregisteredPredicate.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPLTTripleHavingUnregisteredPredicate.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlNsXSD} xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:datatype=\"http://www.w3.org/2001/XMLSchema#integer\">25</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithBPLTTripleHavingRegisteredPredicate()
    {
        RDFGraph graph = new RDFGraph();
        graph.AddTriple(new RDFTriple(new RDFResource("bnode:12345"), RDFVocabulary.RDF.ALT, new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPLTTripleHavingRegisteredPredicate.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPLTTripleHavingRegisteredPredicate.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBPLTTripleHavingRegisteredPredicate.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlNsXSD} {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<rdf:Alt rdf:datatype=\"http://www.w3.org/2001/XMLSchema#integer\">25</rdf:Alt>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithFloatingContainerOfResources()
    {
        RDFContainer cont = new RDFContainer(RDFModelEnums.RDFContainerTypes.Alt, RDFModelEnums.RDFItemTypes.Resource);
        cont.AddItem(new RDFResource("http://item1/"));
        cont.AddItem(new RDFResource("http://item2/"));
        cont.ReificationSubject = new RDFResource("bnode:12345");
        RDFXml.Serialize(cont.ReifyContainer(), Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithFloatingContainerOfResources.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithFloatingContainerOfResources.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithFloatingContainerOfResources.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<rdf:type rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#Alt\" />{Environment.NewLine}{" ",4}<rdf:_1 rdf:resource=\"http://item1/\" />{Environment.NewLine}{" ",4}<rdf:_2 rdf:resource=\"http://item2/\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithFloatingContainerOfBlankResources()
    {
        RDFContainer cont = new RDFContainer(RDFModelEnums.RDFContainerTypes.Alt, RDFModelEnums.RDFItemTypes.Resource);
        cont.AddItem(new RDFResource("bnode:item1"));
        cont.AddItem(new RDFResource("bnode:item2"));
        cont.ReificationSubject = new RDFResource("bnode:12345");
        RDFXml.Serialize(cont.ReifyContainer(), Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithFloatingContainerOfBlankResources.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithFloatingContainerOfBlankResources.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithFloatingContainerOfBlankResources.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<rdf:type rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#Alt\" />{Environment.NewLine}{" ",4}<rdf:_1 rdf:nodeID=\"item1\" />{Environment.NewLine}{" ",4}<rdf:_2 rdf:nodeID=\"item2\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithBothFloatingAndNotFloatingContainersOfResources()
    {
        RDFGraph graph = new RDFGraph();
        RDFContainer cont = new RDFContainer(RDFModelEnums.RDFContainerTypes.Alt, RDFModelEnums.RDFItemTypes.Resource);
        cont.AddItem(new RDFResource("http://item1/"));
        cont.AddItem(new RDFResource("http://item2/"));
        cont.ReificationSubject = new RDFResource("bnode:12345");
        graph.AddContainer(cont);
        RDFContainer cont2 = new RDFContainer(RDFModelEnums.RDFContainerTypes.Alt, RDFModelEnums.RDFItemTypes.Resource);
        cont2.AddItem(new RDFResource("http://item1/"));
        cont2.AddItem(new RDFResource("http://item2/"));
        cont2.ReificationSubject = new RDFResource("bnode:54321");
        graph.AddContainer(cont2);
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred"),cont2.ReificationSubject));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBothFloatingAndNotFloatingContainersOfResources.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBothFloatingAndNotFloatingContainersOfResources.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBothFloatingAndNotFloatingContainersOfResources.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<rdf:type rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#Alt\" />{Environment.NewLine}{" ",4}<rdf:_1 rdf:resource=\"http://item1/\" />{Environment.NewLine}{" ",4}<rdf:_2 rdf:resource=\"http://item2/\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<rdf:Alt>{Environment.NewLine}{" ",8}<rdf:_1 rdf:resource=\"http://item1/\" />{Environment.NewLine}{" ",8}<rdf:_2 rdf:resource=\"http://item2/\" />{Environment.NewLine}{" ",6}</rdf:Alt>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithBothFloatingAndNotFloatingContainersOfBlankResources()
    {
        RDFGraph graph = new RDFGraph();
        RDFContainer cont = new RDFContainer(RDFModelEnums.RDFContainerTypes.Alt, RDFModelEnums.RDFItemTypes.Resource);
        cont.AddItem(new RDFResource("bnode:item1"));
        cont.AddItem(new RDFResource("bnode:item2"));
        cont.ReificationSubject = new RDFResource("bnode:12345");
        graph.AddContainer(cont);
        RDFContainer cont2 = new RDFContainer(RDFModelEnums.RDFContainerTypes.Alt, RDFModelEnums.RDFItemTypes.Resource);
        cont2.AddItem(new RDFResource("bnode:item1"));
        cont2.AddItem(new RDFResource("bnode:item2"));
        cont2.ReificationSubject = new RDFResource("bnode:54321");
        graph.AddContainer(cont2);
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred"), cont2.ReificationSubject));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBothFloatingAndNotFloatingContainersOfBlankResources.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBothFloatingAndNotFloatingContainersOfBlankResources.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBothFloatingAndNotFloatingContainersOfBlankResources.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<rdf:type rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#Alt\" />{Environment.NewLine}{" ",4}<rdf:_1 rdf:nodeID=\"item1\" />{Environment.NewLine}{" ",4}<rdf:_2 rdf:nodeID=\"item2\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<rdf:Alt>{Environment.NewLine}{" ",8}<rdf:_1 rdf:nodeID=\"item1\" />{Environment.NewLine}{" ",8}<rdf:_2 rdf:nodeID=\"item2\" />{Environment.NewLine}{" ",6}</rdf:Alt>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithFloatingContainerOfLiterals()
    {
        RDFContainer cont = new RDFContainer(RDFModelEnums.RDFContainerTypes.Alt, RDFModelEnums.RDFItemTypes.Literal);
        cont.AddItem(new RDFPlainLiteral("item1", "en-US--ltr"));
        cont.AddItem(new RDFPlainLiteral("item2"));
        cont.ReificationSubject = new RDFResource("bnode:12345");
        RDFXml.Serialize(cont.ReifyContainer(), Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithFloatingContainerOfLiterals.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithFloatingContainerOfLiterals.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithFloatingContainerOfLiterals.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<rdf:type rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#Alt\" />{Environment.NewLine}{" ",4}<rdf:_1 xml:lang=\"EN-US--LTR\">item1</rdf:_1>{Environment.NewLine}{" ",4}<rdf:_2>item2</rdf:_2>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithBothFloatingAndNotFloatingContainersOfLiterals()
    {
        RDFGraph graph = new RDFGraph();
        RDFContainer cont = new RDFContainer(RDFModelEnums.RDFContainerTypes.Alt, RDFModelEnums.RDFItemTypes.Literal);
        cont.AddItem(new RDFPlainLiteral("item1"));
        cont.AddItem(new RDFPlainLiteral("item2"));
        cont.ReificationSubject = new RDFResource("bnode:12345");
        graph.AddContainer(cont);
        RDFContainer cont2 = new RDFContainer(RDFModelEnums.RDFContainerTypes.Alt, RDFModelEnums.RDFItemTypes.Literal);
        cont2.AddItem(new RDFPlainLiteral("item1"));
        cont2.AddItem(new RDFPlainLiteral("item2"));
        cont2.ReificationSubject = new RDFResource("bnode:54321");
        graph.AddContainer(cont2);
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred"), cont2.ReificationSubject));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBothFloatingAndNotFloatingContainersOfLiterals.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBothFloatingAndNotFloatingContainersOfLiterals.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBothFloatingAndNotFloatingContainersOfLiterals.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<rdf:type rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#Alt\" />{Environment.NewLine}{" ",4}<rdf:_1>item1</rdf:_1>{Environment.NewLine}{" ",4}<rdf:_2>item2</rdf:_2>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<rdf:Alt>{Environment.NewLine}{" ",8}<rdf:_1>item1</rdf:_1>{Environment.NewLine}{" ",8}<rdf:_2>item2</rdf:_2>{Environment.NewLine}{" ",6}</rdf:Alt>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithFloatingCollectionOfResources()
    {
        RDFCollection coll = new RDFCollection(RDFModelEnums.RDFItemTypes.Resource);
        coll.AddItem(new RDFResource("http://item1/"));
        coll.AddItem(new RDFResource("http://item2/"));
        coll.AddItem(new RDFResource("http://item3/"));
        coll.ReificationSubject = new RDFResource("bnode:12345");
        RDFXml.Serialize(coll.ReifyCollection(), Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithFloatingCollectionOfResources.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithFloatingCollectionOfResources.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithFloatingCollectionOfResources.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<rdf:type rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#List\" />{Environment.NewLine}{" ",4}<rdf:first rdf:resource=\"http://item1/\" />{Environment.NewLine}{" ",4}<rdf:rest rdf:parseType=\"Collection\">{Environment.NewLine}{" ",6}<rdf:Description rdf:about=\"http://item2/\" />{Environment.NewLine}{" ",6}<rdf:Description rdf:about=\"http://item3/\" />{Environment.NewLine}{" ",4}</rdf:rest>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithFloatingCollectionOfBlankResources()
    {
        RDFCollection coll = new RDFCollection(RDFModelEnums.RDFItemTypes.Resource);
        coll.AddItem(new RDFResource("bnode:item1"));
        coll.AddItem(new RDFResource("bnode:item2"));
        coll.AddItem(new RDFResource("bnode:item3"));
        coll.ReificationSubject = new RDFResource("bnode:12345");
        RDFXml.Serialize(coll.ReifyCollection(), Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithFloatingCollectionOfBlankResources.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithFloatingCollectionOfBlankResources.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithFloatingCollectionOfBlankResources.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<rdf:type rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#List\" />{Environment.NewLine}{" ",4}<rdf:first rdf:nodeID=\"item1\" />{Environment.NewLine}{" ",4}<rdf:rest rdf:parseType=\"Collection\">{Environment.NewLine}{" ",6}<rdf:Description rdf:nodeID=\"item2\" />{Environment.NewLine}{" ",6}<rdf:Description rdf:nodeID=\"item3\" />{Environment.NewLine}{" ",4}</rdf:rest>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithBothFloatingAndNonFloatingCollectionsOfResources()
    {
        RDFGraph graph = new RDFGraph();
        RDFCollection coll = new RDFCollection(RDFModelEnums.RDFItemTypes.Resource);
        coll.AddItem(new RDFResource("http://item1/"));
        coll.AddItem(new RDFResource("http://item2/"));
        coll.AddItem(new RDFResource("http://item3/"));
        coll.ReificationSubject = new RDFResource("bnode:12345");
        graph.AddCollection(coll);
        RDFCollection coll2 = new RDFCollection(RDFModelEnums.RDFItemTypes.Resource);
        coll2.AddItem(new RDFResource("http://item1/"));
        coll2.AddItem(new RDFResource("http://item2/"));
        coll2.AddItem(new RDFResource("http://item3/"));
        coll2.ReificationSubject = new RDFResource("bnode:54321");
        graph.AddCollection(coll2);
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred"), coll2.ReificationSubject));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBothFloatingAndNonFloatingCollectionsOfResources.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBothFloatingAndNonFloatingCollectionsOfResources.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBothFloatingAndNonFloatingCollectionsOfResources.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<rdf:type rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#List\" />{Environment.NewLine}{" ",4}<rdf:first rdf:resource=\"http://item1/\" />{Environment.NewLine}{" ",4}<rdf:rest rdf:parseType=\"Collection\">{Environment.NewLine}{" ",6}<rdf:Description rdf:about=\"http://item2/\" />{Environment.NewLine}{" ",6}<rdf:Description rdf:about=\"http://item3/\" />{Environment.NewLine}{" ",4}</rdf:rest>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:parseType=\"Collection\">{Environment.NewLine}{" ",6}<rdf:Description rdf:about=\"http://item1/\" />{Environment.NewLine}{" ",6}<rdf:Description rdf:about=\"http://item2/\" />{Environment.NewLine}{" ",6}<rdf:Description rdf:about=\"http://item3/\" />{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithBothFloatingAndNonFloatingCollectionsOfBlankResources()
    {
        RDFGraph graph = new RDFGraph();
        RDFCollection coll = new RDFCollection(RDFModelEnums.RDFItemTypes.Resource);
        coll.AddItem(new RDFResource("bnode:item1"));
        coll.AddItem(new RDFResource("bnode:item2"));
        coll.AddItem(new RDFResource("bnode:item3"));
        coll.ReificationSubject = new RDFResource("bnode:12345");
        graph.AddCollection(coll);
        RDFCollection coll2 = new RDFCollection(RDFModelEnums.RDFItemTypes.Resource);
        coll2.AddItem(new RDFResource("bnode:item1"));
        coll2.AddItem(new RDFResource("bnode:item2"));
        coll2.AddItem(new RDFResource("bnode:item3"));
        coll2.ReificationSubject = new RDFResource("bnode:54321");
        graph.AddCollection(coll2);
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred"), coll2.ReificationSubject));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBothFloatingAndNonFloatingCollectionsOfBlankResources.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBothFloatingAndNonFloatingCollectionsOfBlankResources.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBothFloatingAndNonFloatingCollectionsOfBlankResources.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<rdf:type rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#List\" />{Environment.NewLine}{" ",4}<rdf:first rdf:nodeID=\"item1\" />{Environment.NewLine}{" ",4}<rdf:rest rdf:parseType=\"Collection\">{Environment.NewLine}{" ",6}<rdf:Description rdf:nodeID=\"item2\" />{Environment.NewLine}{" ",6}<rdf:Description rdf:nodeID=\"item3\" />{Environment.NewLine}{" ",4}</rdf:rest>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:parseType=\"Collection\">{Environment.NewLine}{" ",6}<rdf:Description rdf:nodeID=\"item1\" />{Environment.NewLine}{" ",6}<rdf:Description rdf:nodeID=\"item2\" />{Environment.NewLine}{" ",6}<rdf:Description rdf:nodeID=\"item3\" />{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithFloatingCollectionOfLiterals()
    {
        RDFCollection coll = new RDFCollection(RDFModelEnums.RDFItemTypes.Literal);
        coll.AddItem(new RDFPlainLiteral("item1","en--rtl"));
        coll.ReificationSubject = new RDFResource("bnode:12345");
        RDFXml.Serialize(coll.ReifyCollection(), Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithFloatingCollectionOfLiterals.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithFloatingCollectionOfLiterals.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithFloatingCollectionOfLiterals.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<rdf:type rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#List\" />{Environment.NewLine}{" ",4}<rdf:first xml:lang=\"EN--RTL\">item1</rdf:first>{Environment.NewLine}{" ",4}<rdf:rest rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#nil\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldSerializeGraphWithBothFloatingAndNonFloatingCollectionsOfLiterals()
    {
        RDFGraph graph = new RDFGraph();
        RDFCollection coll = new RDFCollection(RDFModelEnums.RDFItemTypes.Literal);
        coll.AddItem(new RDFPlainLiteral("item1"));
        coll.ReificationSubject = new RDFResource("bnode:12345");
        graph.AddCollection(coll);
        RDFCollection coll2 = new RDFCollection(RDFModelEnums.RDFItemTypes.Literal);
        coll2.AddItem(new RDFPlainLiteral("item1"));
        coll2.ReificationSubject = new RDFResource("bnode:54321");
        graph.AddCollection(coll2);
        graph.AddTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred"), coll2.ReificationSubject));
        RDFXml.Serialize(graph, Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBothFloatingAndNonFloatingCollectionsOfLiterals.rdf"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBothFloatingAndNonFloatingCollectionsOfLiterals.rdf")));
        string fileContent = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "RDFXmlTest_ShouldSerializeGraphWithBothFloatingAndNonFloatingCollectionsOfLiterals.rdf"));
        Assert.IsTrue(fileContent.Equals($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<rdf:type rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#List\" />{Environment.NewLine}{" ",4}<rdf:first>item1</rdf:first>{Environment.NewLine}{" ",4}<rdf:rest rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#nil\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"54321\">{Environment.NewLine}{" ",4}<rdf:type rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#List\" />{Environment.NewLine}{" ",4}<rdf:first>item1</rdf:first>{Environment.NewLine}{" ",4}<rdf:rest rdf:resource=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#nil\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:nodeID=\"54321\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>", StringComparison.Ordinal));
    }

    //DESERIALIZE

    [TestMethod]
    public void ShouldDeserializeEmptyGraph()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlBaseDefault} {XmlNsRDF} />");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.AreEqual(0, graph.TriplesCount);
    }

    [TestMethod]
    public void ShouldDeserializeEmptyNamedGraph()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlBaseExample} {XmlNsRDF} />");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(new Uri("http://example.com/")));
        Assert.AreEqual(0, graph.TriplesCount);
    }

    [TestMethod]
    public void ShouldDeserializeEmptyGraphEvenOnXmlnsAttribute()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlNsDefault} {XmlNsRDF} />");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.AreEqual(0, graph.TriplesCount);
    }

    [TestMethod]
    public void ShouldDeserializeEmptyGraphEvenOnMissingBaseAttribute()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlNsRDF} />");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.AreEqual(0, graph.TriplesCount);
    }

    [TestMethod]
    public void ShouldThrowExceptionOnDeserializingGraphWithSPOTripleBecauseInvalidRDFRootNode()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDH {XmlNsRDF} xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:resource=\"http://obj/\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDH>");
        Assert.ThrowsExactly<RDFModelException>(() => RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithSPOTriple()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:resource=\"http://obj/\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred"), new RDFResource("http://obj/"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithSPOTripleHavingDTDEntityAsObject()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<!DOCTYPE foo [ <!ENTITY ent \"http://ex.org/\"> ]>{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:resource=\"&ent;\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred"), new RDFResource("http://ex.org/"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithSPOTripleHavingRDFTypeAttribute()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:type=\"http://type/\" rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:resource=\"http://obj/\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred"), new RDFResource("http://obj/"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://subj/"), RDFVocabulary.RDF.TYPE, new RDFResource("http://type/"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithSPOTripleHavingDirectTypeDescription()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Alt rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:resource=\"http://obj/\" />{Environment.NewLine}{" ",2}</rdf:Alt>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://subj/"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDF.ALT)));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred"), new RDFResource("http://obj/"))));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnDeserializingGraphBecauseNodeElementWithoutNamespace()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<Example rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:resource=\"http://obj/\" />{Environment.NewLine}{" ",2}</Example>{Environment.NewLine}</rdf:RDF>");

        Assert.ThrowsExactly<RDFModelException>(() => RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithSPOTripleHavingLiteralAttribute()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:typex=\"lit\" rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:resource=\"http://obj/\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/pred"), new RDFResource("http://obj/"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource(RDFVocabulary.RDF.BASE_URI + "typex"), new RDFPlainLiteral("lit"))));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnDeserializingGraphBecauseAttributeWithoutNamespace()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description typex=\"lit\" rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:resource=\"http://obj/\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");

        Assert.ThrowsExactly<RDFModelException>(() => RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnDeserializingGraphBecausePropertyElementWithoutNamespace()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<pred rdf:resource=\"http://obj/\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");

        Assert.ThrowsExactly<RDFModelException>(() => RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPOTriple()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:resource=\"http://obj/\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource("bnode:12345")) && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object.Equals(new RDFResource("http://obj/"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPOAnonymousTriple()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description>{Environment.NewLine}{" ",4}<autoNS1:pred rdf:resource=\"http://obj/\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object.Equals(new RDFResource("http://obj/"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPBAnonymousNestedTriples()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description>{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<rdf:Description>{Environment.NewLine}{" ",8}<autoNS1:pred2 rdf:nodeID=\"12345\" />{Environment.NewLine}{" ",6}</rdf:Description>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object is RDFResource
        {
            IsBlank: true
        }));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource("http://pred/pred2")) && t.Object is RDFResource
        {
            IsBlank: true
        }));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPBAnonymousNestedTriplesHavingAltContainer()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description>{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<rdf:Alt>{Environment.NewLine}{" ",8}<rdf:_1 rdf:resource=\"http://item1/\" />{Environment.NewLine}{" ",6}</rdf:Alt>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object is RDFResource
        {
            IsBlank: true
        }));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(RDFVocabulary.RDF.TYPE) && t.Object.Equals(RDFVocabulary.RDF.ALT)));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_1")) && t.Object.Equals(new RDFResource("http://item1/"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPBAnonymousNestedTriplesHavingAltContainerOfBlankResources()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description>{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<rdf:Alt>{Environment.NewLine}{" ",8}<rdf:_1 rdf:nodeID=\"12345\" />{Environment.NewLine}{" ",6}</rdf:Alt>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object is RDFResource
        {
            IsBlank: true
        }));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(RDFVocabulary.RDF.TYPE) && t.Object.Equals(RDFVocabulary.RDF.ALT)));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_1")) && t.Object.Equals(new RDFResource("bnode:12345"))));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnDeserializingGraphBecauseUnprefixedAltContainer()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description>{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<Alt>{Environment.NewLine}{" ",8}<rdf:_1 rdf:resource=\"http://item1/\" />{Environment.NewLine}{" ",6}</Alt>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");

        Assert.ThrowsExactly<RDFModelException>(() => RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPBAnonymousNestedTriplesHavingBagContainer()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description>{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<rdf:Bag>{Environment.NewLine}{" ",8}<rdf:_1 rdf:resource=\"http://item1/\" />{Environment.NewLine}{" ",6}</rdf:Bag>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object is RDFResource
        {
            IsBlank: true
        }));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(RDFVocabulary.RDF.TYPE) && t.Object.Equals(RDFVocabulary.RDF.BAG)));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_1")) && t.Object.Equals(new RDFResource("http://item1/"))));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnDeserializingGraphBecauseUnprefixedBagContainer()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description>{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<Bag>{Environment.NewLine}{" ",8}<rdf:_1 rdf:resource=\"http://item1/\" />{Environment.NewLine}{" ",6}</Bag>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");

        Assert.ThrowsExactly<RDFModelException>(() => RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPBAnonymousNestedTriplesHavingSeqContainer()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description>{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<rdf:Seq>{Environment.NewLine}{" ",8}<rdf:_1 rdf:resource=\"http://item1/\" />{Environment.NewLine}{" ",6}</rdf:Seq>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object is RDFResource
        {
            IsBlank: true
        }));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(RDFVocabulary.RDF.TYPE) && t.Object.Equals(RDFVocabulary.RDF.SEQ)));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_1")) && t.Object.Equals(new RDFResource("http://item1/"))));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnDeserializingGraphBecauseUnprefixedSeqContainer()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description>{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<Seq>{Environment.NewLine}{" ",8}<rdf:_1 rdf:resource=\"http://item1/\" />{Environment.NewLine}{" ",6}</Seq>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");

        Assert.ThrowsExactly<RDFModelException>(() => RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPBAnonymousNestedTriplesHavingAltContainerOfLiterals()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description>{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<rdf:Alt>{Environment.NewLine}{" ",8}<rdf:_1>item1</rdf:_1>{Environment.NewLine}{" ",8}<rdf:_1>item1</rdf:_1>{Environment.NewLine}{" ",8}<rdf:_2>item2</rdf:_2>{Environment.NewLine}{" ",6}</rdf:Alt>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object is RDFResource
        {
            IsBlank: true
        }));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(RDFVocabulary.RDF.TYPE) && t.Object.Equals(RDFVocabulary.RDF.ALT)));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_1")) && t.Object.Equals(new RDFPlainLiteral("item1"))));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_2")) && t.Object.Equals(new RDFPlainLiteral("item2"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPBAnonymousNestedTriplesHavingAltContainerOfLiteralsWithSubjectScopedLanguage()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description xml:lang=\"en-US\">{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<rdf:Alt>{Environment.NewLine}{" ",8}<rdf:_1>item1</rdf:_1>{Environment.NewLine}{" ",8}<rdf:_1>item1</rdf:_1>{Environment.NewLine}{" ",8}<rdf:_2>item2</rdf:_2>{Environment.NewLine}{" ",6}</rdf:Alt>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object is RDFResource
        {
            IsBlank: true
        }));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(RDFVocabulary.RDF.TYPE) && t.Object.Equals(RDFVocabulary.RDF.ALT)));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_1")) && t.Object.Equals(new RDFPlainLiteral("item1", "en-US"))));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_2")) && t.Object.Equals(new RDFPlainLiteral("item2", "en-US"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPBAnonymousNestedTriplesHavingAltContainerOfLiteralsWithPredicateScopedLanguage()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description>{Environment.NewLine}{" ",4}<autoNS1:pred xml:lang=\"en-US\">{Environment.NewLine}{" ",6}<rdf:Alt>{Environment.NewLine}{" ",8}<rdf:_1>item1</rdf:_1>{Environment.NewLine}{" ",8}<rdf:_1>item1</rdf:_1>{Environment.NewLine}{" ",8}<rdf:_2>item2</rdf:_2>{Environment.NewLine}{" ",6}</rdf:Alt>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object is RDFResource
        {
            IsBlank: true
        }));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(RDFVocabulary.RDF.TYPE) && t.Object.Equals(RDFVocabulary.RDF.ALT)));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_1")) && t.Object.Equals(new RDFPlainLiteral("item1", "en-US"))));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_2")) && t.Object.Equals(new RDFPlainLiteral("item2", "en-US"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPBAnonymousNestedTriplesHavingAltContainerOfLiteralsWithAltScopedLanguage()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description>{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<rdf:Alt xml:lang=\"en-US\">{Environment.NewLine}{" ",8}<rdf:_1>item1</rdf:_1>{Environment.NewLine}{" ",8}<rdf:_1>item1</rdf:_1>{Environment.NewLine}{" ",8}<rdf:_2>item2</rdf:_2>{Environment.NewLine}{" ",6}</rdf:Alt>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object is RDFResource
        {
            IsBlank: true
        }));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(RDFVocabulary.RDF.TYPE) && t.Object.Equals(RDFVocabulary.RDF.ALT)));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_1")) && t.Object.Equals(new RDFPlainLiteral("item1", "en-US"))));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_2")) && t.Object.Equals(new RDFPlainLiteral("item2", "en-US"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPBAnonymousNestedTriplesHavingAltContainerOfLiteralsWithItemScopedLanguage()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description>{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<rdf:Alt>{Environment.NewLine}{" ",8}<rdf:_1 xml:lang=\"en-US\">item1</rdf:_1>{Environment.NewLine}{" ",8}<rdf:_1 xml:lang=\"en-US\">item1</rdf:_1>{Environment.NewLine}{" ",8}<rdf:_2 xml:lang=\"en-US\">item2</rdf:_2>{Environment.NewLine}{" ",6}</rdf:Alt>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object is RDFResource
        {
            IsBlank: true
        }));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(RDFVocabulary.RDF.TYPE) && t.Object.Equals(RDFVocabulary.RDF.ALT)));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_1")) && t.Object.Equals(new RDFPlainLiteral("item1", "en-US"))));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_2")) && t.Object.Equals(new RDFPlainLiteral("item2", "en-US"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPBAnonymousNestedTriplesHavingAltContainerOfLiteralsWithDatatype()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description>{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<rdf:Alt>{Environment.NewLine}{" ",8}<rdf:_1 rdf:datatype=\"{RDFVocabulary.XSD.STRING}\">item1</rdf:_1>{Environment.NewLine}{" ",8}<rdf:_1 rdf:datatype=\"{RDFVocabulary.XSD.STRING}\">item1</rdf:_1>{Environment.NewLine}{" ",8}<rdf:_2 rdf:datatype=\"{RDFVocabulary.XSD.STRING}\">item2</rdf:_2>{Environment.NewLine}{" ",6}</rdf:Alt>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object is RDFResource
        {
            IsBlank: true
        }));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(RDFVocabulary.RDF.TYPE) && t.Object.Equals(RDFVocabulary.RDF.ALT)));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_1")) && t.Object.Equals(new RDFTypedLiteral("item1", RDFModelEnums.RDFDatatypes.XSD_STRING))));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_2")) && t.Object.Equals(new RDFTypedLiteral("item2", RDFModelEnums.RDFDatatypes.XSD_STRING))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPBAnonymousNestedTriplesHavingBagContainerOfLiterals()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description>{Environment.NewLine}{" ",4}<autoNS1:pred>{Environment.NewLine}{" ",6}<rdf:Bag>{Environment.NewLine}{" ",8}<rdf:_1>item1</rdf:_1>{Environment.NewLine}{" ",8}<rdf:_1>item1</rdf:_1>{Environment.NewLine}{" ",8}<rdf:_2>item2</rdf:_2>{Environment.NewLine}{" ",6}</rdf:Bag>{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object is RDFResource
        {
            IsBlank: true
        }));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(RDFVocabulary.RDF.TYPE) && t.Object.Equals(RDFVocabulary.RDF.BAG)));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_1")) && t.Object.Equals(new RDFPlainLiteral("item1"))));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_2")) && t.Object.Equals(new RDFPlainLiteral("item2"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPBTripleUsingParseTypeResourceAttribute()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:parseType=\"Resource\">{Environment.NewLine}{" ",6}<autoNS1:pred2 rdf:parseType=\"Resource\" />{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource("bnode:12345")) && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object is RDFResource
        {
            IsBlank: true
        }));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource("http://pred/pred2")) && t.Object is RDFResource
        {
            IsBlank: true
        }));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPLTriple()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<autoNS1:pred>Hello</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource("bnode:12345")) && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object.Equals(new RDFPlainLiteral("Hello"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPLTripleUsingParseTypeLiteralAttribute()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:parseType=\"Literal\"><example>XML Literal!</example></autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource("bnode:12345")) && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object.Equals(new RDFTypedLiteral("<example>XML Literal!</example>", RDFModelEnums.RDFDatatypes.RDF_XMLLITERAL))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPLTripleUsingParseTypeLiteralAttributeOnSeveralTopLevelNodes()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:parseType=\"Literal\"><b>one</b><i>two</i></autoNS1:pred>{Environment.NewLine}{" ",4}<autoNS1:pred rdf:parseType=\"Literal\">one <b>two</b> three</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.AreEqual(2, graph.TriplesCount);
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource("http://subj/")) && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object.Equals(new RDFTypedLiteral("<b>one</b><i>two</i>", RDFModelEnums.RDFDatatypes.RDF_XMLLITERAL))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource("http://subj/")) && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object.Equals(new RDFTypedLiteral("one <b>two</b> three", RDFModelEnums.RDFDatatypes.RDF_XMLLITERAL))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPLTripleUsingDatatypeAttribute()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:datatype=\"http://www.w3.org/2001/XMLSchema#string\">Hello</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource("bnode:12345")) && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object.Equals(new RDFTypedLiteral("Hello", RDFModelEnums.RDFDatatypes.XSD_STRING))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPLTripleUsingLangAttribute()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\">{Environment.NewLine}{" ",4}<autoNS1:pred xml:lang=\"en-US\">Hello</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource("bnode:12345")) && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object.Equals(new RDFPlainLiteral("Hello", "en-US"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPLTripleUsingParentLangAttribute()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\" xml:lang=\"en-US\">{Environment.NewLine}{" ",4}<autoNS1:pred>Hello</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource("bnode:12345")) && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object.Equals(new RDFPlainLiteral("Hello", "en-US"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPLTripleUsingMixedLangAttribute()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:nodeID=\"12345\" xml:lang=\"en-US\">{Environment.NewLine}{" ",4}<autoNS1:pred xml:lang=\"en-UK--ltr\">Hello</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource("bnode:12345")) && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object.Equals(new RDFPlainLiteral("Hello", "en-UK--ltr"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithTripleUsingIdAttributeAtSubjectLevel()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:ID=\"snack\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:resource=\"fruit/apple\"/>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#snack")) && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "fruit/apple"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithTripleUsingIdAttributeAtPredicateLevelSPO()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:ID=\"triple1\" rdf:resource=\"http://obj/\"/>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource("http://subj/")) && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object.Equals(new RDFResource("http://obj/"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.TYPE) && t.Object.Equals(RDFVocabulary.RDF.STATEMENT)));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.SUBJECT) && t.Object.Equals(new RDFResource("http://subj/"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.PREDICATE) && t.Object.Equals(new RDFResource("http://pred/pred"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.OBJECT) && t.Object.Equals(new RDFResource("http://obj/"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithTripleUsingIdAttributeAtPredicateLevelSPB()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:ID=\"triple1\" rdf:nodeID=\"bnode:12345\"/>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource("http://subj/")) && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object.Equals(new RDFResource("bnode:12345"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.TYPE) && t.Object.Equals(RDFVocabulary.RDF.STATEMENT)));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.SUBJECT) && t.Object.Equals(new RDFResource("http://subj/"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.PREDICATE) && t.Object.Equals(new RDFResource("http://pred/pred"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.OBJECT) && t.Object.Equals(new RDFResource("bnode:12345"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithTripleUsingIdAttributeAtPredicateLevelSPL()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:ID=\"triple1\">lit</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource("http://subj/")) && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object.Equals(new RDFPlainLiteral("lit"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.TYPE) && t.Object.Equals(RDFVocabulary.RDF.STATEMENT)));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.SUBJECT) && t.Object.Equals(new RDFResource("http://subj/"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.PREDICATE) && t.Object.Equals(new RDFResource("http://pred/pred"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.OBJECT) && t.Object.Equals(new RDFPlainLiteral("lit"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithTripleUsingIdAttributeAtPredicateLevelSPLL1()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:ID=\"triple1\" xml:lang=\"en-US--ltr\">lit</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource("http://subj/")) && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object.Equals(new RDFPlainLiteral("lit","en-US--ltr"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.TYPE) && t.Object.Equals(RDFVocabulary.RDF.STATEMENT)));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.SUBJECT) && t.Object.Equals(new RDFResource("http://subj/"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.PREDICATE) && t.Object.Equals(new RDFResource("http://pred/pred"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.OBJECT) && t.Object.Equals(new RDFPlainLiteral("lit", "en-US--ltr"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithTripleUsingIdAttributeAtPredicateLevelSPLL2()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\" xml:lang=\"en--rtl\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:ID=\"triple1\">lit</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource("http://subj/")) && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object.Equals(new RDFPlainLiteral("lit", "en--rtl"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.TYPE) && t.Object.Equals(RDFVocabulary.RDF.STATEMENT)));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.SUBJECT) && t.Object.Equals(new RDFResource("http://subj/"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.PREDICATE) && t.Object.Equals(new RDFResource("http://pred/pred"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.OBJECT) && t.Object.Equals(new RDFPlainLiteral("lit", "en--rtl"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithTripleUsingIdAttributeAtPredicateLevelSPLT()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:ID=\"triple1\" rdf:datatype=\"{RDFVocabulary.XSD.STRING}\">lit</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource("http://subj/")) && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object.Equals(new RDFTypedLiteral("lit", RDFModelEnums.RDFDatatypes.XSD_STRING))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.TYPE) && t.Object.Equals(RDFVocabulary.RDF.STATEMENT)));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.SUBJECT) && t.Object.Equals(new RDFResource("http://subj/"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.PREDICATE) && t.Object.Equals(new RDFResource("http://pred/pred"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.OBJECT) && t.Object.Equals(new RDFTypedLiteral("lit", RDFModelEnums.RDFDatatypes.XSD_STRING))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithTripleUsingIdAttributeAtPredicateLevelSPLTParseTypeLiteral()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:ID=\"triple1\" rdf:parseType=\"Literal\"><hello>lit</hello></autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource("http://subj/")) && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object.Equals(new RDFTypedLiteral("<hello>lit</hello>", RDFModelEnums.RDFDatatypes.RDF_XMLLITERAL))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.TYPE) && t.Object.Equals(RDFVocabulary.RDF.STATEMENT)));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.SUBJECT) && t.Object.Equals(new RDFResource("http://subj/"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.PREDICATE) && t.Object.Equals(new RDFResource("http://pred/pred"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.OBJECT) && t.Object.Equals(new RDFTypedLiteral("<hello>lit</hello>", RDFModelEnums.RDFDatatypes.RDF_XMLLITERAL))));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnDeserializingGraphWithTripleUsingIdAttributeAtPredicateLevelBecauseUnsupportedAboutAttribute()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:ID=\"triple1\" rdf:about=\"http://obj/\" />{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        Assert.ThrowsExactly<RDFModelException>(() => RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithTripleUsingIdAttributeBothAtSubjectAndPredicateLevel()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:ID=\"snack\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:ID=\"triple1\" rdf:resource=\"http://obj/\"/>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#snack")) && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object.Equals(new RDFResource("http://obj/"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.TYPE) && t.Object.Equals(RDFVocabulary.RDF.STATEMENT)));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.SUBJECT) && t.Object.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#snack"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.PREDICATE) && t.Object.Equals(new RDFResource("http://pred/pred"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource(RDFNamespaceRegister.DefaultNamespace + "#triple1")) && t.Predicate.Equals(RDFVocabulary.RDF.OBJECT) && t.Object.Equals(new RDFResource("http://obj/"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphResolvingRelativeReferencesAgainstXmlBase()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:owl=\"http://www.w3.org/2002/07/owl#\" xml:base=\"http://ex.org/dir/doc2\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<owl:Class rdf:about=\"doc1#A\"/>{Environment.NewLine}{" ",2}<owl:Class rdf:about=\"other/doc3#B\"/>{Environment.NewLine}{" ",2}<owl:Class rdf:about=\"../up#C\"/>{Environment.NewLine}{" ",2}<owl:Class rdf:about=\"#D\"/>{Environment.NewLine}{" ",2}<owl:Class rdf:ID=\"E\">{Environment.NewLine}{" ",4}<owl:equivalentClass rdf:resource=\"./doc1#A\"/>{Environment.NewLine}{" ",2}</owl:Class>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.AreEqual(6, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex.org/dir/doc1#A"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.CLASS)));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex.org/dir/other/doc3#B"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.CLASS)));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex.org/up#C"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.CLASS)));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex.org/dir/doc2#D"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.CLASS)));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex.org/dir/doc2#E"), RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.CLASS)));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex.org/dir/doc2#E"), RDFVocabulary.OWL.EQUIVALENT_CLASS, new RDFResource("http://ex.org/dir/doc1#A"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphResolvingRelativeReferencesAgainstXmlBaseWithFragment()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" xml:base=\"http://ex.org/dir/file#frag\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:resource=\"relpath\"/>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}{" ",2}<rdf:Description rdf:ID=\"foo\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:resource=\"#bar\"/>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.AreEqual(2, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex.org/dir/file"), new RDFResource("http://pred/pred"), new RDFResource("http://ex.org/dir/relpath"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex.org/dir/file#foo"), new RDFResource("http://pred/pred"), new RDFResource("http://ex.org/dir/file#bar"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithIdAttributeAlreadyWrittenWithHash()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" xml:base=\"http://ex.org/dir/doc\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:ID=\"#snack\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:resource=\"http://obj/\"/>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.AreEqual(1, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex.org/dir/doc#snack"), new RDFResource("http://pred/pred"), new RDFResource("http://obj/"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphApplyingXmlBaseOfNodeElement()
    {
        //An absolute xml:base on a node element replaces the document base for its rdf:ID and is not turned into a triple
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:eg=\"http://example.org/\" xml:base=\"http://example.org/dir/file\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:ID=\"frag\" eg:value=\"v\" xml:base=\"http://example.org/file2\"/>{Environment.NewLine}{" ",2}<eg:type rdf:about=\"relFile\"/>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.AreEqual(2, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/file2#frag"), new RDFResource("http://example.org/value"), new RDFPlainLiteral("v"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/dir/relFile"), RDFVocabulary.RDF.TYPE, new RDFResource("http://example.org/type"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphInheritingRelativeXmlBaseOfNodeElement()
    {
        //A relative xml:base resolves against the base of the parent and reaches the property elements and the descriptions nested in them
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:eg=\"http://example.org/\" xml:base=\"http://example.org/dir/file\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"a\" xml:base=\"sub/\">{Environment.NewLine}{" ",4}<eg:link rdf:resource=\"b\"/>{Environment.NewLine}{" ",4}<eg:nested>{Environment.NewLine}{" ",6}<rdf:Description rdf:about=\"c\" xml:base=\"deeper/\">{Environment.NewLine}{" ",8}<eg:link rdf:resource=\"../d\"/>{Environment.NewLine}{" ",6}</rdf:Description>{Environment.NewLine}{" ",4}</eg:nested>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"e\">{Environment.NewLine}{" ",4}<eg:link rdf:resource=\"f\"/>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.AreEqual(4, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/dir/sub/a"), new RDFResource("http://example.org/link"), new RDFResource("http://example.org/dir/sub/b"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/dir/sub/a"), new RDFResource("http://example.org/nested"), new RDFResource("http://example.org/dir/sub/deeper/c"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/dir/sub/deeper/c"), new RDFResource("http://example.org/link"), new RDFResource("http://example.org/dir/sub/d"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/dir/e"), new RDFResource("http://example.org/link"), new RDFResource("http://example.org/dir/f"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphApplyingXmlBaseOfPropertyElement()
    {
        //An xml:base on a property element applies to its object and to the reification of its rdf:ID, not to the subject
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:eg=\"http://example.org/\" xml:base=\"http://example.org/dir/file\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"a\">{Environment.NewLine}{" ",4}<eg:link rdf:resource=\"b\" xml:base=\"http://other.org/x/\"/>{Environment.NewLine}{" ",4}<eg:link rdf:ID=\"st\" rdf:resource=\"c\" xml:base=\"http://other.org/doc\"/>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.AreEqual(6, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/dir/a"), new RDFResource("http://example.org/link"), new RDFResource("http://other.org/x/b"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/dir/a"), new RDFResource("http://example.org/link"), new RDFResource("http://other.org/c"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://other.org/doc#st"), RDFVocabulary.RDF.TYPE, RDFVocabulary.RDF.STATEMENT)));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://other.org/doc#st"), RDFVocabulary.RDF.OBJECT, new RDFResource("http://other.org/c"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphApplyingXmlBaseOfParseTypeResourcePropertyElementOnce()
    {
        //The properties of an rdf:parseType="Resource" element resolve against its xml:base, applied once even when relative
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:eg=\"http://example.org/\" xml:base=\"http://example.org/dir/file\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"a\">{Environment.NewLine}{" ",4}<eg:part rdf:parseType=\"Resource\" xml:base=\"sub/\">{Environment.NewLine}{" ",6}<eg:link rdf:resource=\"b\"/>{Environment.NewLine}{" ",4}</eg:part>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.AreEqual(2, graph.TriplesCount);
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource("http://example.org/dir/a")) && t.Predicate.Equals(new RDFResource("http://example.org/part")) && t.Object is RDFResource { IsBlank: true }));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource("http://example.org/link")) && t.Object.Equals(new RDFResource("http://example.org/dir/sub/b"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphApplyingXmlBaseOfParseTypeCollectionPropertyElement()
    {
        //The items of an rdf:parseType="Collection" element resolve against its xml:base
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:eg=\"http://example.org/\" xml:base=\"http://example.org/dir/file\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"a\">{Environment.NewLine}{" ",4}<eg:list rdf:parseType=\"Collection\" xml:base=\"items/\">{Environment.NewLine}{" ",6}<rdf:Description rdf:about=\"i1\"/>{Environment.NewLine}{" ",4}</eg:list>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Any(t => t.Predicate.Equals(RDFVocabulary.RDF.FIRST) && t.Object.Equals(new RDFResource("http://example.org/dir/items/i1"))));
        Assert.IsFalse(graph.Any(t => t.Predicate.ToString().StartsWith(RDFVocabulary.XML.BASE_URI, StringComparison.Ordinal)));
    }

    [TestMethod]
    public void ShouldDeserializeGraphApplyingEmptyXmlBaseOfNodeElement()
    {
        //An empty xml:base keeps the base of the parent without its fragment
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:eg=\"http://example.org/\" xml:base=\"http://example.org/dir/file#frag\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"#x\" xml:base=\"\" eg:value=\"v\"/>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.AreEqual(1, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/dir/file#x"), new RDFResource("http://example.org/value"), new RDFPlainLiteral("v"))));
    }

    [TestMethod]
    [DataRow("//[x/")]
    [DataRow("a b/")]
    public void ShouldThrowExceptionOnDeserializingGraphBecauseXmlBaseOfNodeElementIsNotValid(string xmlBase)
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:eg=\"http://example.org/\" xml:base=\"http://example.org/dir/file\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"a\" xml:base=\"{xmlBase}\" eg:value=\"v\"/>{Environment.NewLine}</rdf:RDF>");

        Assert.ThrowsExactly<RDFModelException>(() => RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithLegacyUnqualifiedAttributes()
    {
        //The unqualified about, resource, parseType and type of the first RDF/XML act as their "rdf:" forms and are not turned into properties
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:eg=\"http://example.org/\" xml:base=\"http://example.org/dir/doc\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description about=\"s\" type=\"http://example.org/C\">{Environment.NewLine}{" ",4}<eg:link resource=\"o\"/>{Environment.NewLine}{" ",4}<eg:part parseType=\"Resource\">{Environment.NewLine}{" ",6}<eg:value>v</eg:value>{Environment.NewLine}{" ",4}</eg:part>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.AreEqual(4, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/dir/s"), RDFVocabulary.RDF.TYPE, new RDFResource("http://example.org/C"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/dir/s"), new RDFResource("http://example.org/link"), new RDFResource("http://example.org/dir/o"))));
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource("http://example.org/dir/s")) && t.Predicate.Equals(new RDFResource("http://example.org/part")) && t.Object is RDFResource { IsBlank: true }));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource("http://example.org/value")) && t.Object.Equals(new RDFPlainLiteral("v"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithLegacyUnqualifiedIdAttribute()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:eg=\"http://example.org/\" xml:base=\"http://example.org/dir/doc\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description ID=\"s\" eg:value=\"v\"/>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.AreEqual(1, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/dir/doc#s"), new RDFResource("http://example.org/value"), new RDFPlainLiteral("v"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphIgnoringNamespaceDeclarationsAndXmlAttributesOfNodeElement()
    {
        //Namespace declarations, xml:lang and unprefixed names starting with "xml" are no RDF/XML attributes, so they give no triples
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:eg=\"http://example.org/\" xml:base=\"http://example.org/dir/doc\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"s\" xmlns:ex=\"http://ex.org/\" xmlns=\"http://default.org/\" xml:lang=\"en\" xmlfuture=\"x\" ex:p=\"v\"/>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.AreEqual(1, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/dir/s"), new RDFResource("http://ex.org/p"), new RDFPlainLiteral("v", "en"))));
    }

    [TestMethod]
    [DataRow("nodeID=\"b1\"")]
    [DataRow("rdf:about=\"s\" foo=\"v\"")]
    public void ShouldThrowExceptionOnDeserializingGraphBecauseForbiddenUnqualifiedAttributeOfNodeElement(string attributes)
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:eg=\"http://example.org/\" xml:base=\"http://example.org/dir/doc\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description {attributes}/>{Environment.NewLine}</rdf:RDF>");

        Assert.ThrowsExactly<RDFModelException>(() => RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null));
    }

    [TestMethod]
    [DataRow("nodeID=\"b1\"")]
    [DataRow("datatype=\"http://www.w3.org/2001/XMLSchema#string\"")]
    [DataRow("foo=\"v\"")]
    public void ShouldThrowExceptionOnDeserializingGraphBecauseForbiddenUnqualifiedAttributeOfPropertyElement(string attribute)
    {
        //A forbidden attribute of a property element stops the parse instead of being silently ignored
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:eg=\"http://example.org/\" xml:base=\"http://example.org/dir/doc\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"s\">{Environment.NewLine}{" ",4}<eg:p {attribute}>v</eg:p>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");

        Assert.ThrowsExactly<RDFModelException>(() => RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null));
    }

    [TestMethod]
    public void ShouldDeserializeGraphResolvingRelativeDatatype()
    {
        //A relative rdf:datatype resolves against the base of its element, on plain property elements and on those carrying rdf:ID
        RDFDatatypeRegister.AddDatatype(new RDFDatatype(new Uri("http://example.org/dir/myType"), RDFModelEnums.RDFDatatypes.XSD_STRING, null));
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:eg=\"http://example.org/\" xml:base=\"http://example.org/dir/doc\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"s\">{Environment.NewLine}{" ",4}<eg:p rdf:datatype=\"myType\">v</eg:p>{Environment.NewLine}{" ",4}<eg:q rdf:ID=\"st\" rdf:datatype=\"../dir/myType\">w</eg:q>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);
        RDFDatatype myType = RDFDatatypeRegister.GetDatatype("http://example.org/dir/myType");

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/dir/s"), new RDFResource("http://example.org/p"), new RDFTypedLiteral("v", myType))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/dir/s"), new RDFResource("http://example.org/q"), new RDFTypedLiteral("w", myType))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithPropertyElementWhoseLocalNameStartsWithAutoNS()
    {
        //A local name starting with "autoNS" is a name like any other: the predicate is still namespace plus local name
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:eg=\"http://example.org/\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\">{Environment.NewLine}{" ",4}<eg:autoNSx rdf:resource=\"http://obj/\"/>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.AreEqual(1, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://example.org/autoNSx"), new RDFResource("http://obj/"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphTakingDescriptionAndContainerNamesOutsideRdfNamespaceAsTypedNodes()
    {
        //Only rdf:Description and rdf:Bag in the RDF namespace have their special meaning: in another namespace they are types like any other
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:eg=\"http://example.org/\" xml:base=\"http://example.org/dir/doc\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<eg:Description rdf:about=\"s\">{Environment.NewLine}{" ",4}<eg:p><eg:Bag rdf:about=\"b\"><eg:x rdf:resource=\"o\"/></eg:Bag></eg:p>{Environment.NewLine}{" ",2}</eg:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.AreEqual(4, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/dir/s"), RDFVocabulary.RDF.TYPE, new RDFResource("http://example.org/Description"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/dir/s"), new RDFResource("http://example.org/p"), new RDFResource("http://example.org/dir/b"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/dir/b"), RDFVocabulary.RDF.TYPE, new RDFResource("http://example.org/Bag"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/dir/b"), new RDFResource("http://example.org/x"), new RDFResource("http://example.org/dir/o"))));
    }

    [TestMethod]
    [DataRow("<ex:p ex:name=\"Anna\"/>", "_:b http://ex/name Anna")]
    [DataRow("<ex:p ex:name=\"Anna\"></ex:p>", "_:b http://ex/name Anna")]
    [DataRow("<ex:p xml:lang=\"it\" ex:name=\"Anna\"/>", "_:b http://ex/name Anna@IT")]
    [DataRow("<ex:p ex:name=\"\"/>", "_:b http://ex/name ")]
    [DataRow("<ex:p rdf:type=\"http://ex/Person\"/>", "_:b http://www.w3.org/1999/02/22-rdf-syntax-ns#type http://ex/Person")]
    [DataRow("<ex:p rdf:resource=\"http://ex/o\" ex:name=\"Anna\"/>", "http://ex/o http://ex/name Anna")]
    [DataRow("<ex:p rdf:resource=\"http://ex/o\" rdf:type=\"http://ex/Person\"/>", "http://ex/o http://www.w3.org/1999/02/22-rdf-syntax-ns#type http://ex/Person")]
    [DataRow("<ex:p xml:base=\"http://ex/dir/\" rdf:resource=\"o\" ex:name=\"Anna\"/>", "http://ex/dir/o http://ex/name Anna")]
    [DataRow("<ex:p rdf:nodeID=\"o\" ex:name=\"Anna\"/>", "bnode:o http://ex/name Anna")]
    public void ShouldDeserializeGraphWithPropertyAttributesDescribingTheObject(string propertyElement, string expectedTriple)
    {
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(Encoding.UTF8.GetBytes($"<rdf:RDF {XmlNsRDF} xmlns:ex=\"http://ex/\"><rdf:Description rdf:about=\"http://ex/s\">{propertyElement}</rdf:Description></rdf:RDF>")), null);

        Assert.AreEqual(2, graph.TriplesCount);
        RDFResource describedObject = (RDFResource)graph.SelectTriples(s: new RDFResource("http://ex/s"), p: new RDFResource("http://ex/p")).Single().Object;
        RDFTriple description = graph.SelectTriples(s: describedObject).Single();
        Assert.AreEqual(expectedTriple.Replace("_:b", describedObject.ToString()), description.ToString());
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithPropertyAttributesDescribingTheObjectOfReifiedTriple()
    {
        string propertyElement = "<ex:p rdf:ID=\"r\" xml:base=\"http://ex/doc\" rdf:resource=\"http://ex/o\" ex:name=\"Anna\"/>";
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(Encoding.UTF8.GetBytes($"<rdf:RDF {XmlNsRDF} xmlns:ex=\"http://ex/\"><rdf:Description rdf:about=\"http://ex/s\">{propertyElement}</rdf:Description></rdf:RDF>")), null);

        Assert.AreEqual(6, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex/s"), new RDFResource("http://ex/p"), new RDFResource("http://ex/o"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex/o"), new RDFResource("http://ex/name"), new RDFPlainLiteral("Anna"))));
        Assert.AreEqual(4, graph.SelectTriples(s: new RDFResource("http://ex/doc#r")).Count);
    }

    [TestMethod]
    [DataRow("<ex:p rdf:parseType=\"Unknown\"/>", 0)]
    [DataRow("<ex:p parseType=\"Unknown\"/>", 0)]
    [DataRow("<ex:p xmlns:r=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\" r:resource=\"http://ex/o\"/>", 0)]
    [DataRow("<ex:p rdf:resource=\"http://ex/o\"/>", 1)]
    [DataRow("<ex:p rdf:resource=\"http://ex/o\" xml:lang=\"it\"/>", 1)]
    [DataRow("<ex:p rdf:resource=\"http://ex/o\" rdf:datatype=\"http://www.w3.org/2001/XMLSchema#string\"/>", 1)]
    public void ShouldNotDescribeTheObjectWithSyntaxAttributes(string propertyElement, int expectedTriples)
    {
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(Encoding.UTF8.GetBytes($"<rdf:RDF {XmlNsRDF} xmlns:ex=\"http://ex/\"><rdf:Description rdf:about=\"http://ex/s\">{propertyElement}</rdf:Description></rdf:RDF>")), null);

        Assert.AreEqual(expectedTriples, graph.TriplesCount);
        Assert.AreEqual(expectedTriples, graph.SelectTriples(s: new RDFResource("http://ex/s")).Count);
    }

    [TestMethod]
    [DataRow("<rdf:Seq><rdf:li>Roma</rdf:li><rdf:li>Siena</rdf:li><rdf:li>Roma</rdf:li></rdf:Seq>", "_1 Roma|_2 Siena|_3 Roma")]
    [DataRow("<rdf:Bag><rdf:li>Roma</rdf:li><rdf:li>Siena</rdf:li><rdf:li>Roma</rdf:li></rdf:Bag>", "_1 Roma|_2 Siena|_3 Roma")]
    [DataRow("<rdf:Description><rdf:li>Roma</rdf:li><rdf:li>Siena</rdf:li><rdf:li>Roma</rdf:li></rdf:Description>", "_1 Roma|_2 Siena|_3 Roma")]
    [DataRow("<ex:Trip><ex:stops><rdf:Seq><rdf:li>Roma</rdf:li><rdf:li>Siena</rdf:li><rdf:li>Roma</rdf:li></rdf:Seq></ex:stops></ex:Trip>", "_1 Roma|_2 Siena|_3 Roma")]
    [DataRow("<ex:Trip><ex:stops><rdf:Bag><rdf:li>Roma</rdf:li><rdf:li>Siena</rdf:li><rdf:li>Roma</rdf:li></rdf:Bag></ex:stops></ex:Trip>", "_1 Roma|_2 Siena|_3 Roma")]
    [DataRow("<ex:Trip><ex:stops><rdf:Alt><rdf:li>Roma</rdf:li><rdf:li>Siena</rdf:li></rdf:Alt></ex:stops></ex:Trip>", "_1 Roma|_2 Siena")]
    [DataRow("<rdf:Seq><rdf:li>Roma</rdf:li><ex:name>Trip</ex:name><rdf:li>Siena</rdf:li></rdf:Seq>", "_1 Roma|_2 Siena")]
    [DataRow("<rdf:Seq><rdf:_3>Pisa</rdf:_3><rdf:li>Roma</rdf:li><rdf:li>Siena</rdf:li></rdf:Seq>", "_1 Roma|_2 Siena|_3 Pisa")]
    public void ShouldDeserializeGraphNumberingContainerItems(string nodeElement, string expectedItems)
    {
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(Encoding.UTF8.GetBytes($"<rdf:RDF {XmlNsRDF} xmlns:ex=\"http://ex/\">{nodeElement}</rdf:RDF>")), null);

        string itemPrefix = RDFVocabulary.RDF.BASE_URI + "_";
        string[] items = graph.Where(t => t.Predicate.ToString().StartsWith(itemPrefix, StringComparison.Ordinal))
                              .Select(t => $"{t.Predicate.ToString().Substring(RDFVocabulary.RDF.BASE_URI.Length)} {t.Object}")
                              .OrderBy(item => item, StringComparer.Ordinal)
                              .ToArray();
        Assert.AreEqual(expectedItems, string.Join("|", items));
        Assert.AreEqual(0, graph.SelectTriples(p: RDFVocabulary.RDF.LI).Count);
    }

    [TestMethod]
    public void ShouldDeserializeGraphNumberingItemsOfEachContainerFromOne()
    {
        string nodeElement = "<rdf:Seq rdf:about=\"http://ex/outer\"><rdf:li><rdf:Seq><rdf:li>Roma</rdf:li><rdf:li>Siena</rdf:li></rdf:Seq></rdf:li><rdf:li>Pisa</rdf:li></rdf:Seq>";
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(Encoding.UTF8.GetBytes($"<rdf:RDF {XmlNsRDF} xmlns:ex=\"http://ex/\">{nodeElement}</rdf:RDF>")), null);

        RDFResource firstItem = new RDFResource(RDFVocabulary.RDF.BASE_URI + "_1");
        RDFResource secondItem = new RDFResource(RDFVocabulary.RDF.BASE_URI + "_2");
        Assert.AreEqual(6, graph.TriplesCount);
        RDFResource innerContainer = (RDFResource)graph.SelectTriples(s: new RDFResource("http://ex/outer"), p: firstItem).Single().Object;
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex/outer"), secondItem, new RDFPlainLiteral("Pisa"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(innerContainer, firstItem, new RDFPlainLiteral("Roma"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(innerContainer, secondItem, new RDFPlainLiteral("Siena"))));
    }

    [TestMethod]
    [DataRow("rdf:about=\"http://ex/stops\"", "http://ex/stops")]
    [DataRow("rdf:nodeID=\"stops\"", "bnode:stops")]
    [DataRow("xml:base=\"http://ex/doc\" rdf:ID=\"stops\"", "http://ex/doc#stops")]
    public void ShouldDeserializeGraphKeepingTheNameOfNestedContainer(string containerName, string expectedContainer)
    {
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(Encoding.UTF8.GetBytes($"<rdf:RDF {XmlNsRDF} xmlns:ex=\"http://ex/\"><rdf:Description rdf:about=\"http://ex/trip\"><ex:stops><rdf:Seq {containerName}><rdf:li>Roma</rdf:li></rdf:Seq></ex:stops></rdf:Description></rdf:RDF>")), null);

        RDFResource container = new RDFResource(expectedContainer);
        Assert.AreEqual(3, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex/trip"), new RDFResource("http://ex/stops"), container)));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(container, RDFVocabulary.RDF.TYPE, RDFVocabulary.RDF.SEQ)));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(container, new RDFResource(RDFVocabulary.RDF.BASE_URI + "_1"), new RDFPlainLiteral("Roma"))));
    }

    [TestMethod]
    [DataRow("<rdf:li><ex:City rdf:about=\"http://ex/roma\" ex:name=\"Roma\"/></rdf:li>", 5)]
    [DataRow("<rdf:li ex:name=\"Roma\"/>", 4)]
    [DataRow("<rdf:li rdf:parseType=\"Resource\"><ex:name>Roma</ex:name></rdf:li>", 4)]
    [DataRow("<rdf:li><rdf:Seq><ex:name>Roma</ex:name></rdf:Seq></rdf:li>", 5)]
    public void ShouldDeserializeGraphWithNestedContainerDescribingItsItems(string item, int expectedTriples)
    {
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(Encoding.UTF8.GetBytes($"<rdf:RDF {XmlNsRDF} xmlns:ex=\"http://ex/\"><rdf:Description rdf:about=\"http://ex/trip\"><ex:stops><rdf:Bag>{item}</rdf:Bag></ex:stops></rdf:Description></rdf:RDF>")), null);

        Assert.AreEqual(expectedTriples, graph.TriplesCount);
        RDFResource describedItem = (RDFResource)graph.SelectTriples(p: new RDFResource(RDFVocabulary.RDF.BASE_URI + "_1")).Single().Object;
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(describedItem, new RDFResource("http://ex/name"), new RDFPlainLiteral("Roma"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithNestedContainerHavingCollectionItem()
    {
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(Encoding.UTF8.GetBytes($"<rdf:RDF {XmlNsRDF} xmlns:ex=\"http://ex/\"><rdf:Description rdf:about=\"http://ex/trip\"><ex:stops><rdf:Bag><rdf:li rdf:parseType=\"Collection\"><rdf:Description rdf:about=\"http://ex/roma\"/></rdf:li></rdf:Bag></ex:stops></rdf:Description></rdf:RDF>")), null);

        RDFResource collection = (RDFResource)graph.SelectTriples(p: new RDFResource(RDFVocabulary.RDF.BASE_URI + "_1")).Single().Object;
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(collection, RDFVocabulary.RDF.FIRST, new RDFResource("http://ex/roma"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(collection, RDFVocabulary.RDF.REST, RDFVocabulary.RDF.NIL)));
    }

    [TestMethod]
    [DataRow("<rdf:li>Roma</rdf:li>", "Roma")]
    [DataRow("<rdf:li/>", "")]
    [DataRow("<rdf:li rdf:ID=\"firstStop\"/>", "")]
    [DataRow("<rdf:li><![CDATA[Roma]]></rdf:li>", "Roma")]
    [DataRow("<rdf:li>Ro<!-- note -->ma</rdf:li>", "Roma")]
    public void ShouldDeserializeGraphWithNestedContainerHavingTextItem(string item, string expectedText)
    {
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(Encoding.UTF8.GetBytes($"<rdf:RDF {XmlNsRDF} xmlns:ex=\"http://ex/\"><rdf:Description rdf:about=\"http://ex/trip\"><ex:stops><rdf:Bag>{item}</rdf:Bag></ex:stops></rdf:Description></rdf:RDF>")), null);

        Assert.AreEqual(3, graph.TriplesCount);
        Assert.AreEqual(new RDFPlainLiteral(expectedText), graph.SelectTriples(p: new RDFResource(RDFVocabulary.RDF.BASE_URI + "_1")).Single().Object);
    }

    [TestMethod]
    [DataRow("ex:trip ex:stops [ a rdf:Seq ; rdf:_1 \"Roma\" ] .")]
    [DataRow("ex:trip ex:stops ex:list . ex:list a rdf:Seq ; rdf:_1 \"Roma\" .")]
    [DataRow("ex:trip ex:stops _:list . ex:tour ex:stops _:list . _:list a rdf:Seq ; rdf:_1 \"Roma\" .")]
    [DataRow("ex:trip ex:stops [ a rdf:Seq ; rdf:_1 [ a rdf:Bag ; rdf:_1 \"Roma\" ] ] .")]
    [DataRow("ex:list a rdf:Seq ; rdf:_1 ex:inner . ex:inner a rdf:Bag ; rdf:_1 \"Roma\" .")]
    [DataRow("_:list a rdf:Seq ; rdf:_1 _:list .")]
    [DataRow("ex:trip ex:stops ( [ a rdf:Seq ; rdf:_1 \"Roma\" ] ex:siena ) .")]
    public void ShouldSerializeAndDeserializeGraphWithContainers(string statements)
    {
        RDFGraph graph = RDFTurtle.Deserialize(new MemoryStream(Encoding.UTF8.GetBytes($"@prefix rdf: <{RDFVocabulary.RDF.BASE_URI}> . @prefix ex: <http://ex/> . {statements}")), null);
        MemoryStream stream = new MemoryStream();
        RDFXml.Serialize(graph, stream);
        RDFGraph writtenGraph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.AreEqual(DescribeTriples(graph), DescribeTriples(writtenGraph));

        //Blank nodes get new labels when they are read back, so they are compared by their position only
        static string DescribeTriples(RDFGraph graph)
            => string.Join("|", graph.Select(t => Regex.Replace($"{t.Subject} {t.Predicate} {t.Object}", "bnode:\\S+", "_:b")).OrderBy(t => t, StringComparer.Ordinal));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnDeserializingGraphBecauseRootElementWithoutNamespace()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\" xmlns:eg=\"http://example.org/\">{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://example.org/s\" eg:value=\"v\"/>{Environment.NewLine}</RDF>");

        Assert.ThrowsExactly<RDFModelException>(() => RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null));
    }

    [TestMethod]
    public void ShouldDeserializeGraphResolvingContainerItemsAgainstTheirBase()
    {
        //Container items resolve rdf:resource and rdf:datatype against the base in scope on them: their own xml:base,
        //otherwise the one of the container, otherwise the one of the property element
        RDFDatatypeRegister.AddDatatype(new RDFDatatype(new Uri("http://example.org/dir/sub/bag/myItemType"), RDFModelEnums.RDFDatatypes.XSD_STRING, null));
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:eg=\"http://example.org/\" xml:base=\"http://example.org/dir/doc\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"s\">{Environment.NewLine}{" ",4}<eg:items xml:base=\"sub/\"><rdf:Bag xml:base=\"bag/\"><rdf:li rdf:resource=\"i1\"/><rdf:li xml:base=\"http://other.org/x/\" rdf:resource=\"i2\"/><rdf:li rdf:nodeID=\"n1\"/><rdf:li rdf:datatype=\"myItemType\">v</rdf:li><eg:member rdf:resource=\"i3\"/></rdf:Bag></eg:items>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);
        RDFDatatype myItemType = RDFDatatypeRegister.GetDatatype("http://example.org/dir/sub/bag/myItemType");

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Any(t => t.Subject.Equals(new RDFResource("http://example.org/dir/s")) && t.Predicate.Equals(new RDFResource("http://example.org/items")) && t.Object is RDFResource { IsBlank: true }));
        Assert.IsTrue(graph.Any(t => t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_1")) && t.Object.Equals(new RDFResource("http://example.org/dir/sub/bag/i1"))));
        Assert.IsTrue(graph.Any(t => t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_2")) && t.Object.Equals(new RDFResource("http://other.org/x/i2"))));
        Assert.IsTrue(graph.Any(t => t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_3")) && t.Object.Equals(new RDFResource("bnode:n1"))));
        Assert.IsTrue(graph.Any(t => t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_4")) && t.Object.Equals(new RDFTypedLiteral("v", myItemType))));
        Assert.IsTrue(graph.Any(t => t.Predicate.Equals(new RDFResource("http://example.org/member")) && t.Object.Equals(new RDFResource("http://example.org/dir/sub/bag/i3"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphKeepingFirstOfAlternativesEqualOnceResolved()
    {
        //Two alternatives written differently but resolving to the same IRI are the same alternative
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:eg=\"http://example.org/\" xml:base=\"http://example.org/dir/doc\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"s\">{Environment.NewLine}{" ",4}<eg:choice><rdf:Alt><rdf:li rdf:resource=\"a\"/><rdf:li rdf:resource=\"http://example.org/dir/a\"/></rdf:Alt></eg:choice>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.AreEqual(1, graph.Count(t => t.Object.Equals(new RDFResource("http://example.org/dir/a"))));
    }

    [TestMethod]
    [DataRow("<li rdf:resource=\"x\"/>")]
    [DataRow("<rdf:li nodeID=\"x\"/>")]
    public void ShouldThrowExceptionOnDeserializingGraphBecauseContainerItemIsNotValid(string item)
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:eg=\"http://example.org/\" xml:base=\"http://example.org/dir/doc\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"s\">{Environment.NewLine}{" ",4}<eg:items><rdf:Bag>{item}</rdf:Bag></eg:items>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");

        Assert.ThrowsExactly<RDFModelException>(() => RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null));
    }

    [TestMethod]
    public void ShouldDeserializeGraphToleratingCaseOfRdfSyntaxNames()
    {
        //A wrong case in the local name of rdf:Description, of a container or of rdf:type keeps their meaning, as it always did
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:eg=\"http://example.org/\" xml:base=\"http://example.org/dir/doc\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:description rdf:about=\"s\" rdf:TYPE=\"http://example.org/C\" TYPE=\"http://example.org/D\">{Environment.NewLine}{" ",4}<eg:items><rdf:bag><rdf:li rdf:resource=\"i1\"/></rdf:bag></eg:items>{Environment.NewLine}{" ",2}</rdf:description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.AreEqual(5, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/dir/s"), RDFVocabulary.RDF.TYPE, new RDFResource("http://example.org/C"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/dir/s"), RDFVocabulary.RDF.TYPE, new RDFResource("http://example.org/D"))));
        Assert.IsTrue(graph.Any(t => t.Predicate.Equals(RDFVocabulary.RDF.TYPE) && t.Object.Equals(RDFVocabulary.RDF.BAG)));
        Assert.IsTrue(graph.Any(t => t.Predicate.Equals(new RDFResource(RDFVocabulary.RDF.BASE_URI + "_1")) && t.Object.Equals(new RDFResource("http://example.org/dir/i1"))));
    }

    [TestMethod]
    [DataRow("j.0")]
    [DataRow("a.")]
    [DataRow("_x")]
    public void ShouldDeserializeGraphWithNamespacePrefixOfXml(string prefix)
    {
        //Any prefix that XML accepts declares a namespace, including the dotted ones written by Jena and those ending with a dot
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF {XmlNsRDF} xmlns:{prefix}=\"http://ex.org/r#\">{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://ex.org/r#a\"><{prefix}:p rdf:resource=\"http://ex.org/r#b\"/></rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.AreEqual(1, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex.org/r#a"), new RDFResource("http://ex.org/r#p"), new RDFResource("http://ex.org/r#b"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithNamespaceDeclaredThroughEntity()
    {
        //A namespace declared with an entity names the namespace the entity stands for, in prefixed and default declarations alike
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<!DOCTYPE rdf:RDF [ <!ENTITY ex \"http://ex.org/r#\"> <!ENTITY ey \"http://ey.org/r#\"> ]>{Environment.NewLine}<rdf:RDF xmlns:ex=\"&ex;\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"&ex;a\"><ex:p rdf:resource=\"&ex;b\"/><q xmlns=\"&ey;\">v</q></rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.AreEqual(2, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex.org/r#a"), new RDFResource("http://ex.org/r#p"), new RDFResource("http://ex.org/r#b"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex.org/r#a"), new RDFResource("http://ey.org/r#q"), new RDFPlainLiteral("v"))));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnDeserializingGraphBecauseNestedEntitiesExceedTheLimit()
    {
        //Nested entities expanding to a billion characters ("billion laughs") are stopped by the limit on characters coming from entities,
        //also now that the reader expands them itself, in content and in namespace declarations alike
        StringBuilder dtd = new StringBuilder("<!DOCTYPE rdf:RDF [ <!ENTITY l0 \"lollollollollollollollollollol\">");
        for (int level = 1; level <= 9; level++)
            dtd.Append($"<!ENTITY l{level} \"{string.Concat(Enumerable.Repeat($"&l{level - 1};", 10))}\">");
        dtd.Append(" ]>");
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}{dtd}{Environment.NewLine}<rdf:RDF xmlns:ex=\"http://ex.org/&l9;\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://ex.org/a\"><ex:p>&l9;</ex:p></rdf:Description>{Environment.NewLine}</rdf:RDF>");

        RDFModelException exception = Assert.ThrowsExactly<RDFModelException>(() => RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null));
        Assert.Contains("MaxCharactersFromEntities", exception.Message);
    }

    [TestMethod]
    [DataRow("<![CDATA[Roma]]>", "Roma")]
    [DataRow("<![CDATA[<b>Roma</b> & Siena]]>", "<b>Roma</b> & Siena")]
    [DataRow("Ro<![CDATA[ma]]>", "Roma")]
    [DataRow("<![CDATA[Ro]]><![CDATA[ma]]>", "Roma")]
    [DataRow("Ro<!-- note -->ma", "Roma")]
    [DataRow("<!-- note -->Roma", "Roma")]
    [DataRow("Ro<?note here?>ma", "Roma")]
    [DataRow("<!-- note -->", "")]
    public void ShouldDeserializeGraphWithTextSplitInMorePieces(string content, string expectedText)
    {
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(Encoding.UTF8.GetBytes($"<rdf:RDF {XmlNsRDF} xmlns:ex=\"http://ex/\" xml:base=\"http://ex/doc\"><rdf:Description rdf:about=\"http://ex/roma\"><ex:name xml:lang=\"it\">{content}</ex:name><ex:label rdf:ID=\"stmt\">{content}</ex:label></rdf:Description></rdf:RDF>")), null);

        //1 triple for the name, then 1 triple for the label with the 4 ones of its reification
        Assert.AreEqual(6, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex/roma"), new RDFResource("http://ex/name"), new RDFPlainLiteral(expectedText, "it"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex/roma"), new RDFResource("http://ex/label"), new RDFPlainLiteral(expectedText))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex/doc#stmt"), RDFVocabulary.RDF.OBJECT, new RDFPlainLiteral(expectedText))));
    }

    [TestMethod]
    [DataRow("<ex:city><!-- note --><rdf:Description rdf:about=\"http://ex/roma\"/></ex:city>")]
    [DataRow("<ex:city rdf:ID=\"stmt\"><!-- note --><rdf:Description rdf:about=\"http://ex/roma\"/></ex:city>")]
    [DataRow("<ex:city rdf:parseType=\"Resource\"><!-- note --></ex:city>")]
    [DataRow("<ex:city rdf:ID=\"stmt\" rdf:parseType=\"Resource\"><!-- note --></ex:city>")]
    public void ShouldDeserializeGraphWithCommentNextToResource(string property)
    {
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(Encoding.UTF8.GetBytes($"<rdf:RDF {XmlNsRDF} xmlns:ex=\"http://ex/\" xml:base=\"http://ex/doc\"><rdf:Description rdf:about=\"http://ex/trip\">{property}</rdf:Description></rdf:RDF>")), null);

        Assert.IsInstanceOfType<RDFResource>(graph.SelectTriples(p: new RDFResource("http://ex/city")).Single().Object);
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithEmptyPropertyElementAsEmptyLiteral()
    {
        //An empty property element, also with xml:lang or with an entity expanding to nothing, stands for the empty literal
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<!DOCTYPE rdf:RDF [ <!ENTITY none \"\"> ]>{Environment.NewLine}<rdf:RDF xmlns:eg=\"http://example.org/\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://example.org/s\"><eg:p/><eg:q xml:lang=\"en\"></eg:q><eg:r>&none;</eg:r></rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.AreEqual(3, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/s"), new RDFResource("http://example.org/p"), RDFPlainLiteral.Empty)));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/s"), new RDFResource("http://example.org/q"), new RDFPlainLiteral(string.Empty, "en"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://example.org/s"), new RDFResource("http://example.org/r"), RDFPlainLiteral.Empty)));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithoutEmptyLiteralForEmptyPropertyElementHavingPropertyAttributes()
    {
        //Property attributes on an empty property element describe a blank node, which the parser does not build: no empty literal appears
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:eg=\"http://example.org/\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://example.org/s\"><eg:p eg:q=\"v\"/></rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsFalse(graph.Any(t => t.Object.Equals(RDFPlainLiteral.Empty)));
    }

    [TestMethod]
    public void ShouldDeserializeGraphResolvingAbsolutePathAndNetworkPathReferencesAgainstXmlBase()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" xml:base=\"http://ex.org/dir/\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"/x\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:resource=\"//other.org/y\"/>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.AreEqual(1, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex.org/x"), new RDFResource("http://pred/pred"), new RDFResource("http://other.org/y"))));
    }

    [TestMethod]
    public void ShouldDeserializeGraphResolvingRelativeReferencesWithoutDecodingThem()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" xml:base=\"http://ex.org/a%20b/doc\" {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"c%2Fd\">{Environment.NewLine}{" ",4}<autoNS1:pred rdf:resource=\"città#è\"/>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.AreEqual(1, graph.TriplesCount);
        RDFTriple triple = graph.Single();
        Assert.AreEqual("http://ex.org/a%20b/c%2Fd", triple.Subject.ToString());
        Assert.AreEqual("http://ex.org/a%20b/città#è", triple.Object.ToString());
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithBPBAnonymousNestedTriplesHavingCollection()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description>{Environment.NewLine}{" ",4}<autoNS1:pred rdf:parseType=\"Collection\">{Environment.NewLine}{" ",6}<rdf:Description rdf:about=\"http://item1/\" />{Environment.NewLine}{" ",6}<rdf:Description rdf:about=\"http://item2/\" />{Environment.NewLine}{" ",4}</autoNS1:pred>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsNotNull(graph);
        Assert.IsTrue(graph.Context.Equals(RDFNamespaceRegister.DefaultNamespace.NamespaceUri));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(new RDFResource("http://pred/pred")) && t.Object is RDFResource
        {
            IsBlank: true
        }));
        Assert.AreEqual(2, graph.Count(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(RDFVocabulary.RDF.TYPE) && t.Object.Equals(RDFVocabulary.RDF.LIST)));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(RDFVocabulary.RDF.FIRST) && t.Object.Equals(new RDFResource("http://item1/"))));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(RDFVocabulary.RDF.REST) && t.Object is RDFResource
        {
            IsBlank: true
        }));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(RDFVocabulary.RDF.FIRST) && t.Object.Equals(new RDFResource("http://item2/"))));
        Assert.IsTrue(graph.Any(t => t.Subject is RDFResource { IsBlank: true } && t.Predicate.Equals(RDFVocabulary.RDF.REST) && t.Object.Equals(RDFVocabulary.RDF.NIL)));
    }

    [TestMethod]
    [DataRow("a a")]
    [DataRow("a b a")]
    [DataRow("a a b")]
    [DataRow("b a a")]
    [DataRow("a a a a")]
    public void ShouldDeserializeGraphWithCollectionRepeatingTheSameResource(string itemNames)
    {
        string[] names = itemNames.Split(' ');
        string items = string.Concat(names.Select(name => $"<rdf:Description rdf:about=\"http://example.org/{name}\"/>"));
        string xml = $"<rdf:RDF {XmlNsRDF} xmlns:ex=\"http://example.org/\"><rdf:Description rdf:about=\"http://example.org/s\"><ex:list rdf:parseType=\"Collection\">{items}</ex:list></rdf:Description></rdf:RDF>";
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(Encoding.UTF8.GetBytes(xml)), null);

        RDFResource node = (RDFResource)graph[new RDFResource("http://example.org/s"), new RDFResource("http://example.org/list"), null, null].Single().Object;
        for (int i = 0; i < names.Length; i++)
        {
            Assert.IsTrue(node.IsBlank);
            Assert.AreEqual(1, graph[node, RDFVocabulary.RDF.TYPE, RDFVocabulary.RDF.LIST, null].TriplesCount);
            Assert.AreEqual(new RDFResource($"http://example.org/{names[i]}"), graph[node, RDFVocabulary.RDF.FIRST, null, null].Single().Object);
            node = (RDFResource)graph[node, RDFVocabulary.RDF.REST, null, null].Single().Object;
        }
        Assert.AreEqual(RDFVocabulary.RDF.NIL, node);
        Assert.AreEqual(0, graph[RDFVocabulary.RDF.NIL, null, null, null].TriplesCount);
        Assert.AreEqual(1 + 3 * names.Length, graph.TriplesCount);
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithCollectionRepeatingTheSameBlankNode()
    {
        string xml = $"<rdf:RDF {XmlNsRDF} xmlns:ex=\"http://example.org/\"><rdf:Description rdf:about=\"http://example.org/s\"><ex:list rdf:parseType=\"Collection\"><rdf:Description rdf:nodeID=\"x\"/><rdf:Description rdf:nodeID=\"x\"/></ex:list></rdf:Description></rdf:RDF>";
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(Encoding.UTF8.GetBytes(xml)), null);

        RDFResource firstNode = (RDFResource)graph[new RDFResource("http://example.org/s"), new RDFResource("http://example.org/list"), null, null].Single().Object;
        RDFResource secondNode = (RDFResource)graph[firstNode, RDFVocabulary.RDF.REST, null, null].Single().Object;
        RDFResource firstItem = (RDFResource)graph[firstNode, RDFVocabulary.RDF.FIRST, null, null].Single().Object;
        RDFResource secondItem = (RDFResource)graph[secondNode, RDFVocabulary.RDF.FIRST, null, null].Single().Object;
        Assert.IsTrue(secondNode.IsBlank);
        Assert.AreNotEqual(firstNode, secondNode);
        Assert.IsTrue(firstItem.IsBlank);
        Assert.AreEqual(firstItem, secondItem);
        Assert.AreEqual(RDFVocabulary.RDF.NIL, graph[secondNode, RDFVocabulary.RDF.REST, null, null].Single().Object);
        Assert.AreEqual(0, graph[RDFVocabulary.RDF.NIL, null, null, null].TriplesCount);
        Assert.AreEqual(7, graph.TriplesCount);
    }

    [TestMethod]
    [DataRow("<ex:list rdf:parseType=\"Collection\"/>")]
    [DataRow("<ex:list rdf:parseType=\"Collection\"></ex:list>")]
    [DataRow("<ex:list rdf:parseType=\"Collection\">\n   \t</ex:list>")]
    [DataRow("<ex:list rdf:parseType=\"Collection\"><!-- no items --></ex:list>")]
    [DataRow("<ex:list rdf:parseType=\"Collection\" xml:lang=\"it\">\n  <!-- no items -->\n</ex:list>")]
    public void ShouldDeserializeGraphWithEmptyCollectionAsNil(string propertyElement)
    {
        string xml = $"<rdf:RDF {XmlNsRDF} xmlns:ex=\"http://example.org/\"><rdf:Description rdf:about=\"http://example.org/s\">{propertyElement}</rdf:Description></rdf:RDF>";
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(Encoding.UTF8.GetBytes(xml)), null);

        Assert.AreEqual(1, graph.TriplesCount);
        Assert.AreEqual(new RDFTriple(new RDFResource("http://example.org/s"), new RDFResource("http://example.org/list"), RDFVocabulary.RDF.NIL), graph.Single());
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithEmptyCollectionNextToNonEmptyOne()
    {
        string xml = $"<rdf:RDF {XmlNsRDF} xmlns:ex=\"http://example.org/\"><rdf:Description rdf:about=\"http://example.org/s\"><ex:empty rdf:parseType=\"Collection\"/><ex:full rdf:parseType=\"Collection\"><rdf:Description rdf:about=\"http://example.org/a\"><ex:inner rdf:parseType=\"Collection\"/></rdf:Description></ex:full></rdf:Description></rdf:RDF>";
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(Encoding.UTF8.GetBytes(xml)), null);

        Assert.AreEqual(RDFVocabulary.RDF.NIL, graph[new RDFResource("http://example.org/s"), new RDFResource("http://example.org/empty"), null, null].Single().Object);
        Assert.AreEqual(RDFVocabulary.RDF.NIL, graph[new RDFResource("http://example.org/a"), new RDFResource("http://example.org/inner"), null, null].Single().Object);
        RDFResource node = (RDFResource)graph[new RDFResource("http://example.org/s"), new RDFResource("http://example.org/full"), null, null].Single().Object;
        Assert.IsTrue(node.IsBlank);
        Assert.AreEqual(new RDFResource("http://example.org/a"), graph[node, RDFVocabulary.RDF.FIRST, null, null].Single().Object);
        Assert.AreEqual(RDFVocabulary.RDF.NIL, graph[node, RDFVocabulary.RDF.REST, null, null].Single().Object);
        Assert.AreEqual(0, graph[RDFVocabulary.RDF.NIL, null, null, null].TriplesCount);
        Assert.AreEqual(6, graph.TriplesCount);
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithCollectionGivingItsLanguageToTheLiteralsOfItsItems()
    {
        string xml = $"<rdf:RDF {XmlNsRDF} xmlns:ex=\"http://example.org/\"><rdf:Description rdf:about=\"http://example.org/s\"><ex:list rdf:parseType=\"Collection\" xml:lang=\"it\"><rdf:Description rdf:about=\"http://example.org/a\" ex:label=\"ciao\"/></ex:list></rdf:Description></rdf:RDF>";
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(Encoding.UTF8.GetBytes(xml)), null);

        Assert.AreEqual(new RDFPlainLiteral("ciao", "it"), graph[new RDFResource("http://example.org/a"), new RDFResource("http://example.org/label"), null, null].Single().Object);
        Assert.AreEqual(5, graph.TriplesCount);
    }

    [TestCleanup]
    public void Cleanup()
    {
        foreach (string file in Directory.EnumerateFiles(Environment.CurrentDirectory, "RDFXmlTest_Should*"))
            File.Delete(file);
    }

    [TestMethod]
    public void ShouldRoundTripPercentEncodedIriWithoutDecodingIt()
    {
        RDFResource percentEncodedResource = new RDFResource("http://ex/a%3E%20%22%7Bb");
        RDFGraph graph = new RDFGraph([new RDFTriple(percentEncodedResource, new RDFResource("http://ex/p"), percentEncodedResource)]);
        MemoryStream stream = new MemoryStream();
        graph.ToStream(RDFModelEnums.RDFFormats.RdfXml, stream);
        string written = System.Text.Encoding.UTF8.GetString(stream.ToArray());
        RDFGraph reloadedGraph = RDFGraph.FromStream(RDFModelEnums.RDFFormats.RdfXml, new MemoryStream(stream.ToArray()));

        Assert.IsTrue(written.Contains("http://ex/a%3E%20%22%7Bb", StringComparison.Ordinal));
        Assert.AreEqual(1, reloadedGraph.TriplesCount);
        RDFTriple reloadedTriple = reloadedGraph.Single();
        Assert.AreEqual("http://ex/a%3E%20%22%7Bb", reloadedTriple.Subject.ToString());
        Assert.AreEqual(percentEncodedResource.PatternMemberID, reloadedTriple.Subject.PatternMemberID);
        Assert.AreEqual("http://ex/a%3E%20%22%7Bb", reloadedTriple.Object.ToString());
        Assert.AreEqual(percentEncodedResource.PatternMemberID, reloadedTriple.Object.PatternMemberID);
    }

    [TestMethod]
    [DataRow("rdf:about=\"http://ex/a&gt;b\"")]
    [DataRow("rdf:about=\"http://ex/a&#10;b\"")]
    [DataRow("rdf:about=\"http://ex/a b\"")]
    [DataRow("rdf:about=\"http://ex/a&quot;b\"")]
    public void ShouldThrowExceptionOnDeserializingBecauseSubjectIriLeavingItsDelimiters(string aboutAttribute)
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"<?xml version=\"1.0\" encoding=\"utf-8\"?><rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\"><rdf:Description {aboutAttribute}><rdf:type rdf:resource=\"http://ex/o\"/></rdf:Description></rdf:RDF>");

        Assert.ThrowsExactly<RDFModelException>(() => RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null));
    }

    [TestMethod]
    [DataRow("rdf:resource=\"http://ex/a&gt;b\"")]
    [DataRow("rdf:resource=\"http://ex/a&#10;b\"")]
    [DataRow("rdf:resource=\"http://ex/a b\"")]
    [DataRow("rdf:resource=\"http://ex/a&quot;b\"")]
    public void ShouldThrowExceptionOnDeserializingBecauseObjectIriLeavingItsDelimiters(string resourceAttribute)
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"<?xml version=\"1.0\" encoding=\"utf-8\"?><rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\" xmlns:ex=\"http://ex/\"><rdf:Description rdf:about=\"http://ex/s\"><ex:p {resourceAttribute}/></rdf:Description></rdf:RDF>");

        Assert.ThrowsExactly<RDFModelException>(() => RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null));
    }

    [TestMethod]
    [DataRow("ends with quote\"")]
    [DataRow("</ex:p><ex:q rdf:resource=\"http://evil/\"/><ex:p>")]
    [DataRow("a\\\"b")]
    public void ShouldRoundTripLiteralsBreakingOutOfTheirDelimiters(string value)
    {
        RDFGraph graph = new RDFGraph([new RDFTriple(new RDFResource("http://ex/s"), new RDFResource("http://ex/p"), new RDFPlainLiteral(value))]);
        MemoryStream stream = new MemoryStream();
        graph.ToStream(RDFModelEnums.RDFFormats.RdfXml, stream);
        RDFGraph reloadedGraph = RDFGraph.FromStream(RDFModelEnums.RDFFormats.RdfXml, new MemoryStream(stream.ToArray()));

        Assert.AreEqual(1, reloadedGraph.TriplesCount);
        Assert.AreEqual(value, ((RDFLiteral)reloadedGraph.Single().Object).Value);
    }

    [TestMethod]
    public void ShouldResolveRelativeIriAgainstAuthorityOnlyBase()
    {
        string rdfXml = "<?xml version=\"1.0\"?><rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\" xmlns:ex=\"http://example.org/\" xml:base=\"http://example.org\"><rdf:Description rdf:about=\"relfile\"><ex:p>x</ex:p></rdf:Description></rdf:RDF>";
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(rdfXml)), null);

        Assert.AreEqual("http://example.org/relfile", graph.Single().Subject.ToString());
        Assert.AreEqual("http://example.org", graph.Context.OriginalString);
    }

    [TestMethod]
    [DataRow("AT&amp;T")]
    [DataRow("if a &lt; b &amp;&amp; c &gt; d")]
    [DataRow("&copy; &nbsp; &#169; &#x20AC;")]
    [DataRow("&amp;amp;")]
    public void ShouldRoundTripLiteralsHavingEntityLikeSequences(string value)
    {
        RDFLiteral[] literals = [new RDFPlainLiteral(value), new RDFPlainLiteral(value, "en"), new RDFTypedLiteral(value, RDFModelEnums.RDFDatatypes.XSD_STRING)];
        foreach (RDFLiteral literal in literals)
        {
            RDFGraph graph = new RDFGraph([new RDFTriple(new RDFResource("http://ex/s"), new RDFResource("http://ex/p"), literal)]);
            MemoryStream stream = new MemoryStream();
            graph.ToStream(RDFModelEnums.RDFFormats.RdfXml, stream);
            RDFGraph reloadedGraph = RDFGraph.FromStream(RDFModelEnums.RDFFormats.RdfXml, new MemoryStream(stream.ToArray()));

            Assert.AreEqual(1, reloadedGraph.TriplesCount);
            Assert.AreEqual(value, ((RDFLiteral)reloadedGraph.Single().Object).Value);
        }
    }

    [TestMethod]
    public void ShouldDeserializeGraphKeepingEntityLikeSequencesInLiterals()
    {
        MemoryStream stream = new MemoryStream();
        using (StreamWriter writer = new StreamWriter(stream))
            writer.WriteLine($"{XmlHeader}{Environment.NewLine}<rdf:RDF xmlns:autoNS1=\"http://pred/\" {XmlBaseDefault} {XmlNsRDF}>{Environment.NewLine}{" ",2}<rdf:Description rdf:about=\"http://subj/\" autoNS1:attr=\"AT&amp;amp;T\">{Environment.NewLine}{" ",4}<autoNS1:xml rdf:parseType=\"Literal\"><b>1 &lt; 2 &amp;amp; 3</b></autoNS1:xml>{Environment.NewLine}{" ",4}<autoNS1:idplain rdf:ID=\"t1\">&amp;copy;</autoNS1:idplain>{Environment.NewLine}{" ",4}<autoNS1:idtyped rdf:ID=\"t2\" rdf:datatype=\"{RDFVocabulary.XSD.STRING}\">&amp;lt;</autoNS1:idtyped>{Environment.NewLine}{" ",4}<autoNS1:idxml rdf:ID=\"t3\" rdf:parseType=\"Literal\"><b>1 &lt; 2</b></autoNS1:idxml>{Environment.NewLine}{" ",2}</rdf:Description>{Environment.NewLine}</rdf:RDF>");
        RDFGraph graph = RDFXml.Deserialize(new MemoryStream(stream.ToArray()), null);

        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/attr"), new RDFPlainLiteral("AT&amp;T"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/xml"), new RDFTypedLiteral("<b>1 &lt; 2 &amp;amp; 3</b>", RDFModelEnums.RDFDatatypes.RDF_XMLLITERAL))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/idplain"), new RDFPlainLiteral("&copy;"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/idtyped"), new RDFTypedLiteral("&lt;", RDFModelEnums.RDFDatatypes.XSD_STRING))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://subj/"), new RDFResource("http://pred/idxml"), new RDFTypedLiteral("<b>1 &lt; 2</b>", RDFModelEnums.RDFDatatypes.RDF_XMLLITERAL))));
    }

    private static RDFGraph DeserializePropertyElement(string propertyElement)
        => RDFXml.Deserialize(new MemoryStream(Encoding.UTF8.GetBytes(
            $"<rdf:RDF xmlns:rdf='{RDFVocabulary.RDF.BASE_URI}' xmlns:ex='http://ex/' xml:base='http://ex/doc'><rdf:Description rdf:about='http://ex/s'>{propertyElement}</rdf:Description></rdf:RDF>")), null);

    [TestMethod]
    [DataRow("<ex:p rdf:ID='st'/>", 5)]
    [DataRow("<ex:p rdf:ID='st'></ex:p>", 5)]
    [DataRow("<ex:p rdf:ID='st' xml:lang='en'/>", 5)]
    [DataRow("<ex:p rdf:ID='st'><rdf:Description rdf:about='http://ex/b'/></ex:p>", 5)]
    [DataRow("<ex:p rdf:ID='st'>\n  <!-- comment -->\n  <rdf:Description rdf:about='http://ex/b'/>\n</ex:p>", 5)]
    [DataRow("<ex:p rdf:ID='st'><ex:Type rdf:about='http://ex/b'/></ex:p>", 6)]
    [DataRow("<ex:p rdf:ID='st'><rdf:Description ex:q='v'/></ex:p>", 6)]
    [DataRow("<ex:p rdf:ID='st' rdf:parseType='Resource'/>", 5)]
    [DataRow("<ex:p rdf:ID='st' rdf:parseType='Resource'><ex:q>v</ex:q></ex:p>", 6)]
    [DataRow("<ex:p rdf:ID='st' ex:q='v'/>", 6)]
    [DataRow("<ex:p rdf:ID='st' ex:q='v' ex:r='w' rdf:type='http://ex/Type'/>", 8)]
    [DataRow("<ex:p rdf:ID='st' rdf:resource='http://ex/b'/>", 5)]
    [DataRow("<ex:p rdf:ID='st'>text</ex:p>", 5)]
    public void ShouldDeserializeGraphReifyingThePropertyElementWithID(string propertyElement, int expectedTriples)
    {
        RDFGraph graph = DeserializePropertyElement(propertyElement);

        //The statement describes the very triple of the property element
        RDFResource statement = new RDFResource("http://ex/doc#st");
        RDFTriple triple = graph[s: new RDFResource("http://ex/s"), p: new RDFResource("http://ex/p")].Single();
        Assert.AreEqual(expectedTriples, graph.TriplesCount);
        Assert.AreEqual(4, graph[s: statement].TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(statement, RDFVocabulary.RDF.TYPE, RDFVocabulary.RDF.STATEMENT)));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(statement, RDFVocabulary.RDF.SUBJECT, new RDFResource("http://ex/s"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(statement, RDFVocabulary.RDF.PREDICATE, new RDFResource("http://ex/p"))));
        Assert.IsTrue(graph[s: statement, p: RDFVocabulary.RDF.OBJECT].Single().Object.Equals(triple.Object));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithEmptyPropertyElementWithIDAsEmptyLiteral()
    {
        RDFTriple plainTriple = DeserializePropertyElement("<ex:p rdf:ID='st'/>")[p: new RDFResource("http://ex/p")].Single();
        RDFTriple languageTriple = DeserializePropertyElement("<ex:p rdf:ID='st' xml:lang='en'/>")[p: new RDFResource("http://ex/p")].Single();

        Assert.IsTrue(plainTriple.Object.Equals(new RDFPlainLiteral(string.Empty)));
        Assert.IsTrue(languageTriple.Object.Equals(new RDFPlainLiteral(string.Empty, "en")));
    }

    [TestMethod]
    public void ShouldDeserializeGraphWithNestedPropertyElementsWithID()
    {
        RDFGraph graph = DeserializePropertyElement("<ex:p rdf:ID='outer' xml:base='http://ex/sub/'><rdf:Description rdf:about='b'><ex:q rdf:ID='inner' ex:r='v'/></rdf:Description></ex:p>");

        Assert.AreEqual(11, graph.TriplesCount);
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex/sub/#outer"), RDFVocabulary.RDF.OBJECT, new RDFResource("http://ex/sub/b"))));
        Assert.IsTrue(graph.ContainsTriple(new RDFTriple(new RDFResource("http://ex/sub/#inner"), RDFVocabulary.RDF.SUBJECT, new RDFResource("http://ex/sub/b"))));
    }

    [TestMethod]
    [DataRow("<ex:p rdf:ID='st'><rdf:Description rdf:about='http://ex/b'/><rdf:Description rdf:about='http://ex/c'/></ex:p>")]
    [DataRow("<ex:p rdf:ID='st' rdf:about='http://ex/b'/>")]
    [DataRow("<ex:p rdf:ID='st' rdf:parseType='Unknown'/>")]
    public void ShouldThrowExceptionOnDeserializingGraphWithPropertyElementWithIDNotDescribingOneObject(string propertyElement)
        => Assert.ThrowsExactly<RDFModelException>(() => DeserializePropertyElement(propertyElement));
    #endregion
}