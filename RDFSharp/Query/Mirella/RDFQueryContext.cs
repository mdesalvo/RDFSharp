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

using RDFSharp.Model;

namespace RDFSharp.Query
{
    /// <summary>
    /// RDFQueryContext carries what a query engine hands over to the engines it starts for subqueries, operands and named graphs.
    /// </summary>
    /// <remarks>It never changes once built: a GRAPH clause asks for a new context with ForActiveGraph, so the enclosing evaluation keeps its own.</remarks>
    internal sealed class RDFQueryContext
    {
        #region Properties
        /// <summary>
        /// The solution pre-bound into every group graph pattern of the query (the $this of SHACL-SPARQL).
        /// </summary>
        internal RDFValues PreBoundValues { get; }

        /// <summary>
        /// The data source the query was applied to, where a GRAPH clause finds the named graphs: set only while a graph is active.
        /// </summary>
        internal RDFDataSource DataSource { get; private set; }

        /// <summary>
        /// The graph made active by the GRAPH clause being evaluated, as written there (an IRI or a variable): null is the default graph.
        /// </summary>
        internal RDFPatternMember ActiveGraph { get; private set; }
        #endregion

        #region Ctors
        /// <summary>
        /// Builds the context of a query evaluated on its default graph, with the given solution pre-bound into it.
        /// </summary>
        internal RDFQueryContext(RDFValues preBoundValues = null)
            //SHACL-SPARQL validates each focus node by pre-binding it as $this, while a plain query has no pre-bound solution
            => PreBoundValues = preBoundValues;
        #endregion

        #region Methods
        /// <summary>
        /// Gives the context in which P of Graph(g, P) is evaluated: this context, with the given graph active over the given data source.
        /// </summary>
        internal RDFQueryContext ForActiveGraph(RDFPatternMember activeGraph, RDFDataSource dataSource)
        {
            //The pre-bound solution holds inside the GRAPH clause too, so the new context starts as a copy of this one
            RDFQueryContext graphContext = (RDFQueryContext)MemberwiseClone();

            //The data source keeps the named graphs for the patterns of an inner GRAPH clause, which look past the active graph
            graphContext.DataSource = dataSource;

            //The active graph tells the patterns of this GRAPH clause, answered by its graph alone, from those of an inner one
            graphContext.ActiveGraph = activeGraph;
            return graphContext;
        }
        #endregion
    }
}