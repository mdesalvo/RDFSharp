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
using System.Globalization;
using System.Text;
using RDFSharp.Model;

namespace RDFSharp.Query
{
    /// <summary>
    /// RDFCastExpression represents a SPARQL XPath constructor function (xsd:boolean, xsd:double, xsd:float, xsd:decimal, xsd:integer, xsd:dateTime, xsd:string) to be applied on a query results table.
    /// </summary>
    public sealed class RDFCastExpression : RDFExpression
    {
        #region Properties
        /// <summary>
        /// Datatype the argument is converted to
        /// </summary>
        public RDFModelEnums.RDFDatatypes TargetDatatype { get; }
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a cast function with given argument and target datatype
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public RDFCastExpression(RDFExpression argument, RDFModelEnums.RDFDatatypes targetDatatype)
            : this(argument as RDFExpressionArgument, targetDatatype) { }

        /// <summary>
        /// Builds a cast function with given argument and target datatype
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public RDFCastExpression(RDFVariable argument, RDFModelEnums.RDFDatatypes targetDatatype)
            : this(argument as RDFExpressionArgument, targetDatatype) { }

        /// <summary>
        /// Builds a cast function with given argument (expression or variable) and target datatype
        /// </summary>
        private RDFCastExpression(RDFExpressionArgument argument, RDFModelEnums.RDFDatatypes targetDatatype) : base(argument, null as RDFExpressionArgument)
        {
            //Only the seven datatypes that SPARQL 1.1 defines as constructor functions can be a cast target
            if (targetDatatype != RDFModelEnums.RDFDatatypes.XSD_BOOLEAN
                 && targetDatatype != RDFModelEnums.RDFDatatypes.XSD_DOUBLE
                 && targetDatatype != RDFModelEnums.RDFDatatypes.XSD_FLOAT
                 && targetDatatype != RDFModelEnums.RDFDatatypes.XSD_DECIMAL
                 && targetDatatype != RDFModelEnums.RDFDatatypes.XSD_INTEGER
                 && targetDatatype != RDFModelEnums.RDFDatatypes.XSD_DATETIME
                 && targetDatatype != RDFModelEnums.RDFDatatypes.XSD_STRING)
                throw new RDFQueryException("Cannot create expression because given \"targetDatatype\" parameter is not a SPARQL cast datatype (boolean, double, float, decimal, integer, dateTime, string)");

            TargetDatatype = targetDatatype;
        }
        #endregion

        #region Interfaces
        /// <summary>
        /// Gives the string representation of the cast function
        /// </summary>
        public override string ToString()
            => ToString(RDFModelUtilities.EmptyNamespaceList);
        internal override string ToString(List<RDFNamespace> prefixes)
        {
            StringBuilder sb = new StringBuilder();

            //The function IRI is the XSD datatype IRI of the target (abbreviated when its prefix is declared)
            RDFResource functionIri = new RDFResource(TargetDatatype.GetDatatypeFromEnum());

            //(xsd:integer(L))
            sb.Append('(');
            sb.Append(RDFQueryPrinter.PrintPatternMember(functionIri, prefixes));
            sb.Append('(');
            if (LeftArgument is RDFExpression expLeftArgument)
                sb.Append(expLeftArgument.ToString(prefixes));
            else
                sb.Append(RDFQueryPrinter.PrintPatternMember((RDFPatternMember)LeftArgument, prefixes));
            sb.Append("))");

            return sb.ToString();
        }
        #endregion

