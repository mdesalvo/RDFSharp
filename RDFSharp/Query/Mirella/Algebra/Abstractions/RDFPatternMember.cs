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
using RDFSharp.Model;

namespace RDFSharp.Query
{
    /// <summary>
    /// RDFPatternMember defines an object which can be member of a pattern
    /// </summary>
    public abstract class RDFPatternMember : RDFExpressionArgument, IEquatable<RDFPatternMember>
    {
        #region Properties
        /// <summary>
        /// Unique identifier of the pattern member
        /// </summary>
        public long PatternMemberID
            => LazyPatternMemberID.Value;

        /// <summary>
        /// Lazy evaluation of the pattern member identifier
        /// </summary>
        protected Lazy<long> LazyPatternMemberID;

        /// <summary>
        /// Kind of term represented by the pattern member
        /// </summary>
        internal abstract RDFQueryEnums.RDFTermKinds TermKind { get; }

        /// <summary>
        /// Key which only the same term has: the identifier alone is shared by the terms written with the same text
        /// </summary>
        internal string TermKey => $"{(int)TermKind}:{PatternMemberID}";
        #endregion

        #region Interfaces
        /// <summary>
        /// Gives the string representation of the pattern member
        /// </summary>
        public override string ToString()
            => string.Empty;

        /// <summary>
        /// Performs the equality comparison between two pattern members
        /// </summary>
        public bool Equals(RDFPatternMember other)
            //Terms written with the same text share the identifier: the kind tells the IRI ex:a from the literal "ex:a"
            => other != null && PatternMemberID == other.PatternMemberID && TermKind == other.TermKind;

        /// <summary>
        /// Performs the equality comparison between two pattern members
        /// </summary>
        public override bool Equals(object other)
            => Equals(other as RDFPatternMember);

        /// <summary>
        /// Calculates the hashcode of this pattern member
        /// </summary>
        public override int GetHashCode()
            => PatternMemberID.GetHashCode();
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a pattern member
        /// </summary>
        internal RDFPatternMember()
            => LazyPatternMemberID = new Lazy<long>(() => RDFModelUtilities.CreateHash(ToString()));
        #endregion
    }
}