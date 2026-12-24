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

namespace RDFSharp.Query
{
    /// <summary>
    /// RDFQueryEnums represents a collector for all the enumerations used by the "RDFSharp.Query" namespace
    /// </summary>
    public static class RDFQueryEnums
    {
        /// <summary>
        /// RDFOrderByFlavors represents an enumeration for possible directions of query results ordering on a given variable.
        /// </summary>
        public enum RDFOrderByFlavors
        {
            /// <summary>
            /// Orders SPARQL results in ascending mode on the selected variable
            /// </summary>
            ASC = 1,
            /// <summary>
            /// Orders SPARQL results in descending mode on the selected variable
            /// </summary>
            DESC = 2
        }

        /// <summary>
        /// RDFLanguageDirections represents an enumeration for possible directions of a plainliteral's language tag.
        /// </summary>
        public enum RDFLanguageDirections
        {
            /// <summary>
            /// Left-to-Right
            /// </summary>
            LTR = 1,
            /// <summary>
            /// Right-to-Left
            /// </summary>
            RTL = 2
        }

        /// <summary>
        /// RDFComparisonFlavors represents an enumeration for possible comparison modes between two patten members.
        /// </summary>
        public enum RDFComparisonFlavors
        {
            /// <summary>
            /// Represents the less-or-equal comparison operator
            /// </summary>
            LessOrEqualThan = 1,
            /// <summary>
            /// Represents the less comparison operator
            /// </summary>
            LessThan = 2,
            /// <summary>
            /// Represents the equal comparison operator
            /// </summary>
            EqualTo = 3,
            /// <summary>
            /// Represents the not-equal comparison operator
            /// </summary>
            NotEqualTo = 4,
            /// <summary>
            /// Represents the greater comparison operator
            /// </summary>
            GreaterThan = 5,
            /// <summary>
            /// Represents the greater-or-equal comparison operator
            /// </summary>
            GreaterOrEqualThan = 6
        }

        /// <summary>
        /// RDFTermKinds represents an enumeration for the kinds of term, which tell apart the terms written with the same text (e.g. the IRI ex:a and the literal "ex:a")
        /// </summary>
        internal enum RDFTermKinds
        {
            /// <summary>
            /// IRI or blank node, including the name of a graph
            /// </summary>
            Resource = 1,
            /// <summary>
            /// Literal without language and datatype
            /// </summary>
            PlainLiteral = 2,
            /// <summary>
            /// Literal with language
            /// </summary>
            LanguageLiteral = 3,
            /// <summary>
            /// Literal with datatype
            /// </summary>
            TypedLiteral = 4,
            /// <summary>
            /// Variable
            /// </summary>
            Variable = 5
        }

        /// <summary>
        /// RDFPropertyPathStepKinds represents an enumeration for the node kinds of a SPARQL property path step tree.
        /// </summary>
        public enum RDFPropertyPathStepKinds
        {
            /// <summary>
            /// A single predicate IRI (the atomic step)
            /// </summary>
            Link = 1,
            /// <summary>
            /// An ordered composition of sub-paths (SPARQL /)
            /// </summary>
            Sequence = 2,
            /// <summary>
            /// A union of sub-paths (SPARQL |)
            /// </summary>
            Alternative = 3,
            /// <summary>
            /// One hop over any predicate not in the given set (SPARQL !)
            /// </summary>
            NegatedPropertySet = 4
        }

        /// <summary>
        /// RDFPropertyPathStepCardinalities represents an enumeration for possible cardinality constraints on a property path step.
        /// </summary>
        public enum RDFPropertyPathStepCardinalities
        {
            /// <summary>
            /// The path step is traversed exactly once (default)
            /// </summary>
            ExactlyOne = 1,
            /// <summary>
            /// The path step is traversed zero or one times (SPARQL ?)
            /// </summary>
            ZeroOrOne = 2,
            /// <summary>
            /// The path step is traversed one or more times — transitive closure (SPARQL +)
            /// </summary>
            OneOrMore = 3,
            /// <summary>
            /// The path step is traversed zero or more times — reflexive-transitive closure (SPARQL *)
            /// </summary>
            ZeroOrMore = 4
        }

        /// <summary>
        /// RDFMinMaxAggregatorFlavors represents an enumeration for supported flavors of MIN/MAX aggregators
        /// </summary>
        public enum RDFMinMaxAggregatorFlavors
        {
            /// <summary>
            /// MIN/MAX aggregator suitable for working on columns with numeric typedliteral values
            /// </summary>
            Numeric = 1,
            /// <summary>
            /// MIN/MAX aggregator suitable for working on columns with generic values
            /// </summary>
            String = 2
        }

        /// <summary>
        /// RDFSPARQLEndpointQueryErrorBehaviors represents an enumeration for possible handling behaviors of SPARQL endpoint query errors
        /// </summary>
        public enum RDFSPARQLEndpointQueryErrorBehaviors
        {
            /// <summary>
            /// An exception will be delivered to the application
            /// </summary>
            ThrowException = 1,
            /// <summary>
            /// An empty SPARQL result will be delivered to the application
            /// </summary>
            GiveEmptyResult = 2
        }

