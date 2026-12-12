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

using RDFSharp.Model;

namespace RDFSharp.Query
{
    /// <summary>
    /// RDFBooleanExpression represents a boolean expression to be applied on a query results table.
    /// </summary>
    public abstract class RDFBooleanExpression : RDFExpression
    {
        #region Ctors
        /// <summary>
        /// Builds a boolean expression with given arguments
        /// </summary>
        protected RDFBooleanExpression(RDFExpression leftArgument, RDFExpression rightArgument)
            : base(leftArgument, rightArgument)
        {
            #region Guards
            if (rightArgument == null)
                throw new RDFQueryException("Cannot create expression because given \"rightArgument\" parameter is null");
            #endregion
        }
        #endregion

        #region Methods
        /// <summary>
        /// Applies the boolean "AND"/"OR" expression on the given datarow, following the SPARQL error rules
        /// </summary>
        internal override RDFPatternMember ApplyExpression(RDFTableRow row)
        {
            //The deciding value is the one that fixes the result alone: "true" for "OR", "false" for "AND".
            //SPARQL 17.2 lets it win over an error of the other operand (T||E=T, E||T=T, F&&E=F, E&&F=F)
            bool decidingValue = this is RDFBooleanOrExpression;

            //A deciding left operand fixes the result, whatever the right operand would give.
            //Operands count by their effective boolean value: a term without one is an error, like the null an expression gives on its own errors
            RDFPatternMember leftOperand = ((RDFExpression)LeftArgument).ApplyExpression(row);
            bool? leftValue = RDFModelUtilities.GetEffectiveBooleanValue(leftOperand);
            if (leftValue == decidingValue)
                return decidingValue ? RDFTypedLiteral.True : RDFTypedLiteral.False;

            //A deciding right operand fixes the result even when the left operand is an error
            RDFPatternMember rightOperand = ((RDFExpression)RightArgument).ApplyExpression(row);
            bool? rightValue = RDFModelUtilities.GetEffectiveBooleanValue(rightOperand);
            if (rightValue == decidingValue)
                return decidingValue ? RDFTypedLiteral.True : RDFTypedLiteral.False;

            //No operand decides: two valid operands give the other value ("false" for "OR", "true" for "AND"), any error makes the whole expression an error
            if (leftValue.HasValue && rightValue.HasValue)
                return decidingValue ? RDFTypedLiteral.False : RDFTypedLiteral.True;
            return null;
        }
        #endregion
    }
}