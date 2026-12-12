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
using System.Collections.Generic;
using RDFSharp.Model;
using RDFSharp.Query;

namespace RDFSharp.Test.Query;

[TestClass]
public class RDFIfExpressionTest
{
    #region Tests
    [TestMethod]
    public void ShouldCreateConditionalExpression()
    {
        RDFIfExpression expression = new RDFIfExpression(
            new RDFComparisonExpression(RDFQueryEnums.RDFComparisonFlavors.LessOrEqualThan,
                new RDFVariableExpression(new RDFVariable("?V1")),
                new RDFConstantExpression(new RDFTypedLiteral("45", RDFModelEnums.RDFDatatypes.XSD_BYTE))),
            new RDFVariableExpression(new RDFVariable("?V1")),
            new RDFVariableExpression(new RDFVariable("?V2")));

        Assert.IsNotNull(expression);
        Assert.IsNotNull(expression.LeftArgument);
        Assert.IsNotNull(expression.RightArgument);
        Assert.IsTrue(expression.ToString().Equals("(IF((?V1 <= 45), ?V1, ?V2))", System.StringComparison.Ordinal));
        Assert.IsTrue(expression.ToString([]).Equals("(IF((?V1 <= 45), ?V1, ?V2))", System.StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingConditionalExpressionWithExpressionBecauseNullConditionArgument()
        => Assert.ThrowsExactly<RDFQueryException>(() => _ = new RDFIfExpression(
            null,
            new RDFVariableExpression(new RDFVariable("?V1")),
            new RDFVariableExpression(new RDFVariable("?V2"))));

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingConditionalExpressionWithExpressionBecauseNullLeftArgument()
        => Assert.ThrowsExactly<RDFQueryException>(() => _ = new RDFIfExpression(
            new RDFComparisonExpression(RDFQueryEnums.RDFComparisonFlavors.LessOrEqualThan,
                new RDFVariableExpression(new RDFVariable("?V1")),
                new RDFConstantExpression(new RDFTypedLiteral("45", RDFModelEnums.RDFDatatypes.XSD_BYTE))),
            null,
            new RDFVariableExpression(new RDFVariable("?V2"))));

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingConditionalExpressionWithVariableBecauseNullLeftArgument()
        => Assert.ThrowsExactly<RDFQueryException>(() => _ = new RDFIfExpression(
            new RDFComparisonExpression(RDFQueryEnums.RDFComparisonFlavors.LessOrEqualThan,
                new RDFVariableExpression(new RDFVariable("?V1")),
                new RDFConstantExpression(new RDFTypedLiteral("45", RDFModelEnums.RDFDatatypes.XSD_BYTE))),
            new RDFVariableExpression(new RDFVariable("?V1")),
            null));

    [TestMethod]
    public void ShouldApplyExpressionAndCalculateResultLeft()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?A");
        table.AddColumn("?B");
        table.AddRow(new Dictionary<string, string>
        {
            { "?A", new RDFTypedLiteral("5.1", RDFModelEnums.RDFDatatypes.XSD_DOUBLE).ToString() },
            { "?B", new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INT).ToString() }
        });

        RDFIfExpression expression = new RDFIfExpression(
            new RDFComparisonExpression(RDFQueryEnums.RDFComparisonFlavors.LessOrEqualThan,
                new RDFVariableExpression(new RDFVariable("?A")),
                new RDFConstantExpression(new RDFTypedLiteral("45", RDFModelEnums.RDFDatatypes.XSD_BYTE))),
            new RDFConstantExpression(new RDFPlainLiteral("yes")),
            new RDFConstantExpression(new RDFPlainLiteral("no")));
        RDFPatternMember expressionResult = expression.ApplyExpression(table.Rows[0]);

        Assert.IsNotNull(expressionResult);
        Assert.IsTrue(expressionResult.Equals(new RDFPlainLiteral("yes")));
    }

    [TestMethod]
    public void ShouldApplyExpressionAndCalculateResultRight()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?A");
        table.AddColumn("?B");
        table.AddRow(new Dictionary<string, string>
        {
            { "?A", new RDFTypedLiteral("5.1", RDFModelEnums.RDFDatatypes.XSD_DOUBLE).ToString() },
            { "?B", new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INT).ToString() }
        });

        RDFIfExpression expression = new RDFIfExpression(
            new RDFComparisonExpression(RDFQueryEnums.RDFComparisonFlavors.GreaterOrEqualThan,
                new RDFVariableExpression(new RDFVariable("?A")),
                new RDFConstantExpression(new RDFTypedLiteral("45", RDFModelEnums.RDFDatatypes.XSD_BYTE))),
            new RDFConstantExpression(new RDFPlainLiteral("yes")),
            new RDFConstantExpression(new RDFPlainLiteral("no")));
        RDFPatternMember expressionResult = expression.ApplyExpression(table.Rows[0]);

