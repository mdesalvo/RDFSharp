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
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RDFSharp.Model;
using RDFSharp.Query;
using RDFSharp.Store;

namespace RDFSharp.Test.Query;

/// <summary>
/// Unit tests for RDFQueryContext: the default graph of a plain query and the context in which a GRAPH clause makes a graph active.
/// </summary>
[TestClass]
public class RDFQueryContextTest
{
    [TestMethod]
    public void ShouldCreateContextOfPlainQuery()
    {
        RDFQueryContext queryContext = new RDFQueryContext();

        Assert.IsNull(queryContext.PreBoundValues);
        Assert.IsNull(queryContext.DataSource);
        Assert.IsNull(queryContext.ActiveGraph);
    }

    [TestMethod]
    public void ShouldCreateContextWithPreBoundSolution()
    {
        RDFValues thisBinding = new RDFValues().AddColumn(new RDFVariable("?this"), new List<RDFPatternMember> { new RDFResource("ex:s1") });

        RDFQueryContext queryContext = new RDFQueryContext(thisBinding);

        Assert.AreSame(thisBinding, queryContext.PreBoundValues);
        Assert.IsNull(queryContext.ActiveGraph);
    }

    [TestMethod]
    public void ShouldMakeGraphActiveKeepingPreBoundSolution()
    {
        RDFValues thisBinding = new RDFValues().AddColumn(new RDFVariable("?this"), new List<RDFPatternMember> { new RDFResource("ex:s1") });
        RDFQueryContext queryContext = new RDFQueryContext(thisBinding);
        RDFMemoryStore store = new RDFMemoryStore();
        RDFVariable graphVariable = new RDFVariable("?g");

        RDFQueryContext graphContext = queryContext.ForActiveGraph(graphVariable, store);

        //The new context makes the graph active over the store, while the enclosing evaluation keeps its default graph
        Assert.AreSame(thisBinding, graphContext.PreBoundValues);
        Assert.AreSame(store, graphContext.DataSource);
        Assert.AreSame(graphVariable, graphContext.ActiveGraph);
        Assert.IsNull(queryContext.DataSource);
        Assert.IsNull(queryContext.ActiveGraph);
    }

    [TestMethod]
    public void ShouldMakeInnerGraphActiveOverTheSameDataSource()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        RDFQueryContext outerGraphContext = new RDFQueryContext().ForActiveGraph(new RDFVariable("?g"), store);

        RDFQueryContext innerGraphContext = outerGraphContext.ForActiveGraph(new RDFContext("ex:g1"), store);

        Assert.AreEqual("ex:g1", innerGraphContext.ActiveGraph.ToString());
        Assert.AreEqual("?G", outerGraphContext.ActiveGraph.ToString());
        Assert.AreSame(store, innerGraphContext.DataSource);
    }
}