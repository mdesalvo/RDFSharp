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
using System;

namespace RDFSharp.Test.Model;

[TestClass]
public class RDFDatatypeTest
{
    #region Tests
    [TestMethod]
    public void ShouldCreateFacetedDatatype()
    {
        RDFDatatype length6 = new RDFDatatype(new Uri("ex:length6"), RDFModelEnums.RDFDatatypes.XSD_STRING, [
            new RDFLengthFacet(6) ]);

        Assert.IsNotNull(length6);
        Assert.AreEqual(RDFModelEnums.RDFDatatypes.XSD_STRING, length6.TargetDatatype);
        Assert.IsTrue(length6.URI.Equals(new Uri("ex:length6")));
        Assert.IsTrue(length6.Facets[0] is RDFLengthFacet { Length: 6 });
        Assert.IsTrue(string.Equals(length6.ToString(), "ex:length6", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldConvertFacetedDatatypeToGraph()
    {
        RDFDatatype length6 = new RDFDatatype(new Uri("ex:length6"), RDFModelEnums.RDFDatatypes.XSD_STRING, [ new RDFLengthFacet(6) ]);
        RDFGraph length6Graph = length6.ToRDFGraph();

        Assert.IsNotNull(length6Graph);
        Assert.AreEqual(7, length6Graph.TriplesCount);
        Assert.AreEqual(1, length6Graph[s: new RDFResource("ex:length6"), p: RDFVocabulary.RDF.TYPE, o: RDFVocabulary.RDFS.DATATYPE].TriplesCount);
        Assert.AreEqual(1, length6Graph[s: new RDFResource("ex:length6"), p: RDFVocabulary.OWL.WITH_RESTRICTIONS].TriplesCount);
        Assert.AreEqual(1, length6Graph[s: new RDFResource("ex:length6"), p: RDFVocabulary.OWL.ON_DATATYPE, o: RDFVocabulary.XSD.STRING].TriplesCount);
        Assert.AreEqual(1, length6Graph[p: RDFVocabulary.RDF.TYPE, o: RDFVocabulary.RDF.LIST].TriplesCount);
        Assert.AreEqual(1, length6Graph[p: RDFVocabulary.RDF.FIRST].TriplesCount);
        Assert.AreEqual(1, length6Graph[p: RDFVocabulary.XSD.LENGTH, l: new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_NONNEGATIVEINTEGER)].TriplesCount);
        Assert.AreEqual(1, length6Graph[p: RDFVocabulary.RDF.REST].TriplesCount);
    }

    [TestMethod]
    public void ShouldValidateFacetedDatatype()
    {
        RDFDatatype length6 = new RDFDatatype(new Uri("ex:length6"), RDFModelEnums.RDFDatatypes.XSD_STRING, [
            new RDFLengthFacet(6) ]);

        Assert.AreEqual("123456", new RDFTypedLiteral("123456", length6).Value);
        Assert.ThrowsExactly<RDFModelException>(() => _ = new RDFTypedLiteral("1234567", length6));
    }

    [TestMethod]
    public void ShouldCreateAliasDatatype()
    {
        RDFDatatype exString = new RDFDatatype(new Uri("ex:string"), RDFModelEnums.RDFDatatypes.XSD_STRING, []);

        Assert.IsNotNull(exString);
        Assert.AreEqual(RDFModelEnums.RDFDatatypes.XSD_STRING, exString.TargetDatatype);
        Assert.IsTrue(exString.URI.Equals(new Uri("ex:string")));
        Assert.IsEmpty(exString.Facets);
    }

    [TestMethod]
    public void ShouldConvertAliasDatatypeToGraph()
    {
        RDFDatatype exString = new RDFDatatype(new Uri("ex:string"), RDFModelEnums.RDFDatatypes.XSD_STRING, []);
        RDFGraph exStringGraph = exString.ToRDFGraph();

        Assert.IsNotNull(exStringGraph);
        Assert.AreEqual(2, exStringGraph.TriplesCount);
        Assert.AreEqual(1, exStringGraph[s: new RDFResource("ex:string"), p: RDFVocabulary.RDF.TYPE, o: RDFVocabulary.RDFS.DATATYPE].TriplesCount);
        Assert.AreEqual(1, exStringGraph[s: new RDFResource("ex:string"), p: RDFVocabulary.OWL.EQUIVALENT_CLASS, o: RDFVocabulary.XSD.STRING].TriplesCount);
    }

    [TestMethod]
    public void ShouldValidateAliasDatatype()
    {
        RDFDatatype exString = new RDFDatatype(new Uri("ex:string"), RDFModelEnums.RDFDatatypes.XSD_STRING, []);

        Assert.AreEqual("hello", new RDFTypedLiteral("hello", exString).Value);
    }

    [TestMethod]
    [DataRow("http://ex/g>h")]
    [DataRow("http://ex/g h")]
    [DataRow("http://ex/g\"h")]
    [DataRow("http://ex/g}h")]
    public void ShouldThrowExceptionOnCreatingDatatypeBecauseIriLeavingItsDelimiters(string datatypeIri)
        => Assert.ThrowsExactly<RDFModelException>(() => new RDFDatatype(new Uri(datatypeIri), RDFModelEnums.RDFDatatypes.XSD_STRING, null));

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingDatatypeBecauseNullURI()
        => Assert.ThrowsExactly<RDFModelException>(() => _ = new RDFDatatype(null, RDFModelEnums.RDFDatatypes.XSD_STRING, null));
    #endregion
}