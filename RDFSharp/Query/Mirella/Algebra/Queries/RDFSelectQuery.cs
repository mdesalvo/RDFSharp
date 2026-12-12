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
using System.Linq;
using System.Threading.Tasks;
using RDFSharp.Model;
using RDFSharp.Store;

namespace RDFSharp.Query
{
    /// <summary>
    /// RDFSelectQuery is the SPARQL "SELECT" query implementation.
    /// </summary>
    public sealed class RDFSelectQuery : RDFQuery
    {
        #region Properties
        /// <summary>
        /// Flag indicating the query to be joined as Optional
        /// </summary>
        internal bool IsOptional { get; set; }

        /// <summary>
        /// Flag indicating that the query is a subquery
        /// </summary>
        internal bool IsSubQuery { get; set; }

        /// <summary>
        /// Graph (an RDFContext or an RDFVariable) of the GRAPH clause in whose scope the subquery is evaluated once per named graph
        /// </summary>
        /// <remarks>Set by the parser for a GRAPH group holding no triple pattern (VALUES, paths, a subquery or nothing), where no pattern can carry the context.</remarks>
        internal RDFPatternMember GraphContext { get; set; }

        /// <summary>
        /// Dictionary of projection variables and associated ordinals
        /// </summary>
        internal Dictionary<RDFVariable, (int, RDFExpression)> ProjectionVars { get; set; }
        #endregion

        #region Ctors
        /// <summary>
        /// Builds an empty SELECT query
        /// </summary>
        public RDFSelectQuery()
            => ProjectionVars = new Dictionary<RDFVariable, (int, RDFExpression)>();
        #endregion

        #region Interfaces
        /// <summary>
        /// Gives the string representation of the SELECT query
        /// </summary>
        public override string ToString()
            => RDFQueryPrinter.PrintSelectQuery(this, 0, false);
        #endregion

        #region Methods
        /// <summary>
        /// Parses the given SPARQL string into an RDFSelectQuery.
        /// </summary>
        /// <exception cref="RDFQueryException">When the string is not a syntactically valid SELECT query.</exception>
        public static RDFSelectQuery FromString(string selectQuery, RDFQueryOptions queryOptions = null)
        {
            RDFQuery parsedQuery = RDFQueryParserFactory.ParseQuery(selectQuery, queryOptions);

            //The factory dispatches on the query form: enforce that the parsed query is indeed a SELECT
            if (parsedQuery is RDFSelectQuery parsedSelectQuery)
                return parsedSelectQuery;

            throw new RDFQueryException("Cannot parse SELECT query because the given command represents a different SPARQL query form (" + parsedQuery.GetType().Name + ")");
        }

        /// <summary>
        /// Adds the given pattern group to the query
        /// </summary>
        public RDFSelectQuery AddPatternGroup(RDFPatternGroup patternGroup)
            => AddPatternGroup<RDFSelectQuery>(patternGroup);

        /// <summary>
        /// Adds the given operator tree to the query
        /// </summary>
        public RDFSelectQuery AddBinaryQueryMember(RDFBinaryQueryMember binaryMember)
            => AddBinaryQueryMember<RDFSelectQuery>(binaryMember);

        /// <summary>
        /// Adds the given SERVICE (federated query) member to the query
        /// </summary>
        public RDFSelectQuery AddService(RDFService service)
            => AddService<RDFSelectQuery>(service);

        /// <summary>
        /// Adds the given variable to the results of the query (it may come from evaluation of an expression, if specified)
        /// </summary>
        public RDFSelectQuery AddProjectionVariable(RDFVariable projectionVariable, RDFExpression projectionExpression=null)
        {
            if (projectionVariable != null && !ProjectionVars.Any(pv => pv.Key.Equals(projectionVariable)))
                ProjectionVars.Add(projectionVariable, (ProjectionVars.Count, projectionExpression));
            return this;
        }

        /// <summary>
        /// Adds the given modifier to the query
        /// </summary>
        public RDFSelectQuery AddModifier(RDFModifier modifier)
        {
            if (modifier != null && CheckModifierIsAcceptable(modifier, allowsDistinct: true))
                QueryMembers.Add(modifier);
            return this;
        }

        /// <summary>
        /// Adds the given filter at the scope of the whole WHERE clause
        /// </summary>
        public RDFSelectQuery AddFilter(RDFFilter filter)
            => AddQueryFilter<RDFSelectQuery>(filter);

        /// <summary>
        /// Sets the trailing query-level inline-data block
        /// </summary>
        public RDFSelectQuery SetValues(RDFValues values)
            => SetValues<RDFSelectQuery>(values);

