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

using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RDFSharp.Model;

namespace RDFSharp.Test.Model;

[TestClass]
public class RDFPatternFacetTest
{
    #region Tests
    [TestMethod]

    public void ShouldCreatePatternFacet()
    {
        RDFPatternFacet facet = new RDFPatternFacet("^ex");

        Assert.IsNotNull(facet);
        Assert.AreEqual("^ex", facet.Pattern);
        Assert.IsTrue(facet.URI.IsBlank);
    }

    [TestMethod]

    public void ShouldValidatePatternFacet()
    {
        RDFPatternFacet facet = new RDFPatternFacet("^ex");

        Assert.IsTrue(facet.Validate(new RDFTypedLiteral("example", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsFalse(facet.Validate(new RDFTypedLiteral(null, RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsFalse(facet.Validate(new RDFTypedLiteral(string.Empty, RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsFalse(facet.Validate(new RDFTypedLiteral("a", RDFModelEnums.RDFDatatypes.XSD_STRING)));

        RDFPatternFacet facet0 = new RDFPatternFacet(null);
        Assert.IsTrue(facet0.Validate(new RDFTypedLiteral("abcdef", RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(facet0.Validate(new RDFTypedLiteral(null, RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(facet0.Validate(new RDFTypedLiteral(string.Empty, RDFModelEnums.RDFDatatypes.XSD_STRING)));
    }

    [TestMethod]

    public void ShouldConvertPatternFacetToGraph()
    {
        RDFPatternFacet facet = new RDFPatternFacet("^ex");
        RDFGraph graph = facet.ToRDFGraph();

        Assert.IsNotNull(graph);
        Assert.AreEqual(1, graph.TriplesCount);
        Assert.IsTrue(graph.Single().Predicate.Equals(RDFVocabulary.XSD.PATTERN));
        Assert.IsTrue(graph.Single().Object.Equals(new RDFTypedLiteral("^ex", RDFDatatypeRegister.GetDatatype(RDFVocabulary.XSD.STRING.ToString()))));
    }

    [TestMethod]
    public void ShouldMatchPatternAgainstWrittenValue()
    {
        RDFDatatype agentCode = new RDFDatatype(new System.Uri("ex:agentCode"), RDFModelEnums.RDFDatatypes.XSD_INTEGER, [ new RDFPatternFacet("^[0-9]{3}$") ]);

        //Both write the integer 7 but only the first one has 3 digits
        Assert.AreEqual("007", new RDFTypedLiteral("007", agentCode).Value);
        Assert.ThrowsExactly<RDFModelException>(() => _ = new RDFTypedLiteral("7", agentCode));
    }
    #endregion
}