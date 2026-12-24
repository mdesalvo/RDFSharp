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
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RDFSharp.Model;

namespace RDFSharp.Test.Model;

[TestClass]
public class RDFBoundFacetTest
{
    #region Tests
    private static RDFFacet BuildFacet(string facetName, RDFTypedLiteral bound)
        => facetName switch
        {
            "minInclusive" => new RDFMinInclusiveFacet(bound),
            "minExclusive" => new RDFMinExclusiveFacet(bound),
            "maxInclusive" => new RDFMaxInclusiveFacet(bound),
            _ => new RDFMaxExclusiveFacet(bound)
        };

    private static bool AcceptsValue(string value, RDFModelEnums.RDFDatatypes datatype, RDFFacet facet)
    {
        try
        {
            _ = new RDFTypedLiteral(value, new RDFDatatype(new Uri("ex:bounded"), datatype, [ facet ]));
            return true;
        }
        catch (RDFModelException) { return false; }
    }

    [TestMethod]
    //Integers and decimals beyond the precision of a double
    [DataRow("minInclusive", "9007199254740993", RDFModelEnums.RDFDatatypes.XSD_INTEGER, "9007199254740993", "9007199254740992", RDFModelEnums.RDFDatatypes.XSD_INTEGER)]
    [DataRow("minExclusive", "9007199254740992", RDFModelEnums.RDFDatatypes.XSD_INTEGER, "9007199254740993", "9007199254740992", RDFModelEnums.RDFDatatypes.XSD_INTEGER)]
    [DataRow("maxInclusive", "9007199254740992", RDFModelEnums.RDFDatatypes.XSD_LONG, "9007199254740992", "9007199254740993", RDFModelEnums.RDFDatatypes.XSD_LONG)]
    [DataRow("maxExclusive", "0.12345678901234567891", RDFModelEnums.RDFDatatypes.XSD_DECIMAL, "0.12345678901234567890", "0.12345678901234567891", RDFModelEnums.RDFDatatypes.XSD_DECIMAL)]
    //Exponents and infinities
    [DataRow("minInclusive", "10", RDFModelEnums.RDFDatatypes.XSD_DOUBLE, "1E3", "1E-3", RDFModelEnums.RDFDatatypes.XSD_DOUBLE)]
    [DataRow("minInclusive", "10", RDFModelEnums.RDFDatatypes.XSD_DOUBLE, "INF", "-INF", RDFModelEnums.RDFDatatypes.XSD_FLOAT)]
    [DataRow("maxInclusive", "10", RDFModelEnums.RDFDatatypes.XSD_DOUBLE, "-INF", "NaN", RDFModelEnums.RDFDatatypes.XSD_DOUBLE)]
    [DataRow("maxExclusive", "INF", RDFModelEnums.RDFDatatypes.XSD_DOUBLE, "5", "NaN", RDFModelEnums.RDFDatatypes.XSD_DOUBLE)]
    //Rationals with and without a denominator
    [DataRow("minInclusive", "1/2", RDFModelEnums.RDFDatatypes.OWL_RATIONAL, "5", "1/3", RDFModelEnums.RDFDatatypes.OWL_RATIONAL)]
    //Dates, times and durations
    [DataRow("minInclusive", "2020-01-01", RDFModelEnums.RDFDatatypes.XSD_DATE, "2020-01-01", "2019-12-31", RDFModelEnums.RDFDatatypes.XSD_DATE)]
    [DataRow("maxExclusive", "2020-01-01T00:00:00Z", RDFModelEnums.RDFDatatypes.XSD_DATETIME, "2020-01-01T01:00:00+02:00", "2019-12-31T23:00:00-02:00", RDFModelEnums.RDFDatatypes.XSD_DATETIME)]
    [DataRow("minExclusive", "2000", RDFModelEnums.RDFDatatypes.XSD_GYEAR, "2001", "2000", RDFModelEnums.RDFDatatypes.XSD_GYEAR)]
    [DataRow("maxInclusive", "PT1H", RDFModelEnums.RDFDatatypes.XSD_DURATION, "PT60M", "PT61M", RDFModelEnums.RDFDatatypes.XSD_DURATION)]
    //A datatype without an order leaves the reading to the datatype of the bound
    [DataRow("minInclusive", "18", RDFModelEnums.RDFDatatypes.XSD_INTEGER, "20", "9", RDFModelEnums.RDFDatatypes.RDFS_LITERAL)]
    [DataRow("maxInclusive", "18", RDFModelEnums.RDFDatatypes.XSD_INTEGER, "9", "nine", RDFModelEnums.RDFDatatypes.XSD_STRING)]
    [DataRow("maxExclusive", "18", RDFModelEnums.RDFDatatypes.XSD_INTEGER, "9", "nine", RDFModelEnums.RDFDatatypes.RDFS_LITERAL)]
    public void ShouldCompareValueWithTypedBound(string facetName, string bound, RDFModelEnums.RDFDatatypes boundDatatype,
        string acceptedValue, string refusedValue, RDFModelEnums.RDFDatatypes valueDatatype)
    {
        RDFFacet facet = BuildFacet(facetName, new RDFTypedLiteral(bound, boundDatatype));

        Assert.IsTrue(AcceptsValue(acceptedValue, valueDatatype, facet));
        Assert.IsFalse(AcceptsValue(refusedValue, valueDatatype, facet));
    }

