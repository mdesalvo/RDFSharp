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

using System.Data;
using System.Threading.Tasks;
using RDFSharp.Model;

namespace RDFSharp.Query
{
    /// <summary>
    /// RDFConstructQueryResult is a container for SPARQL "CONSTRUCT" query results.
    /// </summary>
    public sealed class RDFConstructQueryResult : RDFQueryResult
    {
        #region Properties
        /// <summary>
        /// Tabular response of the query
        /// </summary>
        public DataTable ConstructResults
            //Whoever only counts, serializes or converts the results never pays for their copy as strings
            => _constructResults ?? (_constructResults = ResultTable.ToDataTable());
        private DataTable _constructResults;

        /// <summary>
        /// Table holding the RDF terms of the results, of which the tabular response is a copy as strings
        /// </summary>
        internal RDFTable ResultTable { get; }

        /// <summary>
        /// Gets the number of results produced by the query
        /// </summary>
        public long ConstructResultsCount
            => ResultTable.RowsCount;
        #endregion

        #region Ctors
        /// <summary>
        /// Builds an empty CONSTRUCT result
        /// </summary>
        internal RDFConstructQueryResult() : this(new RDFTable()) { }

        /// <summary>
        /// Builds a CONSTRUCT result on the given table
        /// </summary>
        internal RDFConstructQueryResult(RDFTable resultTable)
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
        /// Gets a query result corresponding to the given graph
        /// </summary>
        public static RDFConstructQueryResult FromRDFGraph(RDFGraph graph)
        {
            //Without a graph there are no results
            if (graph == null)
                return new RDFConstructQueryResult();

            //The pattern matching every triple gives the whole graph as a table, which exports the name of the graph as its own
            RDFTable resultTable = new RDFQueryEngine().ApplyPatternToGraph(RDFQueryEngine.AnyTriplePattern, graph);
            resultTable.Name = graph.ToString();
            return new RDFConstructQueryResult(resultTable);
        }

        /// <summary>
        /// Asynchronously gets a query result corresponding to the given graph
        /// </summary>
        public static Task<RDFConstructQueryResult> FromRDFGraphAsync(RDFGraph graph)
            => Task.Run(() => FromRDFGraph(graph));
        #endregion
    }
}