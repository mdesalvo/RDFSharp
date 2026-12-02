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

namespace RDFSharp.Query
{
    /// <summary>
    /// RDFLoadOperation is the SPARQL "LOAD" operation implementation
    /// </summary>
    public sealed class RDFLoadOperation : RDFOperation
    {
        #region Properties
        /// <summary>
        /// Flag indicating that the operation will hide errors from the SPARQL UPDATE endpoint
        /// </summary>
        public bool IsSilent { get; internal set; }

        /// <summary>
        /// Represents the Uri of the remote graph from which RDF data will be fetched
        /// </summary>
        public Uri FromContext { get; internal set; }

        /// <summary>
        /// Represents the Uri of the graph into which RDF data will be inserted
        /// </summary>
        public Uri ToContext { get; internal set; }
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a LOAD operation for the given remote graph Uri
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public RDFLoadOperation(Uri fromContext)
            => FromContext = CheckGraphIri(fromContext, nameof(fromContext)) ?? throw new RDFQueryException("Cannot create RDFLoadOperation because given \"fromContext\" parameter is null.");
        #endregion

        #region Interfaces
        /// <summary>
        /// Gives the string representation of the LOAD operation
        /// </summary>
        public override string ToString()
            => RDFOperationPrinter.PrintLoadOperation(this);
        #endregion

        #region Methods
        /// <summary>
        /// Parses the given SPARQL UPDATE string into an RDFLoadOperation.
        /// </summary>
        /// <exception cref="RDFQueryException">When the string is not a syntactically valid LOAD operation.</exception>
        public static RDFLoadOperation FromString(string loadOperation, RDFQueryOptions queryOptions = null)
        {
            RDFOperation parsedOperation = RDFOperationParserFactory.ParseOperation(loadOperation, queryOptions);

            //The factory dispatches on the operation form: enforce that the parsed operation is indeed a LOAD
            if (parsedOperation is RDFLoadOperation parsedLoadOperation)
                return parsedLoadOperation;

            throw new RDFQueryException("Cannot parse LOAD operation because the given command represents a different SPARQL UPDATE operation (" + parsedOperation.GetType().Name + ")");
        }

        /// <summary>
        /// Sets the context of the graph into which RDF data will be inserted
        /// </summary>
        public RDFLoadOperation SetContext(Uri toContext)
        {
            ToContext = CheckGraphIri(toContext, nameof(toContext));
            return this;
        }

        /// <summary>
        /// Sets the operation as silent, so that errors will not be delivered to the application
        /// </summary>
        public RDFLoadOperation Silent()
        {
            IsSilent = true;
            return this;
        }
        #endregion
    }
}