        /// <summary>
        /// RDFSPARQLEndpointAuthorizationTypes represents an enumeration for possible authorization header types to be sent to a SPARQL endpoint
        /// </summary>
        public enum RDFSPARQLEndpointAuthorizationTypes
        {
            /// <summary>
            /// No authorization header will be sent to the SPARQL endpoint
            /// </summary>
            None = 0,
            /// <summary>
            /// Basic authorization header will be sent to the SPARQL endpoint
            /// </summary>
            Basic = 1,
            /// <summary>
            /// Bearer authorization header will be sent to the SPARQL endpoint
            /// </summary>
            Bearer = 2
        }

        /// <summary>
        /// RDFSPARQLEndpointQueryMethods represents an enumeration for possible HTTP methods of SPARQL endpoint query
        /// </summary>
        public enum RDFSPARQLEndpointQueryMethods
        {
            /// <summary>
            /// SPARQL endpoint will be contacted with HTTP/GET
            /// </summary>
            Get = 1,
            /// <summary>
            /// SPARQL endpoint will be contacted with HTTP/POST
            /// </summary>
            Post = 2
        }

        /// <summary>
        /// RDFSPARQLEndpointOperationContentTypes represents an enumeration for supported Content-Type headers to be sent for SPARQL UPDATE operations
        /// </summary>
        public enum RDFSPARQLEndpointOperationContentTypes
        {
            /// <summary>
            /// Posts the SPARQL UPDATE operation with "application/sparql-update" Content-Type header
            /// </summary>
            Sparql_Update = 1,
            /// <summary>
            /// Posts the SPARQL UPDATE operation with "application/x-www-form-urlencoded" Content-Type header
            /// </summary>
            X_WWW_FormUrlencoded = 2
        }

        /// <summary>
        /// RDFClearOperationFlavor represents an enumeration for supported flavors of implicit SPARQL CLEAR operation
        /// </summary>
        public enum RDFClearOperationFlavor
        {
            /// <summary>
            /// Indicates to remove only triples belonging to the default graph
            /// </summary>
            DEFAULT = 0,
            /// <summary>
            /// Indicates to remove only triples belonging to the named graphs
            /// </summary>
            NAMED = 1,
            /// <summary>
            /// Indicates to remove only triples belonging to the both default and named graphs
            /// </summary>
            ALL = 2
        }

        /// <summary>
        /// Represents an enumeration for the set of built-in Egenhofer spatial relations
        /// </summary>
        public enum RDFGeoEgenhoferRelations
        {
            /// <summary>
            /// geof:ehEquals
            /// </summary>
            Equals = 1,
            /// <summary>
            /// geof:ehDisjoint
            /// </summary>
            Disjoint = 2,
            /// <summary>
            /// geof:ehMeet
            /// </summary>
            Meet = 3,
            /// <summary>
            /// geof:ehOverlap
            /// </summary>
            Overlap = 4,
            /// <summary>
            /// geof:ehCovers
            /// </summary>
            Covers = 5,
            /// <summary>
            /// geof:ehCoveredBy
            /// </summary>
            CoveredBy = 6,
            /// <summary>
            /// geof:ehInside
            /// </summary>
            Inside = 7,
            /// <summary>
            /// geof:ehContains
            /// </summary>
            Contains = 8
        }

        /// <summary>
        /// RDFBinaryOperatorType represents an enumeration for supported SPARQL algebra binary operators
        /// </summary>
        public enum RDFBinaryOperatorType
        {
            /// <summary>
            /// SPARQL UNION operator
            /// </summary>
            Union = 1,
            /// <summary>
            /// SPARQL MINUS operator
            /// </summary>
            Minus = 2
        }

        /// <summary>
        /// Represents an enumeration for the set of built-in Region-Connected-Calculus-8 spatial relations
        /// </summary>
        public enum RDFGeoRCC8Relations
        {
            /// <summary>
            /// geosf:rcc8dc    -> geof:relate("FFTFFTTTT")
            /// </summary>
            RCC8DC = 1,
            /// <summary>
            /// geosf:rcc8dc    -> geof:relate("FFTFTTTTT")
            /// </summary>
            RCC8EC = 2,
            /// <summary>
            /// geosf:rcc8po    -> geof:relate("TTTTTTTTT")
            /// </summary>
            RCC8PO = 3,
            /// <summary>
            /// geosf:rcc8tppi  -> geof:relate("TTTFTTFFT")
            /// </summary>
            RCC8TPPI = 4,
            /// <summary>
            /// geosf:rcc8tpp   -> geof:relate("TFFTTFTTT")
            /// </summary>
            RCC8TPP = 5,
            /// <summary>
            /// geosf:rcc8ntpp  -> geof:relate("TFFTFFTTT")
            /// </summary>
            RCC8NTPP = 6,
            /// <summary>
            /// geosf:rcc8ntppi -> geof:relate("TTTFFTFFT")
            /// </summary>
            RCC8NTPPI = 7,
            /// <summary>
            /// geosf:rcc8eq    -> geof:relate("TFFFTFFFT")
            /// </summary>
            RCC8EQ = 8
        }
    }
}