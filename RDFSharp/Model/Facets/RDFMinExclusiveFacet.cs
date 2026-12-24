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
    /// RDFMinExclusiveFacet represents a constraint requiring the values of a literal to have a minimum lower bound (excluded)
    /// </summary>
    public sealed class RDFMinExclusiveFacet : RDFBoundFacet
    {
        #region Properties
        /// <summary>
        /// Minimum numeric lower bound (excluded) required by the facet (NaN when the bound cannot be read as a double)
        /// </summary>
        public double ExclusiveLowerBound => NumericBound;
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a facet requiring the given exclusive lower bound
        /// </summary>
        public RDFMinExclusiveFacet(double exclusiveLowerBound)
            : base(exclusiveLowerBound) { }

        /// <summary>
        /// Builds a facet requiring the given exclusive lower bound, which can be a number, a date, a time or a duration
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public RDFMinExclusiveFacet(RDFTypedLiteral exclusiveLowerBound)
            : base(exclusiveLowerBound) { }
        #endregion

        #region Methods
        /// <summary>
        /// Gives a graph representation of the MinExclusive facet
        /// </summary>
        public override RDFGraph ToRDFGraph()
            => new RDFGraph(new List<RDFTriple>(1) {
                new RDFTriple(URI, RDFVocabulary.XSD.MIN_EXCLUSIVE, Bound) });

        /// <summary>
        /// Validates the given literal against the MinExclusive facet
        /// </summary>
        public override bool Validate(RDFTypedLiteral literal)
            => CompareWithBound(literal) > 0;
        #endregion
    }
}