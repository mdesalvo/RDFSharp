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

using Microsoft.VisualStudio.TestTools.UnitTesting;
using RDFSharp.Model;
using RDFSharp.Store;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Net;
using RDFSharp.Query;
using System.Threading;
using System.Threading.Tasks;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace RDFSharp.Test.Store;

[TestClass]
public class RDFMemoryStoreTest
{
    #region Tests (Sync)
    [TestMethod]
    public void ShouldCreateMemoryStore()
    {
        RDFMemoryStore store = new RDFMemoryStore();

        Assert.IsNotNull(store);
        Assert.IsTrue(store.StoreType.Equals("MEMORY", StringComparison.Ordinal));
        Assert.IsNotNull(store.Index);
        Assert.IsNotNull(store.Index.Hashes);
        Assert.AreEqual(0, store.QuadruplesCount);
        Assert.IsEmpty(store.Index.Contexts);
        Assert.IsEmpty(store.Index.Resources);
        Assert.IsEmpty(store.Index.Literals);
        Assert.IsEmpty(store.Index.IDXContexts);
        Assert.IsEmpty(store.Index.IDXSubjects);
        Assert.IsEmpty(store.Index.IDXPredicates);
        Assert.IsEmpty(store.Index.IDXObjects);
        Assert.IsEmpty(store.Index.IDXLiterals);
        Assert.IsTrue(store.StoreID.Equals(RDFModelUtilities.CreateHash(store.ToString())));
        Assert.IsTrue(store.ToString().Equals($"MEMORY|ID={store.StoreGUID}", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldCreateMemoryStoreWithQuadruples()
    {
        RDFMemoryStore store = new RDFMemoryStore(
        [
            new RDFQuadruple(new RDFContext("ex:c"), new RDFResource("ex:s"), new RDFResource("ex:p"), new RDFResource("ex:o")),
            new RDFQuadruple(new RDFContext("ex:c"), new RDFResource("ex:s"), new RDFResource("ex:p"), new RDFPlainLiteral("lit"))
        ]);

        Assert.IsNotNull(store);
        Assert.IsTrue(store.StoreType.Equals("MEMORY", StringComparison.Ordinal));
        Assert.IsNotNull(store.Index);
        Assert.IsNotNull(store.Index.Hashes);
        Assert.AreEqual(2, store.QuadruplesCount);
        Assert.HasCount(1, store.Index.Contexts);
        Assert.HasCount(3, store.Index.Resources);
        Assert.HasCount(1, store.Index.Literals);
        Assert.HasCount(1, store.Index.IDXContexts);
        Assert.HasCount(1, store.Index.IDXSubjects);
        Assert.HasCount(1, store.Index.IDXPredicates);
        Assert.HasCount(1, store.Index.IDXObjects);
        Assert.HasCount(1, store.Index.IDXLiterals);
        Assert.IsTrue(store.StoreID.Equals(RDFModelUtilities.CreateHash(store.ToString())));
        Assert.IsTrue(store.ToString().Equals($"MEMORY|ID={store.StoreGUID}", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldEnumerateQuadruples()
    {
        RDFMemoryStore store = new RDFMemoryStore(
        [
            new RDFQuadruple(new RDFContext("ex:c"), new RDFResource("ex:s"), new RDFResource("ex:p"), new RDFResource("ex:o")),
            new RDFQuadruple(new RDFContext("ex:c"), new RDFResource("ex:s"), new RDFResource("ex:p"), new RDFPlainLiteral("lit"))
        ]);

        int i = store.Count();
        Assert.AreEqual(2, i);

        int j = 0;
        IEnumerator<RDFQuadruple> quads = store.QuadruplesEnumerator;
        while (quads.MoveNext()) j++;
        Assert.AreEqual(2, j);
    }

    [TestMethod]
    public void ShouldDisposeMemoryStoreWithUsing()
    {
        RDFMemoryStore store;
        using (store = new RDFMemoryStore([
                   new RDFQuadruple(new RDFContext("ex:c"), new RDFResource("ex:s"), new RDFResource("ex:p"), new RDFResource("ex:o")) ]))
        {
            Assert.IsFalse(store.Disposed);
            Assert.IsNotNull(store.Index);
        }
        Assert.IsTrue(store.Disposed);
        Assert.IsNull(store.Index);
    }

    [TestMethod]
    public void ShouldEqualsMemoryStores()
    {
        RDFMemoryStore store1 = new RDFMemoryStore();
        Assert.IsTrue(store1.Equals(store1));
        Assert.IsFalse(store1.Equals(null));

        RDFMemoryStore store2 = new RDFMemoryStore();
        Assert.IsTrue(store1.Equals(store2));

        store2.AddQuadruple(new RDFQuadruple(new RDFContext("ex:c"), new RDFResource("ex:s"), new RDFResource("ex:p"), new RDFResource("ex:o")));
        Assert.IsFalse(store1.Equals(store2));

        store1.AddQuadruple(new RDFQuadruple(new RDFContext("ex:c"), new RDFResource("ex:s"), new RDFResource("ex:p"), new RDFResource("ex:o")));
        Assert.IsTrue(store1.Equals(store2));

        store1.AddQuadruple(new RDFQuadruple(new RDFContext("ex:c"), new RDFResource("ex:s"), new RDFResource("ex:p"), new RDFResource("ex:o1")));
        store2.AddQuadruple(new RDFQuadruple(new RDFContext("ex:c"), new RDFResource("ex:s"), new RDFResource("ex:p"), new RDFResource("ex:o2")));
        Assert.IsFalse(store1.Equals(store2));
    }

    [TestMethod]
    public void ShouldMergeGraph()
    {
        RDFGraph graph = new RDFGraph([
            new RDFTriple(new RDFResource("ex:subj"),new RDFResource("ex:pred"),new RDFResource("ex:obj")),
            new RDFTriple(new RDFResource("ex:subj"),new RDFResource("ex:pred"),new RDFPlainLiteral("lit"))
        ]).SetContext(new Uri("ex:ctx"));
        RDFMemoryStore store = new RDFMemoryStore();
        store.MergeGraph(graph);

        Assert.AreEqual(2, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit"))));

        store.MergeGraph(null);
        Assert.AreEqual(2, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldAddQuadruple()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));

        store.AddQuadruple(null);
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRemoveQuadruple()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.RemoveQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));

        store.RemoveQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        Assert.AreEqual(1, store.QuadruplesCount);

        store.RemoveQuadruple(null);
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRemoveQuadruplesByContext()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.RemoveQuadruples(c: new RDFContext("ex:ctx1"));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));

        store.RemoveQuadruples(c: new RDFContext("ex:ctx1"));
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRemoveQuadruplesBySubject()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj1"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj2"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.RemoveQuadruples(s: new RDFResource("ex:subj1"));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj2"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));

        store.RemoveQuadruples(s: new RDFResource("ex:subj1"));
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRemoveQuadruplesByPredicate()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred1"), new RDFResource("ex:obj")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred2"), new RDFResource("ex:obj")));
        store.RemoveQuadruples(p: new RDFResource("ex:pred1"));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred2"), new RDFResource("ex:obj"))));

