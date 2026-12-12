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
using System.Text;
using RDFSharp.Model;

namespace RDFSharp.Query
{
    /// <summary>
    /// RDFConcatExpression represents a string concat function to be applied on a query results table.
    /// </summary>
    public sealed class RDFConcatExpression : RDFExpression
    {
        #region Ctors
        /// <summary>
        /// Builds a string concat function without arguments (it yields the empty simple literal)
        /// </summary>
        public RDFConcatExpression() : base(null as RDFExpression, null as RDFExpression) { }

        /// <summary>
        /// Builds a string concat function with the given single argument
        /// </summary>
        public RDFConcatExpression(RDFExpression argument) : base(argument, null as RDFExpression) { }

        /// <summary>
        /// Builds a string concat function with the given single argument
        /// </summary>
        public RDFConcatExpression(RDFVariable argument) : base(argument, null as RDFExpression) { }

        /// <summary>
        /// Builds a string concat function with given arguments
        /// </summary>
        public RDFConcatExpression(RDFExpression leftArgument, RDFExpression rightArgument) : base(leftArgument, rightArgument) { }

        /// <summary>
        /// Builds a string concat function with given arguments
        /// </summary>
        public RDFConcatExpression(RDFExpression leftArgument, RDFVariable rightArgument) : base(leftArgument, rightArgument) { }

        /// <summary>
        /// Builds a string concat function with given arguments
        /// </summary>
        public RDFConcatExpression(RDFVariable leftArgument, RDFExpression rightArgument) : base(leftArgument, rightArgument) { }

        /// <summary>
        /// Builds a string concat function with given arguments
        /// </summary>
        public RDFConcatExpression(RDFVariable leftArgument, RDFVariable rightArgument) : base(leftArgument, rightArgument) { }
        #endregion

        #region Interfaces
        /// <summary>
        /// Gives the string representation of the string concat function
        /// </summary>
        public override string ToString()
            => ToString(RDFModelUtilities.EmptyNamespaceList);
        internal override string ToString(List<RDFNamespace> prefixes)
        {
            StringBuilder sb = new StringBuilder();

            //(CONCAT(L,R))
            sb.Append("(CONCAT(");

            //The nullary form prints no argument at all
            if (LeftArgument != null)
            {
                if (LeftArgument is RDFExpression expLeftArgument)
                    sb.Append(expLeftArgument.ToString(prefixes));
                else
                    sb.Append(RDFQueryPrinter.PrintPatternMember((RDFPatternMember)LeftArgument, prefixes));
            }

            //Only the binary form prints a second argument
            if (RightArgument != null)
            {
                sb.Append(", ");
                if (RightArgument is RDFExpression expRightArgument)
                    sb.Append(expRightArgument.ToString(prefixes));
                else
                    sb.Append(RDFQueryPrinter.PrintPatternMember((RDFPatternMember)RightArgument, prefixes));
            }

            sb.Append("))");

            return sb.ToString();
        }
        #endregion

        #region Methods
        /// <summary>
        /// Applies the string concat function on the given datarow
        /// </summary>
        internal override RDFPatternMember ApplyExpression(RDFTableRow row)
        {
            RDFLiteral expressionResult = null;

            #region Guards
            if (LeftArgument is RDFVariable && !row.HasColumn(LeftArgument.ToString()))
                return null;
            if (RightArgument is RDFVariable && !row.HasColumn(RightArgument.ToString()))
                return null;

            //CONCAT() has nothing to join: SPARQL defines its result as the empty simple literal
            if (LeftArgument == null)
                return new RDFPlainLiteral(string.Empty);
            #endregion

            try
            {
                #region Evaluate Arguments
                //Evaluate left argument (Expression VS Variable)
                RDFPatternMember leftArgumentPMember;
                if (LeftArgument is RDFExpression leftArgumentExpression)
                    leftArgumentPMember = leftArgumentExpression.ApplyExpression(row);
                else
                    leftArgumentPMember = row.GetPatternMember(LeftArgument.ToString());

                //Evaluate right argument (Expression VS Variable)
                RDFPatternMember rightArgumentPMember = null;
                if (RightArgument is RDFExpression rightArgumentExpression)
                    rightArgumentPMember = rightArgumentExpression.ApplyExpression(row);
                //The unary form has no right argument: the left one is converted with nothing appended
                else if (RightArgument != null)
                    rightArgumentPMember = row.GetPatternMember(RightArgument.ToString());

                //An errored or UNBOUND argument makes the whole CONCAT an error: it is never joined as an empty string
                if (leftArgumentPMember == null || (RightArgument != null && rightArgumentPMember == null))
                    return null;

                //CONCAT is defined over string literals only (SPARQL 1.1 17.4.3.12): simple and language-tagged literals
                //qualify as they are, while a typed literal qualifies only with the xsd:string datatype
                bool isLeftXsdString = leftArgumentPMember is RDFTypedLiteral leftArgumentTLiteral
                                        && leftArgumentTLiteral.Datatype.TargetDatatype == RDFModelEnums.RDFDatatypes.XSD_STRING;
                bool isLeftStringLiteral = leftArgumentPMember is RDFPlainLiteral || isLeftXsdString;

                //The unary form has no second input, which therefore never spoils the call
                bool isRightXsdString = rightArgumentPMember is RDFTypedLiteral rightArgumentTLiteral
                                         && rightArgumentTLiteral.Datatype.TargetDatatype == RDFModelEnums.RDFDatatypes.XSD_STRING;
                bool isRightStringLiteral = rightArgumentPMember == null || rightArgumentPMember is RDFPlainLiteral || isRightXsdString;

                //A number, a date, an IRI or a blank node is a type error: the variable stays unbound as in other engines,
                //so that FILTER(BOUND(...)) and OPTIONAL behave the same (STR makes such terms joinable)
                if (!isLeftStringLiteral || !isRightStringLiteral)
                    return null;
                #endregion

                #region Calculate Result

                //The joined text keeps a language tag only when every input carries that same tag (SPARQL 1.1 17.4.3.12),
                //so that labels built from text of one language can still be filtered or shown by that language
                string resultLanguage = (leftArgumentPMember as RDFPlainLiteral)?.Language ?? string.Empty;

                //A second input of another language, or without one, turns the result into a simple literal
                if (rightArgumentPMember != null && !string.Equals(resultLanguage, (rightArgumentPMember as RDFPlainLiteral)?.Language, StringComparison.Ordinal))
                    resultLanguage = string.Empty;

                //The result's lexical form is the inputs' lexical forms joined in order
                string resultValue = string.Concat(((RDFLiteral)leftArgumentPMember).Value, (rightArgumentPMember as RDFLiteral)?.Value);

                //Inputs that are all typed xsd:string give back an xsd:string (SPARQL 1.1 17.4.3.12),
                //so that the result keeps comparing equal to the typed strings it was built from
                if (isLeftXsdString && (rightArgumentPMember == null || isRightXsdString))
                    expressionResult = new RDFTypedLiteral(resultValue, RDFModelEnums.RDFDatatypes.XSD_STRING);
                //Every other mix gives the language tag shared by all inputs or, lacking one, a simple literal
                else
                    expressionResult = new RDFPlainLiteral(resultValue, resultLanguage);
                #endregion
            }
            catch { /* Just a no-op, since type errors are normal when trying to face variable's bindings */ }

            return expressionResult;
        }
        #endregion
    }
}