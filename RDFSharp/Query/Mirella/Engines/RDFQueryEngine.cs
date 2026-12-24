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
using System.Data;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using RDFSharp.Model;
using RDFSharp.Store;
using static RDFSharp.Query.RDFQueryUtilities;

namespace RDFSharp.Query
{
    /// <summary>
    /// RDFQueryEngine is the engine for execution of SPARQL queries (MIRELLA)
    /// </summary>
    internal class RDFQueryEngine
    {
        #region Properties
        /// <summary>
        /// Dictionary of result tables produced by evaluation of patternGroup members
        /// </summary>
        internal Dictionary<long, List<RDFTable>> PatternGroupMemberResultTables { get; set; }

        /// <summary>
        /// Dictionary of result tables produced by evaluation of query members
        /// </summary>
        internal Dictionary<long, RDFTable> QueryMemberResultTables { get; set; }

        /// <summary>
        /// What this engine hands over to the engines it starts: the pre-bound solution and the graph made active by GRAPH
        /// </summary>
        internal RDFQueryContext QueryContext { get; }

        /// <summary>
        /// Attribute denoting an optional pattern/patternGroup/query
        /// </summary>
        internal const string IsOptional = nameof(IsOptional);
        #endregion

        #region Ctors
        /// <summary>
        /// Initializes a query engine instance working in the given context (without one it works on the default graph of a plain query)
        /// </summary>
        internal RDFQueryEngine(RDFQueryContext queryContext = null)
        {
            PatternGroupMemberResultTables = new Dictionary<long, List<RDFTable>>();
            QueryMemberResultTables = new Dictionary<long, RDFTable>();

            //An engine started for a subquery, an operand or a named graph shares the context of the engine starting it
            QueryContext = queryContext ?? new RDFQueryContext();
        }
        #endregion

        #region Methods
        /// <summary>
        /// Evaluates the given SPARQL SELECT query on the given RDF datasource
        /// </summary>
        internal RDFSelectQueryResult EvaluateSelectQuery(RDFSelectQuery selectQuery, RDFDataSource datasource)
        {
            //Evaluate the query down to its internal RDFTable (body + modifiers)
            RDFTable finalTable = EvaluateSelectQueryToTable(selectQuery, datasource);

            //Expose the result of the query
            DataTable selectResults = finalTable.ToDataTable();
            selectResults.ExtendedProperties[IsOptional] = finalTable.IsOptional;
            return new RDFSelectQueryResult
            {
                SelectResults = selectResults
            };
        }

        /// <summary>
        /// Evaluates the given SPARQL SELECT query on the given RDF datasource down to its internal RDFTable
        /// (body + modifiers), carrying the OPTIONAL/UNION/MINUS join flags on the table itself. This is the
        /// shared core of EvaluateSelectQuery and lets in-memory subqueries be consumed directly as RDFTable,
        /// without the RDFTable -> DataTable -> RDFTable round-trip imposed by the public result type.
        /// </summary>
        internal RDFTable EvaluateSelectQueryToTable(RDFSelectQuery selectQuery, RDFDataSource datasource)
        {
            //The named graphs are those of the data source the query was applied to: inside a GRAPH clause the datasource is only
            //the active graph, so an inner GRAPH clause finds them through the context
            RDFDataSource namedGraphsSource = QueryContext.DataSource ?? datasource;

            //A subquery in the scope of a GRAPH clause is Graph(g, P) of SPARQL §18.6: the union, over the named graphs, of P
            //evaluated with that graph as its active graph. Only the stores of a store or of a federation hold named graphs:
            //on a lone graph the GRAPH clause is ignored, as it is for the patterns that carry it
            if (selectQuery.GraphContext != null && (namedGraphsSource is RDFStore || namedGraphsSource is RDFFederation))
            {
                //The named graphs are the contexts holding statements: a fixed graph name narrows them to itself (to none when no store holds it)
                List<RDFQuadruple> graphScopeQuadruples = new List<RDFQuadruple>();
                CollectNamedGraphQuadruples(namedGraphsSource, graphScopeQuadruples);

                //Without named graphs there is no solution, yet the variables of P stay in scope: SELECT * still names them
                if (graphScopeQuadruples.Count == 0)
                {
                    //P runs on no data only to tell its variables, which its own evaluation knows exactly (projection and modifiers included)
                    RDFMemoryStore noDataStore = new RDFMemoryStore();
                    RDFQueryEngine noDataEngine = new RDFQueryEngine(QueryContext);
                    RDFTable noSolutionTable = noDataEngine.ApplyModifiers(selectQuery, noDataEngine.EvaluateQuery(selectQuery, noDataStore), noDataStore).Clone();

                    //The graph variable is in scope of the GRAPH clause too, though no graph binds it
                    if (selectQuery.GraphContext is RDFVariable scopeGraphVariable)
                        noSolutionTable.AddColumn(scopeGraphVariable.ToString());
                    return noSolutionTable;
                }

                //The union starts with no solution and gathers those of every named graph
                RDFTable graphScopeTable = new RDFTable();
                foreach (IGrouping<long, RDFQuadruple> namedGraphQuadruples in graphScopeQuadruples.GroupBy(quadruple => quadruple.Context.PatternMemberID))
                {
                    //The named graph becomes a store of its own, the active graph: the patterns of this GRAPH clause, those of its
                    //subqueries, paths and modifiers see that graph only (the same statements gathered from several stores count once)
                    RDFMemoryStore namedGraphStore = new RDFMemoryStore(namedGraphQuadruples.ToList());

                    //P is evaluated on a dedicated engine per graph, because the intermediate tables of an engine are keyed by the
                    //members of P; its context makes the graph active, while the patterns of an inner GRAPH clause keep looking
                    //for their own graph among the named graphs. Body and modifiers run directly, so that OFFSET/LIMIT apply within each graph
                    RDFQueryEngine namedGraphEngine = new RDFQueryEngine(QueryContext.ForActiveGraph(selectQuery.GraphContext, namedGraphsSource));
                    RDFTable namedGraphTable = namedGraphEngine.ApplyModifiers(selectQuery, namedGraphEngine.EvaluateQuery(selectQuery, namedGraphStore), namedGraphStore);

                    //A graph variable is bound to the name of the graph by a join: a solution of P binding it to another graph is incompatible and dropped
                    if (selectQuery.GraphContext is RDFVariable graphVariable)
                    {
                        //The graph name is written as the patterns carrying a graph variable write it in their tables
                        string graphName = namedGraphQuadruples.First().Context.ToString();

                        //One solution binding the graph variable alone: its join with P is the binding of the variable
                        RDFTable graphNameTable = new RDFTable();
                        graphNameTable.AddColumn(graphVariable.ToString());
                        graphNameTable.AddRow(new[] { graphName });
                        namedGraphTable = RDFTableEngine.CombineTables(new List<RDFTable> { namedGraphTable, graphNameTable });
                    }

                    //The solutions of each graph add to those of the previous ones
                    RDFTableEngine.MergeTable(graphScopeTable, namedGraphTable);
                }
                return graphScopeTable;
            }

            //Evaluate the body of the query
            RDFTable queryResultTable = EvaluateQuery(selectQuery, datasource);

            //Evaluate the modifiers of the query
            return ApplyModifiers(selectQuery, queryResultTable, datasource);

            #region Utilities
            //Gathers into the given list the statements of the named graphs scoped by the GRAPH clause from every store of the given data source
            void CollectNamedGraphQuadruples(RDFDataSource dataSource, List<RDFQuadruple> namedGraphQuadruples)
            {
                //Graphs and SPARQL endpoints hold no named graph that a store could list, so they add nothing
                switch (dataSource)
                {
                    //A store gives the statements of its contexts, narrowed to the fixed graph name if the clause has one
                    case RDFStore dataSourceStore:
                        namedGraphQuadruples.AddRange(dataSourceStore.SelectQuadruples(c: selectQuery.GraphContext as RDFContext));
                        break;

                    //A federation holds the named graphs of all its members, nested federations included
                    case RDFFederation dataSourceFederation:
                        foreach (RDFDataSource federationMember in dataSourceFederation)
                            CollectNamedGraphQuadruples(federationMember, namedGraphQuadruples);
                        break;
                }
            }
            #endregion
        }

        /// <summary>
        /// Evaluates the given SPARQL DESCRIBE query on the given RDF datasource
        /// </summary>
        internal RDFDescribeQueryResult EvaluateDescribeQuery(RDFDescribeQuery describeQuery, RDFDataSource datasource)
        {
            #region Utilities
            RDFTable FillDescribeTerms(RDFTable qResultTable)
            {
                RDFTable resultTable = new RDFTable();
                if (datasource.IsFederation())
                {
                    foreach (RDFDataSource fedDataSource in ((RDFFederation)datasource).Where(fedDataSource => !fedDataSource.IsFederation() || ((RDFFederation)fedDataSource).DataSourcesCount != 0))
                        RDFTableEngine.MergeTable(resultTable, DescribeTerms(describeQuery, fedDataSource, qResultTable));
                }
                else
                {
                    resultTable = DescribeTerms(describeQuery, datasource, qResultTable);
                }
                return resultTable;
            }
            #endregion

            //Evaluate the body of the query
            RDFTable queryResultTable = EvaluateQuery(describeQuery, datasource);

            //Expose the result of the query. A DESCRIBE result is an RDF graph (a SET of triples), so the filled
            //describe terms are de-duplicated: DISTINCT is not a CONSTRUCT/DESCRIBE modifier, the set semantics is inherent.
            return new RDFDescribeQueryResult
            {
                DescribeResults = RDFTableEngine.DistinctTable(FillDescribeTerms(ApplyModifiers(describeQuery, queryResultTable, datasource))).ToDataTable()
            };
        }

        /// <summary>
        /// Evaluates the given SPARQL CONSTRUCT query on the given RDF datasource
        /// </summary>
        internal RDFConstructQueryResult EvaluateConstructQuery(RDFConstructQuery constructQuery, RDFDataSource datasource)
        {
            //Evaluate the body of the query
            RDFTable queryResultTable = EvaluateQuery(constructQuery, datasource);

            //Expose the result of the query. A CONSTRUCT result is an RDF graph (a SET of triples), so the
            //instantiated templates are de-duplicated: DISTINCT is not a CONSTRUCT/DESCRIBE modifier, the set semantics is inherent.
            return new RDFConstructQueryResult
            {
                ConstructResults = RDFTableEngine.DistinctTable(FillTemplates(constructQuery.Templates, ApplyModifiers(constructQuery, queryResultTable, datasource), false, true)).ToDataTable()
            };
        }

