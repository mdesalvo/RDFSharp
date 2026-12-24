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
using RDFSharp.Query;

namespace RDFSharp.Model
{
    /// <summary>
    /// RDFResource represents a generic resource in the RDF model.
    /// </summary>
    public class RDFResource : RDFPatternMember
    {
        #region Properties
        /// <summary>
        /// Uri of the resource
        /// </summary>
        public Uri URI { get; internal set; }

        /// <summary>
        /// Flag indicating the resource is blank or not
        /// </summary>
        public bool IsBlank => string.Equals(URI.Scheme, "bnode");

        /// <summary>
        /// Kind of term represented by the resource
        /// </summary>
        internal override RDFQueryEnums.RDFTermKinds TermKind => RDFQueryEnums.RDFTermKinds.Resource;
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a blank resource
        /// </summary>
        public RDFResource() : this($"bnode:{Guid.NewGuid():N}", null) { }

        /// <summary>
        /// Builds a non-blank resource (if starting with "_:" or "bnode:", it builds a blank resource)
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public RDFResource(string uriString) : this(uriString, null) { }

        /// <summary>
        /// Builds a resource (for internal performance purposes)
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        internal RDFResource(string uriString, Dictionary<string, long> hashContext)
        {
            URI = RDFModelUtilities.GetUriFromString(uriString)
                   ?? throw new RDFModelException("Cannot create RDFResource because given \"uriString\" parameter is null or cannot be converted to a valid Uri");

            if (hashContext != null)
            {
                LazyPatternMemberID = new Lazy<long>(() =>
                {
                    uriString = URI.OriginalString;

                    //Cache-Hit
                    if (hashContext.TryGetValue(uriString, out long hashValue))
                        return hashValue;

                    //Cache-Miss
                    hashValue = RDFModelUtilities.CreateHash(uriString);
                    hashContext.Add(uriString, hashValue);
                    return hashValue;
                });
            }
        }
        #endregion

        #region Interfaces
        /// <summary>
        /// Gives the IRI of the resource exactly as it was written
        /// </summary>
        /// <remarks>RDF compares IRIs character by character, so System.Uri's normalized and unescaped form would be another IRI.</remarks>
        public override string ToString() => URI.OriginalString;
        #endregion
    }
}