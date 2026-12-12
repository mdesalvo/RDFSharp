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
    /// RDFStrAfterExpression represents a string "after" function to be applied on a query results table.
    /// </summary>
    public sealed class RDFStrAfterExpression : RDFExpression
    {
        #region Ctors
        /// <summary>
        /// Builds a string "after" function with given arguments
        /// </summary>
        public RDFStrAfterExpression(RDFExpression leftArgument, RDFExpression rightArgument) : base(leftArgument, rightArgument) { }

        /// <summary>
        /// Builds a string "after" function with given arguments
        /// </summary>
        public RDFStrAfterExpression(RDFExpression leftArgument, RDFVariable rightArgument) : base(leftArgument, rightArgument) { }

        /// <summary>
        /// Builds a string "after" function with given arguments
        /// </summary>
        public RDFStrAfterExpression(RDFVariable leftArgument, RDFExpression rightArgument) : base(leftArgument, rightArgument) { }

        /// <summary>
        /// Builds a string "after" function with given arguments
        /// </summary>
        public RDFStrAfterExpression(RDFVariable leftArgument, RDFVariable rightArgument) : base(leftArgument, rightArgument) { }
        #endregion

        #region Interfaces
        /// <summary>
        /// Gives the string representation of the string "after" function
        /// </summary>
        public override string ToString()
            => ToString(RDFModelUtilities.EmptyNamespaceList);
        internal override string ToString(List<RDFNamespace> prefixes)
        {
            StringBuilder sb = new StringBuilder();

            //(STRAFTER(L,R))
            sb.Append("(STRAFTER(");
            if (LeftArgument is RDFExpression expLeftArgument)
                sb.Append(expLeftArgument.ToString(prefixes));
            else
                sb.Append(RDFQueryPrinter.PrintPatternMember((RDFPatternMember)LeftArgument, prefixes));
            sb.Append(", ");
            if (RightArgument is RDFExpression expRightArgument)
                sb.Append(expRightArgument.ToString(prefixes));
            else
                sb.Append(RDFQueryPrinter.PrintPatternMember((RDFPatternMember)RightArgument, prefixes));
            sb.Append("))");

            return sb.ToString();
        }
        #endregion

        #region Methods
        /// <summary>
        /// Applies the string "after" function on the given datarow
        /// </summary>
        internal override RDFPatternMember ApplyExpression(RDFTableRow row)
        {
            RDFPlainLiteral expressionResult = null;

            #region Guards
            if (LeftArgument is RDFVariable && !row.HasColumn(LeftArgument.ToString()))
                return null;
            if (RightArgument is RDFVariable && !row.HasColumn(RightArgument.ToString()))
                return null;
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
                RDFPatternMember rightArgumentPMember;
                if (RightArgument is RDFExpression rightArgumentExpression)
                    rightArgumentPMember = rightArgumentExpression.ApplyExpression(row);
                else
                    rightArgumentPMember = row.GetPatternMember(RightArgument.ToString());
                #endregion

                #region Calculate Result
                //Both arguments keep their language: SPARQL STRAFTER propagates the source's language tag onto
                //the (non-empty) result while the needle's tag decides whether the two arguments are compatible
                RDFPlainLiteral sourcePLit = AsWorkingPlainLiteral(leftArgumentPMember);
                RDFPlainLiteral needlePLit = AsWorkingPlainLiteral(rightArgumentPMember);
                if (sourcePLit == null || needlePLit == null)
                    return null;

                //A language-tagged needle is compatible only with a source of the same language (SPARQL 17.4.3.1.2):
                //searching "b"@cy inside "abc" or "abc"@en is a type error
                if (needlePLit.HasLanguage() && !string.Equals(needlePLit.Language, sourcePLit.Language, StringComparison.Ordinal))
                    return null;

                //Locate the first occurrence of the needle inside the source (ordinal, as in SPARQL string ops)
                int needleIndex = sourcePLit.Value.IndexOf(needlePLit.Value, StringComparison.Ordinal);

                //Not found => empty PLAIN literal (no language), per SPARQL semantics
                if (needleIndex < 0)
                    expressionResult = new RDFPlainLiteral(string.Empty);
                //Found (including the empty-needle case at index 0 => whole source) => substring after it, carrying the source language
                else
                    expressionResult = new RDFPlainLiteral(sourcePLit.Value.Substring(needleIndex + needlePLit.Value.Length), sourcePLit.Language);
                #endregion
            }
            catch { /* Just a no-op, since type errors are normal when trying to face variable's bindings */ }

            return expressionResult;
        }

        /// <summary>
        /// Reduces an evaluated argument to the plain literal the string function works on (resource/plain/typed-string
        /// only), preserving its language tag; any other binding shape yields null (binding error).
        /// </summary>
        private static RDFPlainLiteral AsWorkingPlainLiteral(RDFPatternMember argumentPMember)
        {
            switch (argumentPMember)
            {
                case RDFResource _:
                    return new RDFPlainLiteral(argumentPMember.ToString());
                case RDFPlainLiteral plainLiteral:
                    return plainLiteral;
                case RDFTypedLiteral typedLiteral when typedLiteral.HasStringDatatype():
                    return new RDFPlainLiteral(typedLiteral.Value);
                default:
                    return null;
            }
        }
        #endregion
    }
}