        /// <summary>
        /// Evaluates the given SPARQL ASK query on the given RDF datasource
        /// </summary>
        internal RDFAskQueryResult EvaluateAskQuery(RDFAskQuery askQuery, RDFDataSource datasource)
        {
            //Evaluate the body of the query, then apply the solution modifiers
            RDFTable queryResultTable = ApplyModifiers(askQuery, EvaluateQuery(askQuery, datasource), datasource);

            //Expose the result of the query
            return new RDFAskQueryResult
            {
                 AskResult = queryResultTable.RowsCount > 0
            };
        }

        /// <summary>
        /// Evaluates the given SPARQL query on the given RDF datasource
        /// </summary>
        private RDFTable EvaluateQuery(RDFQuery query, RDFDataSource datasource)
        {
            //Evaluate the active members of the query (none at all is the empty group)
            EvaluateQueryMembers(query.GetEvaluableQueryMembers().ToList(), datasource);

            //Combine intermediate results into final table: without members this is the empty solution of the empty group.
            //A pre-bound solution (SHACL-SPARQL $this) is joined here too: the WHERE-scoped filters below must see it
            //even when the query has no pattern groups to carry it
            RDFTable queryResultTable = RDFTableEngine.CombineTables(QueryContext.PreBoundValues == null
                ? QueryMemberResultTables.Values.ToList()
                : QueryMemberResultTables.Values.Append(QueryContext.PreBoundValues.GetRDFTable()).ToList());

            //EXISTS expressions living in WHERE-clause-scoped filters need their inner group graph pattern evaluated
            //(into PatternResults) before being applied, exactly as EvaluatePatternGroup does for pattern-group ones.
            //Descend the FILTER-level boolean connectives to reach the RDFFilter leaves and their EXISTS.
            PreEvaluateExistsInFilters(query.QueryFilters, datasource);

            //Apply the WHERE-clause-scoped filters (those ranging over the whole top-level group graph pattern) AFTER
            //joining all query members, so they see variables bound by sibling members regardless of textual position
            return FilterTable(queryResultTable, query.QueryFilters);
        }

        /// <summary>
        /// Evaluates the given list of query members against the given datasource
        /// </summary>
        internal void EvaluateQueryMembers(List<RDFQueryMember> evaluableQueryMembers, RDFDataSource datasource)
        {
            //A variable-endpoint SERVICE (SERVICE ?ep {…}) depends on the endpoint IRI being bound by a sibling
            //member, so it cannot be evaluated independently: it is DEFERRED and resolved in a second phase, after
            //the binding-independent members have produced their tables.
            List<RDFService> deferredVariableServices = new List<RDFService>();

            //**Phase 1** — evaluate the binding-independent members (everything but variable-endpoint SERVICE)
            foreach (RDFQueryMember evaluableQueryMember in evaluableQueryMembers)
                switch (evaluableQueryMember)
                {
                    case RDFPatternGroup patternGroup:
                        //Get the intermediate result tables of the patternGroup
                        EvaluatePatternGroup(patternGroup, datasource);

                        //Get the result table of the patternGroup
                        FinalizePatternGroup(patternGroup);

                        //Apply the filters of the patternGroup to its result table
                        ApplyFilters(patternGroup);
                        break;

                    case RDFSelectQuery subQuery:
                        RDFTable subQueryTable;
                        if (datasource.IsSPARQLEndpoint())
                        {
                            //Remote subquery: results come back over the wire as a DataTable, so import them
                            RDFSelectQueryResult subQueryResult = subQuery.ApplyToDataSource(datasource);
                            subQueryTable = RDFTable.FromDataTable(subQueryResult.SelectResults);
                            subQueryTable.IsOptional = subQuery.IsOptional || subQueryResult.SelectResults.ExtendedProperties[IsOptional] is true;
                        }
                        else
                        {
                            //In-memory subquery (graph/store/federation): evaluate straight to RDFTable on a
                            //dedicated engine, skipping the RDFTable -> DataTable -> RDFTable round-trip
                            subQueryTable = new RDFQueryEngine(QueryContext).EvaluateSelectQueryToTable(subQuery, datasource);
                            subQueryTable.IsOptional = subQuery.IsOptional || subQueryTable.IsOptional;
                        }

                        //Save updates
                        QueryMemberResultTables[subQuery.QueryMemberID] = subQueryTable;
                        break;

                    case RDFBinaryQueryMember binaryQueryMember:
                        //Evaluate the binary algebra tree (Union/Minus)
                        RDFTable binaryQueryMemberResultTable = EvaluateOperatorQueryMemberTree(binaryQueryMember, datasource);
                        binaryQueryMemberResultTable.IsOptional = binaryQueryMember.IsOptional || binaryQueryMemberResultTable.IsOptional;
                        //Save updates
                        QueryMemberResultTables[binaryQueryMember.QueryMemberID] = binaryQueryMemberResultTable;
                        break;

                    case RDFService service:
                        if (service.EndpointVariable != null)
                            //Variable endpoint: defer until the sibling members have bound the endpoint variable
                            deferredVariableServices.Add(service);
                        else
                            //Concrete endpoint: no binding dependency, evaluate now against its own endpoint
                            QueryMemberResultTables[service.QueryMemberID] = RDFServiceEngine.EvaluateConcreteService(service);
                        break;
                }

            //**Phase 2** — resolve the deferred variable-endpoint SERVICE members against the bindings produced so far
            if (deferredVariableServices.Count > 0)
            {
                //Combine the binding-independent tables: this is the context from which the endpoint IRIs are read
                RDFTable contextTable = RDFTableEngine.CombineTables(QueryMemberResultTables.Values.ToList());
                foreach (RDFService deferredVariableService in deferredVariableServices)
                    QueryMemberResultTables[deferredVariableService.QueryMemberID] = RDFServiceEngine.EvaluateVariableService(deferredVariableService, contextTable);
            }
        }

        /// <summary>
        /// Gets the intermediate result tables of the given patternGroup
        /// </summary>
        internal void EvaluatePatternGroup(RDFPatternGroup patternGroup, RDFDataSource dataSource)
        {
            //Grab the set of evaluable patternGroup members
            List<RDFPatternGroupMember> evaluablePGMembers = patternGroup.GetEvaluablePatternGroupMembers()
                                                                         .Distinct()
                                                                         .ToList();

            //Determine if query optimizations are eligible on the given set of patternGroup members
            //(tries to optimize the execution order of patterns within reorderable inner-join blocks)
            if (dataSource is RDFGraph || dataSource is RDFMemoryStore)
                evaluablePGMembers = RDFQueryOptimizer.OptimizePatternGroup(evaluablePGMembers, dataSource);

            //Before starting effective evaluation, initialize the list of result tables for this patternGroup
            PatternGroupMemberResultTables[patternGroup.QueryMemberID] = new List<RDFTable>(evaluablePGMembers.Count);

            //A pre-bound solution (SHACL-SPARQL $this) enters every group as its first table: joining it before the
            //BINDs and FILTERs makes the variable behave as if replaced by its value throughout the group
            if (QueryContext.PreBoundValues != null)
                PatternGroupMemberResultTables[patternGroup.QueryMemberID].Add(QueryContext.PreBoundValues.GetRDFTable());

            //EXISTS is now a value-expression that can appear inside the group's FILTERs and BINDs: pre-evaluate the
            //inner group graph pattern of every nested EXISTS (into its PatternResults) BEFORE the members are
            //processed, so the later ProjectBind (BIND) and ApplyFilters (FILTER) only do per-row correlation lookups.
            PreEvaluateExistsInFilters(patternGroup.GetFilters(), dataSource);
            PreEvaluateNestedExistsExpressions(patternGroup.GetBinds().Select(bind => bind.Expression), dataSource);

            //Iterate the active members of the pattern group, evaluating each into an intermediate result table
            foreach (RDFPatternGroupMember evaluablePGMember in evaluablePGMembers)
                switch (evaluablePGMember)
                {
                    case RDFPattern pattern:
                        //Evaluate pattern on the given data source
                        RDFTable patternResultsTable = ApplyPattern(pattern, dataSource);
                        //Set metadata of the result table
                        patternResultsTable.IsOptional = pattern.IsOptional;
                        //Save the result table
                        PatternGroupMemberResultTables[patternGroup.QueryMemberID].Add(patternResultsTable);
                        break;

                    case RDFPropertyPath propertyPath:
                        //Evaluate property path on the given data source
                        RDFTable pPathResultsTable = ApplyPropertyPath(propertyPath, dataSource);
                        //Set metadata of the result table
                        pPathResultsTable.IsOptional = propertyPath.IsOptional;
                        //Save the result table
                        PatternGroupMemberResultTables[patternGroup.QueryMemberID].Add(pPathResultsTable);
                        break;

                    case RDFValues values:
                        //SPARQL VALUES is a Join with the multiset built from its data block (SPARQL [4] ValuesClause):
                        //materialize that multiset as a table and let it participate in the pattern group's CombineTables
                        //like any other member. The join alone enforces the binding constraint (UNDEF rows are carried as
                        //an optional table, so they stay compatible with anything) — no dedicated filter is needed.
                        PatternGroupMemberResultTables[patternGroup.QueryMemberID].Add(values.GetRDFTable());
                        break;

                    case RDFBind bind:
                        //Bind operator is evaluated like an "artificial ending" of the patternGroup:
                        // first we combine the tables collected until this moment
                        // then we evaluate the bind expression and project the bind variable, producing the comprehensive bind table
                        // finally we drop all tables collected until this moment, except the comprehensive bind table
                        //Populate current patternGroup result table
                        RDFTable currentPatternGroupResultTable = RDFTableEngine.CombineTables(PatternGroupMemberResultTables[patternGroup.QueryMemberID]);
                        //Evaluate bind operator on the current patternGroup result table
                        RDFTableEngine.ProjectBind(bind, currentPatternGroupResultTable);
                        //Delete previous patternGroup result tables and replace them with bind operator's one
                        PatternGroupMemberResultTables[patternGroup.QueryMemberID].Clear();
                        PatternGroupMemberResultTables[patternGroup.QueryMemberID].Add(currentPatternGroupResultTable);
                        break;

                    case RDFBinaryPatternGroupMember operatorPGMember:
                        //Recursively evaluate the binary algebra tree (Union/Minus) at pattern-group level
                        RDFTable operatorPGResultTable = EvaluateOperatorPatternGroupMemberTree(operatorPGMember, dataSource);
                        //Propagate the Optional flag from the operator node to its result table
                        operatorPGResultTable.IsOptional = operatorPGMember.IsOptional;
                        //Save the result table into the patternGroup's intermediate results
                        PatternGroupMemberResultTables[patternGroup.QueryMemberID].Add(operatorPGResultTable);
                        break;
                }
        }

