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

namespace RDFSharp.Model
{
    /// <summary>
    /// RDFMinInclusiveFacet represents a constraint requiring the values of a literal to have a minimum lower bound (included)
    /// </summary>
    public sealed class RDFMinInclusiveFacet : RDFBoundFacet
    {
        #region Properties
        /// <summary>
        /// Minimum numeric lower bound (included) required by the facet (NaN when the bound cannot be read as a double)
        /// </summary>
        public double InclusiveLowerBound => NumericBound;
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a facet requiring the given inclusive lower bound
        /// </summary>
        public RDFMinInclusiveFacet(double inclusiveLowerBound)
            : base(inclusiveLowerBound) { }

        /// <summary>
        /// Builds a facet requiring the given inclusive lower bound, which can be a number, a date, a time or a duration
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public RDFMinInclusiveFacet(RDFTypedLiteral inclusiveLowerBound)
            : base(inclusiveLowerBound) { }
        #endregion

        #region Methods
        /// <summary>
        /// Gives a graph representation of the MinInclusive facet
        /// </summary>
        public override RDFGraph ToRDFGraph()
            => new RDFGraph(new List<RDFTriple>(1) {
                new RDFTriple(URI, RDFVocabulary.XSD.MIN_INCLUSIVE, Bound) });

        /// <summary>
        /// Validates the given literal against the MinInclusive facet
        /// </summary>
        public override bool Validate(RDFTypedLiteral literal)
            => CompareWithBound(literal) >= 0;
        #endregion
    }
}