    [TestMethod]
    public void ShouldCompareExactValuesWithBoundGivenAsDouble()
    {
        Assert.IsTrue(AcceptsValue("9007199254740993", RDFModelEnums.RDFDatatypes.XSD_INTEGER, new RDFMinExclusiveFacet(9007199254740992)));
        Assert.IsFalse(AcceptsValue("9007199254740992", RDFModelEnums.RDFDatatypes.XSD_INTEGER, new RDFMinExclusiveFacet(9007199254740992)));
        Assert.IsTrue(AcceptsValue("6.145", RDFModelEnums.RDFDatatypes.XSD_DECIMAL, new RDFMaxInclusiveFacet(6.145)));
        Assert.IsTrue(AcceptsValue("5", RDFModelEnums.RDFDatatypes.XSD_INTEGER, new RDFMaxInclusiveFacet(double.PositiveInfinity)));
        //A calendar year is not a number but its digits can still be bounded as such
        Assert.IsTrue(AcceptsValue("2020", RDFModelEnums.RDFDatatypes.XSD_GYEAR, new RDFMinInclusiveFacet(2000)));
        Assert.IsFalse(AcceptsValue("1999", RDFModelEnums.RDFDatatypes.XSD_GYEAR, new RDFMinInclusiveFacet(2000)));
    }

    [TestMethod]
    public void ShouldExposeTypedBound()
    {
        RDFTypedLiteral harvestDay = new RDFTypedLiteral("2020-10-01", RDFModelEnums.RDFDatatypes.XSD_DATE);

        Assert.IsTrue(new RDFMinInclusiveFacet(harvestDay).Bound.Equals(harvestDay));
        Assert.IsTrue(double.IsNaN(new RDFMinInclusiveFacet(harvestDay).InclusiveLowerBound));
        Assert.AreEqual(6d, new RDFMinExclusiveFacet(new RDFTypedLiteral("6", RDFModelEnums.RDFDatatypes.XSD_INTEGER)).ExclusiveLowerBound);
        Assert.AreEqual(double.PositiveInfinity, new RDFMaxInclusiveFacet(double.PositiveInfinity).InclusiveUpperBound);
        Assert.AreEqual(6.5d, new RDFMaxExclusiveFacet(6.5).ExclusiveUpperBound);
    }