        /// <summary>
        /// Gets the final result table of the given pattern group
        /// </summary>
        internal void FinalizePatternGroup(RDFPatternGroup patternGroup)
        {
            //Grab the set of evaluable patternGroup members
            List<RDFPatternGroupMember> evaluablePGMembers = patternGroup.GetEvaluablePatternGroupMembers()
                                                                         .Distinct()
                                                                         .ToList();
            if (evaluablePGMembers.Count > 0)
            {
                //Populate patternGroup result table
                RDFTable patternGroupResultTable = RDFTableEngine.CombineTables(PatternGroupMemberResultTables[patternGroup.QueryMemberID]);

                //Populate its metadata (IsOptional)
                patternGroupResultTable.IsOptional = patternGroup.IsOptional || patternGroupResultTable.IsOptional;

                //Add it to the list of query member result tables
                QueryMemberResultTables.Add(patternGroup.QueryMemberID, patternGroupResultTable);
            }
        }

        /// <summary>
        /// Applies the filters of the given pattern group to its result table
        /// </summary>
        internal void ApplyFilters(RDFPatternGroup patternGroup)
        {
            //Grab the set of evaluable patternGroup members
            List<RDFPatternGroupMember> evaluablePGMembers = patternGroup.GetEvaluablePatternGroupMembers()
                                                                         .Distinct()
                                                                         .ToList();
            List<RDFFilter> filters = patternGroup.GetFilters().ToList();
            if (evaluablePGMembers.Count > 0 && filters.Count > 0)
                //Filter the pattern group's result table in place and save it back
                QueryMemberResultTables[patternGroup.QueryMemberID] = FilterTable(QueryMemberResultTables[patternGroup.QueryMemberID], filters);
        }

        /// <summary>
        /// Returns a copy of the given table keeping only the rows that satisfy ALL the given filters (logical AND).
        /// This is the shared filtering primitive used both for per-pattern-group filters (<see cref="ApplyFilters"/>)
        /// and for WHERE-clause-scoped filters (the filters ranging over the whole top-level group graph pattern,
        /// see <see cref="RDFQuery.QueryFilters"/>): in both cases the conjunction of filters is evaluated against
        /// an already-joined result table. When there are no filters the original table is returned unchanged.
        /// </summary>
        internal static RDFTable FilterTable(RDFTable tableToFilter, List<RDFFilter> filters)
        {
            //Nothing to filter: hand back the original table untouched
            if (filters == null || filters.Count == 0)
                return tableToFilter;

            RDFTable filteredTable = tableToFilter.Clone();
            int columnsCount = tableToFilter.ColumnsCount;

            //Iterate the rows of the table to be filtered
            foreach (RDFTableRow currentRow in tableToFilter.Rows)
            {
                //Apply the filters on the row (logical AND of all of them)
                bool keepRow = true;
                foreach (RDFFilter filter in filters)
                {
                    keepRow = filter.ApplyFilter(currentRow, false);
                    //Quick-Exit at the first failure
                    if (!keepRow)
                        break;
                }

                //If the row has passed all the filters, keep it in the filtered result table
                if (keepRow)
                {
                    string[] cells = new string[columnsCount];
                    for (int c = 0; c < columnsCount; c++)
                        cells[c] = currentRow[c];
                    filteredTable.AddRow(cells);
                }
            }

            return filteredTable;
        }

        /// <summary>
        /// Applies the query modifiers to the query result table
        /// </summary>
        internal RDFTable ApplyModifiers(RDFQuery query, RDFTable table, RDFDataSource datasource)
        {
            //Save the incoming Optional flag so it can be carried onto the modified result
            bool inOptional = table.IsOptional;

            //EXISTS can appear in any query-level expression (projection, ORDER BY, GROUP BY/HAVING, aggregator): its
            //inner group graph pattern must be pre-evaluated against the data source BEFORE the modifiers run their
            //per-row expression evaluation (which has no access to the data source).
            PreEvaluateNestedExistsExpressions(CollectQueryLevelExpressions(query), datasource);

            #region GROUPBY/VALUES/PROJECTION
            List<RDFModifier> modifiers = query.GetModifiers().ToList();

            //Group/aggregate the WHERE results (HAVING lives inside the GroupBy modifier)
            RDFGroupByModifier groupByModifier = modifiers.OfType<RDFGroupByModifier>().FirstOrDefault();
            if (groupByModifier != null)
                table = groupByModifier.ApplyModifier(table);

            //The trailing VALUES clause (… WHERE { … } VALUES …) is joined after grouping and HAVING, before projection and
            //ORDER BY (SPARQL §18.2.4.3): its variables reach the projection, the ordering keys and the CONSTRUCT templates
            //even when the query groups by other variables. Every query form, subqueries included, comes through here
            if (query.QueryValues?.IsEvaluable == true)
                table = RDFTableEngine.OuterJoinTables(table, query.QueryValues.GetRDFTable());

            if (query is RDFSelectQuery selectQuery)
            {
                #region GROUPBY
                if (groupByModifier != null)
                {
                    //Preserve the user's computed projections (e.g. '?x + COUNT(?y) AS ?v'): they reference the
                    //columns the GroupBy modifier just materialized and must be re-evaluated AFTER it, so they
                    //cannot be wiped by the projection rebuild below.
                    List<KeyValuePair<RDFVariable, (int, RDFExpression)>> computedProjections = selectQuery.ProjectionVars
                        .Where(projectionVar => projectionVar.Value.Item2 != null)
                        .OrderBy(projectionVar => projectionVar.Value.Item1)
                        .ToList();

                    //A plain projected variable of the trailing VALUES clause got its value after grouping, so it stays
                    //in the projection next to the partition variables (e.g. 'SELECT ?s ?v … GROUP BY ?s VALUES ?v { 1 }')
                    List<RDFVariable> valuesProjections = selectQuery.ProjectionVars
                        .Where(projectionVar => projectionVar.Value.Item2 == null && query.QueryValues?.Bindings.ContainsKey(projectionVar.Key.ToString()) == true)
                        .OrderBy(projectionVar => projectionVar.Value.Item1)
                        .Select(projectionVar => projectionVar.Key)
                        .ToList();

                    //Adjust projection to work only with partition variables and aggregator variables
                    selectQuery.ProjectionVars.Clear();
                    groupByModifier.PartitionConditions.ForEach(condition => selectQuery.AddProjectionVariable(condition.Variable));
                    //Hidden aggregators exist only to feed HAVING/projection expressions: keep them OUT of the
                    //output projection (their materialized column stays in the table to be read by those expressions)
                    foreach (RDFAggregator visibleAggregator in groupByModifier.ProjectableAggregators)
                        selectQuery.AddProjectionVariable(visibleAggregator.Metadata.ProjectionVariable);
                    //Re-attach the variables of the trailing VALUES clause the user projected
                    valuesProjections.ForEach(valuesVariable => selectQuery.AddProjectionVariable(valuesVariable));
                    //Re-attach the computed projections so the engine evaluates them over the grouped/aggregated table
                    computedProjections.ForEach(cp => selectQuery.AddProjectionVariable(cp.Key, cp.Value.Item2));
                }
                #endregion

                #region PROJECTION
                //SPARQL algebra order: Extend (projection expressions) → OrderBy → Project (keep projected columns).
                //ORDER BY sits between Extend and Project so it can sort by a non-projected column dropped afterwards.
                RDFTableEngine.ProjectExpressions(selectQuery, table);
                table = ApplyOrderBy(selectQuery, table);
                table = RDFTableEngine.ProjectColumns(selectQuery, table);
                #endregion
            }
            else
            {
                //CONSTRUCT/DESCRIBE/ASK have no projection: the grouped solutions are sorted before templates are instantiated / resources described
                table = ApplyOrderBy(query, table);
            }
            #endregion

            #region DISTINCT
            RDFDistinctModifier distinctModifier = modifiers.OfType<RDFDistinctModifier>().FirstOrDefault();
            if (distinctModifier != null)
                table = distinctModifier.ApplyModifier(table);
            #endregion

            #region OFFSET
            RDFOffsetModifier offsetModifier = modifiers.OfType<RDFOffsetModifier>().FirstOrDefault();
            if (offsetModifier != null)
                table = offsetModifier.ApplyModifier(table);
            #endregion

            #region  LIMIT
            RDFLimitModifier limitModifier = modifiers.OfType<RDFLimitModifier>().FirstOrDefault();
            if (limitModifier != null)
                table = limitModifier.ApplyModifier(table);
            #endregion

            //Carry the incoming Optional flag through the modifiers onto the query result table
            table.IsOptional = inOptional;
            return table;
        }

        /// <summary>
        /// Applies the query's ORDER BY modifiers to the given table (query-level orchestration over the table
        /// primitive <see cref="RDFTableEngine.SortTable"/>). Each modifier resolves its own ordering-key column via
        /// <see cref="RDFOrderByModifier.EnsureSortColumn"/>: a bare variable sorts on its existing column, any other
        /// expression is materialized into a (synthetic) column dropped right after the sort (so it never surfaces
        /// in the results, e.g. under SELECT *). Used by SELECT (between Extend and Project) and by CONSTRUCT/DESCRIBE
        /// (sorting the WHERE solution sequence before templates are instantiated / resources are described).
        /// </summary>
        private static RDFTable ApplyOrderBy(RDFQuery query, RDFTable table)
        {
            RDFOrderByModifier[] orderByModifiers = query.GetModifiers().OfType<RDFOrderByModifier>().ToArray();
            if (orderByModifiers.Length > 0)
            {
                List<(string, bool)> sortKeys = orderByModifiers
                    .Select(m => (m.EnsureSortColumn(table), m.OrderByFlavor == RDFQueryEnums.RDFOrderByFlavors.DESC))
                    .ToList();
                table = RDFTableEngine.SortTable(table, sortKeys);

                //Drop any synthetic ordering-key column so it never surfaces in the results (e.g. under SELECT *)
                foreach (RDFTableColumn syntheticColumn in table.Columns.Where(column => column.IsSynthetic).ToList())
                    table.RemoveColumn(syntheticColumn.Name);
            }
            return table;
        }

