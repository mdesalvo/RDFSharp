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
using System.Linq;
using System.Threading.Tasks;
using RDFSharp.Model;
using RDFSharp.Store;

namespace RDFSharp.Query
{
    /// <summary>
    /// RDFOperation is the foundation class for modeling SPARQL UPDATE operations
    /// </summary>
    public class RDFOperation : RDFQuery
    {
        #region Properties
        /// <summary>
        /// Templates for SPARQL DELETE operation
        /// </summary>
        internal List<RDFPattern> DeleteTemplates { get; set; }

        /// <summary>
        /// Templates for SPARQL INSERT operation
        /// </summary>
        internal List<RDFPattern> InsertTemplates { get; set; }

        /// <summary>
        /// List of variables carried by the templates of the operation
        /// </summary>
        internal List<RDFVariable> Variables { get; set; }
        #endregion

        #region Ctors
        /// <summary>
        /// Builds an empty operation
        /// </summary>
        internal RDFOperation()
        {
            DeleteTemplates = new List<RDFPattern>();
            InsertTemplates = new List<RDFPattern>();
            Variables = new List<RDFVariable>();
        }
        #endregion

        #region Methods
        /// <summary>
        /// Gives back the given graph IRI after checking that it can be written into the text of an operation
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        internal static Uri CheckGraphIri(Uri graphIri, string parameterName)
        {
            //A graph IRI with a control, a space or one of <>"{}|^`\ would leave its <...> delimiters in the printed
            //operation sent to a SPARQL UPDATE endpoint, turning the rest of the IRI into other operations
            if (graphIri != null && RDFModelUtilities.GetUriFromString(graphIri.OriginalString) == null)
                throw new RDFQueryException($"Cannot use given \"{parameterName}\" parameter because it contains characters that an IRI cannot contain.");
            return graphIri;
        }

        /// <summary>
        /// Applies the operation to the given graph
        /// </summary>
        public RDFOperationResult ApplyToGraph(RDFGraph graph)
            => graph != null ? new RDFOperationEngine().EvaluateOperationOnGraphOrStore(this, graph)
                             : new RDFOperationResult();

        /// <summary>
        /// Asynchronously applies the operation to the given graph
        /// </summary>
        public Task<RDFOperationResult> ApplyToGraphAsync(RDFGraph graph)
            => Task.Run(() => ApplyToGraph(graph));

        /// <summary>
        /// Applies the operation to the given store
        /// </summary>
        public RDFOperationResult ApplyToStore(RDFStore store)
            => store != null ? new RDFOperationEngine().EvaluateOperationOnGraphOrStore(this, store)
                             : new RDFOperationResult();

        /// <summary>
        /// Applies the operation to the given asynchronous store
        /// </summary>
        public Task<RDFOperationResult> ApplyToStoreAsync(RDFStore store)
            => Task.Run(() => ApplyToStore(store));

        /// <summary>
        /// Applies the operation to the given SPARQL UPDATE endpoint
        /// </summary>
        public bool ApplyToSPARQLUpdateEndpoint(RDFSPARQLEndpoint sparqlUpdateEndpoint)
            => ApplyToSPARQLUpdateEndpoint(sparqlUpdateEndpoint, new RDFSPARQLEndpointOperationOptions());

        /// <summary>
        /// Applies the operation to the given SPARQL UPDATE endpoint
        /// </summary>
        public bool ApplyToSPARQLUpdateEndpoint(RDFSPARQLEndpoint sparqlUpdateEndpoint, RDFSPARQLEndpointOperationOptions sparqlUpdateEndpointOperationOptions)
            => sparqlUpdateEndpoint != null && new RDFOperationEngine().EvaluateOperationOnSPARQLUpdateEndpoint(this, sparqlUpdateEndpoint, sparqlUpdateEndpointOperationOptions);

        /// <summary>
        /// Asynchronously applies the operation to the given SPARQL UPDATE endpoint
        /// </summary>
        public Task<bool> ApplyToSPARQLUpdateEndpointAsync(RDFSPARQLEndpoint sparqlUpdateEndpoint)
            => ApplyToSPARQLUpdateEndpointAsync(sparqlUpdateEndpoint, new RDFSPARQLEndpointOperationOptions());

        /// <summary>
        /// Asynchronously applies the operation to the given SPARQL UPDATE endpoint
        /// </summary>
        public Task<bool> ApplyToSPARQLUpdateEndpointAsync(RDFSPARQLEndpoint sparqlUpdateEndpoint, RDFSPARQLEndpointOperationOptions sparqlUpdateEndpointOperationOptions)
            => Task.Run(() => ApplyToSPARQLUpdateEndpoint(sparqlUpdateEndpoint, sparqlUpdateEndpointOperationOptions));
        #endregion