        /// <summary>
        /// Adds the given prefix declaration to the query
        /// </summary>
        public RDFSelectQuery AddPrefix(RDFNamespace prefix)
            => AddPrefix<RDFSelectQuery>(prefix);

        /// <summary>
        /// Adds the given subquery to the query
        /// </summary>
        public RDFSelectQuery AddSubQuery(RDFSelectQuery subQuery)
            => AddSubQuery<RDFSelectQuery>(subQuery);

        /// <summary>
        /// Applies the query to the given graph
        /// </summary>
        public RDFSelectQueryResult ApplyToGraph(RDFGraph graph)
            => graph != null ? new RDFQueryEngine().EvaluateSelectQuery(this, graph) : new RDFSelectQueryResult();

        /// <summary>
        /// Asynchronously applies the query to the given graph
        /// </summary>
        public Task<RDFSelectQueryResult> ApplyToGraphAsync(RDFGraph graph)
            => Task.Run(() => ApplyToGraph(graph));

        /// <summary>
        /// Applies the query to the given store
        /// </summary>
        public RDFSelectQueryResult ApplyToStore(RDFStore store)
            => store != null ? new RDFQueryEngine().EvaluateSelectQuery(this, store) : new RDFSelectQueryResult();

        /// <summary>
        /// Applies the query to the given asynchronous store
        /// </summary>
        public Task<RDFSelectQueryResult> ApplyToStoreAsync(RDFStore store)
            => Task.Run(() => ApplyToStore(store));

        /// <summary>
        /// Applies the query to the given federation
        /// </summary>
        public RDFSelectQueryResult ApplyToFederation(RDFFederation federation)
            => federation != null ? new RDFQueryEngine().EvaluateSelectQuery(this, federation) : new RDFSelectQueryResult();

        /// <summary>
        /// Asynchronously applies the query to the given federation
        /// </summary>
        public Task<RDFSelectQueryResult> ApplyToFederationAsync(RDFFederation federation)
            => Task.Run(() => ApplyToFederation(federation));

        /// <summary>
        /// Applies the query to the given SPARQL endpoint
        /// </summary>
        public RDFSelectQueryResult ApplyToSPARQLEndpoint(RDFSPARQLEndpoint sparqlEndpoint)
            => ApplyRawToSPARQLEndpoint(ToString(), sparqlEndpoint, new RDFSPARQLEndpointQueryOptions());

        /// <summary>
        /// Applies the query to the given SPARQL endpoint
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public RDFSelectQueryResult ApplyToSPARQLEndpoint(RDFSPARQLEndpoint sparqlEndpoint, RDFSPARQLEndpointQueryOptions sparqlEndpointQueryOptions)
            => ApplyRawToSPARQLEndpoint(ToString(), sparqlEndpoint, sparqlEndpointQueryOptions);

        /// <summary>
        /// Applies the given raw string SELECT query to the given SPARQL endpoint
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public static RDFSelectQueryResult ApplyRawToSPARQLEndpoint(string selectQuery, RDFSPARQLEndpoint sparqlEndpoint)
            => ApplyRawToSPARQLEndpoint(selectQuery, sparqlEndpoint, new RDFSPARQLEndpointQueryOptions());

        /// <summary>
        /// Applies the given raw string SELECT query to the given SPARQL endpoint
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public static RDFSelectQueryResult ApplyRawToSPARQLEndpoint(string selectQuery, RDFSPARQLEndpoint sparqlEndpoint, RDFSPARQLEndpointQueryOptions sparqlEndpointQueryOptions)
            => sparqlEndpoint != null ? (RDFSelectQueryResult)RDFQueryEngine.ApplyRawToSPARQLEndpoint("SELECT", selectQuery, sparqlEndpoint, sparqlEndpointQueryOptions) : new RDFSelectQueryResult();

        /// <summary>
        /// Asynchronously applies the query to the given SPARQL endpoint
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public Task<RDFSelectQueryResult> ApplyToSPARQLEndpointAsync(RDFSPARQLEndpoint sparqlEndpoint)
            => ApplyRawToSPARQLEndpointAsync(ToString(), sparqlEndpoint, new RDFSPARQLEndpointQueryOptions());

        /// <summary>
        /// Asynchronously applies the query to the given SPARQL endpoint
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public Task<RDFSelectQueryResult> ApplyToSPARQLEndpointAsync(RDFSPARQLEndpoint sparqlEndpoint, RDFSPARQLEndpointQueryOptions sparqlEndpointQueryOptions)
            => ApplyRawToSPARQLEndpointAsync(ToString(), sparqlEndpoint, sparqlEndpointQueryOptions);