        /// <summary>
        /// Applies the given pattern to the given data source
        /// </summary>
        internal RDFTable ApplyPattern(RDFPattern pattern, RDFDataSource dataSource)
        {
            //Inside a GRAPH clause the datasource is the active graph, which answers the patterns of that clause by itself; a pattern
            //carrying another graph belongs to an inner GRAPH clause and looks for that graph among the named graphs of the data source
            if (QueryContext.ActiveGraph != null && pattern.Context != null && !pattern.Context.Equals(QueryContext.ActiveGraph))
                dataSource = QueryContext.DataSource;

            switch (dataSource)
            {
                case RDFGraph graph:
                    return ApplyPatternToGraph(pattern, graph);

                case RDFStore store:
                    return ApplyPatternToStore(pattern, store);

                case RDFFederation federation:
                    return ApplyPatternToFederation(pattern, federation);
            }
            return new RDFTable();
        }

        /// <summary>
        /// Applies the given pattern to the given graph
        /// </summary>
        internal RDFTable ApplyPatternToGraph(RDFPattern pattern, RDFGraph graph)
        {
            RDFTable patternResultTable = new RDFTable();
            StringBuilder templateHoleDetector = new StringBuilder();

            //Analyze subject of the pattern
            if (pattern.Subject is RDFVariable)
            {
                templateHoleDetector.Append('S');
                patternResultTable.AddColumn(pattern.Subject.ToString());
            }

            //Analyze predicate of the pattern
            if (pattern.Predicate is RDFVariable)
            {
                templateHoleDetector.Append('P');
                patternResultTable.AddColumn(pattern.Predicate.ToString());
            }

            //Analyze object of the pattern
            bool pObjRes = pattern.Object is RDFResource;
            bool pObjLit = pattern.Object is RDFLiteral;
            if (pattern.Object is RDFVariable)
            {
                templateHoleDetector.Append('O');
                patternResultTable.AddColumn(pattern.Object.ToString());
            }

            //Analyze templateHoleDetector to refine the set of matching triples
            List<RDFTriple> matchingTriples = null;
            switch (templateHoleDetector.ToString())
            {
                case "":
                    matchingTriples = graph.SelectTriples(s: (RDFResource)pattern.Subject, p: (RDFResource)pattern.Predicate, o: pObjRes ? (RDFResource)pattern.Object : null, l: pObjLit ? (RDFLiteral)pattern.Object : null);
                    break;

                case "S":
                    matchingTriples = graph.SelectTriples(p: (RDFResource)pattern.Predicate, o: pObjRes ? (RDFResource)pattern.Object : null, l: pObjLit ? (RDFLiteral)pattern.Object : null);
                    break;

                case "P":
                    matchingTriples = graph.SelectTriples(s: (RDFResource)pattern.Subject, o: pObjRes ? (RDFResource)pattern.Object : null, l: pObjLit ? (RDFLiteral)pattern.Object : null);
                    break;

                case "O":
                    matchingTriples = graph.SelectTriples(s: (RDFResource)pattern.Subject, p: (RDFResource)pattern.Predicate);
                    break;

                case "SP":
                    matchingTriples = graph.SelectTriples(o: pObjRes ? (RDFResource)pattern.Object : null, l: pObjLit ? (RDFLiteral)pattern.Object : null);
                    //In case of same S and P variable, must refine matching triples with a further value comparison
                    if (pattern.Subject.Equals(pattern.Predicate))
                        matchingTriples = matchingTriples.FindAll(mt => mt.Subject.Equals(mt.Predicate));
                    break;

                case "SO":
                    matchingTriples = graph.SelectTriples(p: (RDFResource)pattern.Predicate);
                    //In case of same S and O variable, must refine matching triples with a further value comparison
                    if (pattern.Subject.Equals(pattern.Object))
                        matchingTriples = matchingTriples.FindAll(mt => mt.Subject.Equals(mt.Object));
                    break;

                case "PO":
                    matchingTriples = graph.SelectTriples(s: (RDFResource)pattern.Subject);
                    //In case of same P and O variable, must refine matching triples with a further value comparison
                    if (pattern.Predicate.Equals(pattern.Object))
                        matchingTriples = matchingTriples.FindAll(mt => mt.Predicate.Equals(mt.Object));
                    break;

                case "SPO":
                    matchingTriples = graph.SelectTriples();
                    //In case of same S and P variable, must refine matching triples with a further value comparison
                    if (pattern.Subject.Equals(pattern.Predicate))
                        matchingTriples = matchingTriples.FindAll(mt => mt.Subject.Equals(mt.Predicate));
                    //In case of same S and O variable, must refine matching triples with a further value comparison
                    if (pattern.Subject.Equals(pattern.Object))
                        matchingTriples = matchingTriples.FindAll(mt => mt.Subject.Equals(mt.Object));
                    //In case of same P and O variable, must refine matching triples with a further value comparison
                    if (pattern.Predicate.Equals(pattern.Object))
                        matchingTriples = matchingTriples.FindAll(mt => mt.Predicate.Equals(mt.Object));
                    break;
            }

            //Each matching triple becomes one row with the values of the pattern's variables
            RDFTableEngine.PopulateTable(pattern, matchingTriples, patternResultTable);

            return patternResultTable;
        }

        /// <summary>
        /// Applies the given pattern to the given store
        /// </summary>
        internal RDFTable ApplyPatternToStore(RDFPattern pattern, RDFStore store)
        {
            RDFTable patternResultTable = new RDFTable();
            StringBuilder templateHoleDetector = new StringBuilder();

            //Analyze context of the pattern
            bool hasContext = pattern.Context != null;
            if (hasContext && pattern.Context is RDFVariable)
            {
                templateHoleDetector.Append('C');
                patternResultTable.AddColumn(pattern.Context.ToString());
            }

            //Analyze subject of the pattern
            if (pattern.Subject is RDFVariable)
            {
                templateHoleDetector.Append('S');
                patternResultTable.AddColumn(pattern.Subject.ToString());
            }

            //Analyze predicate of the pattern
            if (pattern.Predicate is RDFVariable)
            {
                templateHoleDetector.Append('P');
                patternResultTable.AddColumn(pattern.Predicate.ToString());
            }

            //Analyze object of the pattern
            bool pObjRes = pattern.Object is RDFResource;
            bool pObjLit = pattern.Object is RDFLiteral;
            if (pattern.Object is RDFVariable)
            {
                templateHoleDetector.Append('O');
                patternResultTable.AddColumn(pattern.Object.ToString());
            }

            //Analyze templateHoleDetector to refine the set of matching quadruples
            List<RDFQuadruple> matchingQuadruples = null;
            switch (templateHoleDetector.ToString())
            {
                case "":
                    matchingQuadruples = store.SelectQuadruples(c: hasContext ? (RDFContext)pattern.Context : null, s: (RDFResource)pattern.Subject, p: (RDFResource)pattern.Predicate, o: pObjRes ? (RDFResource)pattern.Object : null, l: pObjLit ? (RDFLiteral)pattern.Object : null).Take(1).ToList();
                    break;

                case "C":
                    matchingQuadruples = store.SelectQuadruples(s: (RDFResource)pattern.Subject, p: (RDFResource)pattern.Predicate, o: pObjRes ? (RDFResource)pattern.Object : null, l: pObjLit ? (RDFLiteral)pattern.Object : null);
                    break;

                case "S":
                    matchingQuadruples = store.SelectQuadruples(c: hasContext ? (RDFContext)pattern.Context : null, p: (RDFResource)pattern.Predicate, o: pObjRes ? (RDFResource)pattern.Object : null, l: pObjLit ? (RDFLiteral)pattern.Object : null);
                    break;

                case "P":
                    matchingQuadruples = store.SelectQuadruples(c: hasContext ? (RDFContext)pattern.Context : null, s: (RDFResource)pattern.Subject, o: pObjRes ? (RDFResource)pattern.Object : null, l: pObjLit ? (RDFLiteral)pattern.Object : null);
                    break;

                case "O":
                    matchingQuadruples = store.SelectQuadruples(c: hasContext ? (RDFContext)pattern.Context : null, s: (RDFResource)pattern.Subject, p: (RDFResource)pattern.Predicate);
                    break;

                case "CS":
                    matchingQuadruples = store.SelectQuadruples(p: (RDFResource)pattern.Predicate, o: pObjRes ? (RDFResource)pattern.Object : null, l: pObjLit ? (RDFLiteral)pattern.Object : null);
                    //In case of same C and S variable, must refine matching quadruples with a further value comparison
                    if (pattern.Context.Equals(pattern.Subject))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Context.Equals(mq.Subject));
                    break;

                case "CP":
                    matchingQuadruples = store.SelectQuadruples(s: (RDFResource)pattern.Subject, o: pObjRes ? (RDFResource)pattern.Object : null, l: pObjLit ? (RDFLiteral)pattern.Object : null);
                    //In case of same C and P variable, must refine matching quadruples with a further value comparison
                    if (pattern.Context.Equals(pattern.Predicate))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Context.Equals(mq.Predicate));
                    break;

                case "CO":
                    matchingQuadruples = store.SelectQuadruples(s: (RDFResource)pattern.Subject, p: (RDFResource)pattern.Predicate);
                    //In case of same C and O variable, must refine matching quadruples with a further value comparison
                    if (pattern.Context.Equals(pattern.Object))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Context.Equals(mq.Object));
                    break;

