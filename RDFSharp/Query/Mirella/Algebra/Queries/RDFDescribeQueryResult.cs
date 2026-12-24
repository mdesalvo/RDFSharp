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
using System.Data;
using System.Threading.Tasks;
using RDFSharp.Model;
using RDFSharp.Store;

namespace RDFSharp.Query
{
    /// <summary>
    /// RDFDescribeQueryResult is a container for SPARQL "DESCRIBE" query results.
    /// </summary>
    public sealed class RDFDescribeQueryResult : RDFQueryResult
    {
        #region Properties
        /// <summary>
        /// Tabular response of the query
        /// </summary>
        public DataTable DescribeResults
            //Whoever only counts, serializes or converts the results never pays for their copy as strings
            => _describeResults ?? (_describeResults = ResultTable.ToDataTable());
        private DataTable _describeResults;

        /// <summary>
        /// Table holding the RDF terms of the results, of which the tabular response is a copy as strings
        /// </summary>
        internal RDFTable ResultTable { get; }

        /// <summary>
        /// Gets the number of results produced by the query
        /// </summary>
        public long DescribeResultsCount
            => ResultTable.RowsCount;
        #endregion

        #region Ctors
        /// <summary>
        /// Builds an empty DESCRIBE result
        /// </summary>
        internal RDFDescribeQueryResult() : this(new RDFTable()) { }

        /// <summary>
        /// Builds a DESCRIBE result on the given table
        /// </summary>
        internal RDFDescribeQueryResult(RDFTable resultTable)
            => ResultTable = resultTable;
        #endregion

        #region Methods
        /// <summary>
        /// Gets a graph corresponding to the query result
        /// </summary>
        public RDFGraph ToRDFGraph()
        {
            RDFGraph result = new RDFGraph();

            //Iterate the table rows and generate the corresponding triples to be added to the result graph
            foreach (RDFTableRow resultRow in ResultTable.Rows)
            {
                RDFResource subj = (RDFResource)resultRow["?SUBJECT"];
                RDFResource pred = (RDFResource)resultRow["?PREDICATE"];
                if (resultRow["?OBJECT"] is RDFResource objRes)
                    result.AddTriple(new RDFTriple(subj, pred, objRes));
                else
                    result.AddTriple(new RDFTriple(subj, pred, (RDFLiteral)resultRow["?OBJECT"]));
            }

            return result;
        }

        /// <summary>
        /// Asynchronously gets a graph corresponding to the query result
        /// </summary>
        public Task<RDFGraph> ToRDFGraphAsync()
            => Task.Run(ToRDFGraph);

        /// <summary>
        /// Gets a memory store corresponding to the query result
        /// </summary>
        public RDFMemoryStore ToRDFMemoryStore()
        {
            RDFMemoryStore result = new RDFMemoryStore();

            //Prepare context data
            bool hasCtx = ResultTable.HasColumn("?CONTEXT");
            RDFContext defCtx = new RDFContext();
            //The quadruples of a graph share the context of its name, instead of reading its IRI again one by one
            Dictionary<RDFPatternMember, RDFContext> contexts = new Dictionary<RDFPatternMember, RDFContext>();

            //Iterate the table rows and generate the corresponding quadruples to be added to the result memory store
            foreach (RDFTableRow resultRow in ResultTable.Rows)
            {
                //In case the context column is unbound, we can safely apply default context
                RDFContext ctx = defCtx;
                if (hasCtx && resultRow.IsBound("?CONTEXT") && !contexts.TryGetValue(resultRow["?CONTEXT"], out ctx))
                    contexts[resultRow["?CONTEXT"]] = ctx = new RDFContext(resultRow["?CONTEXT"].ToString());
                RDFResource subj = (RDFResource)resultRow["?SUBJECT"];
                RDFResource pred = (RDFResource)resultRow["?PREDICATE"];
                if (resultRow["?OBJECT"] is RDFResource objRes)
                    result.AddQuadruple(new RDFQuadruple(ctx, subj, pred, objRes));
                else
                    result.AddQuadruple(new RDFQuadruple(ctx, subj, pred, (RDFLiteral)resultRow["?OBJECT"]));
            }

            return result;
        }

        /// <summary>
        /// Asynchronously gets a memory store corresponding to the query result
        /// </summary>
        public Task<RDFMemoryStore> ToRDFMemoryStoreAsync()
            => Task.Run(ToRDFMemoryStore);

        /// <summary>
        /// Gets a query result corresponding to the given graph
        /// </summary>
        public static RDFDescribeQueryResult FromRDFGraph(RDFGraph graph)
        {
            //Without a graph there are no results
            if (graph == null)
                return new RDFDescribeQueryResult();

            //The pattern matching every triple gives the whole graph as a table, which exports the name of the graph as its own
            RDFTable resultTable = new RDFQueryEngine().ApplyPatternToGraph(RDFQueryEngine.AnyTriplePattern, graph);
            resultTable.Name = graph.ToString();
            return new RDFDescribeQueryResult(resultTable);
        }

        /// <summary>
        /// Asynchronously gets a query result corresponding to the given graph
        /// </summary>
        public static Task<RDFDescribeQueryResult> FromRDFGraphAsync(RDFGraph graph)
            => Task.Run(() => FromRDFGraph(graph));

        /// <summary>
        /// Gets a query result corresponding to the given memory store
        /// </summary>
        public static RDFDescribeQueryResult FromRDFMemoryStore(RDFMemoryStore store)
        {
            //Without a store there are no results
            if (store == null)
                return new RDFDescribeQueryResult();

            //The pattern matching every quadruple gives the whole store as a table, which exports the name of the store as its own
            RDFTable resultTable = new RDFQueryEngine().ApplyPatternToStore(RDFQueryEngine.AnyQuadruplePattern, store);
            resultTable.Name = store.ToString();
            return new RDFDescribeQueryResult(resultTable);
        }

        /// <summary>
        /// Asynchronously gets a query result corresponding to the given memory store
        /// </summary>
        public static Task<RDFDescribeQueryResult> FromRDFMemoryStoreAsync(RDFMemoryStore store)
            => Task.Run(() => FromRDFMemoryStore(store));
        #endregion
    }
}