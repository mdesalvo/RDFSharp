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

namespace RDFSharp.Model
{
    /// <summary>
    /// RDFNamespace represents a generic namespace in the RDF model.
    /// </summary>
    public sealed class RDFNamespace : IEquatable<RDFNamespace>
    {
        #region Properties
        /// <summary>
        /// Prefix representation of the namespace (e.g: rdfs)
        /// </summary>
        public string NamespacePrefix { get; internal set; }

        /// <summary>
        /// Uri representation of the namespace (e.g: http://www.w3.org/2000/01/rdf-schema#)
        /// </summary>
        public Uri NamespaceUri { get; internal set; }

        /// <summary>
        /// Uri dereference representation of the namespace (e.g: http://www.w3.org/2000/01/rdf-schema#)
        /// </summary>
        public Uri DereferenceUri { get; internal set; }

        /// <summary>
        /// Unique representation of the namespace
        /// </summary>
        internal long NamespaceID { get; }

        /// <summary>
        /// Flag indicating that the namespace is temporary
        /// </summary>
        internal bool IsTemporary { get; set; }

        /// <summary>
        /// Flag indicating that the namespace is reserved (cannot be removed)
        /// </summary>
        internal bool IsReserved { get; set; }
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a namespace with given prefix and Uri
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public RDFNamespace(string prefix, string uri)
        {
            #region Guards
            if (string.IsNullOrWhiteSpace(prefix))
                throw new RDFModelException("Cannot create RDFNamespace because \"prefix\" parameter is null or empty");
            if (string.IsNullOrWhiteSpace(uri))
                throw new RDFModelException("Cannot create RDFNamespace because \"uri\" parameter is null or empty");
            #endregion

            //The prefix must follow the prefix grammar of Turtle, TriG and SPARQL, which also admits the NCName prefixes
            //that RDF/XML documents declare in practice (such as "j.0", written by Jena)
            string finalPrefix = prefix.Trim();
            if (!RDFModelUtilities.FollowsPrefixGrammar(finalPrefix))
                throw new RDFModelException("Cannot create RDFNamespace because \"prefix\" parameter contains unallowed characters");

            //"bnode" introduces blank node labels and "xmlns" declares XML namespaces, so neither may name a namespace
            if (string.Equals(finalPrefix, "bnode", StringComparison.OrdinalIgnoreCase) || string.Equals(finalPrefix, "xmlns", StringComparison.OrdinalIgnoreCase))
                throw new RDFModelException("Cannot create RDFNamespace because \"prefix\" parameter cannot be \"bnode\" or \"xmlns\"");

            //Uri must be absolute and cannot start with "bnode:" or "xmlns:"
            Uri finalUri = RDFModelUtilities.GetUriFromString(uri.Trim())
                            ?? throw new RDFModelException("Cannot create RDFNamespace because \"uri\" parameter is not a valid Uri");
            if (finalUri.OriginalString.StartsWith("bnode", StringComparison.OrdinalIgnoreCase) || finalUri.OriginalString.StartsWith("xmlns", StringComparison.OrdinalIgnoreCase))
                throw new RDFModelException("Cannot create RDFNamespace because \"uri\" parameter cannot start with \"bnode:\" or \"xmlns:\"");

            NamespacePrefix = finalPrefix;
            NamespaceUri = finalUri;
            DereferenceUri = finalUri;
            NamespaceID = RDFModelUtilities.CreateHash(ToString());
        }
        #endregion

        #region Interfaces
        /// <summary>
        /// Gives the string representation of the namespace
        /// </summary>
        public override string ToString()
            => NamespaceUri.OriginalString;

        /// <summary>
        /// Performs the equality comparison between two namespaces
        /// </summary>
        public bool Equals(RDFNamespace other)
            => other != null && NamespaceID.Equals(other.NamespaceID);

        /// <summary>
        /// Performs the equality comparison between two namespaces
        /// </summary>
        public override bool Equals(object other)
            => other is RDFNamespace ns && NamespaceID == ns.NamespaceID;

        /// <summary>
        /// Calculates the hashcode of this namespace
        /// </summary>
        public override int GetHashCode()
            => NamespaceID.GetHashCode();
        #endregion

        #region Methods
        /// <summary>
        /// Sets the Uri for dereferencing the namespace when invoked as RDF representation
        /// </summary>
        public RDFNamespace SetDereferenceUri(Uri dereferenceUri)
        {
            if (dereferenceUri?.IsAbsoluteUri == true
                 && !dereferenceUri.OriginalString.StartsWith("bnode:", StringComparison.OrdinalIgnoreCase)
                 && !dereferenceUri.OriginalString.StartsWith("xmlns:", StringComparison.OrdinalIgnoreCase))
            {
                DereferenceUri = dereferenceUri;
            }
            return this;
        }

        /// <summary>
        /// Sets or unsets this namespace as temporary
        /// </summary>
        internal RDFNamespace SetTemporary(bool temporary)
        {
            IsTemporary = temporary;
            return this;
        }

        /// <summary>
        /// Sets or unsets this namespace as reserved
        /// </summary>
        internal RDFNamespace SetReserved(bool reserved)
        {
            IsReserved = reserved;
            return this;
        }
        #endregion
    }
}