        #region Methods
        /// <summary>
        /// Applies the cast function on the given datarow
        /// </summary>
        internal override RDFPatternMember ApplyExpression(RDFTableRow row)
        {
            #region Guards
            if (LeftArgument is RDFVariable && !row.HasColumn(LeftArgument.ToString()))
                return null;
            #endregion

            #region Evaluate Arguments
            //Evaluate left argument (Expression VS Variable)
            RDFPatternMember leftArgumentPMember;
            if (LeftArgument is RDFExpression leftArgumentExpression)
                leftArgumentPMember = leftArgumentExpression.ApplyExpression(row);
            else
                leftArgumentPMember = row.GetPatternMember(LeftArgument.ToString());
            #endregion

            #region Calculate Result
            //An unbound variable or an errored sub-expression has no value to convert
            if (leftArgumentPMember == null)
                return null;

            //An IRI is castable to string only (its IRI text) while a blank node has no castable value at all
            if (leftArgumentPMember is RDFResource leftArgumentResource)
                return TargetDatatype == RDFModelEnums.RDFDatatypes.XSD_STRING && !leftArgumentResource.IsBlank
                    ? new RDFTypedLiteral(leftArgumentResource.ToString(), RDFModelEnums.RDFDatatypes.XSD_STRING)
                    : null;

            //Only resources and literals can be cast: anything else gives no value
            if (!(leftArgumentPMember is RDFLiteral leftArgumentLiteral))
                return null;

            //Every literal (whatever its datatype or language) is castable to string through its lexical form
            if (TargetDatatype == RDFModelEnums.RDFDatatypes.XSD_STRING)
                return new RDFTypedLiteral(leftArgumentLiteral.Value, RDFModelEnums.RDFDatatypes.XSD_STRING);

            //A language-tagged literal is castable to string only
            if (leftArgumentLiteral is RDFPlainLiteral leftArgumentPlainLiteral && leftArgumentPlainLiteral.HasLanguage())
                return null;

            //The plain literals left are the simple ones (no language): they carry no datatype so this stays null for them
            RDFTypedLiteral leftArgumentTypedLiteral = leftArgumentLiteral as RDFTypedLiteral;

            //A simple literal or an xsd:string literal converts when its lexical form is well-formed for the target datatype
            if (leftArgumentTypedLiteral == null || leftArgumentTypedLiteral.Datatype.TargetDatatype == RDFModelEnums.RDFDatatypes.XSD_STRING)
            {
                try
                {
                    return new RDFTypedLiteral(leftArgumentLiteral.Value, TargetDatatype);
                }
                catch (RDFModelException)
                {
                    //The typed literal constructor rejects a lexical form that is not valid for the target datatype: SPARQL calls it a type error
                    return null;
                }
            }

            //A numeric literal converts along the XPath numeric casting rules
            if (leftArgumentTypedLiteral.HasDecimalDatatype())
            {
                //The value as a double: it is exact enough for float and double targets and decides the zero or NaN test of the boolean target
                double leftArgumentDouble;
                if (leftArgumentTypedLiteral.Datatype.TargetDatatype == RDFModelEnums.RDFDatatypes.OWL_RATIONAL)
                    leftArgumentDouble = System.Convert.ToDouble(RDFArithmeticEngine.ComputeOWLRationalValue(leftArgumentTypedLiteral), CultureInfo.InvariantCulture);
                else
                    //The literal was validated at creation: its lexical form (INF and -INF included) always reads back as a double
                    RDFModelUtilities.TryParseFloatingPoint(leftArgumentTypedLiteral.Value, out leftArgumentDouble);

                switch (TargetDatatype)
                {
                    //A numeric value has no dateTime counterpart
                    case RDFModelEnums.RDFDatatypes.XSD_DATETIME:
                        return null;

                    //Double and float keep the value (the typed literal constructor narrows it to float and spells NaN and INF in XSD form)
                    case RDFModelEnums.RDFDatatypes.XSD_DOUBLE:
                    case RDFModelEnums.RDFDatatypes.XSD_FLOAT:
                        return new RDFTypedLiteral(leftArgumentDouble.ToString("R", CultureInfo.InvariantCulture), TargetDatatype);

                    //Zero and NaN are the false numeric values: every other number is true
                    case RDFModelEnums.RDFDatatypes.XSD_BOOLEAN:
                        return new RDFTypedLiteral(leftArgumentDouble == 0d || double.IsNaN(leftArgumentDouble) ? "false" : "true", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN);

                    //Decimal and integer need an exact finite value: NaN and the infinities give no value
                    case RDFModelEnums.RDFDatatypes.XSD_DECIMAL:
                    case RDFModelEnums.RDFDatatypes.XSD_INTEGER:
                        if (double.IsNaN(leftArgumentDouble) || double.IsInfinity(leftArgumentDouble))
                            return null;

                        //The exact value is read from the lexical form (or the rational fraction) so that no digit is lost through the double
                        decimal leftArgumentDecimal;
                        if (leftArgumentTypedLiteral.Datatype.TargetDatatype == RDFModelEnums.RDFDatatypes.OWL_RATIONAL)
                            leftArgumentDecimal = RDFArithmeticEngine.ComputeOWLRationalValue(leftArgumentTypedLiteral);
                        else if (!decimal.TryParse(leftArgumentTypedLiteral.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out leftArgumentDecimal))
                            //A magnitude beyond the decimal range cannot be represented: no value
                            return null;

                        //The integer cast drops the fractional part (truncation toward zero)
                        if (TargetDatatype == RDFModelEnums.RDFDatatypes.XSD_INTEGER)
                            leftArgumentDecimal = decimal.Truncate(leftArgumentDecimal);
                        return new RDFTypedLiteral(leftArgumentDecimal.ToString(CultureInfo.InvariantCulture), TargetDatatype);

                    //Every cast target is handled above: any other value gives no result
                    default:
                        return null;
                }
            }

            //A boolean literal converts to numbers as 1 or 0 and to itself
            if (leftArgumentTypedLiteral.HasBooleanDatatype())
            {
                //A boolean is its own cast
                if (TargetDatatype == RDFModelEnums.RDFDatatypes.XSD_BOOLEAN)
                    return leftArgumentTypedLiteral;

                //A boolean has no dateTime counterpart
                if (TargetDatatype == RDFModelEnums.RDFDatatypes.XSD_DATETIME)
                    return null;

                //The stored boolean form is normalized to "true" or "false": it becomes 1 or 0 in the numeric target
                bool leftArgumentBoolean = string.Equals(leftArgumentTypedLiteral.Value, "true", System.StringComparison.Ordinal);
                return new RDFTypedLiteral(leftArgumentBoolean ? "1" : "0", TargetDatatype);
            }

            //An xsd:dateTime literal is castable to dateTime (itself) and to string only
            if (leftArgumentTypedLiteral.Datatype.TargetDatatype == RDFModelEnums.RDFDatatypes.XSD_DATETIME)
                return TargetDatatype == RDFModelEnums.RDFDatatypes.XSD_DATETIME ? leftArgumentTypedLiteral : null;

            //Any other typed literal (date, custom datatypes, ...) is castable to string only (handled above)
            return null;
            #endregion
        }
        #endregion
    }
}