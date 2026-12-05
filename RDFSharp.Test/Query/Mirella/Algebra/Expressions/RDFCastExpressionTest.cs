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

using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RDFSharp.Model;
using RDFSharp.Query;

namespace RDFSharp.Test.Query;

[TestClass]
public class RDFCastExpressionTest
{
    #region Tests
    [TestMethod]
    public void ShouldCreateCastExpressionWithExpression()
    {
        RDFCastExpression expression = new RDFCastExpression(
            new RDFAddExpression(new RDFVariable("?V1"), new RDFVariable("?V2")), RDFModelEnums.RDFDatatypes.XSD_INTEGER);

        Assert.IsNotNull(expression);
        Assert.IsNotNull(expression.LeftArgument);
        Assert.IsNull(expression.RightArgument);
        Assert.AreEqual(RDFModelEnums.RDFDatatypes.XSD_INTEGER, expression.TargetDatatype);
        Assert.AreEqual("(<http://www.w3.org/2001/XMLSchema#integer>((?V1 + ?V2)))", expression.ToString());
        Assert.AreEqual("(xsd:integer((?V1 + ?V2)))", expression.ToString([RDFNamespaceRegister.GetByPrefix("xsd")]));
    }

    [TestMethod]
    public void ShouldCreateCastExpressionWithVariable()
    {
        RDFCastExpression expression = new RDFCastExpression(
            new RDFVariable("?V1"), RDFModelEnums.RDFDatatypes.XSD_DATETIME);

        Assert.IsNotNull(expression);
        Assert.IsNotNull(expression.LeftArgument);
        Assert.IsNull(expression.RightArgument);
        Assert.AreEqual(RDFModelEnums.RDFDatatypes.XSD_DATETIME, expression.TargetDatatype);
        Assert.AreEqual("(<http://www.w3.org/2001/XMLSchema#dateTime>(?V1))", expression.ToString());
        Assert.AreEqual("(xsd:dateTime(?V1))", expression.ToString([RDFNamespaceRegister.GetByPrefix("xsd")]));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingCastExpressionBecauseNullArgument()
    {
        Assert.ThrowsExactly<RDFQueryException>(() => _ = new RDFCastExpression(null as RDFExpression, RDFModelEnums.RDFDatatypes.XSD_INTEGER));
        Assert.ThrowsExactly<RDFQueryException>(() => _ = new RDFCastExpression(null as RDFVariable, RDFModelEnums.RDFDatatypes.XSD_INTEGER));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingCastExpressionBecauseUnsupportedTargetDatatype()
    {
        Assert.ThrowsExactly<RDFQueryException>(() => _ = new RDFCastExpression(new RDFVariable("?V1"), RDFModelEnums.RDFDatatypes.XSD_DATE));
        Assert.ThrowsExactly<RDFQueryException>(() => _ = new RDFCastExpression(new RDFVariableExpression(new RDFVariable("?V1")), RDFModelEnums.RDFDatatypes.XSD_LONG));
    }

    [TestMethod]
    public void ShouldApplyExpressionOnMissingColumn()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?A");
        table.AddRow(new Dictionary<string, string> { { "?A", new RDFPlainLiteral("13").ToString() } });

        RDFCastExpression expression = new RDFCastExpression(new RDFVariable("?B"), RDFModelEnums.RDFDatatypes.XSD_INTEGER);

        Assert.IsNull(expression.ApplyExpression(table.Rows[0]));
    }

    [TestMethod]
    public void ShouldApplyExpressionOnSimpleLiteralWithValidLexicalForm()
    {
        AssertCast(new RDFPlainLiteral("true"), RDFModelEnums.RDFDatatypes.XSD_BOOLEAN, new RDFTypedLiteral("true", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN));
        AssertCast(new RDFPlainLiteral("1.5E0"), RDFModelEnums.RDFDatatypes.XSD_DOUBLE, new RDFTypedLiteral("1.5", RDFModelEnums.RDFDatatypes.XSD_DOUBLE));
        AssertCast(new RDFPlainLiteral("1.5"), RDFModelEnums.RDFDatatypes.XSD_FLOAT, new RDFTypedLiteral("1.5", RDFModelEnums.RDFDatatypes.XSD_FLOAT));
        AssertCast(new RDFPlainLiteral("+33.3300"), RDFModelEnums.RDFDatatypes.XSD_DECIMAL, new RDFTypedLiteral("33.3300", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
        AssertCast(new RDFPlainLiteral("13"), RDFModelEnums.RDFDatatypes.XSD_INTEGER, new RDFTypedLiteral("13", RDFModelEnums.RDFDatatypes.XSD_INTEGER));
        AssertCast(new RDFPlainLiteral("2024-01-01T10:00:00Z"), RDFModelEnums.RDFDatatypes.XSD_DATETIME, new RDFTypedLiteral("2024-01-01T10:00:00Z", RDFModelEnums.RDFDatatypes.XSD_DATETIME));
        AssertCast(new RDFPlainLiteral("string"), RDFModelEnums.RDFDatatypes.XSD_STRING, new RDFTypedLiteral("string", RDFModelEnums.RDFDatatypes.XSD_STRING));
        AssertCast(new RDFTypedLiteral("13", RDFModelEnums.RDFDatatypes.XSD_STRING), RDFModelEnums.RDFDatatypes.XSD_INTEGER, new RDFTypedLiteral("13", RDFModelEnums.RDFDatatypes.XSD_INTEGER));
    }

    [TestMethod]
    public void ShouldApplyExpressionOnSimpleLiteralWithInvalidLexicalFormAndGiveError()
    {
        RDFModelEnums.RDFDatatypes[] nonStringTargets =
        [
            RDFModelEnums.RDFDatatypes.XSD_BOOLEAN,
            RDFModelEnums.RDFDatatypes.XSD_DOUBLE,
            RDFModelEnums.RDFDatatypes.XSD_FLOAT,
            RDFModelEnums.RDFDatatypes.XSD_DECIMAL,
            RDFModelEnums.RDFDatatypes.XSD_INTEGER,
            RDFModelEnums.RDFDatatypes.XSD_DATETIME
        ];
        foreach (RDFModelEnums.RDFDatatypes target in nonStringTargets)
        {
            AssertCast(new RDFPlainLiteral("string"), target, null);
            AssertCast(new RDFTypedLiteral("string", RDFModelEnums.RDFDatatypes.XSD_STRING), target, null);
        }
        AssertCast(new RDFPlainLiteral("13.5"), RDFModelEnums.RDFDatatypes.XSD_INTEGER, null);
        AssertCast(new RDFPlainLiteral("1.5E0"), RDFModelEnums.RDFDatatypes.XSD_DECIMAL, null);
    }

    [TestMethod]
    public void ShouldApplyExpressionOnSimpleLiteralToBooleanAlsoWithTalkingForms()
    {
        //The cast reads booleans like every RDFSharp typed literal: besides true, false, 1 and 0 it understands talking forms such as "yes" or "on"
        AssertCast(new RDFPlainLiteral("1"), RDFModelEnums.RDFDatatypes.XSD_BOOLEAN, new RDFTypedLiteral("true", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN));
        AssertCast(new RDFPlainLiteral("0"), RDFModelEnums.RDFDatatypes.XSD_BOOLEAN, new RDFTypedLiteral("false", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN));
        AssertCast(new RDFPlainLiteral("false"), RDFModelEnums.RDFDatatypes.XSD_BOOLEAN, new RDFTypedLiteral("false", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN));
        AssertCast(new RDFPlainLiteral("yes"), RDFModelEnums.RDFDatatypes.XSD_BOOLEAN, new RDFTypedLiteral("true", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN));
        AssertCast(new RDFPlainLiteral("True"), RDFModelEnums.RDFDatatypes.XSD_BOOLEAN, new RDFTypedLiteral("true", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN));
        AssertCast(new RDFPlainLiteral("off"), RDFModelEnums.RDFDatatypes.XSD_BOOLEAN, new RDFTypedLiteral("false", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN));
    }

    [TestMethod]
    public void ShouldApplyExpressionOnNumericLiteral()
    {
        //Integer to the approximate types and to decimal
        AssertCast(new RDFTypedLiteral("13", RDFModelEnums.RDFDatatypes.XSD_INTEGER), RDFModelEnums.RDFDatatypes.XSD_DOUBLE, new RDFTypedLiteral("13", RDFModelEnums.RDFDatatypes.XSD_DOUBLE));
        AssertCast(new RDFTypedLiteral("13", RDFModelEnums.RDFDatatypes.XSD_INTEGER), RDFModelEnums.RDFDatatypes.XSD_FLOAT, new RDFTypedLiteral("13", RDFModelEnums.RDFDatatypes.XSD_FLOAT));
        AssertCast(new RDFTypedLiteral("13", RDFModelEnums.RDFDatatypes.XSD_INTEGER), RDFModelEnums.RDFDatatypes.XSD_DECIMAL, new RDFTypedLiteral("13", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));

        //Double to integer truncates toward zero on both signs
        AssertCast(new RDFTypedLiteral("13.9", RDFModelEnums.RDFDatatypes.XSD_DOUBLE), RDFModelEnums.RDFDatatypes.XSD_INTEGER, new RDFTypedLiteral("13", RDFModelEnums.RDFDatatypes.XSD_INTEGER));
        AssertCast(new RDFTypedLiteral("-13.9", RDFModelEnums.RDFDatatypes.XSD_DOUBLE), RDFModelEnums.RDFDatatypes.XSD_INTEGER, new RDFTypedLiteral("-13", RDFModelEnums.RDFDatatypes.XSD_INTEGER));
        AssertCast(new RDFTypedLiteral("33.3300", RDFModelEnums.RDFDatatypes.XSD_DECIMAL), RDFModelEnums.RDFDatatypes.XSD_INTEGER, new RDFTypedLiteral("33", RDFModelEnums.RDFDatatypes.XSD_INTEGER));
        AssertCast(new RDFTypedLiteral("-0.5", RDFModelEnums.RDFDatatypes.XSD_DOUBLE), RDFModelEnums.RDFDatatypes.XSD_INTEGER, new RDFTypedLiteral("0", RDFModelEnums.RDFDatatypes.XSD_INTEGER));

        //Double in exponent form to decimal keeps the exact value
        AssertCast(new RDFTypedLiteral("1.5E0", RDFModelEnums.RDFDatatypes.XSD_DOUBLE), RDFModelEnums.RDFDatatypes.XSD_DECIMAL, new RDFTypedLiteral("1.5", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));

        //Decimal to double and float
        AssertCast(new RDFTypedLiteral("33.33", RDFModelEnums.RDFDatatypes.XSD_DECIMAL), RDFModelEnums.RDFDatatypes.XSD_DOUBLE, new RDFTypedLiteral("33.33", RDFModelEnums.RDFDatatypes.XSD_DOUBLE));
        AssertCast(new RDFTypedLiteral("33.33", RDFModelEnums.RDFDatatypes.XSD_DECIMAL), RDFModelEnums.RDFDatatypes.XSD_FLOAT, new RDFTypedLiteral("33.33", RDFModelEnums.RDFDatatypes.XSD_FLOAT));

        //A derived integer type behaves as an integer
        AssertCast(new RDFTypedLiteral("7", RDFModelEnums.RDFDatatypes.XSD_INT), RDFModelEnums.RDFDatatypes.XSD_INTEGER, new RDFTypedLiteral("7", RDFModelEnums.RDFDatatypes.XSD_INTEGER));

        //The infinities survive between the approximate types
        AssertCast(new RDFTypedLiteral("INF", RDFModelEnums.RDFDatatypes.XSD_DOUBLE), RDFModelEnums.RDFDatatypes.XSD_FLOAT, new RDFTypedLiteral("INF", RDFModelEnums.RDFDatatypes.XSD_FLOAT));
        AssertCast(new RDFTypedLiteral("NaN", RDFModelEnums.RDFDatatypes.XSD_DOUBLE), RDFModelEnums.RDFDatatypes.XSD_DOUBLE, new RDFTypedLiteral("NaN", RDFModelEnums.RDFDatatypes.XSD_DOUBLE));

        //An owl:rational is evaluated as its fraction
        AssertCast(new RDFTypedLiteral("1/2", RDFModelEnums.RDFDatatypes.OWL_RATIONAL), RDFModelEnums.RDFDatatypes.XSD_DOUBLE, new RDFTypedLiteral("0.5", RDFModelEnums.RDFDatatypes.XSD_DOUBLE));
        AssertCast(new RDFTypedLiteral("7/2", RDFModelEnums.RDFDatatypes.OWL_RATIONAL), RDFModelEnums.RDFDatatypes.XSD_INTEGER, new RDFTypedLiteral("3", RDFModelEnums.RDFDatatypes.XSD_INTEGER));
    }

    [TestMethod]
    public void ShouldApplyExpressionOnNumericLiteralAndGiveError()
    {
        //NaN and the infinities have no integer or decimal value
        AssertCast(new RDFTypedLiteral("NaN", RDFModelEnums.RDFDatatypes.XSD_DOUBLE), RDFModelEnums.RDFDatatypes.XSD_INTEGER, null);
        AssertCast(new RDFTypedLiteral("NaN", RDFModelEnums.RDFDatatypes.XSD_FLOAT), RDFModelEnums.RDFDatatypes.XSD_DECIMAL, null);
        AssertCast(new RDFTypedLiteral("INF", RDFModelEnums.RDFDatatypes.XSD_DOUBLE), RDFModelEnums.RDFDatatypes.XSD_INTEGER, null);
        AssertCast(new RDFTypedLiteral("-INF", RDFModelEnums.RDFDatatypes.XSD_DOUBLE), RDFModelEnums.RDFDatatypes.XSD_DECIMAL, null);

        //A magnitude beyond the decimal range cannot be an integer or a decimal
        AssertCast(new RDFTypedLiteral("1E+30", RDFModelEnums.RDFDatatypes.XSD_DOUBLE), RDFModelEnums.RDFDatatypes.XSD_INTEGER, null);

        //A number has no dateTime counterpart
        AssertCast(new RDFTypedLiteral("13", RDFModelEnums.RDFDatatypes.XSD_INTEGER), RDFModelEnums.RDFDatatypes.XSD_DATETIME, null);
    }

    [TestMethod]
    public void ShouldApplyExpressionOnNumericLiteralToBoolean()
    {
        AssertCast(new RDFTypedLiteral("0", RDFModelEnums.RDFDatatypes.XSD_INTEGER), RDFModelEnums.RDFDatatypes.XSD_BOOLEAN, new RDFTypedLiteral("false", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN));
        AssertCast(new RDFTypedLiteral("0.0", RDFModelEnums.RDFDatatypes.XSD_DOUBLE), RDFModelEnums.RDFDatatypes.XSD_BOOLEAN, new RDFTypedLiteral("false", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN));
        AssertCast(new RDFTypedLiteral("NaN", RDFModelEnums.RDFDatatypes.XSD_DOUBLE), RDFModelEnums.RDFDatatypes.XSD_BOOLEAN, new RDFTypedLiteral("false", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN));
        AssertCast(new RDFTypedLiteral("5", RDFModelEnums.RDFDatatypes.XSD_INTEGER), RDFModelEnums.RDFDatatypes.XSD_BOOLEAN, new RDFTypedLiteral("true", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN));
        AssertCast(new RDFTypedLiteral("-0.5", RDFModelEnums.RDFDatatypes.XSD_DECIMAL), RDFModelEnums.RDFDatatypes.XSD_BOOLEAN, new RDFTypedLiteral("true", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN));
        AssertCast(new RDFTypedLiteral("INF", RDFModelEnums.RDFDatatypes.XSD_FLOAT), RDFModelEnums.RDFDatatypes.XSD_BOOLEAN, new RDFTypedLiteral("true", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN));
    }

    [TestMethod]
    public void ShouldApplyExpressionOnBooleanLiteral()
    {
        AssertCast(new RDFTypedLiteral("true", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN), RDFModelEnums.RDFDatatypes.XSD_INTEGER, new RDFTypedLiteral("1", RDFModelEnums.RDFDatatypes.XSD_INTEGER));
        AssertCast(new RDFTypedLiteral("false", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN), RDFModelEnums.RDFDatatypes.XSD_DOUBLE, new RDFTypedLiteral("0", RDFModelEnums.RDFDatatypes.XSD_DOUBLE));
        AssertCast(new RDFTypedLiteral("true", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN), RDFModelEnums.RDFDatatypes.XSD_FLOAT, new RDFTypedLiteral("1", RDFModelEnums.RDFDatatypes.XSD_FLOAT));
        AssertCast(new RDFTypedLiteral("true", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN), RDFModelEnums.RDFDatatypes.XSD_DECIMAL, new RDFTypedLiteral("1", RDFModelEnums.RDFDatatypes.XSD_DECIMAL));
        AssertCast(new RDFTypedLiteral("false", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN), RDFModelEnums.RDFDatatypes.XSD_BOOLEAN, new RDFTypedLiteral("false", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN));
        AssertCast(new RDFTypedLiteral("true", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN), RDFModelEnums.RDFDatatypes.XSD_STRING, new RDFTypedLiteral("true", RDFModelEnums.RDFDatatypes.XSD_STRING));
        AssertCast(new RDFTypedLiteral("true", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN), RDFModelEnums.RDFDatatypes.XSD_DATETIME, null);
        AssertCast(new RDFPlainLiteral("0"), RDFModelEnums.RDFDatatypes.XSD_BOOLEAN, new RDFTypedLiteral("false", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN));
    }

    [TestMethod]
    public void ShouldApplyExpressionOnResource()
    {
        AssertCast(new RDFResource("http://ex.org/z"), RDFModelEnums.RDFDatatypes.XSD_STRING, new RDFTypedLiteral("http://ex.org/z", RDFModelEnums.RDFDatatypes.XSD_STRING));
        AssertCast(new RDFResource("http://ex.org/z"), RDFModelEnums.RDFDatatypes.XSD_INTEGER, null);
        AssertCast(new RDFResource("http://ex.org/z"), RDFModelEnums.RDFDatatypes.XSD_BOOLEAN, null);
        AssertCast(new RDFResource("http://ex.org/z"), RDFModelEnums.RDFDatatypes.XSD_DATETIME, null);
    }

    [TestMethod]
    public void ShouldApplyExpressionOnBlankNodeAndGiveError()
    {
        AssertCast(new RDFResource("bnode:12345"), RDFModelEnums.RDFDatatypes.XSD_STRING, null);
        AssertCast(new RDFResource("bnode:12345"), RDFModelEnums.RDFDatatypes.XSD_INTEGER, null);
    }

    [TestMethod]
    public void ShouldApplyExpressionOnLanguageTaggedLiteral()
    {
        AssertCast(new RDFPlainLiteral("13", "en"), RDFModelEnums.RDFDatatypes.XSD_STRING, new RDFTypedLiteral("13", RDFModelEnums.RDFDatatypes.XSD_STRING));
        AssertCast(new RDFPlainLiteral("13", "en"), RDFModelEnums.RDFDatatypes.XSD_INTEGER, null);
        AssertCast(new RDFPlainLiteral("true", "en"), RDFModelEnums.RDFDatatypes.XSD_BOOLEAN, null);
    }

    [TestMethod]
    public void ShouldApplyExpressionOnUnboundVariableAndGiveError()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?A");
        table.AddRow(new Dictionary<string, string> { { "?A", null } });

        RDFModelEnums.RDFDatatypes[] targets =
        [
            RDFModelEnums.RDFDatatypes.XSD_BOOLEAN,
            RDFModelEnums.RDFDatatypes.XSD_DOUBLE,
            RDFModelEnums.RDFDatatypes.XSD_FLOAT,
            RDFModelEnums.RDFDatatypes.XSD_DECIMAL,
            RDFModelEnums.RDFDatatypes.XSD_INTEGER,
            RDFModelEnums.RDFDatatypes.XSD_DATETIME,
            RDFModelEnums.RDFDatatypes.XSD_STRING
        ];
        foreach (RDFModelEnums.RDFDatatypes target in targets)
        {
            Assert.IsNull(new RDFCastExpression(new RDFVariable("?A"), target).ApplyExpression(table.Rows[0]));
            Assert.IsNull(new RDFCastExpression(new RDFVariableExpression(new RDFVariable("?A")), target).ApplyExpression(table.Rows[0]));
        }
    }

    [TestMethod]
    public void ShouldApplyExpressionOnDateTimeLiteral()
    {
        RDFTypedLiteral dateTimeLiteral = new RDFTypedLiteral("2024-01-01T10:00:00Z", RDFModelEnums.RDFDatatypes.XSD_DATETIME);

        AssertCast(dateTimeLiteral, RDFModelEnums.RDFDatatypes.XSD_DATETIME, dateTimeLiteral);
        AssertCast(dateTimeLiteral, RDFModelEnums.RDFDatatypes.XSD_STRING, new RDFTypedLiteral("2024-01-01T10:00:00Z", RDFModelEnums.RDFDatatypes.XSD_STRING));
        AssertCast(dateTimeLiteral, RDFModelEnums.RDFDatatypes.XSD_INTEGER, null);
        AssertCast(dateTimeLiteral, RDFModelEnums.RDFDatatypes.XSD_BOOLEAN, null);
        AssertCast(dateTimeLiteral, RDFModelEnums.RDFDatatypes.XSD_DOUBLE, null);
    }

    [TestMethod]
    public void ShouldApplyExpressionOnOtherTypedLiteralAndCastToStringOnly()
    {
        RDFTypedLiteral dateLiteral = new RDFTypedLiteral("2024-01-01Z", RDFModelEnums.RDFDatatypes.XSD_DATE);

        AssertCast(dateLiteral, RDFModelEnums.RDFDatatypes.XSD_STRING, new RDFTypedLiteral(dateLiteral.Value, RDFModelEnums.RDFDatatypes.XSD_STRING));
        AssertCast(dateLiteral, RDFModelEnums.RDFDatatypes.XSD_DATETIME, null);
        AssertCast(dateLiteral, RDFModelEnums.RDFDatatypes.XSD_INTEGER, null);
    }

    [TestMethod]
    public void ShouldApplyExpressionOnNestedCastExpression()
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?A");
        table.AddRow(new Dictionary<string, string> { { "?A", new RDFPlainLiteral("13.9").ToString() } });

        //13.9 as a simple literal is a valid double but not an integer: the cast chain goes through double first
        RDFCastExpression expression = new RDFCastExpression(
            new RDFCastExpression(new RDFVariable("?A"), RDFModelEnums.RDFDatatypes.XSD_DOUBLE), RDFModelEnums.RDFDatatypes.XSD_INTEGER);
        RDFPatternMember expressionResult = expression.ApplyExpression(table.Rows[0]);

        Assert.AreEqual(new RDFTypedLiteral("13", RDFModelEnums.RDFDatatypes.XSD_INTEGER).ToString(), expressionResult.ToString());
    }
    #endregion

    #region Utilities
    //Applies the cast of the given argument (through a variable) to the target datatype and compares it with the expected term (null = error)
    private static void AssertCast(RDFPatternMember argument, RDFModelEnums.RDFDatatypes target, RDFPatternMember expected)
    {
        RDFTable table = new RDFTable();
        table.AddColumn("?A");
        table.AddRow(new Dictionary<string, string> { { "?A", argument.ToString() } });

        RDFPatternMember expressionResult = new RDFCastExpression(new RDFVariable("?A"), target).ApplyExpression(table.Rows[0]);

        if (expected == null)
            Assert.IsNull(expressionResult, $"{argument} cast to {target} should be an error but gave {expressionResult}");
        else
        {
            Assert.IsNotNull(expressionResult, $"{argument} cast to {target} should give {expected} but gave an error");
            Assert.AreEqual(expected.ToString(), expressionResult.ToString());
        }
    }
    #endregion
}
