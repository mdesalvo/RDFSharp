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
using System.Globalization;
using RDFSharp.Query;

namespace RDFSharp.Model
{
    /// <summary>
    /// RDFBoundFacet represents a constraint requiring the values of a literal to respect a lower or upper bound
    /// </summary>
    public abstract class RDFBoundFacet : RDFFacet
    {
        #region Properties
        /// <summary>
        /// Bound required by the facet, as a typed literal
        /// </summary>
        public RDFTypedLiteral Bound { get; }

        /// <summary>
        /// Bound to compare with the exact numbers: a bound given as a double counts here as the decimal number it writes
        /// </summary>
        private RDFTypedLiteral ExactBound { get; }

        /// <summary>
        /// Bound required by the facet, as a double (NaN when it cannot be read as a double)
        /// </summary>
        private protected double NumericBound { get; }
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a facet requiring the given numeric bound
        /// </summary>
        internal RDFBoundFacet(double bound)
            : this(new RDFTypedLiteral(Convert.ToString(bound, CultureInfo.InvariantCulture), RDFModelEnums.RDFDatatypes.XSD_DOUBLE)) { }

        /// <summary>
        /// Builds a facet requiring the given bound
        /// </summary>
        internal RDFBoundFacet(RDFTypedLiteral bound)
        {
            if (bound == null)
                throw new RDFModelException("Cannot create RDFBoundFacet because given \"bound\" parameter is null.");
            //A string or a boolean gives the values nothing to be greater or less than
            if (!HasOrderedDatatype(bound))
                throw new RDFModelException("Cannot create RDFBoundFacet because given \"bound\" parameter is not a number, a date, a time nor a duration.");

            Bound = bound;

            //A comparison between doubles would round the integers beyond 2^53. A double that no decimal can hold, like INF, stays as it is
            ExactBound = IsFloatingPoint(bound) && decimal.TryParse(bound.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal exactBound)
                ? new RDFTypedLiteral(Convert.ToString(exactBound, CultureInfo.InvariantCulture), RDFModelEnums.RDFDatatypes.XSD_DECIMAL)
                : bound;

            NumericBound = RDFModelUtilities.TryParseFloatingPoint(bound.Value, out double numericBound) ? numericBound : double.NaN;
        }
        #endregion

        #region Methods
        /// <summary>
        /// Checks if the given literal is a number, a date, a time or a duration
        /// </summary>
        internal static bool HasOrderedDatatype(RDFTypedLiteral literal)
            => literal.HasDecimalDatatype() || literal.HasDatetimeDatatype() || literal.HasTimespanDatatype();

        /// <summary>
        /// Compares the given literal with the bound (RDFQueryUtilities.ComparisonTypeError when they have no order)
        /// </summary>
        private protected int CompareWithBound(RDFTypedLiteral literal)
        {
            int comparison = GetComparison(literal);

            //A number written in a datatype without an order, like xsd:string, is still a number: the datatype of the bound tells how to read it
            if (comparison == RDFQueryUtilities.ComparisonTypeError
                 && RDFModelUtilities.ValidateTypedLiteral(literal.Value, Bound.Datatype.TargetDatatype).Item1)
            {
                comparison = GetComparison(new RDFTypedLiteral(literal.Value, Bound.Datatype.TargetDatatype));
            }

            return comparison;

            #region Utilities
            int GetComparison(RDFTypedLiteral comparableLiteral)
                => RDFQueryUtilities.CompareRDFPatternMembers(comparableLiteral, IsFloatingPoint(comparableLiteral) ? Bound : ExactBound);
            #endregion
        }

        /// <summary>
        /// Checks if the given literal is an approximate number (xsd:double or xsd:float)
        /// </summary>
        private static bool IsFloatingPoint(RDFTypedLiteral literal)
            => literal.Datatype.TargetDatatype == RDFModelEnums.RDFDatatypes.XSD_DOUBLE
                || literal.Datatype.TargetDatatype == RDFModelEnums.RDFDatatypes.XSD_FLOAT;
        #endregion
    }
}