        #region Utilities
        /// <summary>
        /// Adds the given ground pattern to the DELETE templates of the operation
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        internal T AddDeleteGroundTemplate<T>(RDFPattern template) where T : RDFOperation
        {
            #region Guards
            if (template == null)
                throw new RDFQueryException("Cannot add DELETE template to operation because it is null.");
            if (template.Variables.Count > 0)
                throw new RDFQueryException($"Cannot add DELETE template '{template}' to operation because it is not ground: please ensure it does not contain variables.");
            #endregion

            if (!DeleteTemplates.Any(tp => tp.Equals(template)))
                DeleteTemplates.Add(template);

            return (T)this;
        }

        /// <summary>
        /// Adds the given pattern to the DELETE templates of the operation
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        internal T AddDeleteNonGroundTemplate<T>(RDFPattern template) where T : RDFOperation
        {
            #region Guards
            if (template == null)
                throw new RDFQueryException("Cannot add DELETE template to operation because it is null.");
            #endregion

            if (!DeleteTemplates.Any(tp => tp.Equals(template)))
            {
                DeleteTemplates.Add(template);
                CollectVariables(template);
            }

            return (T)this;
        }

        /// <summary>
        /// Adds the given ground pattern to the INSERT templates of the operation
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        internal T AddInsertGroundTemplate<T>(RDFPattern template) where T : RDFOperation
        {
            #region Guards
            if (template == null)
                throw new RDFQueryException("Cannot add INSERT template to operation because it is null.");
            if (template.Variables.Count > 0)
                throw new RDFQueryException($"Cannot add INSERT template '{template}' to operation because it is not ground: please ensure it does not contain variables.");
            #endregion

            if (!InsertTemplates.Any(tp => tp.Equals(template)))
                InsertTemplates.Add(template);

            return (T)this;
        }

        /// <summary>
        /// Adds the given pattern to the INSERT templates of the operation
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        internal T AddInsertNonGroundTemplate<T>(RDFPattern template) where T : RDFOperation
        {
            #region Guards
            if (template == null)
                throw new RDFQueryException("Cannot add INSERT template to operation because it is null.");
            #endregion

            if (!InsertTemplates.Any(tp => tp.Equals(template)))
            {
                InsertTemplates.Add(template);
                CollectVariables(template);
            }

            return (T)this;
        }

        /// <summary>
        /// Adds the given prefix declaration to the operation
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        internal new T AddPrefix<T>(RDFNamespace prefix) where T : RDFOperation
        {
            #region Guards
            if (prefix == null)
                throw new RDFQueryException("Cannot add prefix to operation because it is null.");
            #endregion

            if (!Prefixes.Any(p => p.Equals(prefix)))
                Prefixes.Add(prefix);

            return (T)this;
        }

        /// <summary>
        /// Adds the given pattern group to the body of the operation
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        internal new T AddPatternGroup<T>(RDFPatternGroup patternGroup) where T : RDFOperation
        {
            #region Guards
            if (patternGroup == null)
                throw new RDFQueryException("Cannot add pattern group to operation because it is null.");
            #endregion

            if (!GetPatternGroups().Any(q => q.Equals(patternGroup)))
                QueryMembers.Add(patternGroup);

            return (T)this;
        }

        /// <summary>
        /// Adds the given modifier to the operation
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        internal new T AddModifier<T>(RDFDistinctModifier modifier) where T : RDFOperation
        {
            #region Guards
            if (modifier == null)
                throw new RDFQueryException("Cannot add modifier to operation because it is null.");
            #endregion

            if (!GetModifiers().Any(m => m is RDFDistinctModifier))
                QueryMembers.Add(modifier);

            return (T)this;
        }

        /// <summary>
        /// Adds the given subquery to the operation
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        internal new T AddSubQuery<T>(RDFSelectQuery subQuery) where T : RDFOperation
        {
            #region Guards
            if (subQuery == null)
                throw new RDFQueryException("Cannot add sub query to operation because it is null.");
            #endregion

            if (!GetSubQueries().Any(q => q.Equals(subQuery)))
                QueryMembers.Add(subQuery.SubQuery());

            return (T)this;
        }

        /// <summary>
        /// Collects the variables contained in the given non-ground template
        /// </summary>
        internal void CollectVariables(RDFPattern template)
        {
            //Context
            if (template.Context is RDFVariable ctxVar && !Variables.Any(v => v.Equals(ctxVar)))
                Variables.Add(ctxVar);

            //Subject
            if (template.Subject is RDFVariable subjVar && !Variables.Any(v => v.Equals(subjVar)))
                Variables.Add(subjVar);

            //Predicate
            if (template.Predicate is RDFVariable predVar && !Variables.Any(v => v.Equals(predVar)))
                Variables.Add(predVar);

            //Object
            if (template.Object is RDFVariable objVar && !Variables.Any(v => v.Equals(objVar)))
                Variables.Add(objVar);
        }
        #endregion
    }
}