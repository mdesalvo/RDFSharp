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
using System.Text;
using RDFSharp.Model;

namespace RDFSharp.Query
{
    /// <summary>
    /// RDFStrDtExpression represents a datatype creator function to be applied on a query results table.
    /// </summary>
    public sealed class RDFStrDtExpression : RDFExpression
    {
        #region Ctors
        /// <summary>
        /// Builds a datatype creator function with given arguments
        /// </summary>
        public RDFStrDtExpression(RDFExpression leftArgument, RDFExpression rightArgument) : base(leftArgument, rightArgument) { }

        /// <summary>
        /// Builds a datatype creator function with given arguments
        /// </summary>
        public RDFStrDtExpression(RDFExpression leftArgument, RDFVariable rightArgument) : base(leftArgument, rightArgument) { }

        /// <summary>
        /// Builds a datatype creator function with given arguments
        /// </summary>
        public RDFStrDtExpression(RDFVariable leftArgument, RDFExpression rightArgument) : base(leftArgument, rightArgument) { }

        /// <summary>
        /// Builds a datatype creator function with given arguments
        /// </summary>
        public RDFStrDtExpression(RDFVariable leftArgument, RDFVariable rightArgument) : base(leftArgument, rightArgument) { }
        #endregion

        #region Interfaces
        /// <summary>
        /// Gives the string representation of the datatype creator function
        /// </summary>
        public override string ToString()
            => ToString(RDFModelUtilities.EmptyNamespaceList);
        internal override string ToString(List<RDFNamespace> prefixes)
        {
            StringBuilder sb = new StringBuilder();

            //(STRDT(L,R))
            sb.Append("(STRDT(");
            if (LeftArgument is RDFExpression expLeftArgument)
                sb.Append(expLeftArgument.ToString(prefixes));
            else
                sb.Append(RDFQueryPrinter.PrintPatternMember((RDFPatternMember)LeftArgument, prefixes));
            sb.Append(", ");
            if (RightArgument is RDFExpression expRightArgument)
                sb.Append(expRightArgument.ToString(prefixes));
            else
                sb.Append(RDFQueryPrinter.PrintPatternMember((RDFPatternMember)RightArgument, prefixes));
            sb.Append("))");

            return sb.ToString();
        }
        #endregion

        #region Methods
        /// <summary>
        /// Applies the datatype creator function on the given datarow
        /// </summary>
        internal override RDFPatternMember ApplyExpression(RDFTableRow row)
        {
            RDFTypedLiteral expressionResult = null;

            #region Guards
            if (LeftArgument is RDFVariable && !row.HasColumn(LeftArgument.ToString()))
                return null;
            if (RightArgument is RDFVariable && !row.HasColumn(RightArgument.ToString()))
                return null;
            #endregion

            try
            {
                #region Evaluate Arguments
                //Evaluate left argument (Expression VS Variable)
                RDFPatternMember leftArgumentPMember;
                if (LeftArgument is RDFExpression leftArgumentExpression)
                    leftArgumentPMember = leftArgumentExpression.ApplyExpression(row);
                else
                    leftArgumentPMember = row.GetPatternMember(LeftArgument.ToString());

                //Evaluate right argument (Expression VS Variable)
                RDFPatternMember rightArgumentPMember;
                if (RightArgument is RDFExpression rightArgumentExpression)
                    rightArgumentPMember = rightArgumentExpression.ApplyExpression(row);
                else
                    rightArgumentPMember = row.GetPatternMember(RightArgument.ToString());
                #endregion

                #region Calculate Result
                //SPARQL types only a simple literal (in RDF 1.1 also an xsd:string one): a language-tagged literal
                //or a literal already carrying another datatype is a type error, as is an UNBOUND argument
                string lexicalForm;
                switch (leftArgumentPMember)
                {
                    //A simple literal gives its value as the lexical form to type
                    case RDFPlainLiteral leftArgumentPMemberPLiteral when !leftArgumentPMemberPLiteral.HasLanguage():
                        lexicalForm = leftArgumentPMemberPLiteral.Value;
                        break;
                    //An xsd:string literal is the RDF 1.1 spelling of a simple literal
                    case RDFTypedLiteral leftArgumentPMemberTLiteral when leftArgumentPMemberTLiteral.Datatype.TargetDatatype == RDFModelEnums.RDFDatatypes.XSD_STRING:
                        lexicalForm = leftArgumentPMemberTLiteral.Value;
                        break;
                    //An IRI is taken as its string, a leniency RDFSharp keeps beyond SPARQL (e.g. to type it as xsd:anyURI)
                    case RDFResource leftArgumentPMemberResource:
                        lexicalForm = leftArgumentPMemberResource.ToString();
                        break;
                    //Any other argument has no lexical form SPARQL lets STRDT retype
                    default:
                        return null;
                }

                //We can proceed only if the given datatype is an IRI and doesn't belong
                //to the ones explicitly involved in the creation of plain literals
                if (rightArgumentPMember is RDFResource rightArgumentPMemberResource
                     && !rightArgumentPMemberResource.Equals(RDFVocabulary.RDF.PLAIN_LITERAL)
                     && !rightArgumentPMemberResource.Equals(RDFVocabulary.RDF.LANG_STRING)
                     && !rightArgumentPMemberResource.Equals(RDFVocabulary.RDF.DIR_LANG_STRING))
                {
                    RDFDatatype rightArgumentPMemberDatatype = RDFDatatypeRegister.GetDatatype(rightArgumentPMemberResource.ToString())
                                                                ?? new RDFDatatype(rightArgumentPMemberResource.URI, RDFModelEnums.RDFDatatypes.RDFS_LITERAL, null);
                    expressionResult = new RDFTypedLiteral(lexicalForm, rightArgumentPMemberDatatype);
                }
                #endregion
            }
            catch { /* Just a no-op, since type errors are normal when trying to face variable's bindings */ }

            return expressionResult;
        }
        #endregion
    }
}