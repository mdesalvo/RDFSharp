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
public class RDFMinExclusiveFacetTest
{
    #region Tests
    [TestMethod]

    public void ShouldCreateMinExclusiveFacet()
    {
        RDFMinExclusiveFacet facet = new RDFMinExclusiveFacet(6.145);

        Assert.IsNotNull(facet);
        Assert.AreEqual(6.145d, facet.ExclusiveLowerBound);
        Assert.IsTrue(facet.URI.IsBlank);
    }

    [TestMethod]

    public void ShouldValidateMinExclusiveFacet()
    {
        RDFMinExclusiveFacet facet = new RDFMinExclusiveFacet(6);

        Assert.IsFalse(facet.Validate(new RDFTypedLiteral("-2.0089", RDFModelEnums.RDFDatatypes.XSD_DOUBLE)));
        Assert.IsFalse(facet.Validate(new RDFTypedLiteral("2.047", RDFModelEnums.RDFDatatypes.XSD_DOUBLE)));
        Assert.IsFalse(facet.Validate(new RDFTypedLiteral(null, RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsFalse(facet.Validate(new RDFTypedLiteral(string.Empty, RDFModelEnums.RDFDatatypes.XSD_STRING)));
        Assert.IsTrue(facet.Validate(new RDFTypedLiteral("14.5773", RDFModelEnums.RDFDatatypes.XSD_DOUBLE)));
        Assert.IsFalse(facet.Validate(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_DOUBLE)));
        Assert.IsFalse(facet.Validate(new RDFTypedLiteral("abcdefgh", RDFModelEnums.RDFDatatypes.XSD_STRING)));

        RDFMinExclusiveFacet facet0 = new RDFMinExclusiveFacet(-12.45);
        Assert.IsFalse(facet0.Validate(new RDFTypedLiteral("-16.2442", RDFModelEnums.RDFDatatypes.XSD_DOUBLE)));
        Assert.IsFalse(facet0.Validate(new RDFTypedLiteral("-12.45", RDFModelEnums.RDFDatatypes.XSD_DOUBLE)));
        Assert.IsTrue(facet0.Validate(new RDFTypedLiteral("-12", RDFModelEnums.RDFDatatypes.XSD_DOUBLE)));
    }

    [TestMethod]

    public void ShouldConvertMinExclusiveFacetToGraph()
    {
        RDFMinExclusiveFacet facet = new RDFMinExclusiveFacet(6);
        RDFGraph graph = facet.ToRDFGraph();

        Assert.IsNotNull(graph);
        Assert.AreEqual(1, graph.TriplesCount);
        Assert.IsTrue(graph.Single().Predicate.Equals(RDFVocabulary.XSD.MIN_EXCLUSIVE));
        Assert.IsTrue(graph.Single().Object.Equals(new RDFTypedLiteral("6", RDFDatatypeRegister.GetDatatype(RDFVocabulary.XSD.DOUBLE.ToString()))));
    }
    #endregion
}