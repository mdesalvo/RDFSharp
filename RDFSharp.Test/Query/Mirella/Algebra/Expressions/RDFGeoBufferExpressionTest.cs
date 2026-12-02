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
using NetTopologySuite.Geometries;
using ProjNet.CoordinateSystems.Transformations;
using RDFSharp.Model;
using RDFSharp.Query;
using System.Collections.Generic;

namespace RDFSharp.Test.Query;

[TestClass]
public class RDFGeoBufferExpressionTest
{
    #region Tests
    [TestMethod]
    public void ShouldCreateGEOBufferExpressionWithExpression()
    {
        RDFGeoBufferExpression expression = new RDFGeoBufferExpression(
            new RDFVariableExpression(new RDFVariable("?V")), 150); //150mt buffering

        Assert.IsNotNull(expression);
        Assert.IsNotNull(expression.LeftArgument);
        Assert.IsNull(expression.RightArgument);
        Assert.IsTrue(expression.ToString().Equals($"(<{RDFVocabulary.GEOSPARQL.GEOF.BUFFER}>(?V, 150, <http://www.opengis.net/def/uom/OGC/1.0/metre>))", System.StringComparison.Ordinal));
        Assert.IsTrue(expression.ToString([RDFNamespaceRegister.GetByPrefix("geof")]).Equals("(geof:buffer(?V, 150, <http://www.opengis.net/def/uom/OGC/1.0/metre>))", System.StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldCreateGEOBufferExpressionWithVariable()
    {
        RDFGeoBufferExpression expression = new RDFGeoBufferExpression(
            new RDFVariable("?V"), 150); //150mt buffering

        Assert.IsNotNull(expression);
        Assert.IsNotNull(expression.LeftArgument);
        Assert.IsNull(expression.RightArgument);
        Assert.IsTrue(expression.ToString().Equals($"(<{RDFVocabulary.GEOSPARQL.GEOF.BUFFER}>(?V, 150, <http://www.opengis.net/def/uom/OGC/1.0/metre>))", System.StringComparison.Ordinal));
        Assert.IsTrue(expression.ToString([RDFNamespaceRegister.GetByPrefix("geof")]).Equals("(geof:buffer(?V, 150, <http://www.opengis.net/def/uom/OGC/1.0/metre>))", System.StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingGEOBufferExpressionWithEXPBecauseNullLeftArgument()
        => Assert.ThrowsExactly<RDFQueryException>(() => _ = new RDFGeoBufferExpression(null as RDFVariableExpression, 150));

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingGEOBufferExpressionWithVARBecauseNullLeftArgument()
        => Assert.ThrowsExactly<RDFQueryException>(() => _ = new RDFGeoBufferExpression(null as RDFVariable, 150));

    [TestMethod]
    public void ShouldApplyExpressionWithEXPAndCalculateResultPoint()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?MILAN");
        table.AddColumn("?ROME");
        table.AddRow(new Dictionary<string, string>
        {
            { "?MILAN", new RDFTypedLiteral("POINT (9.18854 45.464664)", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT).ToString() },
            { "?ROME", new RDFTypedLiteral("<gml:Point xmlns:gml=\"http://www.opengis.net/gml/3.2\"><gml:pos>12.496365 41.902782</gml:pos></gml:Point>", RDFModelEnums.RDFDatatypes.GEOSPARQL_GML).ToString() }
        });

        RDFGeoBufferExpression expression = new RDFGeoBufferExpression(
            new RDFVariableExpression(new RDFVariable("?MILAN")), 1000); //1000mt buffering
        RDFPatternMember expressionResult = expression.ApplyExpression(table.Rows[0]);

        Assert.IsNotNull(expressionResult);
        Assert.IsTrue(expressionResult.Equals(new RDFTypedLiteral("POLYGON ((9.20132659 45.46466328, 9.20108051 45.46290797, 9.20035255 45.46122016, 9.19917072 45.45966471, 9.19758047 45.45830138, 9.19564291 45.45718255, 9.1934325 45.4563512, 9.19103415 45.45583926, 9.18854 45.4556664, 9.18604585 45.45583926, 9.1836475 45.4563512, 9.18143709 45.45718255, 9.17949953 45.45830138, 9.17790928 45.45966471, 9.17672745 45.46122016, 9.17599949 45.46290797, 9.17575341 45.46466328, 9.17599871 45.46641865, 9.17672601 45.46810661, 9.1779074 45.46966229, 9.1794975 45.47102589, 9.18143521 45.47214499, 9.18364607 45.47297658, 9.18604507 45.47348867, 9.18854 45.47366158, 9.19103493 45.47348867, 9.19343393 45.47297658, 9.19564479 45.47214499, 9.1975825 45.47102589, 9.1991726 45.46966229, 9.20035399 45.46810661, 9.20108129 45.46641865, 9.20132659 45.46466328))", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT)));
    }

    [TestMethod]
    public void ShouldApplyExpressionAndCalculateBufferWithAreaWithinOnePercentOfCircle()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?UNUSED");
        table.AddRow(new string[1]);

        RDFGeoBufferExpression expression = new RDFGeoBufferExpression(
            new RDFConstantExpression(new RDFTypedLiteral("POINT (11.33 43.34)", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT)), 1000);
        RDFPatternMember expressionResult = expression.ApplyExpression(table.Rows[0]);

        Geometry bufferGeometryWGS84 = RDFGeoExpression.WKTReader.Read(((RDFTypedLiteral)expressionResult).Value);
        (MathTransform forward, _) = RDFGeoConverter.CreateDynamicLAEATransforms(11.33, 43.34);
        double bufferArea = RDFGeoConverter.ApplyTransform(bufferGeometryWGS84, forward).Area;

        Assert.AreEqual(System.Math.PI * 1000d * 1000d, bufferArea, System.Math.PI * 1000d * 1000d * 0.01);
    }

    [TestMethod]
    public void ShouldApplyExpressionWithVARAndCalculateResult()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?MILAN");
        table.AddColumn("?ROME");
        table.AddRow(new Dictionary<string, string>
        {
            { "?ROME", new RDFTypedLiteral("POINT (12.496365 41.902782)", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT).ToString() },
            { "?MILAN", new RDFTypedLiteral("<gml:Point xmlns:gml=\"http://www.opengis.net/gml/3.2\"><gml:pos>9.18854 45.464664</gml:pos></gml:Point>", RDFModelEnums.RDFDatatypes.GEOSPARQL_GML).ToString() }
        });

        RDFGeoBufferExpression expression = new RDFGeoBufferExpression(
            new RDFVariable("?MILAN"), 150); //150mt buffering
        RDFPatternMember expressionResult = expression.ApplyExpression(table.Rows[0]);

        Assert.IsNotNull(expressionResult);
        Assert.IsTrue(expressionResult.Equals(new RDFTypedLiteral("POLYGON ((9.19045799 45.46466398, 9.19042113 45.46440068, 9.19031197 45.4641475, 9.19013473 45.46391417, 9.1898962 45.46370965, 9.18960556 45.46354181, 9.18927397 45.46341709, 9.18891417 45.46334029, 9.18854 45.46331436, 9.18816583 45.46334029, 9.18780603 45.46341709, 9.18747444 45.46354181, 9.1871838 45.46370965, 9.18694527 45.46391417, 9.18676803 45.4641475, 9.18665887 45.46440068, 9.18662201 45.46466398, 9.18665886 45.46492728, 9.18676799 45.46518047, 9.18694523 45.4654138, 9.18718375 45.46561833, 9.1874744 45.46578617, 9.187806 45.4659109, 9.18816581 45.4659877, 9.18854 45.46601363, 9.18891419 45.4659877, 9.189274 45.4659109, 9.1896056 45.46578617, 9.18989625 45.46561833, 9.19013477 45.4654138, 9.19031201 45.46518047, 9.19042114 45.46492728, 9.19045799 45.46466398))", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT)));
    }

    [TestMethod]
    public void ShouldApplyExpressionWithEXPAndCalculateResultLineString()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?MILANROME");
        table.AddColumn("?ROMENAPLES");
        table.AddRow(new Dictionary<string, string>
        {
            { "?MILANROME", new RDFTypedLiteral("LINESTRING (9.18854 45.464664, 12.496365 41.902782)", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT).ToString() },
            { "?ROMENAPLES", new RDFTypedLiteral("<gml:LineString xmlns:gml=\"http://www.opengis.net/gml/3.2\"><gml:posList>12.496365 41.902782 14.2681244 40.8517746</gml:posList></gml:LineString>", RDFModelEnums.RDFDatatypes.GEOSPARQL_GML).ToString() }
        });

        RDFGeoBufferExpression expression = new RDFGeoBufferExpression(
            new RDFVariableExpression(new RDFVariable("?MILANROME")), 150); //150mt buffering
        RDFPatternMember expressionResult = expression.ApplyExpression(table.Rows[0]);

        Assert.IsNotNull(expressionResult);
        Assert.IsTrue(expressionResult.Equals(new RDFTypedLiteral("POLYGON ((12.4978835 41.9035144, 12.49804566 41.90327896, 12.49814323 41.90302443, 12.49817246 41.90276057, 12.49813223 41.90249754, 12.49802409 41.90224545, 12.49785219 41.90201397, 12.49762315 41.901812, 12.49734575 41.90164732, 12.49703067 41.90152623, 12.49669001 41.90145341, 12.49633686 41.90143164, 12.49598479 41.90146176, 12.49564733 41.90154262, 12.49533745 41.9016711, 12.49506705 41.90184228, 12.49484654 41.90204956, 9.18697174 45.4638875, 9.18678652 45.46411781, 9.18666869 45.46436911, 9.18662277 45.46463174, 9.18665052 45.46489561, 9.18675089 45.46515059, 9.18692001 45.46538686, 9.1871514 45.46559535, 9.18743614 45.46576805, 9.18776331 45.46589833, 9.18812033 45.46598116, 9.18849348 45.46601338, 9.18886842 45.46599374, 9.18923073 45.465923, 9.1895665 45.46580388, 9.18986282 45.46564094, 9.1901083 45.46544047, 12.4978835 41.9035144))", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT)));
    }

    [TestMethod]
    public void ShouldApplyExpressionWithEXPAndCalculateResultPolygon()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?MILANROMENAPLES");
        table.AddColumn("?ROMENAPLESMILAN");
        table.AddRow(new Dictionary<string, string>
        {
            { "?MILANROMENAPLES", new RDFTypedLiteral("POLYGON ((9.18854 45.464664, 12.496365 41.902782, 14.2681244 40.8517746, 9.18854 45.464664))", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT).ToString() },
            { "?ROMENAPLESMILAN", new RDFTypedLiteral("<gml:Polygon xmlns:gml=\"http://www.opengis.net/gml/3.2\"><gml:exterior><gml:LinearRing><gml:posList>12.496365 41.902782 14.2681244 40.8517746 9.18854 45.464664 12.496365 41.902782</gml:posList></gml:LinearRing></gml:exterior></gml:Polygon>", RDFModelEnums.RDFDatatypes.GEOSPARQL_GML).ToString() }
        });

        RDFGeoBufferExpression expression = new RDFGeoBufferExpression(
            new RDFVariableExpression(new RDFVariable("?ROMENAPLESMILAN")), 150); //150mt buffering
        RDFPatternMember expressionResult = expression.ApplyExpression(table.Rows[0]);

        Assert.IsNotNull(expressionResult);
        Assert.IsTrue(expressionResult.Equals(new RDFTypedLiteral("POLYGON ((12.49484631 41.90204951, 9.18697221 45.46388769, 9.18679159 45.46411065, 9.18667413 45.4643536, 9.18662407 45.46460776, 9.18664322 45.46486396, 9.18673089 45.46511293, 9.18688392 45.46534568, 9.18709678 45.46555381, 9.18736177 45.46572979, 9.18766933 45.46586728, 9.18800834 45.46596129, 9.18836656 45.46600844, 9.18873104 45.46600702, 9.18908863 45.46595708, 9.18942639 45.46586043, 9.18973213 45.46572056, 9.18999481 45.46554252, 14.26954168 40.85259044, 14.26972166 40.85236867, 14.26984225 40.85212481, 14.26989897 40.85186793, 14.26988972 40.85160758, 14.26981483 40.85135344, 14.26967709 40.85111496, 14.26948162 40.850901, 14.26923569 40.85071952, 14.26894845 40.85057728, 14.26863057 40.85047954, 14.26829387 40.85042996, 14.26795087 40.85043037, 14.26761432 40.85048076, 14.26729674 40.85057925, 14.26700993 40.85072218, 12.49526129 41.90171247, 12.49503454 41.90186775, 12.49484631 41.90204951))", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT)));
    }

    [TestMethod]
    public void ShouldApplyExpressionAndNotCalculateResultBecauseUnknownLeftExpression()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?MILAN");
        table.AddColumn("?ROME");
        table.AddRow(new Dictionary<string, string>
        {
            { "?MILAN", new RDFTypedLiteral("POINT (9.18854 45.464664)", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT).ToString() },
            { "?ROME", new RDFTypedLiteral("<gml:Point xmlns:gml=\"http://www.opengis.net/gml/3.2\"><gml:pos>12.496365 41.902782</gml:pos></gml:Point>", RDFModelEnums.RDFDatatypes.GEOSPARQL_GML).ToString() }
        });

        RDFGeoBufferExpression expression = new RDFGeoBufferExpression(
            new RDFVariable("?NAPLES"), 150);
        RDFPatternMember expressionResult = expression.ApplyExpression(table.Rows[0]);

        Assert.IsNull(expressionResult);
    }