    [TestMethod]
    [DataRow("minInclusive")]
    [DataRow("minExclusive")]
    [DataRow("maxInclusive")]
    [DataRow("maxExclusive")]
    public void ShouldKeepTypedBoundThroughGraph(string facetName)
    {
        RDFTypedLiteral bound = new RDFTypedLiteral("2020-10-01", RDFModelEnums.RDFDatatypes.XSD_DATE);
        RDFDatatype datatype = new RDFDatatype(new Uri("ex:harvest"), RDFModelEnums.RDFDatatypes.XSD_DATE, [ BuildFacet(facetName, bound) ]);

        List<RDFDatatype> datatypes = datatype.ToRDFGraph().ExtractDatatypeDefinitions();

        Assert.HasCount(1, datatypes);
        RDFBoundFacet facet = (RDFBoundFacet)datatypes[0].Facets.Single();
        Assert.AreEqual(BuildFacet(facetName, bound).GetType(), facet.GetType());
        Assert.IsTrue(facet.Bound.Equals(bound));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingBoundFacetBecauseNullOrUnorderedBound()
    {
        Assert.ThrowsExactly<RDFModelException>(() => _ = new RDFMinInclusiveFacet(null));
        Assert.ThrowsExactly<RDFModelException>(() => _ = new RDFMaxExclusiveFacet(RDFTypedLiteral.True));
        Assert.ThrowsExactly<RDFModelException>(() => _ = new RDFMaxInclusiveFacet(new RDFTypedLiteral("abc", RDFModelEnums.RDFDatatypes.XSD_STRING)));
    }

    [TestMethod]
    public void ShouldRefuseValuesOnlyWithModelException()
    {
        RDFFacet[] facets =
        [
            new RDFLengthFacet(2), new RDFMinLengthFacet(1), new RDFMaxLengthFacet(3), new RDFPatternFacet("^[0-9]+$"),
            new RDFMinInclusiveFacet(3), new RDFMaxExclusiveFacet(double.PositiveInfinity),
            new RDFMinInclusiveFacet(new RDFTypedLiteral("1/2", RDFModelEnums.RDFDatatypes.OWL_RATIONAL)),
            new RDFMaxInclusiveFacet(new RDFTypedLiteral("2020-01-01", RDFModelEnums.RDFDatatypes.XSD_DATE)),
            new RDFMinExclusiveFacet(new RDFTypedLiteral("PT1M", RDFModelEnums.RDFDatatypes.XSD_DURATION)),
            new RDFMinInclusiveFacet(new RDFTypedLiteral("2000", RDFModelEnums.RDFDatatypes.TIME_GENERALYEAR))
        ];
        string[] values =
        [
            "", "abc", "5", " 5 ", "-0", "+4/9", "4/0", "1E3", "INF", "NaN", "yes", "2020", "2020-01-01", "2020-13-45", "PT1H", "0FB", "AQ=", "AQ==",
            "<ex:crs> POINT(1 2)", "{}", "<a>", new string('9', 42), new string('9', 42) + "/7"
        ];

        //AcceptsValue lets every exception through except the one that a refused value is meant to raise
        int acceptedValues = 0;
        foreach (RDFModelEnums.RDFDatatypes datatype in Enum.GetValues<RDFModelEnums.RDFDatatypes>())
            foreach (RDFFacet facet in facets)
                acceptedValues += values.Count(value => AcceptsValue(value, datatype, facet));

        Assert.IsGreaterThan(0, acceptedValues);
    }

    [TestMethod]
    [DataRow("0FB7", RDFModelEnums.RDFDatatypes.XSD_HEXBINARY, 2)]
    [DataRow("", RDFModelEnums.RDFDatatypes.XSD_HEXBINARY, 0)]
    [DataRow("AQID", RDFModelEnums.RDFDatatypes.XSD_BASE64BINARY, 3)]
    [DataRow("AQ==", RDFModelEnums.RDFDatatypes.XSD_BASE64BINARY, 1)]
    [DataRow("AQI=", RDFModelEnums.RDFDatatypes.XSD_BASE64BINARY, 2)]
    [DataRow("AQID BAU=", RDFModelEnums.RDFDatatypes.XSD_BASE64BINARY, 5)]
    [DataRow("a\U0001F46Ab", RDFModelEnums.RDFDatatypes.XSD_STRING, 3)]
    public void ShouldMeasureLengthInUnitsOfDatatype(string value, RDFModelEnums.RDFDatatypes datatype, int expectedLength)
    {
        uint length = (uint)expectedLength;

        Assert.IsTrue(AcceptsValue(value, datatype, new RDFLengthFacet(length)));
        Assert.IsTrue(AcceptsValue(value, datatype, new RDFMinLengthFacet(length)));
        Assert.IsTrue(AcceptsValue(value, datatype, new RDFMaxLengthFacet(length)));
        Assert.IsFalse(AcceptsValue(value, datatype, new RDFLengthFacet(length + 1)));
        Assert.IsFalse(AcceptsValue(value, datatype, new RDFMinLengthFacet(length + 1)));
        if (length > 0)
            Assert.IsFalse(AcceptsValue(value, datatype, new RDFMaxLengthFacet(length - 1)));
    }
    #endregion
}