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
using RDFSharp.Model;

namespace RDFSharp.Query
{
    /// <summary>
    /// RDFFilter represents a filter to be applied on a query results table: the SPARQL FILTER constraint, keeping a
    /// row when the effective boolean value of its <see cref="Expression"/> is true.
    /// </summary>
    public sealed class RDFFilter : RDFPatternGroupMember
    {
        #region Properties
        /// <summary>
        /// Expression whose effective boolean value decides whether a row is kept
        /// </summary>
        public RDFExpression Expression { get; internal set; }
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a filter keeping the rows on which the effective boolean value of the given expression is true
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public RDFFilter(RDFExpression expression)
            //SPARQL accepts any expression as a constraint (FILTER(?active), FILTER(STRLEN(?name))): its effective boolean value decides
            => Expression = expression ?? throw new RDFQueryException("Cannot create RDFFilter because given \"expression\" parameter is null.");
        #endregion

        #region Interfaces
        /// <summary>
        /// Gives the string representation of the filter
        /// </summary>
        public override string ToString()
            => ToString(RDFModelUtilities.EmptyNamespaceList);
        internal string ToString(List<RDFNamespace> prefixes)
            => $"FILTER ( {Expression.ToString(prefixes)} )";
        #endregion

        #region Methods
        /// <summary>
        /// Applies the filter on the given table row
        /// </summary>
        internal bool ApplyFilter(RDFTableRow row, bool applyNegation)
        {
            //SPARQL keeps the row when the effective boolean value of the expression is true: false and errors drop it
            RDFPatternMember expressionResult = Expression.ApplyExpression(row);
            bool keepRow = RDFModelUtilities.GetEffectiveBooleanValue(expressionResult) ?? false;

            //Apply the eventual negation
            if (applyNegation)
                keepRow = !keepRow;

            return keepRow;
        }
        #endregion
    }
}