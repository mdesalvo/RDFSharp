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
using System.Text;
using RDFSharp.Model;

namespace RDFSharp.Query
{
    /// <summary>
    /// RDFCoalesceExpression represents a string coalesce function to be applied on a query results table.
    /// </summary>
    public sealed class RDFCoalesceExpression : RDFExpression
    {
        #region Ctors
        /// <summary>
        /// Builds a string coalesce function without arguments (it always evaluates to an error)
        /// </summary>
        public RDFCoalesceExpression() : base(null as RDFExpression, null as RDFExpression) { }

        /// <summary>
        /// Builds a string coalesce function with the given single argument
        /// </summary>
        public RDFCoalesceExpression(RDFExpression argument) : base(argument, null as RDFExpression) { }

        /// <summary>
        /// Builds a string coalesce function with the given single argument
        /// </summary>
        public RDFCoalesceExpression(RDFVariable argument) : base(argument, null as RDFExpression) { }

        /// <summary>
        /// Builds a string coalesce function with given arguments
        /// </summary>
        public RDFCoalesceExpression(RDFExpression leftArgument, RDFExpression rightArgument) : base(leftArgument, rightArgument) { }

        /// <summary>
        /// Builds a string coalesce function with given arguments
        /// </summary>
        public RDFCoalesceExpression(RDFExpression leftArgument, RDFVariable rightArgument) : base(leftArgument, rightArgument) { }

        /// <summary>
        /// Builds a string coalesce function with given arguments
        /// </summary>
        public RDFCoalesceExpression(RDFVariable leftArgument, RDFExpression rightArgument) : base(leftArgument, rightArgument) { }

        /// <summary>
        /// Builds a string coalesce function with given arguments
        /// </summary>
        public RDFCoalesceExpression(RDFVariable leftArgument, RDFVariable rightArgument) : base(leftArgument, rightArgument) { }
        #endregion

        #region Interfaces
        /// <summary>
        /// Gives the string representation of the string coalesce function
        /// </summary>
        public override string ToString()
            => ToString(RDFModelUtilities.EmptyNamespaceList);
        internal override string ToString(List<RDFNamespace> prefixes)
        {
            StringBuilder sb = new StringBuilder();

            //(COALESCE(L,R))
            sb.Append("(COALESCE(");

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
        /// Applies the string coalesce function on the given datarow
        /// </summary>
        internal override RDFPatternMember ApplyExpression(RDFTableRow row)
        {
            //COALESCE() has no argument that could evaluate without error: its result is always an error
            if (LeftArgument == null)
                return null;

            try
            {
                #region Evaluate Arguments
                //Evaluate left argument (Expression VS Variable)
                //A variable that is UNBOUND or absent from the solution is an error that COALESCE skips
                RDFPatternMember leftArgumentPMember = null;
                if (LeftArgument is RDFExpression leftArgumentExpression)
                    leftArgumentPMember = leftArgumentExpression.ApplyExpression(row);
                else if (row.HasColumn(LeftArgument.ToString()))
                    leftArgumentPMember = row.GetPatternMember(LeftArgument.ToString());

                //Coalesce left argument
                if (leftArgumentPMember != null)
                    return leftArgumentPMember;

                //The unary form has no right argument to fall back on: the error stands
                if (RightArgument == null)
                    return null;

                //Evaluate right argument (Expression VS Variable)
                //A variable that is UNBOUND or absent from the solution is an error that COALESCE skips
                RDFPatternMember rightArgumentPMember = null;
                if (RightArgument is RDFExpression rightArgumentExpression)
                    rightArgumentPMember = rightArgumentExpression.ApplyExpression(row);
                else if (row.HasColumn(RightArgument.ToString()))
                    rightArgumentPMember = row.GetPatternMember(RightArgument.ToString());

                //Coalesce right argument
                if (rightArgumentPMember != null)
                    return rightArgumentPMember;
                #endregion
            }
            catch { /* Just a no-op, since type errors are normal when trying to face variable's bindings */ }

            //Coalesce null => error
            return null;
        }
        #endregion
    }
}