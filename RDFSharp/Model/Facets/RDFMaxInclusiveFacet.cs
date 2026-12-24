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
using RDFSharp.Query;

namespace RDFSharp.Model
{
    /// <summary>
    /// RDFMaxInclusiveFacet represents a constraint requiring the values of a literal to have a maximum upper bound (included)
    /// </summary>
    public sealed class RDFMaxInclusiveFacet : RDFBoundFacet
    {
        #region Properties
        /// <summary>
        /// Maximum numeric upper bound (included) required by the facet (NaN when the bound cannot be read as a double)
        /// </summary>
        public double InclusiveUpperBound => NumericBound;
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a facet requiring the given inclusive upper bound
        /// </summary>
        public RDFMaxInclusiveFacet(double inclusiveUpperBound)
            : base(inclusiveUpperBound) { }

        /// <summary>
        /// Builds a facet requiring the given inclusive upper bound, which can be a number, a date, a time or a duration
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public RDFMaxInclusiveFacet(RDFTypedLiteral inclusiveUpperBound)
            : base(inclusiveUpperBound) { }
        #endregion

        #region Methods
        /// <summary>
        /// Gives a graph representation of the MaxInclusive facet
        /// </summary>
        public override RDFGraph ToRDFGraph()
            => new RDFGraph(new List<RDFTriple>(1) {
                new RDFTriple(URI, RDFVocabulary.XSD.MAX_INCLUSIVE, Bound) });

        /// <summary>
        /// Validates the given literal against the MaxInclusive facet
        /// </summary>
        public override bool Validate(RDFTypedLiteral literal)
        {
            int comparison = CompareWithBound(literal);

            //A value without an order against the bound is refused: its marker is negative and would pass for a value below the bound
            return comparison != RDFQueryUtilities.ComparisonTypeError && comparison <= 0;
        }
        #endregion
    }
}