        Assert.IsNotNull(expressionResult);
        Assert.IsTrue(expressionResult.Equals(new RDFPlainLiteral("no")));
    }

    [TestMethod]
    public void ShouldApplyExpressionAndCalculateResultBecauseEffectiveBooleanValueOfNumericCondition()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?A");
        table.AddColumn("?B");
        table.AddRow(new Dictionary<string, string>
        {
            { "?A", new RDFTypedLiteral("5.1", RDFModelEnums.RDFDatatypes.XSD_DOUBLE).ToString() },
            { "?B", new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INT).ToString() }
        });

        RDFIfExpression expression = new RDFIfExpression(
            new RDFAddExpression(
                new RDFVariable("?A"),
                new RDFTypedLiteral("45", RDFModelEnums.RDFDatatypes.XSD_BYTE)),
            new RDFConstantExpression(new RDFPlainLiteral("yes")),
            new RDFConstantExpression(new RDFPlainLiteral("no")));
        RDFPatternMember expressionResult = expression.ApplyExpression(table.Rows[0]);

        //SPARQL 17.2.2: the condition 50.1 is a non-zero number, so its effective boolean value picks the first branch
        Assert.IsNotNull(expressionResult);
        Assert.IsTrue(expressionResult.Equals(new RDFPlainLiteral("yes")));
    }

    [TestMethod]
    public void ShouldApplyExpressionAndNotCalculateResultBecauseConditionWithoutEffectiveBooleanValue()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?A");
        table.AddRow(new Dictionary<string, string>
        {
            { "?A", new RDFResource("http://example.org/test").ToString() }
        });

        RDFIfExpression expression = new RDFIfExpression(
            new RDFVariableExpression(new RDFVariable("?A")),
            new RDFConstantExpression(new RDFPlainLiteral("yes")),
            new RDFConstantExpression(new RDFPlainLiteral("no")));
        RDFPatternMember expressionResult = expression.ApplyExpression(table.Rows[0]);

        //SPARQL 17.2.2: an IRI has no effective boolean value, so the IF is an error
        Assert.IsNull(expressionResult);
    }

    [TestMethod]
    public void ShouldApplyExpressionAndNotCalculateResultBecauseUnboundCondition()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?A");
        table.AddColumn("?B");
        table.AddRow(new Dictionary<string, string>
        {
            { "?A", new RDFTypedLiteral("5.1", RDFModelEnums.RDFDatatypes.XSD_DOUBLE).ToString() },
            { "?B", new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INT).ToString() }
        });

        RDFIfExpression expression = new RDFIfExpression(
            new RDFComparisonExpression(RDFQueryEnums.RDFComparisonFlavors.LessOrEqualThan,
                new RDFVariableExpression(new RDFVariable("?Q")),
                new RDFConstantExpression(new RDFTypedLiteral("45", RDFModelEnums.RDFDatatypes.XSD_BYTE))),
            new RDFConstantExpression(new RDFPlainLiteral("yes")),
            new RDFConstantExpression(new RDFPlainLiteral("no")));
        RDFPatternMember expressionResult = expression.ApplyExpression(table.Rows[0]);

        Assert.IsNull(expressionResult);
    }

    [TestMethod]
    public void ShouldApplyExpressionAndNotCalculateResultBecauseUnboundLeft()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?A");
        table.AddColumn("?B");
        table.AddRow(new Dictionary<string, string>
        {
            { "?A", new RDFTypedLiteral("5.1", RDFModelEnums.RDFDatatypes.XSD_DOUBLE).ToString() },
            { "?B", new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INT).ToString() }
        });

        RDFIfExpression expression = new RDFIfExpression(
            new RDFComparisonExpression(RDFQueryEnums.RDFComparisonFlavors.LessOrEqualThan,
                new RDFVariableExpression(new RDFVariable("?A")),
                new RDFConstantExpression(new RDFTypedLiteral("45", RDFModelEnums.RDFDatatypes.XSD_BYTE))),
            new RDFVariableExpression(new RDFVariable("?Q")),
            new RDFConstantExpression(new RDFPlainLiteral("no")));
        RDFPatternMember expressionResult = expression.ApplyExpression(table.Rows[0]);

        Assert.IsNull(expressionResult);
    }

    [TestMethod]
    public void ShouldApplyExpressionAndNotCalculateResultBecauseUnboundRight()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?A");
        table.AddColumn("?B");
        table.AddRow(new Dictionary<string, string>
        {
            { "?A", new RDFTypedLiteral("5.1", RDFModelEnums.RDFDatatypes.XSD_DOUBLE).ToString() },
            { "?B", new RDFTypedLiteral("25", RDFModelEnums.RDFDatatypes.XSD_INT).ToString() }
        });

        RDFIfExpression expression = new RDFIfExpression(
            new RDFComparisonExpression(RDFQueryEnums.RDFComparisonFlavors.GreaterOrEqualThan,
                new RDFVariableExpression(new RDFVariable("?A")),
                new RDFConstantExpression(new RDFTypedLiteral("45", RDFModelEnums.RDFDatatypes.XSD_BYTE))),
            new RDFConstantExpression(new RDFPlainLiteral("no")),
            new RDFVariableExpression(new RDFVariable("?Q")));
        RDFPatternMember expressionResult = expression.ApplyExpression(table.Rows[0]);

        Assert.IsNull(expressionResult);
    }
    #endregion
}