                case "SP":
                    matchingQuadruples = store.SelectQuadruples(c: hasContext ? (RDFContext)pattern.Context : null, o: pObjRes ? (RDFResource)pattern.Object : null, l: pObjLit ? (RDFLiteral)pattern.Object : null);
                    //In case of same S and P variable, must refine matching quadruples with a further value comparison
                    if (pattern.Subject.Equals(pattern.Predicate))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Subject.Equals(mq.Predicate));
                    break;

                case "SO":
                    matchingQuadruples = store.SelectQuadruples(c: hasContext ? (RDFContext)pattern.Context : null, p: (RDFResource)pattern.Predicate);
                    //In case of same S and O variable, must refine matching quadruples with a further value comparison
                    if (pattern.Subject.Equals(pattern.Object))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Subject.Equals(mq.Object));
                    break;

                case "PO":
                    matchingQuadruples = store.SelectQuadruples(c: hasContext ? (RDFContext)pattern.Context : null, s: (RDFResource)pattern.Subject);
                    //In case of same P and O variable, must refine matching quadruples with a further value comparison
                    if (pattern.Predicate.Equals(pattern.Object))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Predicate.Equals(mq.Object));
                    break;

                case "CSP":
                    matchingQuadruples = store.SelectQuadruples(o: pObjRes ? (RDFResource)pattern.Object : null, l: pObjLit ? (RDFLiteral)pattern.Object : null);
                    //In case of same C and S variable, must refine matching quadruples with a further value comparison
                    if (pattern.Context.Equals(pattern.Subject))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Context.Equals(mq.Subject));
                    //In case of same C and P variable, must refine matching quadruples with a further value comparison
                    if (pattern.Context.Equals(pattern.Predicate))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Context.Equals(mq.Predicate));
                    //In case of same S and P variable, must refine matching quadruples with a further value comparison
                    if (pattern.Subject.Equals(pattern.Predicate))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Subject.Equals(mq.Predicate));
                    break;

                case "CSO":
                    matchingQuadruples = store.SelectQuadruples(p: (RDFResource)pattern.Predicate);
                    //In case of same C and S variable, must refine matching quadruples with a further value comparison
                    if (pattern.Context.Equals(pattern.Subject))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Context.Equals(mq.Subject));
                    //In case of same C and O variable, must refine matching quadruples with a further value comparison
                    if (pattern.Context.Equals(pattern.Object))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Context.Equals(mq.Object));
                    //In case of same S and O variable, must refine matching quadruples with a further value comparison
                    if (pattern.Subject.Equals(pattern.Object))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Subject.Equals(mq.Object));
                    break;

                case "CPO":
                    matchingQuadruples = store.SelectQuadruples(s: (RDFResource)pattern.Subject);
                    //In case of same C and P variable, must refine matching quadruples with a further value comparison
                    if (pattern.Context.Equals(pattern.Predicate))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Context.Equals(mq.Predicate));
                    //In case of same C and O variable, must refine matching quadruples with a further value comparison
                    if (pattern.Context.Equals(pattern.Object))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Context.Equals(mq.Object));
                    //In case of same P and O variable, must refine matching quadruples with a further value comparison
                    if (pattern.Predicate.Equals(pattern.Object))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Predicate.Equals(mq.Object));
                    break;

                case "SPO":
                    matchingQuadruples = store.SelectQuadruples(c: hasContext ? (RDFContext)pattern.Context : null);
                    //In case of same S and P variable, must refine matching quadruples with a further value comparison
                    if (pattern.Subject.Equals(pattern.Predicate))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Subject.Equals(mq.Predicate));
                    //In case of same S and O variable, must refine matching quadruples with a further value comparison
                    if (pattern.Subject.Equals(pattern.Object))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Subject.Equals(mq.Object));
                    //In case of same P and O variable, must refine matching quadruples with a further value comparison
                    if (pattern.Predicate.Equals(pattern.Object))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Predicate.Equals(mq.Object));
                    break;

                case "CSPO":
                    matchingQuadruples = store.SelectQuadruples();
                    //In case of same C and S variable, must refine matching quadruples with a further value comparison
                    if (pattern.Context.Equals(pattern.Subject))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Context.Equals(mq.Subject));
                    //In case of same C and P variable, must refine matching quadruples with a further value comparison
                    if (pattern.Context.Equals(pattern.Predicate))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Context.Equals(mq.Predicate));
                    //In case of same C and O variable, must refine matching quadruples with a further value comparison
                    if (pattern.Context.Equals(pattern.Object))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Context.Equals(mq.Object));
                    //In case of same S and P variable, must refine matching quadruples with a further value comparison
                    if (pattern.Subject.Equals(pattern.Predicate))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Subject.Equals(mq.Predicate));
                    //In case of same S and O variable, must refine matching quadruples with a further value comparison
                    if (pattern.Subject.Equals(pattern.Object))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Subject.Equals(mq.Object));
                    //In case of same P and O variable, must refine matching quadruples with a further value comparison
                    if (pattern.Predicate.Equals(pattern.Object))
                        matchingQuadruples = matchingQuadruples.FindAll(mq => mq.Predicate.Equals(mq.Object));
                    break;
            }

            //Each matching quadruple becomes one row with the values of the pattern's variables
            RDFTableEngine.PopulateTable(pattern, matchingQuadruples, patternResultTable);

            return patternResultTable;
        }

        /// <summary>
        /// Applies the given pattern to the given federation
        /// </summary>
        internal RDFTable ApplyPatternToFederation(RDFPattern pattern, RDFFederation federation)
        {
            RDFTable resultTable = new RDFTable();
            List<RDFSPARQLEndpoint> endpointDataSources = new List<RDFSPARQLEndpoint>();

            //Iterate the federation's local (in-memory) data sources sequentially, merging them right away: this
            //is fast, order-independent work, so it is not worth the complexity of parallelizing it. Remote
            //SPARQL endpoints are only collected here: their round-trip is the actually expensive part, handled
            //below, all concurrently, once every local member has already been merged.
            foreach (RDFDataSource dataSource in federation)
            {
                switch (dataSource)
                {
                    case RDFGraph dataSourceGraph:
                        RDFTable graphTable = ApplyPatternToGraph(pattern, dataSourceGraph);
                        RDFTableEngine.MergeTable(resultTable, graphTable);
                        break;

                    case RDFStore dataSourceStore:
                        RDFTable storeTable = ApplyPatternToStore(pattern, dataSourceStore);
                        RDFTableEngine.MergeTable(resultTable, storeTable);
                        break;

                    case RDFFederation dataSourceFederation:
                        RDFTable federationTable = ApplyPatternToFederation(pattern, dataSourceFederation);
                        RDFTableEngine.MergeTable(resultTable, federationTable);
                        break;

                    case RDFSPARQLEndpoint dataSourceSparqlEndpoint:
                        endpointDataSources.Add(dataSourceSparqlEndpoint);
                        break;
                }
            }

            // There is remote I/O to do (SPARQL endpoints)
            if (endpointDataSources.Count > 0)
            {
                //Pattern is transformed into an equivalent "SELECT *" query which is sent to each SPARQL endpoint
                //(options are retrieved directly from the federation); every endpoint is an independent, blocking
                //network round-trip, so they are fired concurrently instead of one after the other
                Task<RDFSelectQueryResult>[] endpointTasks = endpointDataSources
                    .Select(dataSourceSparqlEndpoint =>
                    {
                        federation.EndpointDataSourcesQueryOptions.TryGetValue(dataSourceSparqlEndpoint.ToString(), out RDFSPARQLEndpointQueryOptions dataSourceSparqlEndpointOptions);
                        return new RDFSelectQuery()
                            .AddPatternGroup(new RDFPatternGroup().AddPattern(pattern))
                            .ApplyToSPARQLEndpointAsync(dataSourceSparqlEndpoint, dataSourceSparqlEndpointOptions);
                    })
                    .ToArray();

                try
                {
                    Task.WaitAll(endpointTasks);
                }
                catch (AggregateException aggregateException)
                {
                    //Task.WaitAll wraps every failed endpoint into an AggregateException: unwrap and rethrow the
                    //first one (InnerExceptions keeps the tasks' original order, not their completion order, so
                    //this stays deterministic) so a ThrowException endpoint still surfaces a plain RDFQueryException,
                    //exactly as the previous sequential loop did -- callers must not see their exception contract change.
                    ExceptionDispatchInfo.Capture(aggregateException.Flatten().InnerExceptions[0]).Throw();
                }

                // Aggregate results from each SPARQL endpoint
                foreach (Task<RDFSelectQueryResult> endpointTask in endpointTasks)
                    RDFTableEngine.MergeTable(resultTable, RDFTable.FromDataTable(endpointTask.Result.SelectResults));
            }

            return resultTable;
        }

        /// <summary>
        /// Applies the given property path to the given datasource. A property path is a recursive expression tree
        /// denoting a binary relation over the datasource resources: the evaluation is delegated wholesale to
        /// <see cref="RDFPathEngine"/>, which composes that relation (reusing the memoized per-property adjacency
        /// and SCC transitive closure) and emits the (Start, End) bindings.
        /// </summary>
        internal RDFTable ApplyPropertyPath(RDFPropertyPath propertyPath, RDFDataSource dataSource)
            => RDFPathEngine.ApplyPropertyPath(propertyPath, dataSource);

        /// <summary>
        /// Applies the given raw string query to the given SPARQL endpoint
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        internal static RDFQueryResult ApplyRawToSPARQLEndpoint(string queryType, string query, RDFSPARQLEndpoint sparqlEndpoint, RDFSPARQLEndpointQueryOptions sparqlEndpointQueryOptions)
        {
            RDFQueryResult queryResult = null;
            if (!string.IsNullOrWhiteSpace(query) && sparqlEndpoint != null)
            {
                if (sparqlEndpointQueryOptions == null)
                    sparqlEndpointQueryOptions = new RDFSPARQLEndpointQueryOptions();

                //Establish a connection to the given SPARQL endpoint
                using (RDFWebClient webClient = new RDFWebClient(sparqlEndpointQueryOptions.TimeoutMilliseconds))
                {
                    //Parse user-provided parameters
                    string defaultGraphUri = sparqlEndpoint.QueryParams.Get("default-graph-uri");
                    string namedGraphUri = sparqlEndpoint.QueryParams.Get("named-graph-uri");

                    //Insert request headers
                    sparqlEndpoint.FillWebClientAuthorization(webClient);
                    switch (queryType)
                    {
                        case "ASK":
                        case "SELECT":
                            webClient.Headers.Add(HttpRequestHeader.Accept, "application/sparql-results+xml");
                            break;

                        case "CONSTRUCT":
                        case "DESCRIBE":
                            webClient.Headers.Add(HttpRequestHeader.Accept, "application/turtle");
                            webClient.Headers.Add(HttpRequestHeader.Accept, "text/turtle");
                            break;
                    }

                    //Prepare request (GET vs POST)
                    byte[] sparqlResponse = null;
                    try
                    {
                        switch (sparqlEndpointQueryOptions.QueryMethod)
                        {
                            //query via GET with URL-encoded querystring
                            case RDFQueryEnums.RDFSPARQLEndpointQueryMethods.Get:
                                //Handle user-provided parameters
                                webClient.QueryString.Add("query", HttpUtility.UrlEncode(query));
                                webClient.QueryString.Add(sparqlEndpoint.QueryParams);
                                //Send query to SPARQL endpoint
                                sparqlResponse = webClient.DownloadData(sparqlEndpoint.BaseAddress);
                                break;

                            //query via POST with URL-encoded body
                            case RDFQueryEnums.RDFSPARQLEndpointQueryMethods.Post:
                                webClient.Headers.Add(HttpRequestHeader.ContentType, "application/x-www-form-urlencoded");
                                //Handle user-provided parameters
                                string queryString = $"query={HttpUtility.UrlEncode(query)}";
                                if (!string.IsNullOrEmpty(defaultGraphUri))
                                    queryString = $"using-graph-uri={HttpUtility.UrlEncode(defaultGraphUri)}&{queryString}";
                                if (!string.IsNullOrEmpty(namedGraphUri))
                                    queryString = $"using-named-graph-uri={HttpUtility.UrlEncode(namedGraphUri)}&{queryString}";
                                //Send query to SPARQL endpoint
                                sparqlResponse = Encoding.UTF8.GetBytes(webClient.UploadString(sparqlEndpoint.BaseAddress, queryString));
                                break;
                        }
                    }
                    catch (Exception ex)
                    {
                        if (sparqlEndpointQueryOptions.ErrorBehavior == RDFQueryEnums.RDFSPARQLEndpointQueryErrorBehaviors.ThrowException)
                            throw new RDFQueryException($"{queryType} query on SPARQL endpoint failed because: {ex.Message}", ex);
                    }

                    //Parse response from SPARQL endpoint
                    if (sparqlResponse != null)
                    {
                        try
                        {
                            using (MemoryStream sStream = new MemoryStream(sparqlResponse))
                            {
                                //SELECT and ASK answers are SPARQL XML results while CONSTRUCT and DESCRIBE answers are Turtle graphs
                                switch (queryType)
                                {
                                    case "ASK":
                                        queryResult = RDFAskQueryResult.FromSparqlXmlResult(sStream);
                                        break;

                                    case "SELECT":
                                        queryResult = RDFSelectQueryResult.FromSparqlXmlResult(sStream);
                                        break;

                                    case "CONSTRUCT":
                                        queryResult = RDFConstructQueryResult.FromRDFGraph(RDFGraph.FromStream(RDFModelEnums.RDFFormats.Turtle, sStream));
                                        break;

                                    case "DESCRIBE":
                                        queryResult = RDFDescribeQueryResult.FromRDFGraph(RDFGraph.FromStream(RDFModelEnums.RDFFormats.Turtle, sStream));
                                        break;
                                }
                            }
                        }
                        catch (Exception ex) when ((ex is RDFQueryException || ex is RDFModelException)
                                                    && sparqlEndpointQueryOptions.ErrorBehavior == RDFQueryEnums.RDFSPARQLEndpointQueryErrorBehaviors.GiveEmptyResult)
                        {
                            //The endpoint answered 200 with a body that is not the requested format (a JSON answer to SELECT or ASK, a non-Turtle one to CONSTRUCT or DESCRIBE):
                            //GiveEmptyResult hides it, so that the empty result is given below as for any other failure of the endpoint
                        }
                    }
                }
            }

            //Adjust to give eventual empty result
            switch (queryType)
            {
                case "ASK":
                    return queryResult ?? new RDFAskQueryResult();

                case "SELECT":
                    return queryResult ?? new RDFSelectQueryResult();

                case "CONSTRUCT":
                    return queryResult ?? new RDFConstructQueryResult();

                case "DESCRIBE":
                    return queryResult ?? new RDFDescribeQueryResult();
            }

            return queryResult;
        }

        // CONSTRUCT / DESCRIBE

        /// <summary>
        /// Fills the given templates with data from the given result table<br/>
        /// (needsContext flag is true only when the caller is a store operation, needsNewBlankNodes flag only when the templates create triples)
        /// </summary>
        internal RDFTable FillTemplates(List<RDFPattern> templates, RDFTable resultTable, bool needsContext, bool needsNewBlankNodes)
        {
            //Create the structure of the result table
            RDFTable result = new RDFTable();
            if (needsContext)
                result.AddColumn("?CONTEXT");
            result.AddColumn("?SUBJECT");
            result.AddColumn("?PREDICATE");
            result.AddColumn("?OBJECT");

            //Initialize working variables
            Dictionary<string, string> bindings = new Dictionary<string, string>();
            if (needsContext)
                bindings.Add("?CONTEXT", null);
            bindings.Add("?SUBJECT", null);
            bindings.Add("?PREDICATE", null);
            bindings.Add("?OBJECT", null);

            //A blank node of the templates is a new node in every solution. The seed is random because
            //the nodes may enter a graph or store that already holds those of an earlier execution, which must stay distinct
            long blankNodeSeed = RDFModelUtilities.CreateBlankNodeSeed();

            //Iterate on the templates
            string defaultContext = RDFNamespaceRegister.DefaultNamespace.ToString();
            foreach (RDFPattern template in templates.Where(tp => tp.Variables.Count == 0
                                                                   || tp.Variables.TrueForAll(v => resultTable.HasColumn(v.ToString()))))
            {
                string templateCtx = template.Context?.ToString();
                string templateSubj = template.Subject.ToString();
                string templatePred = template.Predicate.ToString();
                string templateObj = template.Object.ToString();

                //Only subject and object can hold a blank node to replace, since RDF has no blank predicates and a context is always an IRI
                bool subjectNeedsNewBlankNode = needsNewBlankNodes && template.Subject is RDFResource subjectResource && subjectResource.IsBlank;
                bool objectNeedsNewBlankNode = needsNewBlankNodes && template.Object is RDFResource objectResource && objectResource.IsBlank;

                #region GROUND TEMPLATE
                //Without variables and new blank nodes every solution gives the same triple, so one row is enough
                if (template.Variables.Count == 0 && !subjectNeedsNewBlankNode && !objectNeedsNewBlankNode)
                {
                    //A template is instantiated once per solution: a ground one has nothing to instantiate when the WHERE clause has none
                    if (resultTable.RowsCount == 0)
                        continue;

                    if (needsContext)
                        bindings["?CONTEXT"] = templateCtx ?? defaultContext;
                    bindings["?SUBJECT"] = templateSubj;
                    bindings["?PREDICATE"] = templatePred;
                    bindings["?OBJECT"] = templateObj;
                    result.AddRow(bindings);
                    continue;
                }
                #endregion

                #region NON-GROUND TEMPLATE
                for (int solutionIndex = 0; solutionIndex < resultTable.RowsCount; solutionIndex++)
                {
                    RDFTableRow resultRow = resultTable.Rows[solutionIndex];

                    //The next templates give this solution the same seed, so their triples link to the nodes created here
                    long solutionBlankNodeSeed = blankNodeSeed + solutionIndex;

                    #region CONTEXT
                    if (needsContext)
                    {
                        //Context of the template is a variable
                        if (template.Context is RDFVariable)
                        {
                            //Check if the template must be skipped, in order to not produce illegal triples
                            //Row contains an unbound value in position of the variable corresponding to the template context
                            if (resultRow.IsUnbound(templateCtx))
                                continue;

                            RDFPatternMember ctx = ParseRDFPatternMember(resultRow[templateCtx]);
                            //Row contains a literal in position of the variable corresponding to the template context
                            if (ctx is RDFLiteral)
                                continue;
                            //Row contains a resource in position of the variable corresponding to the template context
                            bindings["?CONTEXT"] = ctx.ToString();
                        }
                        //Context of the template is a resource
                        else
                        {
                            bindings["?CONTEXT"] = templateCtx ?? defaultContext;
                        }
                    }
                    #endregion

                    #region SUBJECT
                    //Subject of the template is a variable
                    if (template.Subject is RDFVariable)
                    {
                        //Check if the template must be skipped, in order to not produce illegal triples
                        //Row contains an unbound value in position of the variable corresponding to the template subject
                        if (resultRow.IsUnbound(templateSubj))
                            continue;

                        RDFPatternMember subj = ParseRDFPatternMember(resultRow[templateSubj]);
                        //Row contains a literal in position of the variable corresponding to the template subject
                        if (subj is RDFLiteral)
                            continue;
                        //Row contains a resource in position of the variable corresponding to the template subject
                        bindings["?SUBJECT"] = subj.ToString();
                    }
                    //Subject of the template is a resource
                    else
                    {
                        bindings["?SUBJECT"] = subjectNeedsNewBlankNode ? RDFBNodeExpression.GetBlankNode(solutionBlankNodeSeed, templateSubj).ToString() : templateSubj;
                    }
                    #endregion

                    #region PREDICATE
                    //Predicate of the template is a variable
                    if (template.Predicate is RDFVariable)
                    {
                        //Check if the template must be skipped, in order to not produce illegal triples
                        //Row contains an unbound value in position of the variable corresponding to the template predicate
                        if (resultRow.IsUnbound(templatePred))
                            continue;

                        RDFPatternMember pred = ParseRDFPatternMember(resultRow[templatePred]);
                        //Row contains a blank resource or a literal in position of the variable corresponding to the template predicate
                        if ((pred is RDFResource predRes && predRes.IsBlank) || pred is RDFLiteral)
                            continue;
                        //Row contains a non-blank resource in position of the variable corresponding to the template predicate
                        bindings["?PREDICATE"] = pred.ToString();
                    }
                    //Predicate of the template is a resource
                    else
                    {
                        bindings["?PREDICATE"] = templatePred;
                    }
                    #endregion

                    #region OBJECT
                    //Object of the template is a variable
                    if (template.Object is RDFVariable)
                    {
                        //Check if the template must be skipped, in order to not produce illegal triples
                        //Row contains an unbound value in position of the variable corresponding to the template object
                        if (resultRow.IsUnbound(templateObj))
                            continue;

                        RDFPatternMember obj = ParseRDFPatternMember(resultRow[templateObj]);
                        //Row contains a resource or a literal in position of the variable corresponding to the template object
                        bindings["?OBJECT"] = obj.ToString();
                    }
                    //Object of the template is a resource or a literal
                    else
                    {
                        bindings["?OBJECT"] = objectNeedsNewBlankNode ? RDFBNodeExpression.GetBlankNode(solutionBlankNodeSeed, templateObj).ToString() : templateObj;
                    }
                    #endregion

                    //Insert the triple into the final table
                    result.AddRow(bindings);
                }
                #endregion
            }

            return result;
        }

        /// <summary>
        /// Describes the terms of the given DESCRIBE query with data from the given result table
        /// </summary>
        internal RDFTable DescribeTerms(RDFDescribeQuery describeQuery, RDFDataSource dataSource, RDFTable resultTable)
        {
            //Create the structure of the result table
            RDFTable result = new RDFTable();
            if (dataSource.IsStore())
                result.AddColumn("?CONTEXT");
            result.AddColumn("?SUBJECT");
            result.AddColumn("?PREDICATE");
            result.AddColumn("?OBJECT");

            //In case of "DESCRIBE *" query, all the variables must be considered describe terms
            if (describeQuery.DescribeTerms.Count == 0)
                FetchDescribeVariablesFromQueryMembers(describeQuery, describeQuery.GetEvaluableQueryMembers());

            //Iterate the describe terms of the query
            foreach (RDFPatternMember describeTerm in describeQuery.DescribeTerms)
                switch (describeTerm)
                {
                    case RDFResource describeResource:
                        RDFTableEngine.MergeTable(result, DescribeResourceTerm(describeResource, dataSource, result));
                        break;

                    case RDFVariable describeVariable:
                        RDFTableEngine.MergeTable(result, DescribeVariableTerm(describeVariable, dataSource, result, resultTable));
                        break;
                }

            return result;
        }

        /// <summary>
        /// Describes the given resource term with data from the given result table
        /// </summary>
        internal RDFTable DescribeResourceTerm(RDFResource describeResource, RDFDataSource dataSource, RDFTable describeTemplate)
        {
            #region Utilities
            RDFGraph QueryGraph(RDFGraph dsGraph)
                => describeResource.IsBlank
                   ? dsGraph[s: describeResource]
                      .UnionWith(dsGraph[o: describeResource])
                   : dsGraph[s: describeResource]
                      .UnionWith(dsGraph[p: describeResource])
                      .UnionWith(dsGraph[o: describeResource]);

            RDFMemoryStore QueryStore(RDFStore dsStore)
                => describeResource.IsBlank
                   ? dsStore[s: describeResource]
                      .UnionWith(dsStore[o: describeResource])
                   : dsStore[c: new RDFContext(describeResource.URI)]
                      .UnionWith(dsStore[s: describeResource])
                      .UnionWith(dsStore[p: describeResource])
                      .UnionWith(dsStore[o: describeResource]);

            RDFSelectQuery BuildFederationOrSPARQLEndpointQuery()
                => describeResource.IsBlank
                   ? new RDFSelectQuery()
                        .AddPatternGroup(new RDFPatternGroup()
                          .AddBinaryPatternGroupMember(
                              new RDFPattern(describeResource, new RDFVariable("?PREDICATE"), new RDFVariable("?OBJECT"))
                                  .Union(new RDFPattern(new RDFVariable("?SUBJECT"), new RDFVariable("?PREDICATE"), describeResource))))
                   : new RDFSelectQuery()
                        .AddPatternGroup(new RDFPatternGroup()
                          .AddBinaryPatternGroupMember(
                              new RDFPattern(describeResource, new RDFVariable("?PREDICATE"), new RDFVariable("?OBJECT"))
                                  .Union(new RDFPattern(new RDFVariable("?SUBJECT"), describeResource, new RDFVariable("?OBJECT")))
                                  .Union(new RDFPattern(new RDFVariable("?SUBJECT"), new RDFVariable("?PREDICATE"), describeResource))));
            #endregion

            RDFTable result = describeTemplate.Clone();

            switch (dataSource)
            {
                //GRAPH
                case RDFGraph dataSourceGraph:
                    RDFGraph graph = QueryGraph(dataSourceGraph);
                    RDFTableEngine.MergeTable(result, RDFTable.FromDataTable(graph.ToDataTable()));
                    break;

                //STORE
                case RDFStore dataSourceStore:
                    RDFMemoryStore store = QueryStore(dataSourceStore);
                    RDFTableEngine.MergeTable(result, RDFTable.FromDataTable(store.ToDataTable()));
                    break;

                //FEDERATION / SPARQL ENDPOINT
                default:
                    RDFSelectQuery query = BuildFederationOrSPARQLEndpointQuery();
                    RDFSelectQueryResult queryResults = dataSource.IsSPARQLEndpoint() ? query.ApplyToSPARQLEndpoint((RDFSPARQLEndpoint)dataSource)
                                                                                      : query.ApplyToFederation((RDFFederation)dataSource);
                    RDFTableEngine.MergeTable(result, RDFTable.FromDataTable(queryResults.SelectResults));
                    break;
            }

            return result;
        }

        /// <summary>
        /// Describes the given literal term with data from the given result table
        /// </summary>
        internal RDFTable DescribeLiteralTerm(RDFLiteral describeLiteral, RDFDataSource dataSource, RDFTable describeTemplate)
        {
            #region Utilities
            RDFGraph QueryGraph(RDFGraph dsGraph)
                => dsGraph[l: describeLiteral];

            RDFMemoryStore QueryStore(RDFStore dsStore)
                => dsStore[l: describeLiteral];

            RDFSelectQuery BuildFederationOrSPARQLEndpointQuery()
                => new RDFSelectQuery()
                        .AddPatternGroup(new RDFPatternGroup()
                          .AddPattern(new RDFPattern(new RDFVariable("?SUBJECT"), new RDFVariable("?PREDICATE"), describeLiteral)));
            #endregion

            RDFTable result = describeTemplate.Clone();

            switch (dataSource)
            {
                //GRAPH
                case RDFGraph dataSourceGraph:
                    RDFGraph graph = QueryGraph(dataSourceGraph);
                    RDFTableEngine.MergeTable(result, RDFTable.FromDataTable(graph.ToDataTable()));
                    break;

                //STORE
                case RDFStore dataSourceStore:
                    RDFMemoryStore store = QueryStore(dataSourceStore);
                    RDFTableEngine.MergeTable(result, RDFTable.FromDataTable(store.ToDataTable()));
                    break;

                //FEDERATION / SPARQL ENDPOINT
                default:
                    RDFSelectQuery query = BuildFederationOrSPARQLEndpointQuery();
                    RDFSelectQueryResult queryResults =
                        dataSource.IsSPARQLEndpoint() ? query.ApplyToSPARQLEndpoint((RDFSPARQLEndpoint)dataSource)
                                                      : query.ApplyToFederation((RDFFederation)dataSource);
                    RDFTableEngine.MergeTable(result, RDFTable.FromDataTable(queryResults.SelectResults));
                    break;
            }

            return result;
        }

        /// <summary>
        /// Describes the given variable term with data from the given result table
        /// </summary>
        internal RDFTable DescribeVariableTerm(RDFVariable describeVariable, RDFDataSource dataSource, RDFTable describeTemplate, RDFTable resultTable)
        {
            RDFTable result = describeTemplate.Clone();

            //In order to be processed this variable must be a column of the results table!
            string describeVariableName = describeVariable.ToString();
            if (!resultTable.HasColumn(describeVariableName))
                return result;

            //Iterate the results table's rows to retrieve terms to be described
            foreach (RDFPatternMember describeVariableValue in
                      (from RDFTableRow resultRow
                       in resultTable.Rows
                       where !resultRow.IsUnbound(describeVariableName)
                       select ParseRDFPatternMember(resultRow[describeVariableName])))
            {
                //Execute most appropriate strategy, depending on the type of the variable value
                switch (describeVariableValue)
                {
                    //RESOURCE
                    case RDFResource describeResource:
                        RDFTable describeResourceTable = DescribeResourceTerm(describeResource, dataSource, describeTemplate);
                        RDFTableEngine.MergeTable(result, describeResourceTable);
                        break;

                    //LITERAL
                    case RDFLiteral describeLiteral:
                        RDFTable describeLiteralTable = DescribeLiteralTerm(describeLiteral, dataSource, describeTemplate);
                        RDFTableEngine.MergeTable(result, describeLiteralTable);
                        break;
                }
            }

            return result;
        }

        /// <summary>
        /// Fetches the describe variables from the given collection of query members and propagates them to the given describe query
        /// </summary>
        internal void FetchDescribeVariablesFromQueryMembers(RDFDescribeQuery describeQuery, IEnumerable<RDFQueryMember> evaluableQueryMembers)
        {
            foreach (RDFQueryMember evaluableQueryMember in evaluableQueryMembers)
            {
                switch (evaluableQueryMember)
                {
                    //PATTERN GROUP
                    case RDFPatternGroup pgEvaluableQueryMember:
                        pgEvaluableQueryMember.Variables.ForEach(v => describeQuery.AddDescribeTerm(v));
                        break;

                    //SUBQUERY
                    case RDFSelectQuery sqEvaluableQueryMember:
                        FetchDescribeVariablesFromQueryMembers(describeQuery, sqEvaluableQueryMember.GetEvaluableQueryMembers());
                        break;

                    //OPERATOR TREE NODE (Union/Minus): recurse into both operands so that the
                    //variables of the leaf pattern groups and subqueries are collected for "DESCRIBE *"
                    case RDFBinaryQueryMember opEvaluableQueryMember:
                        FetchDescribeVariablesFromQueryMembers(describeQuery, new RDFQueryMember[] { opEvaluableQueryMember.LeftOperand, opEvaluableQueryMember.RightOperand });
                        break;
                }
            }
        }

        // TREE-BASED OPERATOR EVALUATION

        /// <summary>
        /// Recursively evaluates a binary operator tree at the query-member level (between pattern groups
        /// and subqueries). Each leaf is evaluated independently on a dedicated engine instance so that
        /// intermediate result dictionaries don't collide; then the operator (Union → merge, Minus → diff)
        /// is applied to combine left and right result tables into the final table for this tree node.
        /// </summary>
        internal RDFTable EvaluateOperatorQueryMemberTree(RDFBinaryQueryMember binaryNode, RDFDataSource datasource)
        {
            //Recursively evaluate the left subtree into a result table
            RDFTable leftResultTable = EvaluateQueryMemberLeafOrSubtree(binaryNode.LeftOperand, datasource);

            //Recursively evaluate the right subtree into a result table
            RDFTable rightResultTable = EvaluateQueryMemberLeafOrSubtree(binaryNode.RightOperand, datasource);

            //Apply the binary operator to the two result tables
            switch (binaryNode.OperatorType)
            {
                case RDFQueryEnums.RDFBinaryOperatorType.Union:
                    //Union merges right into a copy of left (preserving left rows, appending right rows)
                    RDFTable unionResultTable = leftResultTable.Clone();
                    RDFTableEngine.MergeTable(unionResultTable, leftResultTable);
                    RDFTableEngine.MergeTable(unionResultTable, rightResultTable);
                    return unionResultTable;

                case RDFQueryEnums.RDFBinaryOperatorType.Minus:
                    //Minus keeps only the left rows that no right row subtracts
                    return RDFTableEngine.DiffJoinTables(leftResultTable, rightResultTable);

                default:
                    return new RDFTable();
            }
        }

        /// <summary>
        /// Evaluates a single leaf (pattern group or subquery) or recurses into an operator subtree,
        /// returning the resulting table. Each leaf is evaluated on a fresh engine instance so that
        /// its PatternGroupMemberResultTables / QueryMemberResultTables don't interfere with siblings.
        /// </summary>
        private RDFTable EvaluateQueryMemberLeafOrSubtree(RDFQueryMember queryMember, RDFDataSource datasource)
        {
            switch (queryMember)
            {
                case RDFPatternGroup patternGroupLeaf:
                {
                    //Evaluate the pattern group on a dedicated engine to isolate its intermediate tables
                    RDFQueryEngine leafEngine = new RDFQueryEngine(QueryContext);
                    leafEngine.EvaluatePatternGroup(patternGroupLeaf, datasource);
                    leafEngine.FinalizePatternGroup(patternGroupLeaf);
                    leafEngine.ApplyFilters(patternGroupLeaf);

                    //Retrieve the finalized result table (may be absent if the patternGroup had no evaluable members)
                    if (leafEngine.QueryMemberResultTables.TryGetValue(patternGroupLeaf.QueryMemberID, out RDFTable patternGroupResult))
                        return patternGroupResult;
                    return new RDFTable();
                }

                case RDFSelectQuery subQueryLeaf:
                {
                    //Evaluate the subquery on a dedicated engine, just like the inline subquery path
                    if (datasource.IsSPARQLEndpoint())
                    {
                        RDFSelectQueryResult subQueryResult = subQueryLeaf.ApplyToDataSource(datasource);
                        return RDFTable.FromDataTable(subQueryResult.SelectResults);
                    }
                    return new RDFQueryEngine(QueryContext).EvaluateSelectQueryToTable(subQueryLeaf, datasource);
                }

                case RDFBinaryQueryMember operatorSubtree:
                    //Recurse into the operator subtree
                    return EvaluateOperatorQueryMemberTree(operatorSubtree, datasource);

                case RDFService serviceLeaf when serviceLeaf.EndpointVariable == null:
                    //Concrete-endpoint SERVICE as an isolated leaf (e.g. inside a binary tree or EXISTS): it has no
                    //sibling context to depend on, so it can be queried directly against its own endpoint. A
                    //variable-endpoint SERVICE in this position has no binder visible and falls through to empty.
                    return RDFServiceEngine.EvaluateConcreteService(serviceLeaf);

                default:
                    return new RDFTable();
            }
        }

        /// <summary>
        /// Pre-evaluates the inner group graph pattern of every EXISTS nested in the given expressions, storing the
        /// result into each <see cref="RDFExistsExpression.PatternResults"/>. EXISTS lives in the value-expression
        /// world (it can sit inside FILTER/BIND/projection/ORDER BY/GROUP BY/HAVING expressions), but the data source
        /// is available only to the engine — not to <see cref="RDFTableEngine"/>'s per-row expression evaluation — so
        /// the inner pattern must be evaluated ONCE here, up front, turning the later per-row work into a pure
        /// correlation lookup. The inner pattern is evaluated via the same leaf evaluator used by EXISTS filters of old
        /// and by binary algebra trees, so any group graph pattern shape (SubSelect, UNION/OPTIONAL/MINUS, …) works.
        /// </summary>
        private void PreEvaluateNestedExistsExpressions(IEnumerable<RDFExpression> expressions, RDFDataSource dataSource)
        {
            foreach (RDFExpression expression in expressions)
                foreach (RDFExistsExpression existsExpression in RDFExistsExpression.FindNestedExistsExpressions(expression))
                    existsExpression.PatternResults = EvaluateQueryMemberLeafOrSubtree(existsExpression.GroupGraphPattern, dataSource);
        }

        /// <summary>
        /// Gathers every query-level expression that could host a nested EXISTS: the projection expressions
        /// (<c>(expr AS ?v)</c> in SELECT), the ORDER BY keys, and the GROUP BY partition-key/aggregator-argument/HAVING
        /// expressions. The WHERE-clause filters and BINDs are pre-evaluated separately (at pattern-group / query scope),
        /// so they are deliberately not collected here.
        /// </summary>
        private static IEnumerable<RDFExpression> CollectQueryLevelExpressions(RDFQuery query)
        {
            //Projection expressions: '(expr AS ?v)' in the SELECT clause (only SELECT queries project expressions)
            if (query is RDFSelectQuery selectQuery)
                foreach (KeyValuePair<RDFVariable, (int, RDFExpression)> projectionVar in selectQuery.ProjectionVars)
                    if (projectionVar.Value.Item2 != null)
                        yield return projectionVar.Value.Item2;

            //ORDER BY keys are full expressions (a bare variable is just an RDFVariableExpression carrying no EXISTS)
            foreach (RDFOrderByModifier orderByModifier in query.GetModifiers().OfType<RDFOrderByModifier>())
                yield return orderByModifier.Expression;

            //GROUP BY: partition-key expressions, aggregator argument expressions and the free HAVING condition
            RDFGroupByModifier groupByModifier = query.GetModifiers().OfType<RDFGroupByModifier>().FirstOrDefault();
            if (groupByModifier != null)
            {
                foreach (RDFGroupByCondition partitionCondition in groupByModifier.PartitionConditions.Where(condition => condition.IsExpression))
                    yield return partitionCondition.Expression;
                foreach (RDFAggregator aggregator in groupByModifier.Aggregators.Where(ag => ag.Metadata.AggregatorExpression != null))
                    yield return aggregator.Metadata.AggregatorExpression;
                if (groupByModifier.HavingExpression != null)
                    yield return groupByModifier.HavingExpression;
            }
        }

        /// <summary>
        /// Pre-evaluates every EXISTS nested in the given filters. Every FILTER is now an <see cref="RDFFilter"/>
        /// wrapping a single boolean expression (the boolean connectives <c>&amp;&amp;</c>/<c>||</c>/<c>!</c> live inside
        /// that expression as <see cref="RDFBooleanAndExpression"/>/<see cref="RDFBooleanOrExpression"/>/<see cref="RDFNotExpression"/>),
        /// so each filter's expression is routed through <see cref="PreEvaluateNestedExistsExpressions"/>, which descends
        /// the whole expression tree (including those connectives) down to every nested EXISTS.
        /// </summary>
        private void PreEvaluateExistsInFilters(IEnumerable<RDFFilter> filters, RDFDataSource dataSource)
        {
            foreach (RDFFilter filter in filters)
                if (filter is RDFFilter)
                    PreEvaluateNestedExistsExpressions(new[] { filter.Expression }, dataSource);
        }

        /// <summary>
        /// Recursively evaluates a binary operator tree at the pattern-group-member level (between
        /// patterns and property paths within a single pattern group). Each leaf pattern/property path
        /// is evaluated against the datasource; then the operator (Union → merge, Minus → diff) is
        /// applied to combine left and right result tables into the final table for this tree node.
        /// </summary>
        internal RDFTable EvaluateOperatorPatternGroupMemberTree(RDFBinaryPatternGroupMember binaryNode, RDFDataSource datasource)
        {
            //Recursively evaluate the left subtree into a result table
            RDFTable leftResultTable = EvaluatePatternGroupMemberLeafOrSubtree(binaryNode.LeftOperand, datasource);

            //Recursively evaluate the right subtree into a result table
            RDFTable rightResultTable = EvaluatePatternGroupMemberLeafOrSubtree(binaryNode.RightOperand, datasource);

            //Apply the binary operator to the two result tables
            switch (binaryNode.OperatorType)
            {
                case RDFQueryEnums.RDFBinaryOperatorType.Union:
                    //Union merges right into a copy of left (preserving left rows, appending right rows)
                    RDFTable unionResultTable = leftResultTable.Clone();
                    RDFTableEngine.MergeTable(unionResultTable, leftResultTable);
                    RDFTableEngine.MergeTable(unionResultTable, rightResultTable);
                    return unionResultTable;

                case RDFQueryEnums.RDFBinaryOperatorType.Minus:
                    //Minus keeps only the left rows that no right row subtracts
                    return RDFTableEngine.DiffJoinTables(leftResultTable, rightResultTable);

                default:
                    return new RDFTable();
            }
        }

        /// <summary>
        /// Evaluates a single pattern-group-member leaf (pattern or property path) or recurses into
        /// an operator subtree, returning the resulting table.
        /// </summary>
        private RDFTable EvaluatePatternGroupMemberLeafOrSubtree(RDFPatternGroupMember pgMember, RDFDataSource datasource)
        {
            switch (pgMember)
            {
                case RDFPattern patternLeaf:
                    //Evaluate the pattern directly against the datasource
                    return ApplyPattern(patternLeaf, datasource);

                case RDFPropertyPath propertyPathLeaf:
                    //Evaluate the property path directly against the datasource
                    return ApplyPropertyPath(propertyPathLeaf, datasource);

                case RDFBinaryPatternGroupMember operatorSubtree:
                    //Recurse into the operator subtree
                    return EvaluateOperatorPatternGroupMemberTree(operatorSubtree, datasource);

                default:
                    return new RDFTable();
            }
        }
        #endregion
    }
}