        /// <summary>
        /// Asynchronously applies the given raw string SELECT query to the given SPARQL endpoint
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public static Task<RDFSelectQueryResult> ApplyRawToSPARQLEndpointAsync(string selectQuery, RDFSPARQLEndpoint sparqlEndpoint)
            => ApplyRawToSPARQLEndpointAsync(selectQuery, sparqlEndpoint, new RDFSPARQLEndpointQueryOptions());

        /// <summary>
        /// Asynchronously applies the given raw string SELECT query to the given SPARQL endpoint
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public static Task<RDFSelectQueryResult> ApplyRawToSPARQLEndpointAsync(string selectQuery, RDFSPARQLEndpoint sparqlEndpoint, RDFSPARQLEndpointQueryOptions sparqlEndpointQueryOptions)
            => Task.Run(() => ApplyRawToSPARQLEndpoint(selectQuery, sparqlEndpoint, sparqlEndpointQueryOptions));

        /// <summary>
        /// Applies the query to the given data source
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        internal RDFSelectQueryResult ApplyToDataSource(RDFDataSource dataSource)
        {
            if (dataSource != null)
            {
                switch (dataSource)
                {
                    case RDFGraph graph:
                        return ApplyToGraph(graph);
                    case RDFStore store:
                        return ApplyToStore(store);
                    case RDFFederation federation:
                        return ApplyToFederation(federation);
                    case RDFSPARQLEndpoint sparqlEndpoint:
                        return ApplyToSPARQLEndpoint(sparqlEndpoint);
                }
            }
            return new RDFSelectQueryResult();
        }

        /// <summary>
        /// Asynchronously applies the query to the given data source
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        internal Task<RDFSelectQueryResult> ApplyToDataSourceAsync(RDFDataSource dataSource)
            => Task.Run(() => ApplyToDataSource(dataSource));

        /// <summary>
        /// Sets the query to be joined as Optional with the previous query member
        /// </summary>
        public RDFSelectQuery Optional()
        {
            IsOptional = true;
            return this;
        }

        /// <summary>
        /// Creates a Union operator combining this subquery with the given pattern group
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public RDFBinaryQueryMember Union(RDFPatternGroup other)
            => new RDFBinaryQueryMember(RDFQueryEnums.RDFBinaryOperatorType.Union, this, other);

        /// <summary>
        /// Creates a Union operator combining this subquery with the given subquery
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public RDFBinaryQueryMember Union(RDFSelectQuery other)
            => new RDFBinaryQueryMember(RDFQueryEnums.RDFBinaryOperatorType.Union, this, other);

        /// <summary>
        /// Creates a Union operator combining this subquery with the given operator tree
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public RDFBinaryQueryMember Union(RDFBinaryQueryMember other)
            => new RDFBinaryQueryMember(RDFQueryEnums.RDFBinaryOperatorType.Union, this, other);

        /// <summary>
        /// Creates a Union operator combining this subquery with the given service
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public RDFBinaryQueryMember Union(RDFService other)
            => new RDFBinaryQueryMember(RDFQueryEnums.RDFBinaryOperatorType.Union, this, other);

        /// <summary>
        /// Creates a Minus operator combining this subquery with the given pattern group
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public RDFBinaryQueryMember Minus(RDFPatternGroup other)
            => new RDFBinaryQueryMember(RDFQueryEnums.RDFBinaryOperatorType.Minus, this, other);

        /// <summary>
        /// Creates a Minus operator combining this subquery with the given subquery
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public RDFBinaryQueryMember Minus(RDFSelectQuery other)
            => new RDFBinaryQueryMember(RDFQueryEnums.RDFBinaryOperatorType.Minus, this, other);

        /// <summary>
        /// Creates a Minus operator combining this subquery with the given operator tree
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public RDFBinaryQueryMember Minus(RDFBinaryQueryMember other)
            => new RDFBinaryQueryMember(RDFQueryEnums.RDFBinaryOperatorType.Minus, this, other);

        /// <summary>
        /// Creates a Minus operator combining this subquery with the given service
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public RDFBinaryQueryMember Minus(RDFService other)
            => new RDFBinaryQueryMember(RDFQueryEnums.RDFBinaryOperatorType.Minus, this, other);

        /// <summary>
        /// Sets the query as a subquery
        /// </summary>
        internal RDFSelectQuery SubQuery()
        {
            IsSubQuery = true;
            return this;
        }
        #endregion
    }
}