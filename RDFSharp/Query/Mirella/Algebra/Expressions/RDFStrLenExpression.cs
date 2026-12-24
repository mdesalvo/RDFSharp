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
using System.Linq;
using System.Text;
using RDFSharp.Model;

namespace RDFSharp.Query
{
    /// <summary>
    /// RDFStrLenExpression represents a string length function to be applied on a query results table.
    /// </summary>
    public sealed class RDFStrLenExpression : RDFExpression
    {
        #region Ctors
        /// <summary>
        /// Builds a string length function with given arguments
        /// </summary>
        public RDFStrLenExpression(RDFExpression leftArgument) : base(leftArgument, null as RDFExpression) { }

        /// <summary>
        /// Builds a string length function with given arguments
        /// </summary>
        public RDFStrLenExpression(RDFVariable leftArgument) : base(leftArgument, null as RDFExpression) { }
        #endregion

        #region Interfaces
        /// <summary>
        /// Gives the string representation of the string length function
        /// </summary>
        public override string ToString()
            => ToString(RDFModelUtilities.EmptyNamespaceList);
        internal override string ToString(List<RDFNamespace> prefixes)
        {
            StringBuilder sb = new StringBuilder();

            //(STRLEN(L))
            sb.Append("(STRLEN(");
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
        /// Applies the string length function on the given datarow
        /// </summary>
        internal override RDFPatternMember ApplyExpression(RDFTableRow row)
        {
            RDFTypedLiteral expressionResult = null;

            #region Guards
            if (LeftArgument is RDFVariable && !row.HasColumn(LeftArgument.ToString()))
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
                #endregion

                #region Calculate Result
                //Only a term with a textual form has a length: a number or a date leaves the result unbound
                string measuredText = null;
                switch (leftArgumentPMember)
                {
                    case RDFResource _:
                        measuredText = leftArgumentPMember.ToString();
                        break;
                    case RDFPlainLiteral leftArgumentPMemberPLiteral:
                        measuredText = leftArgumentPMemberPLiteral.Value;
                        break;
                    case RDFTypedLiteral leftArgumentPMemberTLiteral when leftArgumentPMemberTLiteral.HasStringDatatype():
                        measuredText = leftArgumentPMemberTLiteral.Value;
                        break;
                }

                //An emoji or a rare ideogram is 1 character written with 2 UTF-16 units: leaving out the second unit counts it once
                if (measuredText != null)
                {
                    int charactersCount = measuredText.Count(utf16Unit => !char.IsLowSurrogate(utf16Unit));
                    expressionResult = new RDFTypedLiteral($"{charactersCount}", RDFModelEnums.RDFDatatypes.XSD_INTEGER);
                }
                #endregion
            }
            catch { /* Just a no-op, since type errors are normal when trying to face variable's bindings */ }

            return expressionResult;
        }
        #endregion
    }
}