        store.RemoveQuadruples(p: new RDFResource("ex:pred1"));
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRemoveQuadruplesByObject()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj1")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj2")));
        store.RemoveQuadruples(o: new RDFResource("ex:obj1"));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj2"))));

        store.RemoveQuadruples(o: new RDFResource("ex:obj1"));
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRemoveQuadruplesByLiteral()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit","en-US")));
        store.RemoveQuadruples(l: new RDFPlainLiteral("lit"));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit","en-US"))));

        store.RemoveQuadruples(l: new RDFPlainLiteral("lit"));
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRemoveQuadruplesByContextSubject()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.RemoveQuadruples(c: new RDFContext("ex:ctx1"), s: new RDFResource("ex:subj"));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));

        store.RemoveQuadruples(c: new RDFContext("ex:ctx2"), s: new RDFResource("ex:subj1"));
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRemoveQuadruplesByContextPredicate()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.RemoveQuadruples(c: new RDFContext("ex:ctx1"), p: new RDFResource("ex:pred"));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));

        store.RemoveQuadruples(c: new RDFContext("ex:ctx2"), p: new RDFResource("ex:pred11"));
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRemoveQuadruplesByContextObject()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.RemoveQuadruples(c: new RDFContext("ex:ctx1"), o: new RDFResource("ex:obj"));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));

        store.RemoveQuadruples(c: new RDFContext("ex:ctx2"), o: new RDFResource("ex:obj1"));
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRemoveQuadruplesByContextLiteral()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.RemoveQuadruples(c: new RDFContext("ex:ctx1"), l: new RDFPlainLiteral("lit"));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));

        store.RemoveQuadruples(c: new RDFContext("ex:ctx2"), l: new RDFPlainLiteral("lit"));
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRemoveQuadruplesByContextSubjectPredicate()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.RemoveQuadruples(c: new RDFContext("ex:ctx1"), s: new RDFResource("ex:subj"), p: new RDFResource("ex:pred"));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));

        store.RemoveQuadruples(c: new RDFContext("ex:ctx2"), s: new RDFResource("ex:subj"), p: new RDFResource("ex:pred1"));
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRemoveQuadruplesByContextSubjectObject()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.RemoveQuadruples(c: new RDFContext("ex:ctx1"), s: new RDFResource("ex:subj"), o: new RDFResource("ex:obj"));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));

        store.RemoveQuadruples(c: new RDFContext("ex:ctx2"), s: new RDFResource("ex:subj"), o: new RDFResource("ex:obj1"));
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRemoveQuadruplesByContextSubjectLiteral()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.RemoveQuadruples(c: new RDFContext("ex:ctx1"), s: new RDFResource("ex:subj"), l: new RDFPlainLiteral("lit"));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));

        store.RemoveQuadruples(c: new RDFContext("ex:ctx2"), s: new RDFResource("ex:subj"), l: new RDFPlainLiteral("lit"));
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRemoveQuadruplesByContextPredicateObject()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.RemoveQuadruples(c: new RDFContext("ex:ctx1"), p: new RDFResource("ex:pred"), o: new RDFResource("ex:obj"));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));

        store.RemoveQuadruples(c: new RDFContext("ex:ctx2"), p: new RDFResource("ex:pred"), o: new RDFResource("ex:obj1"));
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRemoveQuadruplesByContextPredicateLiteral()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.RemoveQuadruples(c: new RDFContext("ex:ctx1"), p: new RDFResource("ex:pred"), l: new RDFPlainLiteral("lit"));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));

        store.RemoveQuadruples(c: new RDFContext("ex:ctx2"), p: new RDFResource("ex:pred"), l: new RDFPlainLiteral("lit"));
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRemoveQuadruplesBySubjectPredicate()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx3"), new RDFResource("ex:subj1"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.RemoveQuadruples(s: new RDFResource("ex:subj"), p: new RDFResource("ex:pred"));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx3"), new RDFResource("ex:subj1"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));

        store.RemoveQuadruples(s: new RDFResource("ex:subj"), p: new RDFResource("ex:pred"));
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRemoveQuadruplesBySubjectObject()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx3"), new RDFResource("ex:subj1"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.RemoveQuadruples(s: new RDFResource("ex:subj"), o: new RDFResource("ex:obj"));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx3"), new RDFResource("ex:subj1"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));

        store.RemoveQuadruples(s: new RDFResource("ex:subj1"), o: new RDFResource("ex:obj1"));
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRemoveQuadruplesBySubjectLiteral()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.RemoveQuadruples(s: new RDFResource("ex:subj"), l: new RDFPlainLiteral("lit"));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));

        store.RemoveQuadruples(s: new RDFResource("ex:subj"), l: new RDFPlainLiteral("lit"));
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRemoveQuadruplesByPredicateObject()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx3"), new RDFResource("ex:subj"), new RDFResource("ex:pred1"), new RDFResource("ex:obj")));
        store.RemoveQuadruples(p: new RDFResource("ex:pred"), o: new RDFResource("ex:obj"));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx3"), new RDFResource("ex:subj"), new RDFResource("ex:pred1"), new RDFResource("ex:obj"))));

        store.RemoveQuadruples(p: new RDFResource("ex:pred1"), o: new RDFResource("ex:obj1"));
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRemoveQuadruplesByPredicateLiteral()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.RemoveQuadruples(p: new RDFResource("ex:pred"), l: new RDFPlainLiteral("lit"));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));

        store.RemoveQuadruples(p: new RDFResource("ex:pred"), l: new RDFPlainLiteral("lit"));
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldClearQuadruples()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        store.ClearQuadruples();

        Assert.AreEqual(0, store.QuadruplesCount);
        Assert.IsEmpty(store.Index.IDXContexts);
        Assert.IsEmpty(store.Index.IDXSubjects);
        Assert.IsEmpty(store.Index.IDXPredicates);
        Assert.IsEmpty(store.Index.IDXObjects);
        Assert.IsEmpty(store.Index.IDXLiterals);
    }

    [TestMethod]
    public void ShouldContainQuadruples()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));

        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit"))));
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));
    }

    [TestMethod]
    public void ShouldNotContainQuadruples()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));

        Assert.IsFalse(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("ex:ctx3"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit"))));
        Assert.IsFalse(store.ContainsQuadruple(null));
    }

    [TestMethod]
    public void ShouldSelectAllQuadruplesByAccessor()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore store2 = store[null, null, null, null, null];

        Assert.IsNotNull(store2);
        Assert.AreEqual(2, store2.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldSelectAllQuadruples()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        List<RDFQuadruple> select = store.SelectQuadruples();

        Assert.IsNotNull(select);
        Assert.HasCount(2, select);
    }

    [TestMethod]
    public void ShouldSelectQuadruplesByContextAccessor()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore store2 = store[c: new RDFContext("ex:ctx1")];

        Assert.IsNotNull(store2);
        Assert.AreEqual(1, store2.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldSelectQuadruplesByContext()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        List<RDFQuadruple> select = store.SelectQuadruples(c: new RDFContext("ex:ctx1"));

        Assert.IsNotNull(select);
        Assert.HasCount(1, select);
    }

    [TestMethod]
    public void ShouldNotSelectQuadruplesByContextAccessor()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore store2 = store[c: new RDFContext("ex:ctx3")];

        Assert.IsNotNull(store2);
        Assert.AreEqual(0, store2.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldNotSelectQuadruplesByContext()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        List<RDFQuadruple> select = store.SelectQuadruples(c: new RDFContext("ex:ctx3"));

        Assert.IsNotNull(select);
        Assert.IsEmpty(select);
    }

    [TestMethod]
    public void ShouldSelectQuadruplesBySubjectAccessor()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj1"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj2"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore store2 = store[s: new RDFResource("ex:subj1")];

        Assert.IsNotNull(store2);
        Assert.AreEqual(1, store2.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldSelectQuadruplesBySubject()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj1"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj2"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        List<RDFQuadruple> select = store.SelectQuadruples(s: new RDFResource("ex:subj1"));

        Assert.IsNotNull(select);
        Assert.HasCount(1, select);
    }

    [TestMethod]
    public void ShouldNotSelectQuadruplesBySubjectAccessor()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj1"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj2"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore store2 = store[s: new RDFResource("ex:subj3")];

        Assert.IsNotNull(store2);
        Assert.AreEqual(0, store2.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldNotSelectQuadruplesBySubject()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj1"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj2"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        List<RDFQuadruple> select = store.SelectQuadruples(s: new RDFResource("ex:subj3"));

        Assert.IsNotNull(select);
        Assert.IsEmpty(select);
    }

    [TestMethod]
    public void ShouldSelectQuadruplesByPredicateAccessor()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred1"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred2"), new RDFResource("ex:obj")));
        RDFMemoryStore store2 = store[p: new RDFResource("ex:pred1")];

        Assert.IsNotNull(store2);
        Assert.AreEqual(1, store2.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldSelectQuadruplesByPredicate()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred1"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred2"), new RDFResource("ex:obj")));
        List<RDFQuadruple> select = store.SelectQuadruples(p: new RDFResource("ex:pred1"));

        Assert.IsNotNull(select);
        Assert.HasCount(1, select);
    }

    [TestMethod]
    public void ShouldNotSelectQuadruplesByPredicateAccessor()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred1"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred2"), new RDFResource("ex:obj")));
        RDFMemoryStore store2 = store[p: new RDFResource("ex:pred3")];

        Assert.IsNotNull(store2);
        Assert.AreEqual(0, store2.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldNotSelectQuadruplesByPredicate()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred1"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred2"), new RDFResource("ex:obj")));
        List<RDFQuadruple> select = store.SelectQuadruples(p: new RDFResource("ex:pred3"));

        Assert.IsNotNull(select);
        Assert.IsEmpty(select);
    }

    [TestMethod]
    public void ShouldSelectQuadruplesByObjectAccessor()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore store2 = store[o: new RDFResource("ex:obj")];

        Assert.IsNotNull(store2);
        Assert.AreEqual(1, store2.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldSelectQuadruplesByObject()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        List<RDFQuadruple> select = store.SelectQuadruples(o: new RDFResource("ex:obj"));

        Assert.IsNotNull(select);
        Assert.HasCount(1, select);
    }

    [TestMethod]
    public void ShouldNotSelectQuadruplesByObjectAccessor()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore store2 = store[o: new RDFResource("ex:obj3")];

        Assert.IsNotNull(store2);
        Assert.AreEqual(0, store2.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldNotSelectQuadruplesByObject()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        List<RDFQuadruple> select = store.SelectQuadruples(o: new RDFResource("ex:obj3"));

        Assert.IsNotNull(select);
        Assert.IsEmpty(select);
    }

    [TestMethod]
    public void ShouldSelectQuadruplesByLiteralAccessor()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore store2 = store[l: new RDFPlainLiteral("lit")];

        Assert.IsNotNull(store2);
        Assert.AreEqual(1, store2.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldSelectQuadruplesByLiteral()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        List<RDFQuadruple> select = store.SelectQuadruples(l: new RDFPlainLiteral("lit"));

        Assert.IsNotNull(select);
        Assert.HasCount(1, select);
    }

    [TestMethod]
    public void ShouldNotSelectQuadruplesByLiteralAccessor()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore store2 = store[l: new RDFPlainLiteral("lit","en")];

        Assert.IsNotNull(store2);
        Assert.AreEqual(0, store2.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldNotSelectQuadruplesByLiteral()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        List<RDFQuadruple> select = store.SelectQuadruples(l: new RDFPlainLiteral("lit", "en-US"));

        Assert.IsNotNull(select);
        Assert.IsEmpty(select);
    }

    [TestMethod]
    public void ShouldSelectQuadruplesByFullAccessor()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore store2 = store[c: new RDFContext("ex:ctx1"), s: new RDFResource("ex:subj"), p: new RDFResource("ex:pred"), l: new RDFPlainLiteral("lit")];

        Assert.IsNotNull(store2);
        Assert.AreEqual(1, store2.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldNotSelectQuadruplesByFullAccessor()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore store2 = store[c: new RDFContext("ex:ctx1"), s: new RDFResource("ex:subj2"), p: new RDFResource("ex:pred"), l: new RDFPlainLiteral("lit")];

        Assert.IsNotNull(store2);
        Assert.AreEqual(0, store2.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldThrowExceptionOnSelectingQuadruplesByInvalidAccessor()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));

        Assert.ThrowsExactly<RDFStoreException>(() => _ = store[o: new RDFResource("http://obj/"), l: new RDFPlainLiteral("lit")]);
    }

    [TestMethod]
    public void ShouldExtractGraphs()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit","en-US")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit","en-UK")));
        store.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        List<RDFGraph> graphs = store.ExtractGraphs();

        Assert.IsNotNull(graphs);
        Assert.HasCount(2, graphs);
        Assert.IsTrue(graphs.Any(g => g.Context.Equals(new Uri("ex:ctx1"))));
        Assert.IsTrue(graphs.Any(g => g.Context.Equals(new Uri("ex:ctx2"))));
    }

    [TestMethod]
    public void ShouldIntersectStores()
    {
        RDFMemoryStore store1 = new RDFMemoryStore();
        store1.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit","en-US")));
        store1.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit","en-UK")));
        store1.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore store2 = new RDFMemoryStore();
        store2.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit","en-US")));
        store2.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit","en-UK")));
        store2.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx3"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore intersection12 = store1.IntersectWith(store2);

        Assert.IsNotNull(intersection12);
        Assert.AreEqual(2, intersection12.QuadruplesCount);

        RDFMemoryStore intersection21 = store2.IntersectWith(store1);

        Assert.IsNotNull(intersection21);
        Assert.AreEqual(2, intersection21.QuadruplesCount);

        RDFMemoryStore intersectionEmptyA = store1.IntersectWith(new RDFMemoryStore());
        Assert.IsNotNull(intersectionEmptyA);
        Assert.AreEqual(0, intersectionEmptyA.QuadruplesCount);

        RDFMemoryStore intersectionEmptyB = new RDFMemoryStore().IntersectWith(store1);
        Assert.IsNotNull(intersectionEmptyB);
        Assert.AreEqual(0, intersectionEmptyB.QuadruplesCount);

        RDFMemoryStore intersectionNull = store1.IntersectWith(null);
        Assert.IsNotNull(intersectionNull);
        Assert.AreEqual(0, intersectionNull.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldUnionStores()
    {
        RDFMemoryStore store1 = new RDFMemoryStore();
        store1.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit","en-US")));
        store1.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit","en-UK")));
        store1.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore store2 = new RDFMemoryStore();
        store2.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit","en-US")));
        store2.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit","en-UK")));
        store2.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx3"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore union12 = store1.UnionWith(store2);

        Assert.IsNotNull(union12);
        Assert.AreEqual(4, union12.QuadruplesCount);

        RDFMemoryStore union21 = store2.UnionWith(store1);

        Assert.IsNotNull(union21);
        Assert.AreEqual(4, union21.QuadruplesCount);

        RDFMemoryStore unionEmptyA = store1.UnionWith(new RDFMemoryStore());
        Assert.IsNotNull(unionEmptyA);
        Assert.AreEqual(3, unionEmptyA.QuadruplesCount);

        RDFMemoryStore unionEmptyB = new RDFMemoryStore().UnionWith(store1);
        Assert.IsNotNull(unionEmptyB);
        Assert.AreEqual(3, unionEmptyB.QuadruplesCount);

        RDFMemoryStore unionNull = store1.UnionWith(null);
        Assert.IsNotNull(unionNull);
        Assert.AreEqual(3, unionNull.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldDifferenceStores()
    {
        RDFMemoryStore store1 = new RDFMemoryStore();
        store1.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit","en-US")));
        store1.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit","en-UK")));
        store1.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore store2 = new RDFMemoryStore();
        store2.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit","en-US")));
        store2.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit","en-UK")));
        store2.AddQuadruple(new RDFQuadruple(new RDFContext("ex:ctx3"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore difference12 = store1.DifferenceWith(store2);

        Assert.IsNotNull(difference12);
        Assert.AreEqual(1, difference12.QuadruplesCount);

        RDFMemoryStore difference21 = store2.DifferenceWith(store1);

        Assert.IsNotNull(difference21);
        Assert.AreEqual(1, difference21.QuadruplesCount);

        RDFMemoryStore differenceEmptyA = store1.DifferenceWith(new RDFMemoryStore());
        Assert.IsNotNull(differenceEmptyA);
        Assert.AreEqual(3, differenceEmptyA.QuadruplesCount);

        RDFMemoryStore differenceEmptyB = new RDFMemoryStore().DifferenceWith(store1);
        Assert.IsNotNull(differenceEmptyB);
        Assert.AreEqual(0, differenceEmptyB.QuadruplesCount);

        RDFMemoryStore differenceNull = store1.DifferenceWith(null);
        Assert.IsNotNull(differenceNull);
        Assert.AreEqual(3, differenceNull.QuadruplesCount);
    }

    [TestMethod]
    [DataRow(".nq",RDFStoreEnums.RDFFormats.NQuads)]
    [DataRow(".trix", RDFStoreEnums.RDFFormats.TriX)]
    [DataRow(".trig", RDFStoreEnums.RDFFormats.TriG)]
    public void ShouldExportToFile(string fileExtension, RDFStoreEnums.RDFFormats format)
    {
        RDFMemoryStore store = new RDFMemoryStore();
        RDFQuadruple quadruple1 = new RDFQuadruple(new RDFContext("http://ex/ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFPlainLiteral("lit", "en-US"));
        RDFQuadruple quadruple2 = new RDFQuadruple(new RDFContext("http://ex/ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFResource("http://ex/obj/"));
        store.AddQuadruple(quadruple1).AddQuadruple(quadruple2);
        store.ToFile(format, Path.Combine(Environment.CurrentDirectory, $"RDFMemoryStoreTest_ShouldExportToFile{fileExtension}"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, $"RDFMemoryStoreTest_ShouldExportToFile{fileExtension}")));
        Assert.IsGreaterThan(90, File.ReadAllText(Path.Combine(Environment.CurrentDirectory, $"RDFMemoryStoreTest_ShouldExportToFile{fileExtension}")).Length);
    }

    [TestMethod]
    public void ShouldRaiseExceptionOnExportingToNullOrEmptyFilepath()
        => Assert.ThrowsExactly<RDFStoreException>(() => new RDFMemoryStore().ToFile(RDFStoreEnums.RDFFormats.NQuads, null));

    [TestMethod]
    [DataRow(RDFStoreEnums.RDFFormats.NQuads)]
    [DataRow(RDFStoreEnums.RDFFormats.TriX)]
    [DataRow(RDFStoreEnums.RDFFormats.TriG)]
    public void ShouldExportToStream(RDFStoreEnums.RDFFormats format)
    {
        MemoryStream stream = new MemoryStream();
        RDFMemoryStore store = new RDFMemoryStore();
        RDFQuadruple quadruple1 = new RDFQuadruple(new RDFContext("http://ex/ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFPlainLiteral("lit", "en-US"));
        RDFQuadruple quadruple2 = new RDFQuadruple(new RDFContext("http://ex/ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFResource("http://ex/obj/"));
        store.AddQuadruple(quadruple1).AddQuadruple(quadruple2);
        store.ToStream(format, stream);

        Assert.IsGreaterThan(90, stream.ToArray().Length);
    }

    [TestMethod]
    public void ShouldRaiseExceptionOnExportingToNullStream()
        => Assert.ThrowsExactly<RDFStoreException>(() => new RDFMemoryStore().ToStream(RDFStoreEnums.RDFFormats.NQuads, null));

    [TestMethod]
    public void ShouldExportToDataTable()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        RDFQuadruple quadruple1 = new RDFQuadruple(new RDFContext("http://ctx/"), new RDFResource("http://subj/"), new RDFResource("http://pred/"), new RDFPlainLiteral("lit","en-US"));
        RDFQuadruple quadruple2 = new RDFQuadruple(new RDFContext("http://ctx/"), new RDFResource("http://subj/"), new RDFResource("http://pred/"), new RDFResource("http://obj/"));
        store.AddQuadruple(quadruple1).AddQuadruple(quadruple2);
        DataTable table = store.ToDataTable();

        Assert.IsNotNull(table);
        Assert.AreEqual(4, table.Columns.Count);
        Assert.IsTrue(table.Columns[0].ColumnName.Equals("?CONTEXT", StringComparison.Ordinal));
        Assert.IsTrue(table.Columns[1].ColumnName.Equals("?SUBJECT", StringComparison.Ordinal));
        Assert.IsTrue(table.Columns[2].ColumnName.Equals("?PREDICATE", StringComparison.Ordinal));
        Assert.IsTrue(table.Columns[3].ColumnName.Equals("?OBJECT", StringComparison.Ordinal));
        Assert.AreEqual(2, table.Rows.Count);
        Assert.IsTrue(table.Rows[0]["?CONTEXT"].ToString().Equals("http://ctx/", StringComparison.Ordinal));
        Assert.IsTrue(table.Rows[0]["?SUBJECT"].ToString().Equals("http://subj/", StringComparison.Ordinal));
        Assert.IsTrue(table.Rows[0]["?PREDICATE"].ToString().Equals("http://pred/", StringComparison.Ordinal));
        Assert.IsTrue(table.Rows[0]["?OBJECT"].ToString().Equals("lit@EN-US", StringComparison.Ordinal));
        Assert.IsTrue(table.Rows[1]["?CONTEXT"].ToString().Equals("http://ctx/", StringComparison.Ordinal));
        Assert.IsTrue(table.Rows[1]["?SUBJECT"].ToString().Equals("http://subj/", StringComparison.Ordinal));
        Assert.IsTrue(table.Rows[1]["?PREDICATE"].ToString().Equals("http://pred/", StringComparison.Ordinal));
        Assert.IsTrue(table.Rows[1]["?OBJECT"].ToString().Equals("http://obj/", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldExportEmptyToDataTable()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        DataTable table = store.ToDataTable();

        Assert.IsNotNull(table);
        Assert.AreEqual(4, table.Columns.Count);
        Assert.IsTrue(table.Columns[0].ColumnName.Equals("?CONTEXT", StringComparison.Ordinal));
        Assert.IsTrue(table.Columns[1].ColumnName.Equals("?SUBJECT", StringComparison.Ordinal));
        Assert.IsTrue(table.Columns[2].ColumnName.Equals("?PREDICATE", StringComparison.Ordinal));
        Assert.IsTrue(table.Columns[3].ColumnName.Equals("?OBJECT", StringComparison.Ordinal));
        Assert.AreEqual(0, table.Rows.Count);
    }

    [TestMethod]
    [DataRow(".nq", RDFStoreEnums.RDFFormats.NQuads)]
    [DataRow(".trix", RDFStoreEnums.RDFFormats.TriX)]
    [DataRow(".trig", RDFStoreEnums.RDFFormats.TriG)]
    public void ShouldImportFromFile(string fileExtension, RDFStoreEnums.RDFFormats format)
    {
        RDFMemoryStore store1 = new RDFMemoryStore();
        RDFQuadruple quadruple1 = new RDFQuadruple(new RDFContext("http://ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFPlainLiteral("lit", "en-US"));
        RDFQuadruple quadruple2 = new RDFQuadruple(new RDFContext("http://ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFResource("http://ex/obj/"));
        store1.AddQuadruple(quadruple1).AddQuadruple(quadruple2);
        store1.ToFile(format, Path.Combine(Environment.CurrentDirectory, $"RDFMemoryStoreTest_ShouldImportFromFile{fileExtension}"));
        RDFMemoryStore store2 = RDFMemoryStore.FromFile(format, Path.Combine(Environment.CurrentDirectory, $"RDFMemoryStoreTest_ShouldImportFromFile{fileExtension}"));

        Assert.IsNotNull(store2);
        Assert.AreEqual(2, store2.QuadruplesCount);
        Assert.IsTrue(store2.Equals(store1));
    }

    [TestMethod]
    [DataRow(".nq", RDFStoreEnums.RDFFormats.NQuads)]
    [DataRow(".trix", RDFStoreEnums.RDFFormats.TriX)]
    [DataRow(".trig", RDFStoreEnums.RDFFormats.TriG)]
    public void ShouldImportFromFileWithEnabledDatatypeDiscovery(string fileExtension, RDFStoreEnums.RDFFormats format)
    {
        RDFMemoryStore store1 = new RDFMemoryStore();
        RDFQuadruple quadruple1 = new RDFQuadruple(new RDFContext("http://ex/ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFPlainLiteral("lit", "en-US"));
        RDFQuadruple quadruple2 = new RDFQuadruple(new RDFContext("http://ex/ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFResource("http://ex/obj/"));
        store1.AddQuadruple(quadruple1)
            .AddQuadruple(quadruple2)
            .MergeGraph(new RDFGraph()
                .AddDatatype(new RDFDatatype(new Uri($"ex:mydtPP{(int)format}"), RDFModelEnums.RDFDatatypes.XSD_STRING, [
                    new RDFPatternFacet("^ex$") ])));
        store1.ToFile(format, Path.Combine(Environment.CurrentDirectory, $"RDFMemoryStoreTest_ShouldImportFromFile{fileExtension}WithEnabledDatatypeDiscovery"));
        RDFMemoryStore store2 = RDFMemoryStore.FromFile(format, Path.Combine(Environment.CurrentDirectory, $"RDFMemoryStoreTest_ShouldImportFromFile{fileExtension}WithEnabledDatatypeDiscovery"), true);

        Assert.IsNotNull(store2);
        Assert.AreEqual(9, store2.QuadruplesCount);
        Assert.IsTrue(store2.Equals(store1));
        //Test that automatic datatype discovery happened successfully
        Assert.AreEqual(RDFModelEnums.RDFDatatypes.XSD_STRING, RDFDatatypeRegister.GetDatatype($"ex:mydtPP{(int)format}").TargetDatatype);
        Assert.IsTrue(RDFDatatypeRegister.GetDatatype($"ex:mydtPP{(int)format}").Facets[0] is RDFPatternFacet
        {
            Pattern: "^ex$"
        });
    }

    [TestMethod]
    [DataRow(".nq", RDFStoreEnums.RDFFormats.NQuads)]
    [DataRow(".trix", RDFStoreEnums.RDFFormats.TriX)]
    [DataRow(".trig", RDFStoreEnums.RDFFormats.TriG)]
    public void ShouldImportEmptyFromFile(string fileExtension, RDFStoreEnums.RDFFormats format)
    {
        RDFMemoryStore store1 = new RDFMemoryStore();
        store1.ToFile(format, Path.Combine(Environment.CurrentDirectory, $"RDFMemoryStoreTest_ShouldImportEmptyFromFile{fileExtension}"));
        RDFMemoryStore store2 = RDFMemoryStore.FromFile(format, Path.Combine(Environment.CurrentDirectory, $"RDFMemoryStoreTest_ShouldImportEmptyFromFile{fileExtension}"));

        Assert.IsNotNull(store2);
        Assert.AreEqual(0, store2.QuadruplesCount);
        Assert.IsTrue(store2.Equals(store1));
    }

    [TestMethod]
    public void ShouldRaiseExceptionOnImportingFromNullOrEmptyFilepath()
        => Assert.ThrowsExactly<RDFStoreException>(() => RDFMemoryStore.FromFile(RDFStoreEnums.RDFFormats.NQuads, null));

    [TestMethod]
    public void ShouldRaiseExceptionOnImportingFromUnexistingFilepath()
        => Assert.ThrowsExactly<RDFStoreException>(() => RDFMemoryStore.FromFile(RDFStoreEnums.RDFFormats.NQuads, "blablabla"));

    [TestMethod]
    [DataRow(".nq", RDFStoreEnums.RDFFormats.NQuads)]
    [DataRow(".trix", RDFStoreEnums.RDFFormats.TriX)]
    [DataRow(".trig", RDFStoreEnums.RDFFormats.TriG)]
    public async Task ShouldImportFromFileAsync(string fileExtension, RDFStoreEnums.RDFFormats format)
    {
        RDFMemoryStore store1 = new RDFMemoryStore();
        RDFQuadruple quadruple1 = new RDFQuadruple(new RDFContext("http://ex/ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFPlainLiteral("lit", "en-US"));
        RDFQuadruple quadruple2 = new RDFQuadruple(new RDFContext("http://ex/ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFResource("http://ex/obj/"));
        await (await store1.AddQuadrupleAsync(quadruple1)).AddQuadrupleAsync(quadruple2);
        await store1.ToFileAsync(format, Path.Combine(Environment.CurrentDirectory, $"RDFMemoryStoreTest_ShouldImportFromFileAsync{fileExtension}"));
        RDFMemoryStore store2 = await RDFMemoryStore.FromFileAsync(format, Path.Combine(Environment.CurrentDirectory, $"RDFMemoryStoreTest_ShouldImportFromFileAsync{fileExtension}"));

        Assert.IsNotNull(store2);
        Assert.AreEqual(2, store2.QuadruplesCount);
        Assert.IsTrue(store2.Equals(store1));
    }

    [TestMethod]
    [DataRow(".nq", RDFStoreEnums.RDFFormats.NQuads)]
    [DataRow(".trix", RDFStoreEnums.RDFFormats.TriX)]
    [DataRow(".trig", RDFStoreEnums.RDFFormats.TriG)]
    public async Task ShouldImportFromFileAsyncWithEnabledDatatypeDiscovery(string fileExtension, RDFStoreEnums.RDFFormats format)
    {
        RDFMemoryStore store1 = new RDFMemoryStore();
        RDFQuadruple quadruple1 = new RDFQuadruple(new RDFContext("http://ex/ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFPlainLiteral("lit", "en-US"));
        RDFQuadruple quadruple2 = new RDFQuadruple(new RDFContext("http://ex/ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFResource("http://ex/obj/"));
        await (await (await store1.AddQuadrupleAsync(quadruple1))
                .AddQuadrupleAsync(quadruple2))
            .MergeGraphAsync(new RDFGraph()
                .AddDatatype(new RDFDatatype(new Uri($"ex:mydtP{(int)format}"), RDFModelEnums.RDFDatatypes.XSD_STRING, [ new RDFPatternFacet("^ex$") ])));
        await store1.ToFileAsync(format, Path.Combine(Environment.CurrentDirectory, $"RDFMemoryStoreTest_ShouldImportFromFileAsync{fileExtension}WithEnabledDatatypeDiscovery"));
        RDFMemoryStore store2 = await RDFMemoryStore.FromFileAsync(format, Path.Combine(Environment.CurrentDirectory, $"RDFMemoryStoreTest_ShouldImportFromFileAsync{fileExtension}WithEnabledDatatypeDiscovery"), true);

        Assert.IsNotNull(store2);
        Assert.AreEqual(9, store2.QuadruplesCount);
        Assert.IsTrue(store2.Equals(store1));
        //Test that automatic datatype discovery happened successfully
        Assert.AreEqual(RDFModelEnums.RDFDatatypes.XSD_STRING, RDFDatatypeRegister.GetDatatype($"ex:mydtP{(int)format}").TargetDatatype);
        Assert.IsTrue(RDFDatatypeRegister.GetDatatype($"ex:mydtP{(int)format}").Facets[0] is RDFPatternFacet
        {
            Pattern: "^ex$"
        });
    }

    [TestMethod]
    [DataRow(".nq", RDFStoreEnums.RDFFormats.NQuads)]
    [DataRow(".trix", RDFStoreEnums.RDFFormats.TriX)]
    [DataRow(".trig", RDFStoreEnums.RDFFormats.TriG)]
    public async Task ShouldImportEmptyFromFileAsync(string fileExtension, RDFStoreEnums.RDFFormats format)
    {
        RDFMemoryStore store1 = new RDFMemoryStore();
        await store1.ToFileAsync(format, Path.Combine(Environment.CurrentDirectory, $"RDFMemoryStoreTest_ShouldImportEmptyFromFileAsync{fileExtension}"));
        RDFMemoryStore store2 = await RDFMemoryStore.FromFileAsync(format, Path.Combine(Environment.CurrentDirectory, $"RDFMemoryStoreTest_ShouldImportEmptyFromFileAsync{fileExtension}"));

        Assert.IsNotNull(store2);
        Assert.AreEqual(0, store2.QuadruplesCount);
        Assert.IsTrue(store2.Equals(store1));
    }

    [TestMethod]
    public async Task ShouldRaiseExceptionOnImportingFromNullOrEmptyFilepathAsync()
        => await Assert.ThrowsExactlyAsync<RDFStoreException>(() => RDFMemoryStore.FromFileAsync(RDFStoreEnums.RDFFormats.NQuads, null));

    [TestMethod]
    public async Task ShouldRaiseExceptionOnImportingFromUnexistingFilepathAsync()
        => await Assert.ThrowsExactlyAsync<RDFStoreException>(() => RDFMemoryStore.FromFileAsync(RDFStoreEnums.RDFFormats.NQuads, "blablabla"));

    [TestMethod]
    [DataRow(RDFStoreEnums.RDFFormats.NQuads)]
    [DataRow(RDFStoreEnums.RDFFormats.TriX)]
    [DataRow(RDFStoreEnums.RDFFormats.TriG)]
    public void ShouldImportFromStream(RDFStoreEnums.RDFFormats format)
    {
        MemoryStream stream = new MemoryStream();
        RDFMemoryStore store1 = new RDFMemoryStore();
        RDFQuadruple quadruple1 = new RDFQuadruple(new RDFContext("http://ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFPlainLiteral("lit", "en-US"));
        RDFQuadruple quadruple2 = new RDFQuadruple(new RDFContext("http://ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFResource("http://ex/obj/"));
        store1.AddQuadruple(quadruple1).AddQuadruple(quadruple2);
        store1.ToStream(format, stream);
        RDFMemoryStore store2 = RDFMemoryStore.FromStream(format, new MemoryStream(stream.ToArray()));

        Assert.IsNotNull(store2);
        Assert.AreEqual(2, store2.QuadruplesCount);
        Assert.IsTrue(store2.Equals(store1));
    }

    [TestMethod]
    [DataRow(RDFStoreEnums.RDFFormats.NQuads)]
    [DataRow(RDFStoreEnums.RDFFormats.TriX)]
    [DataRow(RDFStoreEnums.RDFFormats.TriG)]
    public void ShouldImportFromStreamWithEnabledDatatypeDiscovery(RDFStoreEnums.RDFFormats format)
    {
        MemoryStream stream = new MemoryStream();
        RDFMemoryStore store1 = new RDFMemoryStore();
        RDFQuadruple quadruple1 = new RDFQuadruple(new RDFContext("http://ex/ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFPlainLiteral("lit", "en-US"));
        RDFQuadruple quadruple2 = new RDFQuadruple(new RDFContext("http://ex/ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFResource("http://ex/obj/"));
        store1.AddQuadruple(quadruple1)
            .AddQuadruple(quadruple2)
            .MergeGraph(new RDFGraph()
                .AddDatatype(new RDFDatatype(new Uri($"ex:mydtQQ{(int)format}"), RDFModelEnums.RDFDatatypes.XSD_STRING, [
                    new RDFPatternFacet("^ex$") ])));
        store1.ToStream(format, stream);
        RDFMemoryStore store2 = RDFMemoryStore.FromStream(format, new MemoryStream(stream.ToArray()), true);

        Assert.IsNotNull(store2);
        Assert.AreEqual(9, store2.QuadruplesCount);
        Assert.IsTrue(store2.Equals(store1));
        //Test that automatic datatype discovery happened successfully
        Assert.AreEqual(RDFModelEnums.RDFDatatypes.XSD_STRING, RDFDatatypeRegister.GetDatatype($"ex:mydtQQ{(int)format}").TargetDatatype);
        Assert.IsTrue(RDFDatatypeRegister.GetDatatype($"ex:mydtQQ{(int)format}").Facets[0] is RDFPatternFacet
        {
            Pattern: "^ex$"
        });
    }

    [TestMethod]
    [DataRow(RDFStoreEnums.RDFFormats.NQuads)]
    [DataRow(RDFStoreEnums.RDFFormats.TriX)]
    [DataRow(RDFStoreEnums.RDFFormats.TriG)]
    public void ShouldImportFromEmptyStream(RDFStoreEnums.RDFFormats format)
    {
        MemoryStream stream = new MemoryStream();
        RDFMemoryStore store1 = new RDFMemoryStore();
        store1.ToStream(format, stream);
        RDFMemoryStore store2 = RDFMemoryStore.FromStream(format, new MemoryStream(stream.ToArray()));

        Assert.IsNotNull(store2);
        Assert.AreEqual(0, store2.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRaiseExceptionOnImportingFromNullStream()
        => Assert.ThrowsExactly<RDFStoreException>(() => RDFMemoryStore.FromStream(RDFStoreEnums.RDFFormats.NQuads, null));

    [TestMethod]
    [DataRow(RDFStoreEnums.RDFFormats.NQuads)]
    [DataRow(RDFStoreEnums.RDFFormats.TriX)]
    [DataRow(RDFStoreEnums.RDFFormats.TriG)]
    public async Task ShouldImportFromStreamAsync(RDFStoreEnums.RDFFormats format)
    {
        MemoryStream stream = new MemoryStream();
        RDFMemoryStore store1 = new RDFMemoryStore();
        RDFQuadruple quadruple1 = new RDFQuadruple(new RDFContext("http://ex/ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFPlainLiteral("lit", "en-US"));
        RDFQuadruple quadruple2 = new RDFQuadruple(new RDFContext("http://ex/ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFResource("http://ex/obj/"));
        await (await store1.AddQuadrupleAsync(quadruple1)).AddQuadrupleAsync(quadruple2);
        await store1.ToStreamAsync(format, stream);
        RDFMemoryStore store2 = await RDFMemoryStore.FromStreamAsync(format, new MemoryStream(stream.ToArray()));

        Assert.IsNotNull(store2);
        Assert.AreEqual(2, store2.QuadruplesCount);
        Assert.IsTrue(store2.Equals(store1));
    }

    [TestMethod]
    [DataRow(RDFStoreEnums.RDFFormats.NQuads)]
    [DataRow(RDFStoreEnums.RDFFormats.TriX)]
    [DataRow(RDFStoreEnums.RDFFormats.TriG)]
    public async Task ShouldImportFromStreamAsyncWithEnabledDatatypeDiscovery(RDFStoreEnums.RDFFormats format)
    {
        MemoryStream stream = new MemoryStream();
        RDFMemoryStore store1 = new RDFMemoryStore();
        RDFQuadruple quadruple1 = new RDFQuadruple(new RDFContext("http://ex/ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFPlainLiteral("lit", "en-US"));
        RDFQuadruple quadruple2 = new RDFQuadruple(new RDFContext("http://ex/ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFResource("http://ex/obj/"));
        await (await (await store1.AddQuadrupleAsync(quadruple1))
                .AddQuadrupleAsync(quadruple2))
            .MergeGraphAsync(new RDFGraph()
                .AddDatatype(new RDFDatatype(new Uri($"ex:mydtQ{(int)format}"), RDFModelEnums.RDFDatatypes.XSD_STRING, [ new RDFPatternFacet("^ex$") ])));
        await store1.ToStreamAsync(format, stream);
        RDFMemoryStore store2 = await RDFMemoryStore.FromStreamAsync(format, new MemoryStream(stream.ToArray()), true);

        Assert.IsNotNull(store2);
        Assert.AreEqual(9, store2.QuadruplesCount);
        Assert.IsTrue(store2.Equals(store1));
        //Test that automatic datatype discovery happened successfully
        Assert.AreEqual(RDFModelEnums.RDFDatatypes.XSD_STRING, RDFDatatypeRegister.GetDatatype($"ex:mydtQ{(int)format}").TargetDatatype);
        Assert.IsTrue(RDFDatatypeRegister.GetDatatype($"ex:mydtQ{(int)format}").Facets[0] is RDFPatternFacet
        {
            Pattern: "^ex$"
        });
    }

    [TestMethod]
    [DataRow(RDFStoreEnums.RDFFormats.NQuads)]
    [DataRow(RDFStoreEnums.RDFFormats.TriX)]
    [DataRow(RDFStoreEnums.RDFFormats.TriG)]
    public async Task ShouldImportFromEmptyStreamAsync(RDFStoreEnums.RDFFormats format)
    {
        MemoryStream stream = new MemoryStream();
        RDFMemoryStore store1 = new RDFMemoryStore();
        await store1.ToStreamAsync(format, stream);
        RDFMemoryStore store2 = await RDFMemoryStore.FromStreamAsync(format, new MemoryStream(stream.ToArray()));

        Assert.IsNotNull(store2);
        Assert.AreEqual(0, store2.QuadruplesCount);
    }

    [TestMethod]
    public async Task ShouldRaiseExceptionOnImportingFromNullStreamAsync()
        => await Assert.ThrowsExactlyAsync<RDFStoreException>(() => RDFMemoryStore.FromStreamAsync(RDFStoreEnums.RDFFormats.NQuads, null));

    [TestMethod]
    public void ShouldImportFromDataTable()
    {
        RDFMemoryStore store1 = new RDFMemoryStore();
        RDFQuadruple quadruple1 = new RDFQuadruple(new RDFContext("http://ctx/"), new RDFResource("http://subj/"), new RDFResource("http://pred/"), new RDFPlainLiteral("lit", "en-US"));
        RDFQuadruple quadruple2 = new RDFQuadruple(new RDFContext("http://ctx/"), new RDFResource("http://subj/"), new RDFResource("http://pred/"), new RDFResource("http://obj/"));
        store1.AddQuadruple(quadruple1).AddQuadruple(quadruple2);
        DataTable table = store1.ToDataTable();
        RDFMemoryStore store2 = RDFMemoryStore.FromDataTable(table);

        Assert.IsNotNull(store2);
        Assert.AreEqual(2, store2.QuadruplesCount);
        Assert.IsTrue(store2.Equals(store1));
    }

    [TestMethod]
    public void ShouldKeepTheTermsThroughDataTable()
    {
        //The text of these literals could be read as another term
        RDFLiteral[] literals = [new RDFPlainLiteral("hello @marco"), new RDFPlainLiteral("hello ", "marco"), new RDFPlainLiteral("http://ex/page"), new RDFPlainLiteral("x^^http://ex/dt"), new RDFPlainLiteral(""), new RDFTypedLiteral("hello @marco", RDFModelEnums.RDFDatatypes.XSD_STRING)];
        RDFMemoryStore store = new RDFMemoryStore();
        foreach (RDFLiteral literal in literals)
            store.AddQuadruple(new RDFQuadruple(new RDFContext("http://ex/ctx"), new RDFResource("bnode:subj"), new RDFResource("http://ex/pred"), literal));
        DataTable table = store.ToDataTable();
        RDFMemoryStore reloadedStore = RDFMemoryStore.FromDataTable(table);

        foreach (DataColumn column in table.Columns)
            Assert.AreEqual(typeof(RDFPatternMember), column.DataType);
        Assert.AreEqual(literals.Length, reloadedStore.QuadruplesCount);
        foreach (RDFLiteral literal in literals)
            Assert.AreEqual(1, reloadedStore.Count(quadruple => quadruple.Context.Equals(new RDFContext("http://ex/ctx")) && quadruple.Object.GetType() == literal.GetType() && ((RDFLiteral)quadruple.Object).Value == literal.Value && quadruple.Object.Equals(literal)));
    }

    [TestMethod]
    public void ShouldImportFromDataTableOfSelectResults()
    {
        RDFMemoryStore store = new RDFMemoryStore([
            new RDFQuadruple(new RDFContext("http://ex/ctx"), new RDFResource("http://ex/subj"), new RDFResource("http://ex/pred"), new RDFPlainLiteral("hello @marco"))]);
        RDFSelectQueryResult result = RDFSelectQuery.FromString("SELECT ?CONTEXT ?SUBJECT ?PREDICATE ?OBJECT WHERE { GRAPH ?CONTEXT { ?SUBJECT ?PREDICATE ?OBJECT } }").ApplyToStore(store);

        Assert.IsTrue(RDFMemoryStore.FromDataTable(result.SelectResults).Equals(store));
    }

    [TestMethod]
    public void ShouldImportFromDataTableOfStrings()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("http://ex/ctx", "http://ex/subj", "http://ex/pred", "lit@en-US");
        table.Rows.Add(null, "bnode:subj", "http://ex/pred", "http://ex/obj");
        RDFMemoryStore store = RDFMemoryStore.FromDataTable(table);

        Assert.AreEqual(2, store.QuadruplesCount);
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext("http://ex/ctx"), new RDFResource("http://ex/subj"), new RDFResource("http://ex/pred"), new RDFPlainLiteral("lit", "en-US"))));
        Assert.IsTrue(store.ContainsQuadruple(new RDFQuadruple(new RDFContext(), new RDFResource("bnode:subj"), new RDFResource("http://ex/pred"), new RDFResource("http://ex/obj"))));
    }

    [TestMethod]
    public void ShouldRaiseExceptionOnImportingFromDataTableHavingTermsInWrongColumn()
    {
        RDFContext context = new RDFContext("http://ex/ctx");
        RDFResource resource = new RDFResource("http://ex/res");
        RDFPlainLiteral iriLiteral = new RDFPlainLiteral("http://ex/res");
        foreach (RDFPatternMember[] terms in new RDFPatternMember[][] { [iriLiteral, resource, resource, resource], [new RDFResource("bnode:ctx"), resource, resource, resource],
            [context, iriLiteral, resource, resource], [context, resource, iriLiteral, resource], [context, resource, resource, context] })
        {
            DataTable table = new RDFMemoryStore().ToDataTable();
            table.Rows.Add(terms);

            Assert.ThrowsExactly<RDFStoreException>(() => RDFMemoryStore.FromDataTable(table));
        }
    }

    [TestMethod]
    public void ShouldImportFromDataTableWithEnabledDatatypeDiscovery()
    {
        RDFMemoryStore store1 = new RDFMemoryStore();
        RDFQuadruple quadruple1 = new RDFQuadruple(new RDFContext("http://ctx/"), new RDFResource("http://subj/"), new RDFResource("http://pred/"), new RDFPlainLiteral("lit", "en-US"));
        RDFQuadruple quadruple2 = new RDFQuadruple(new RDFContext("http://ctx/"), new RDFResource("http://subj/"), new RDFResource("http://pred/"), new RDFResource("http://obj/"));
        store1.AddQuadruple(quadruple1)
            .AddQuadruple(quadruple2)
            .MergeGraph(new RDFGraph()
                .AddDatatype(new RDFDatatype(new Uri("ex:mydtQ"), RDFModelEnums.RDFDatatypes.XSD_STRING, [
                    new RDFPatternFacet("^ex$") ])));
        DataTable table = store1.ToDataTable();
        RDFMemoryStore store2 = RDFMemoryStore.FromDataTable(table, true);

        Assert.IsNotNull(store2);
        Assert.AreEqual(9, store2.QuadruplesCount);
        Assert.IsTrue(store2.Equals(store1));
        //Test that automatic datatype discovery happened successfully
        Assert.AreEqual(RDFModelEnums.RDFDatatypes.XSD_STRING, RDFDatatypeRegister.GetDatatype("ex:mydtQ").TargetDatatype);
        Assert.IsTrue(RDFDatatypeRegister.GetDatatype("ex:mydtQ").Facets[0] is RDFPatternFacet { Pattern: "^ex$" });
    }

    [TestMethod]
    public void ShouldImportEmptyFromDataTable()
    {
        RDFMemoryStore store1 = new RDFMemoryStore();
        DataTable table = store1.ToDataTable();
        RDFMemoryStore store2 = RDFMemoryStore.FromDataTable(table);

        Assert.IsNotNull(store2);
        Assert.AreEqual(0, store2.QuadruplesCount);
        Assert.IsTrue(store2.Equals(store1));
    }

    [TestMethod]
    public void ShouldRaiseExceptionOnImportingFromNullDataTable()
        => Assert.ThrowsExactly<RDFStoreException>(() => RDFMemoryStore.FromDataTable(null));

    [TestMethod]
    public void ShouldRaiseExceptionOnImportingFromDataTableNotHavingMandatoryColumns()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));

        Assert.ThrowsExactly<RDFStoreException>(() => RDFMemoryStore.FromDataTable(table));
    }

    [TestMethod]
    public void ShouldRaiseExceptionOnImportingFromDataTableNotHavingExactColumns()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECTTTTT", typeof(string));

        Assert.ThrowsExactly<RDFStoreException>(() => RDFMemoryStore.FromDataTable(table));
    }

    [TestMethod]
    public void ShouldImportFromDataTableHavingRowWithNullContext()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add(null, "http://subj/", "http://pred/", "http://obj/");

        RDFMemoryStore store = RDFMemoryStore.FromDataTable(table);

        Assert.IsNotNull(store);
        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.AreEqual(1, store[c: new RDFContext(), s: new RDFResource("http://subj/"), p: new RDFResource("http://pred/"), o: new RDFResource("http://obj/")].QuadruplesCount);
    }

    [TestMethod]
    public void ShouldImportFromDataTableHavingRowWithEmptyContext()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("", "http://subj/", "http://pred/", "http://obj/");

        RDFMemoryStore store = RDFMemoryStore.FromDataTable(table);

        Assert.IsNotNull(store);
        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.AreEqual(1, store[c: new RDFContext(), s: new RDFResource("http://subj/"), p: new RDFResource("http://pred/"), o: new RDFResource("http://obj/")].QuadruplesCount);
    }

    [TestMethod]
    public void ShouldImportFromDataTableHavingRowWithoutContext()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("http://subj/", "http://pred/", "http://obj/");

        RDFMemoryStore store = RDFMemoryStore.FromDataTable(table);

        Assert.IsNotNull(store);
        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.AreEqual(1, store[c: new RDFContext(), s: new RDFResource("http://subj/"), p: new RDFResource("http://pred/"), o: new RDFResource("http://obj/")].QuadruplesCount);
    }

    [TestMethod]
    public void ShouldImportFromDataTableHavingRowWithValorizedContext()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("http://ctx/", "http://subj/", "http://pred/", "http://obj/");

        RDFMemoryStore store = RDFMemoryStore.FromDataTable(table);

        Assert.IsNotNull(store);
        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.AreEqual(1, store[c: new RDFContext("http://ctx/"), s: new RDFResource("http://subj/"), p: new RDFResource("http://pred/"), o: new RDFResource("http://obj/")].QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRaiseExceptionOnImportingFromDataTableHavingBlankContext()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("bnode:12345", "http://subj/", "http://pred/", "http://obj/");

        Assert.ThrowsExactly<RDFStoreException>(() => RDFMemoryStore.FromDataTable(table));
    }

    [TestMethod]
    public void ShouldRaiseExceptionOnImportingFromDataTableHavingRowWithLiteralContext()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("hello@en", "http://subj/", "http://pred/", "http://obj/");

        Assert.ThrowsExactly<RDFStoreException>(() => RDFMemoryStore.FromDataTable(table));
    }

    [TestMethod]
    public void ShouldRaiseExceptionOnImportingFromDataTableHavingRowWithNullSubject()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("http://ctx/", null, "http://pred/", "http://obj/");

        Assert.ThrowsExactly<RDFStoreException>(() => RDFMemoryStore.FromDataTable(table));
    }

    [TestMethod]
    public void ShouldRaiseExceptionOnImportingFromDataTableHavingRowWithEmptySubject()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("http://ctx", "", "http://pred/", "http://obj/");

        Assert.ThrowsExactly<RDFStoreException>(() => RDFMemoryStore.FromDataTable(table));
    }

    [TestMethod]
    public void ShouldRaiseExceptionOnImportingFromDataTableHavingRowWithLiteralSubject()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("http://ctx/", "hello@en", "http://pred/", "http://obj/");

        Assert.ThrowsExactly<RDFStoreException>(() => RDFMemoryStore.FromDataTable(table));
    }

    [TestMethod]
    public void ShouldRaiseExceptionOnImportingFromDataTableHavingRowWithNullPredicate()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("http://ctx/", "http://subj/", null, "http://obj/");

        Assert.ThrowsExactly<RDFStoreException>(() => RDFMemoryStore.FromDataTable(table));
    }

    [TestMethod]
    public void ShouldRaiseExceptionOnImportingFromDataTableHavingRowWithEmptyPredicate()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("http://ctx/", "http://subj/", "", "http://obj/");

        Assert.ThrowsExactly<RDFStoreException>(() => RDFMemoryStore.FromDataTable(table));
    }

    [TestMethod]
    public void ShouldRaiseExceptionOnImportingFromDataTableHavingRowWithBlankPredicate()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("http://ctx/", "http://subj/", "bnode:12345", "http://obj/");

        Assert.ThrowsExactly<RDFStoreException>(() => RDFMemoryStore.FromDataTable(table));
    }

    [TestMethod]
    public void ShouldRaiseExceptionOnImportingFromDataTableHavingRowWithLiteralPredicate()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("http://ctx/", "http://subj/", "hello@en", "http://obj/");

        Assert.ThrowsExactly<RDFStoreException>(() => RDFMemoryStore.FromDataTable(table));
    }

    [TestMethod]
    public void ShouldRaiseExceptionOnImportingFromDataTableHavingRowWithNullObject()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("http://ctx/", "http://subj/", "http://pred/", null);

        Assert.ThrowsExactly<RDFStoreException>(() => RDFMemoryStore.FromDataTable(table));
    }

    [TestMethod]
    public async Task ShouldImportFromDataTableAsync()
    {
        RDFMemoryStore store1 = new RDFMemoryStore();
        RDFQuadruple quadruple1 = new RDFQuadruple(new RDFContext("http://ctx/"), new RDFResource("http://subj/"), new RDFResource("http://pred/"), new RDFPlainLiteral("lit", "en-US"));
        RDFQuadruple quadruple2 = new RDFQuadruple(new RDFContext("http://ctx/"), new RDFResource("http://subj/"), new RDFResource("http://pred/"), new RDFResource("http://obj/"));
        await (await store1.AddQuadrupleAsync(quadruple1)).AddQuadrupleAsync(quadruple2);
        DataTable table = await store1.ToDataTableAsync();
        RDFMemoryStore store2 = await RDFMemoryStore.FromDataTableAsync(table);

        Assert.IsNotNull(store2);
        Assert.AreEqual(2, store2.QuadruplesCount);
        Assert.IsTrue(store2.Equals(store1));
    }

    [TestMethod]
    public async Task ShouldImportFromDataTableAsyncWithEnabledDatatypeDiscovery()
    {
        RDFMemoryStore store1 = new RDFMemoryStore();
        RDFQuadruple quadruple1 = new RDFQuadruple(new RDFContext("http://ctx/"), new RDFResource("http://subj/"), new RDFResource("http://pred/"), new RDFPlainLiteral("lit", "en-US"));
        RDFQuadruple quadruple2 = new RDFQuadruple(new RDFContext("http://ctx/"), new RDFResource("http://subj/"), new RDFResource("http://pred/"), new RDFResource("http://obj/"));
        await (await (await store1.AddQuadrupleAsync(quadruple1))
                .AddQuadrupleAsync(quadruple2))
            .MergeGraphAsync(new RDFGraph()
                .AddDatatype(new RDFDatatype(new Uri("ex:mydtQG"), RDFModelEnums.RDFDatatypes.XSD_STRING, [new RDFPatternFacet("^ex$") ])));
        DataTable table = await store1.ToDataTableAsync();
        RDFMemoryStore store2 = await RDFMemoryStore.FromDataTableAsync(table, true);

        Assert.IsNotNull(store2);
        Assert.AreEqual(9, store2.QuadruplesCount);
        Assert.IsTrue(store2.Equals(store1));
        //Test that automatic datatype discovery happened successfully
        Assert.AreEqual(RDFModelEnums.RDFDatatypes.XSD_STRING, RDFDatatypeRegister.GetDatatype("ex:mydtQG").TargetDatatype);
        Assert.IsTrue(RDFDatatypeRegister.GetDatatype("ex:mydtQG").Facets[0] is RDFPatternFacet { Pattern: "^ex$" });
    }

    [TestMethod]
    public async Task ShouldImportEmptyFromDataTableAsync()
    {
        RDFMemoryStore store1 = new RDFMemoryStore();
        DataTable table = await store1.ToDataTableAsync();
        RDFMemoryStore store2 = await RDFMemoryStore.FromDataTableAsync(table);

        Assert.IsNotNull(store2);
        Assert.AreEqual(0, store2.QuadruplesCount);
        Assert.IsTrue(store2.Equals(store1));
    }

    [TestMethod]
    public async Task ShouldRaiseExceptionOnImportingFromNullDataTableAsync()
        => await Assert.ThrowsExactlyAsync<RDFStoreException>(() => RDFMemoryStore.FromDataTableAsync(null));

    [TestMethod]
    public async Task ShouldRaiseExceptionOnImportingFromDataTableNotHavingMandatoryColumnsAsync()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));

        await Assert.ThrowsExactlyAsync<RDFStoreException>(() => RDFMemoryStore.FromDataTableAsync(table));
    }

    [TestMethod]
    public async Task ShouldRaiseExceptionOnImportingFromDataTableNotHavingExactColumnsAsync()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECTTTTT", typeof(string));

        await Assert.ThrowsExactlyAsync<RDFStoreException>(() => RDFMemoryStore.FromDataTableAsync(table));
    }

    [TestMethod]
    public async Task ShouldImportFromDataTableHavingRowWithNullContextAsync()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add(null, "http://subj/", "http://pred/", "http://obj/");

        RDFMemoryStore store = await RDFMemoryStore.FromDataTableAsync(table);

        Assert.IsNotNull(store);
        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.AreEqual(1, store[c: new RDFContext(), s: new RDFResource("http://subj/"), p: new RDFResource("http://pred/"), o: new RDFResource("http://obj/")].QuadruplesCount);
    }

    [TestMethod]
    public async Task ShouldImportFromDataTableHavingRowWithEmptyContextAsync()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("", "http://subj/", "http://pred/", "http://obj/");

        RDFMemoryStore store = await RDFMemoryStore.FromDataTableAsync(table);

        Assert.IsNotNull(store);
        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.AreEqual(1, store[c: new RDFContext(), s: new RDFResource("http://subj/"), p: new RDFResource("http://pred/"), o: new RDFResource("http://obj/")].QuadruplesCount);
    }

    [TestMethod]
    public async Task ShouldImportFromDataTableHavingRowWithValorizedContextAsync()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("http://ctx/", "http://subj/", "http://pred/", "http://obj/");

        RDFMemoryStore store = await RDFMemoryStore.FromDataTableAsync(table);

        Assert.IsNotNull(store);
        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.AreEqual(1, store[c: new RDFContext("http://ctx/"), s: new RDFResource("http://subj/"), p: new RDFResource("http://pred/"), o: new RDFResource("http://obj/")].QuadruplesCount);
    }

    [TestMethod]
    public async Task ShouldImportFromDataTableHavingRowWithLiteralContextAsync()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("hello@en", "http://subj/", "http://pred/", "http://obj/");

        await Assert.ThrowsExactlyAsync<RDFStoreException>(() => RDFMemoryStore.FromDataTableAsync(table));
    }

    [TestMethod]
    public async Task ShouldRaiseExceptionOnImportingFromDataTableHavingRowWithNullSubjectAsync()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("http://ctx/", null, "http://pred/", "http://obj/");

        await Assert.ThrowsExactlyAsync<RDFStoreException>(() => RDFMemoryStore.FromDataTableAsync(table));
    }

    [TestMethod]
    public async Task ShouldRaiseExceptionOnImportingFromDataTableHavingRowWithEmptySubjectAsync()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("http://ctx/", "", "http://pred/", "http://obj/");

        await Assert.ThrowsExactlyAsync<RDFStoreException>(() => RDFMemoryStore.FromDataTableAsync(table));
    }

    [TestMethod]
    public async Task ShouldRaiseExceptionOnImportingFromDataTableHavingRowWithLiteralSubjectAsync()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("http://ctx/", "hello@en", "http://pred/", "http://obj/");

        await Assert.ThrowsExactlyAsync<RDFStoreException>(() => RDFMemoryStore.FromDataTableAsync(table));
    }

    [TestMethod]
    public async Task ShouldRaiseExceptionOnImportingFromDataTableHavingRowWithNullPredicateAsync()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("http://ctx/", "http://subj/", null, "http://obj/");

        await Assert.ThrowsExactlyAsync<RDFStoreException>(() => RDFMemoryStore.FromDataTableAsync(table));
    }

    [TestMethod]
    public async Task ShouldRaiseExceptionOnImportingFromDataTableHavingRowWithEmptyPredicateAsync()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("http://ctx/", "http://subj/", "", "http://obj/");

        await Assert.ThrowsExactlyAsync<RDFStoreException>(() => RDFMemoryStore.FromDataTableAsync(table));
    }

    [TestMethod]
    public async Task ShouldRaiseExceptionOnImportingFromDataTableHavingRowWithBlankPredicateAsync()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("http://ctx/", "http://subj/", "bnode:12345", "http://obj/");

        await Assert.ThrowsExactlyAsync<RDFStoreException>(() => RDFMemoryStore.FromDataTableAsync(table));
    }

    [TestMethod]
    public async Task ShouldRaiseExceptionOnImportingFromDataTableHavingRowWithLiteralPredicateAsync()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("http://ctx/", "http://subj/", "hello@en", "http://obj/");

        await Assert.ThrowsExactlyAsync<RDFStoreException>(() => RDFMemoryStore.FromDataTableAsync(table));
    }

    [TestMethod]
    public async Task ShouldRaiseExceptionOnImportingFromDataTableHavingRowWithNullObjectAsync()
    {
        DataTable table = new DataTable();
        table.Columns.Add("?CONTEXT", typeof(string));
        table.Columns.Add("?SUBJECT", typeof(string));
        table.Columns.Add("?PREDICATE", typeof(string));
        table.Columns.Add("?OBJECT", typeof(string));
        table.Rows.Add("http://ctx/", "http://subj/", "http://pred/", null);

        await Assert.ThrowsExactlyAsync<RDFStoreException>(() => RDFMemoryStore.FromDataTableAsync(table));
    }

    [TestMethod]
    public void ShouldImportNQuadsFromUri()
    {
        RDFMemoryStore store = RDFMemoryStore.FromUri(new Uri("https://w3c.github.io/rdf-tests/rdf/rdf11/rdf-n-quads/nq-syntax-uri-01.nq"));

        Assert.IsNotNull(store);
        Assert.AreEqual(1, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldImportTrigFromUri()
    {
        RDFMemoryStore store = RDFMemoryStore.FromUri(new Uri("https://w3c.github.io/rdf-tests/rdf/rdf11/rdf-trig/alternating_iri_graphs.trig"));

        Assert.IsNotNull(store);
        Assert.AreEqual(4, store.QuadruplesCount);
    }

    [TestMethod]
    public void ShouldRaiseExceptionOnImportingFromNullUri()
        => Assert.ThrowsExactly<RDFStoreException>(() => RDFMemoryStore.FromUri(null));

    [TestMethod]
    public void ShouldRaiseExceptionOnImportingFromRelativeUri()
        => Assert.ThrowsExactly<RDFStoreException>(() => RDFMemoryStore.FromUri(new Uri("/file/system", UriKind.Relative)));

    [TestMethod]
    public async Task ShouldImportFromUriAsync()
    {
        RDFMemoryStore store = await RDFMemoryStore.FromUriAsync(new Uri("https://w3c.github.io/rdf-tests/rdf/rdf11/rdf-n-quads/nq-syntax-uri-01.nq"));

        Assert.IsNotNull(store);
        Assert.IsGreaterThan(0, store.QuadruplesCount);
    }

    [TestMethod]
    public async Task ShouldRaiseExceptionOnImportingFromNullUriAsync()
        => await Assert.ThrowsExactlyAsync<RDFStoreException>(() => RDFMemoryStore.FromUriAsync(null));

    [TestMethod]
    public async Task ShouldRaiseExceptionOnImportingFromRelativeUriAsync()
        => await Assert.ThrowsExactlyAsync<RDFStoreException>(() => RDFMemoryStore.FromUriAsync(new Uri("/file/system", UriKind.Relative)));

    [TestMethod]
    public async Task ShouldRaiseExceptionOnImportingFromUnreacheableUriAsync()
        => await Assert.ThrowsExactlyAsync<RDFStoreException>(() => RDFMemoryStore.FromUriAsync(new Uri("http://rdfsharp.test/"), 500));

    #region Tests (FromUri on mocked server)
    private const string NQuadsBody = "<http://ex/s> <http://ex/p> <http://ex/o> <http://ex/c> .";
    private const string TriGBody = "<http://ex/c> { <http://ex/s> <http://ex/p> <http://ex/o> . }";

    private static WireMockServer ServeContent(string path, string contentType, string body)
    {
        WireMockServer server = WireMockServer.Start();
        server
            .Given(Request.Create().WithPath(path))
            .RespondWith(
                Response.Create()
                    .WithHeader("Content-Type", contentType)
                    .WithBody(body)
                    .WithStatusCode(HttpStatusCode.OK));
        return server;
    }

    [TestMethod]
    [DataRow("text/plain", "/x.nq", NQuadsBody)]
    [DataRow("text/plain", "/x.NQ", NQuadsBody)]
    [DataRow("application/octet-stream", "/x.trig", TriGBody)]
    [DataRow("application/xml", "/x.nq", NQuadsBody)]
    [DataRow("application/n-quads", "/x.trig", NQuadsBody)]
    public async Task ShouldReadStoreFromUriWithFormatChosenByContentTypeOrExtension(string contentType, string path, string body)
    {
        using WireMockServer server = ServeContent(path, contentType, body);
        Uri uri = new Uri(server.Url + path);

        RDFMemoryStore syncStore = RDFMemoryStore.FromUri(uri);
        RDFMemoryStore asyncStore = await RDFMemoryStore.FromUriAsync(uri);

        Assert.AreEqual(1, syncStore.QuadruplesCount);
        Assert.AreEqual(1, asyncStore.QuadruplesCount);
    }

    [TestMethod]
    [DataRow("text/plain", "/x")]
    [DataRow("text/plain", "/x.txt")]
    [DataRow("text/html", "/x.nq")]
    [DataRow("application/json", "/x.trig")]
    public async Task ShouldRaiseExceptionOnImportingFromUriWithUnreadableContentType(string contentType, string path)
    {
        using WireMockServer server = ServeContent(path, contentType, NQuadsBody);
        Uri uri = new Uri(server.Url + path);

        RDFStoreException syncException = Assert.ThrowsExactly<RDFStoreException>(() => RDFMemoryStore.FromUri(uri));
        RDFStoreException asyncException = await Assert.ThrowsExactlyAsync<RDFStoreException>(() => RDFMemoryStore.FromUriAsync(uri));

        Assert.StartsWith("Cannot read RDF memory store from Uri because:", syncException.Message);
        Assert.Contains(contentType, syncException.Message);
        Assert.StartsWith("Cannot read RDF memory store from Uri because:", asyncException.Message);
        Assert.Contains(contentType, asyncException.Message);
    }
    #endregion
    #endregion

    #region Tests (Async)
    [TestMethod]
    public async Task ShouldEnumerateQuadruplesAsync()
    {
        RDFMemoryStore store = new RDFMemoryStore(
        [
            new RDFQuadruple(new RDFContext("ex:c"), new RDFResource("ex:s"), new RDFResource("ex:p"), new RDFResource("ex:o")),
            new RDFQuadruple(new RDFContext("ex:c"), new RDFResource("ex:s"), new RDFResource("ex:p"), new RDFPlainLiteral("lit"))
        ]);

        int i = store.Count();
        Assert.AreEqual(2, i);

        int j = 0;
        IAsyncEnumerator<RDFQuadruple> quads = store.QuadruplesEnumeratorAsync.GetAsyncEnumerator();
        while (await quads.MoveNextAsync()) j++;
        Assert.AreEqual(2, j);

        int k = 0;
        IAsyncEnumerator<RDFQuadruple> quads2 = store.GetAsyncEnumerator();
        while (await quads2.MoveNextAsync()) k++;
        Assert.AreEqual(2, k);

        int z = 0;
        await foreach (RDFQuadruple q in store) z++;
        Assert.AreEqual(2, z);
    }

    [TestMethod]
    public void ShouldQueryMemoryStoreWithLinqOperators()
    {
        RDFMemoryStore store = new RDFMemoryStore([
            new RDFQuadruple(new RDFContext("ex:c"), new RDFResource("ex:s"), new RDFResource("ex:p"), new RDFResource("ex:o")),
            new RDFQuadruple(new RDFContext("ex:c"), new RDFResource("ex:s"), new RDFResource("ex:p"), new RDFPlainLiteral("lit"))
        ]);

        //Since .NET 10 these operators also exist for async sequences: a store must still bind them unambiguously
        List<RDFPatternMember> objects = store.Where(q => q.Object is RDFResource)
                                              .Select(q => q.Object)
                                              .ToList();
        Assert.HasCount(1, objects);
        Assert.AreEqual(new RDFResource("ex:o"), objects[0]);

        //Paging and ordering are among the operators the async LINQ of .NET 10 shadows
        Assert.HasCount(1, store.OrderBy(q => q.Object.ToString()).Skip(1).Take(1).ToList());
    }

    [TestMethod]
    public async Task ShouldEnumerateMemoryStoreAsyncWithConfiguration()
    {
        RDFMemoryStore store = new RDFMemoryStore([
            new RDFQuadruple(new RDFContext("ex:c"), new RDFResource("ex:s"), new RDFResource("ex:p"), new RDFResource("ex:o")),
            new RDFQuadruple(new RDFContext("ex:c"), new RDFResource("ex:s"), new RDFResource("ex:p"), new RDFPlainLiteral("lit"))
        ]);

        //Consumers detaching the iteration from their synchronization context still see every quadruple
        int z = 0;
        await foreach (RDFQuadruple q in store.ConfigureAwait(false)) z++;
        Assert.AreEqual(2, z);

        //A token cancelled before the iteration stops it at the first quadruple
        using CancellationTokenSource cts = new CancellationTokenSource();
        await cts.CancelAsync();
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(async () =>
        {
            await foreach (RDFQuadruple q in store.WithCancellation(cts.Token)) z++;
        });
    }

    [TestMethod]
    public async Task ShouldDisposeMemoryStoreWithUsingAsync()
    {
        RDFMemoryStore store;
        await using (store = new RDFMemoryStore([
                   new RDFQuadruple(new RDFContext("ex:c"), new RDFResource("ex:s"), new RDFResource("ex:p"), new RDFResource("ex:o")) ]))
        {
            Assert.IsFalse(store.Disposed);
            Assert.IsNotNull(store.Index);
        }
        Assert.IsTrue(store.Disposed);
        Assert.IsNull(store.Index);
    }

    [TestMethod]
    public async Task ShouldMergeGraphAsync()
    {
        RDFGraph graph = new RDFGraph([
            new RDFTriple(new RDFResource("ex:subj"),new RDFResource("ex:pred"),new RDFResource("ex:obj")),
            new RDFTriple(new RDFResource("ex:subj"),new RDFResource("ex:pred"),new RDFPlainLiteral("lit"))
        ]).SetContext(new Uri("ex:ctx"));
        RDFMemoryStore store = new RDFMemoryStore();
        await store.MergeGraphAsync(graph);

        Assert.AreEqual(2, store.QuadruplesCount);
        Assert.AreEqual(2, await store.QuadruplesCountAsync);
        Assert.IsTrue(await store.ContainsQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));
        Assert.IsTrue(await store.ContainsQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit"))));

        await store.MergeGraphAsync(null);
        Assert.AreEqual(2, store.QuadruplesCount);
        Assert.AreEqual(2, await store.QuadruplesCountAsync);
    }

    [TestMethod]
    public async Task ShouldAddQuadrupleAsync()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        await store.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        await store.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.AreEqual(1, await store.QuadruplesCountAsync);
        Assert.IsTrue(await store.ContainsQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));

        await store.AddQuadrupleAsync(null);
        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.AreEqual(1, await store.QuadruplesCountAsync);
    }

    [TestMethod]
    public async Task ShouldRemoveQuadrupleAsync()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        await store.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        await store.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        await store.RemoveQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.AreEqual(1, await store.QuadruplesCountAsync);
        Assert.IsTrue(await store.ContainsQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));

        await store.RemoveQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.AreEqual(1, await store.QuadruplesCountAsync);

        await store.RemoveQuadrupleAsync(null);
        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.AreEqual(1, await store.QuadruplesCountAsync);
    }

    [TestMethod]
    public async Task ShouldRemoveQuadruplesAsync()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        await store.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        await store.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        await store.RemoveQuadruplesAsync(c: new RDFContext("ex:ctx1"));

        Assert.AreEqual(1, store.QuadruplesCount);
        Assert.AreEqual(1, await store.QuadruplesCountAsync);
        Assert.IsTrue(await store.ContainsQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj"))));

        await store.RemoveQuadruplesAsync();
        Assert.AreEqual(0, store.QuadruplesCount);
        Assert.AreEqual(0, await store.QuadruplesCountAsync);
    }

    [TestMethod]
    public async Task ShouldClearQuadruplesAsync()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        await store.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        await store.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        await store.ClearQuadruplesAsync();

        Assert.AreEqual(0, store.QuadruplesCount);
        Assert.AreEqual(0, await store.QuadruplesCountAsync);
        Assert.IsEmpty(store.Index.IDXContexts);
        Assert.IsEmpty(store.Index.IDXSubjects);
        Assert.IsEmpty(store.Index.IDXPredicates);
        Assert.IsEmpty(store.Index.IDXObjects);
        Assert.IsEmpty(store.Index.IDXLiterals);
    }

    [TestMethod]
    public async Task ShouldSelectAllQuadruplesAsync()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        await store.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit")));
        await store.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        List<RDFQuadruple> select = await store.SelectQuadruplesAsync();

        Assert.IsNotNull(select);
        Assert.HasCount(2, select);
    }

    [TestMethod]
    public async Task ShouldIntersectStoresAsync()
    {
        RDFMemoryStore store1 = new RDFMemoryStore();
        await store1.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit", "en-US")));
        await store1.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit", "en-UK")));
        await store1.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore store2 = new RDFMemoryStore();
        await store2.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit", "en-US")));
        await store2.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit", "en-UK")));
        await store2.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx3"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore intersection12 = await store1.IntersectWithAsync(store2);

        Assert.IsNotNull(intersection12);
        Assert.AreEqual(2, await intersection12.QuadruplesCountAsync);

        RDFMemoryStore intersection21 = await store2.IntersectWithAsync(store1);

        Assert.IsNotNull(intersection21);
        Assert.AreEqual(2, await intersection21.QuadruplesCountAsync);

        RDFMemoryStore intersectionEmptyA = await store1.IntersectWithAsync(new RDFMemoryStore());
        Assert.IsNotNull(intersectionEmptyA);
        Assert.AreEqual(0, await intersectionEmptyA.QuadruplesCountAsync);

        RDFMemoryStore intersectionEmptyB = await new RDFMemoryStore().IntersectWithAsync(store1);
        Assert.IsNotNull(intersectionEmptyB);
        Assert.AreEqual(0, await intersectionEmptyB.QuadruplesCountAsync);

        RDFMemoryStore intersectionNull = await store1.IntersectWithAsync(null);
        Assert.IsNotNull(intersectionNull);
        Assert.AreEqual(0, await intersectionNull.QuadruplesCountAsync);
    }

    [TestMethod]
    public async Task ShouldUnionStoresAsync()
    {
        RDFMemoryStore store1 = new RDFMemoryStore();
        await store1.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit", "en-US")));
        await store1.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit", "en-UK")));
        await store1.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore store2 = new RDFMemoryStore();
        await store2.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit", "en-US")));
        await store2.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit", "en-UK")));
        await store2.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx3"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore union12 = await store1.UnionWithAsync(store2);

        Assert.IsNotNull(union12);
        Assert.AreEqual(4, await union12.QuadruplesCountAsync);

        RDFMemoryStore union21 = await store2.UnionWithAsync(store1);

        Assert.IsNotNull(union21);
        Assert.AreEqual(4, await union21.QuadruplesCountAsync);

        RDFMemoryStore unionEmptyA = await store1.UnionWithAsync(new RDFMemoryStore());
        Assert.IsNotNull(unionEmptyA);
        Assert.AreEqual(3, await unionEmptyA.QuadruplesCountAsync);

        RDFMemoryStore unionEmptyB = await new RDFMemoryStore().UnionWithAsync(store1);
        Assert.IsNotNull(unionEmptyB);
        Assert.AreEqual(3, await unionEmptyB.QuadruplesCountAsync);

        RDFMemoryStore unionNull = await store1.UnionWithAsync(null);
        Assert.IsNotNull(unionNull);
        Assert.AreEqual(3, await unionNull.QuadruplesCountAsync);
    }

    [TestMethod]
    public async Task ShouldDifferenceStoresAsync()
    {
        RDFMemoryStore store1 = new RDFMemoryStore();
        await store1.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit", "en-US")));
        await store1.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit", "en-UK")));
        await store1.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx2"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore store2 = new RDFMemoryStore();
        await store2.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit", "en-US")));
        await store2.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx1"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFPlainLiteral("lit", "en-UK")));
        await store2.AddQuadrupleAsync(new RDFQuadruple(new RDFContext("ex:ctx3"), new RDFResource("ex:subj"), new RDFResource("ex:pred"), new RDFResource("ex:obj")));
        RDFMemoryStore difference12 = await store1.DifferenceWithAsync(store2);

        Assert.IsNotNull(difference12);
        Assert.AreEqual(1, await difference12.QuadruplesCountAsync);

        RDFMemoryStore difference21 = await store2.DifferenceWithAsync(store1);

        Assert.IsNotNull(difference21);
        Assert.AreEqual(1, await difference21.QuadruplesCountAsync);

        RDFMemoryStore differenceEmptyA = await store1.DifferenceWithAsync(new RDFMemoryStore());
        Assert.IsNotNull(differenceEmptyA);
        Assert.AreEqual(3, await differenceEmptyA.QuadruplesCountAsync);

        RDFMemoryStore differenceEmptyB = await new RDFMemoryStore().DifferenceWithAsync(store1);
        Assert.IsNotNull(differenceEmptyB);
        Assert.AreEqual(0, await differenceEmptyB.QuadruplesCountAsync);

        RDFMemoryStore differenceNull = await store1.DifferenceWithAsync(null);
        Assert.IsNotNull(differenceNull);
        Assert.AreEqual(3, await differenceNull.QuadruplesCountAsync);
    }

    [TestMethod]
    [DataRow(".nq", RDFStoreEnums.RDFFormats.NQuads)]
    [DataRow(".trix", RDFStoreEnums.RDFFormats.TriX)]
    [DataRow(".trig", RDFStoreEnums.RDFFormats.TriG)]
    public async Task ShouldExportToFileAsync(string fileExtension, RDFStoreEnums.RDFFormats format)
    {
        RDFMemoryStore store = new RDFMemoryStore();
        RDFQuadruple quadruple1 = new RDFQuadruple(new RDFContext("http://ex/ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFPlainLiteral("lit", "en-US"));
        RDFQuadruple quadruple2 = new RDFQuadruple(new RDFContext("http://ex/ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFResource("http://ex/obj/"));
        await (await store.AddQuadrupleAsync(quadruple1)).AddQuadrupleAsync(quadruple2);
        await store.ToFileAsync(format, Path.Combine(Environment.CurrentDirectory, $"RDFMemoryStoreTest_ShouldExportToFileAsync{fileExtension}"));

        Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, $"RDFMemoryStoreTest_ShouldExportToFileAsync{fileExtension}")));
        Assert.IsGreaterThan(90, (await File.ReadAllTextAsync(Path.Combine(Environment.CurrentDirectory, $"RDFMemoryStoreTest_ShouldExportToFileAsync{fileExtension}"), TestContext.CancellationTokenSource.Token)).Length);
    }

    [TestMethod]
    public async Task ShouldRaiseExceptionOnExportingToNullOrEmptyFilepathAsync()
        => await Assert.ThrowsExactlyAsync<RDFStoreException>(() => new RDFMemoryStore().ToFileAsync(RDFStoreEnums.RDFFormats.NQuads, null));

    [TestMethod]
    [DataRow(RDFStoreEnums.RDFFormats.NQuads)]
    [DataRow(RDFStoreEnums.RDFFormats.TriX)]
    [DataRow(RDFStoreEnums.RDFFormats.TriG)]
    public async Task ShouldExportToStreamAsync(RDFStoreEnums.RDFFormats format)
    {
        MemoryStream stream = new MemoryStream();
        RDFMemoryStore store = new RDFMemoryStore();
        RDFQuadruple quadruple1 = new RDFQuadruple(new RDFContext("http://ex/ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFPlainLiteral("lit", "en-US"));
        RDFQuadruple quadruple2 = new RDFQuadruple(new RDFContext("http://ex/ctx/"), new RDFResource("http://ex/subj/"), new RDFResource("http://ex/pred/"), new RDFResource("http://ex/obj/"));
        await (await store.AddQuadrupleAsync(quadruple1)).AddQuadrupleAsync(quadruple2);
        await store.ToStreamAsync(format, stream);

        Assert.IsGreaterThan(90, stream.ToArray().Length);
    }

    [TestMethod]
    public async Task ShouldRaiseExceptionOnExportingToNullStreamAsync()
        => await Assert.ThrowsExactlyAsync<RDFStoreException>(() => new RDFMemoryStore().ToStreamAsync(RDFStoreEnums.RDFFormats.NQuads, null));

    [TestMethod]
    public async Task ShouldExportToDataTableAsync()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        RDFQuadruple quadruple1 = new RDFQuadruple(new RDFContext("http://ctx/"), new RDFResource("http://subj/"), new RDFResource("http://pred/"), new RDFPlainLiteral("lit", "en-US"));
        RDFQuadruple quadruple2 = new RDFQuadruple(new RDFContext("http://ctx/"), new RDFResource("http://subj/"), new RDFResource("http://pred/"), new RDFResource("http://obj/"));
        await (await store.AddQuadrupleAsync(quadruple1)).AddQuadrupleAsync(quadruple2);
        DataTable table = await store.ToDataTableAsync();

        Assert.IsNotNull(table);
        Assert.AreEqual(4, table.Columns.Count);
        Assert.IsTrue(table.Columns[0].ColumnName.Equals("?CONTEXT", StringComparison.Ordinal));
        Assert.IsTrue(table.Columns[1].ColumnName.Equals("?SUBJECT", StringComparison.Ordinal));
        Assert.IsTrue(table.Columns[2].ColumnName.Equals("?PREDICATE", StringComparison.Ordinal));
        Assert.IsTrue(table.Columns[3].ColumnName.Equals("?OBJECT", StringComparison.Ordinal));
        Assert.AreEqual(2, table.Rows.Count);
        Assert.IsTrue(table.Rows[0]["?CONTEXT"].ToString()!.Equals("http://ctx/", StringComparison.Ordinal));
        Assert.IsTrue(table.Rows[0]["?SUBJECT"].ToString()!.Equals("http://subj/", StringComparison.Ordinal));
        Assert.IsTrue(table.Rows[0]["?PREDICATE"].ToString()!.Equals("http://pred/", StringComparison.Ordinal));
        Assert.IsTrue(table.Rows[0]["?OBJECT"].ToString()!.Equals("lit@EN-US", StringComparison.Ordinal));
        Assert.IsTrue(table.Rows[1]["?CONTEXT"].ToString()!.Equals("http://ctx/", StringComparison.Ordinal));
        Assert.IsTrue(table.Rows[1]["?SUBJECT"].ToString()!.Equals("http://subj/", StringComparison.Ordinal));
        Assert.IsTrue(table.Rows[1]["?PREDICATE"].ToString()!.Equals("http://pred/", StringComparison.Ordinal));
        Assert.IsTrue(table.Rows[1]["?OBJECT"].ToString()!.Equals("http://obj/", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ShouldExportEmptyToDataTableAsync()
    {
        RDFMemoryStore store = new RDFMemoryStore();
        DataTable table = await store.ToDataTableAsync();

        Assert.IsNotNull(table);
        Assert.AreEqual(4, table.Columns.Count);
        Assert.IsTrue(table.Columns[0].ColumnName.Equals("?CONTEXT", StringComparison.Ordinal));
        Assert.IsTrue(table.Columns[1].ColumnName.Equals("?SUBJECT", StringComparison.Ordinal));
        Assert.IsTrue(table.Columns[2].ColumnName.Equals("?PREDICATE", StringComparison.Ordinal));
        Assert.IsTrue(table.Columns[3].ColumnName.Equals("?OBJECT", StringComparison.Ordinal));
        Assert.AreEqual(0, table.Rows.Count);
    }

    [TestCleanup]
    public void Cleanup()
    {
        foreach (string file in Directory.EnumerateFiles(Environment.CurrentDirectory, "RDFMemoryStoreTest_Should*"))
            File.Delete(file);
    }

    public TestContext TestContext { get; set; }
    #endregion
}