    [TestMethod]
    public void ShouldApplyExpressionAndNotCalculateResultBecauseNotGeographicLeftExpression()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?MILAN");
        table.AddColumn("?ROME");
        table.AddRow(new Dictionary<string, string>
        {
            { "?MILAN", new RDFTypedLiteral("POINT (9.18854 45.464664)", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT).ToString() },
            { "?ROME", new RDFTypedLiteral("hello", RDFModelEnums.RDFDatatypes.RDFS_LITERAL).ToString() }
        });

        RDFGeoBufferExpression expression = new RDFGeoBufferExpression(
            new RDFVariableExpression(new RDFVariable("?ROME")), 150);
        RDFPatternMember expressionResult = expression.ApplyExpression(table.Rows[0]);

        Assert.IsNull(expressionResult);
    }

    [TestMethod]
    public void ShouldApplyExpressionAndNotCalculateResultBecauseUnboundLeftExpression()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?MILAN");
        table.AddColumn("?ROME");
        table.AddColumn("?NAPLES");
        table.AddRow(new Dictionary<string, string>
        {
            { "?MILAN", new RDFTypedLiteral("POINT (9.18854 45.464664)", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT).ToString() },
            { "?ROME", new RDFTypedLiteral("<gml:Point xmlns:gml=\"http://www.opengis.net/gml/3.2\"><gml:pos>12.496365 41.902782</gml:pos></gml:Point>", RDFModelEnums.RDFDatatypes.GEOSPARQL_GML).ToString() },
            { "?NAPLES", null }
        });

        RDFGeoBufferExpression expression = new RDFGeoBufferExpression(
            new RDFVariableExpression(new RDFVariable("?NAPLES")), 150);
        RDFPatternMember expressionResult = expression.ApplyExpression(table.Rows[0]);

        Assert.IsNull(expressionResult);
    }

    // dynamic (per-row) buffer meters

    [TestMethod]
    public void ShouldCreateGeoBufferExpressionWithDynamicMeters()
    {
        RDFGeoBufferExpression expression = new RDFGeoBufferExpression(
            new RDFVariableExpression(new RDFVariable("?V")), new RDFVariableExpression(new RDFVariable("?M")));

        Assert.IsNotNull(expression);
        Assert.IsNotNull(expression.BufferMetersExpression);
        Assert.IsTrue(expression.ToString().Equals($"(<{RDFVocabulary.GEOSPARQL.GEOF.BUFFER}>(?V, ?M, <http://www.opengis.net/def/uom/OGC/1.0/metre>))", System.StringComparison.Ordinal));
        Assert.IsTrue(expression.ToString([RDFNamespaceRegister.GetByPrefix("geof")]).Equals("(geof:buffer(?V, ?M, <http://www.opengis.net/def/uom/OGC/1.0/metre>))", System.StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingGeoBufferExpressionBecauseNullMetersExpression()
        => Assert.ThrowsExactly<RDFQueryException>(() => _ = new RDFGeoBufferExpression(new RDFVariable("?V"), null as RDFExpression));

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingGeoBufferExpressionWithEXPBecauseNullMetersExpression()
        => Assert.ThrowsExactly<RDFQueryException>(() => _ = new RDFGeoBufferExpression(new RDFVariableExpression(new RDFVariable("?V")), null as RDFExpression));

    [TestMethod]
    public void ShouldCreateGeoBufferExpressionWithVariableAndDynamicMeters()
    {
        RDFGeoBufferExpression expression = new RDFGeoBufferExpression(
            new RDFVariable("?V"), new RDFVariableExpression(new RDFVariable("?M")));

        Assert.IsNotNull(expression);
        Assert.IsNotNull(expression.BufferMetersExpression);
        Assert.IsTrue(expression.ToString().Equals($"(<{RDFVocabulary.GEOSPARQL.GEOF.BUFFER}>(?V, ?M, <http://www.opengis.net/def/uom/OGC/1.0/metre>))", System.StringComparison.Ordinal));
        Assert.IsTrue(expression.ToString([RDFNamespaceRegister.GetByPrefix("geof")]).Equals("(geof:buffer(?V, ?M, <http://www.opengis.net/def/uom/OGC/1.0/metre>))", System.StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldApplyExpressionWithDynamicMetersAndCalculateResultPoint()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?MILAN");
        table.AddColumn("?M");
        table.AddRow(new Dictionary<string, string>
        {
            { "?MILAN", new RDFTypedLiteral("POINT (9.18854 45.464664)", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT).ToString() },
            { "?M", new RDFTypedLiteral("1000", RDFModelEnums.RDFDatatypes.XSD_DOUBLE).ToString() }
        });

        RDFGeoBufferExpression expression = new RDFGeoBufferExpression(
            new RDFVariableExpression(new RDFVariable("?MILAN")), new RDFVariableExpression(new RDFVariable("?M")));
        RDFPatternMember expressionResult = expression.ApplyExpression(table.Rows[0]);

        Assert.IsNotNull(expressionResult);
        Assert.IsTrue(expressionResult.Equals(new RDFTypedLiteral("POLYGON ((9.20132659 45.46466328, 9.20108051 45.46290797, 9.20035255 45.46122016, 9.19917072 45.45966471, 9.19758047 45.45830138, 9.19564291 45.45718255, 9.1934325 45.4563512, 9.19103415 45.45583926, 9.18854 45.4556664, 9.18604585 45.45583926, 9.1836475 45.4563512, 9.18143709 45.45718255, 9.17949953 45.45830138, 9.17790928 45.45966471, 9.17672745 45.46122016, 9.17599949 45.46290797, 9.17575341 45.46466328, 9.17599871 45.46641865, 9.17672601 45.46810661, 9.1779074 45.46966229, 9.1794975 45.47102589, 9.18143521 45.47214499, 9.18364607 45.47297658, 9.18604507 45.47348867, 9.18854 45.47366158, 9.19103493 45.47348867, 9.19343393 45.47297658, 9.19564479 45.47214499, 9.1975825 45.47102589, 9.1991726 45.46966229, 9.20035399 45.46810661, 9.20108129 45.46641865, 9.20132659 45.46466328))", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT)));
    }

    [TestMethod]
    public void ShouldApplyExpressionWithDynamicMetersAndNotCalculateResultBecauseMetersNotNumeric()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?MILAN");
        table.AddColumn("?M");
        table.AddRow(new Dictionary<string, string>
        {
            { "?MILAN", new RDFTypedLiteral("POINT (9.18854 45.464664)", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT).ToString() },
            { "?M", new RDFPlainLiteral("notANumber").ToString() }
        });

        RDFGeoBufferExpression expression = new RDFGeoBufferExpression(
            new RDFVariableExpression(new RDFVariable("?MILAN")), new RDFVariableExpression(new RDFVariable("?M")));
        RDFPatternMember expressionResult = expression.ApplyExpression(table.Rows[0]);

        Assert.IsNull(expressionResult);
    }
    #endregion
}