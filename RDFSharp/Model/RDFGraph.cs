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

using RDFSharp.Query;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
#if NET8_0_OR_GREATER
using System.Runtime.CompilerServices;
using System.Threading;
#endif

namespace RDFSharp.Model
{
    /// <summary>
    /// RDFGraph represents an Uri-named collection of triples
    /// </summary>
#if NET8_0_OR_GREATER
    public sealed class RDFGraph : RDFDataSource, IEquatable<RDFGraph>, IEnumerable<RDFTriple>, IDisposable, IAsyncDisposable
#else
    public sealed class RDFGraph : RDFDataSource, IEquatable<RDFGraph>, IEnumerable<RDFTriple>, IDisposable
#endif
    {
        #region Properties
        /// <summary>
        /// Uri of the graph
        /// </summary>
        public Uri Context { get; internal set; }

        /// <summary>
        /// Count of the graph's triples
        /// </summary>
        public long TriplesCount
            => Index.Hashes.Count;

        /// <summary>
        /// Asynchronous count of the graph's triples
        /// </summary>
        public Task<long> TriplesCountAsync
            => Task.Run(() => TriplesCount);

        /// <summary>
        /// Gets the enumerator on the graph's triples for iteration
        /// </summary>
        public IEnumerator<RDFTriple> TriplesEnumerator
        {
            get
            {
                foreach (RDFHashedTriple hashedTriple in Index.Hashes.Values)
                {
                    yield return hashedTriple.TripleFlavor == 1 //SPO
                            ? new RDFTriple(Index.Resources[hashedTriple.SubjectID],
                                            Index.Resources[hashedTriple.PredicateID],
                                            Index.Resources[hashedTriple.ObjectID])
                            : new RDFTriple(Index.Resources[hashedTriple.SubjectID],
                                            Index.Resources[hashedTriple.PredicateID],
                                            Index.Literals[hashedTriple.ObjectID]);
                }
            }
        }

#if NET8_0_OR_GREATER
        /// <summary>
        /// Asynchronously gets the enumerator on the graph's triples for iteration
        /// </summary>
        public IAsyncEnumerable<RDFTriple> TriplesEnumeratorAsync => GetTriplesAsync();
        private async IAsyncEnumerable<RDFTriple> GetTriplesAsync([EnumeratorCancellation] CancellationToken cancellationToken=default)
        {
            foreach (RDFHashedTriple hashedTriple in Index.Hashes.Values)
            {
                cancellationToken.ThrowIfCancellationRequested();
                yield return hashedTriple.TripleFlavor == 1 //SPO
                                ? new RDFTriple(Index.Resources[hashedTriple.SubjectID],
                                                Index.Resources[hashedTriple.PredicateID],
                                                Index.Resources[hashedTriple.ObjectID])
                                : new RDFTriple(Index.Resources[hashedTriple.SubjectID],
                                                Index.Resources[hashedTriple.PredicateID],
                                                Index.Literals[hashedTriple.ObjectID]);
            }
        }
#endif

        /// <summary>
        /// Index on the triples of the graph
        /// </summary>
        internal RDFGraphIndex Index { get; set; }

        /// <summary>
        /// Flag indicating that the graph has already been disposed
        /// </summary>
        internal bool Disposed { get; set; }
        #endregion

        #region Ctors
        /// <summary>
        /// Builds an empty graph
        /// </summary>
        public RDFGraph()
        {
            Context = RDFNamespaceRegister.DefaultNamespace.NamespaceUri;
            Index = new RDFGraphIndex();
        }

        /// <summary>
        /// Builds a graph with the given list of triples
        /// </summary>
        public RDFGraph(List<RDFTriple> triples) : this()
            => triples?.ForEach(t => AddTriple(t));

        /// <summary>
        /// Destroys the graph instance
        /// </summary>
        ~RDFGraph()
            => Dispose(false);
        #endregion

        #region Interfaces
        /// <summary>
        /// Gives the string representation of the graph
        /// </summary>
        public override string ToString()
            => Context.OriginalString;

        /// <summary>
        /// Performs the equality comparison between two graphs
        /// </summary>
        public bool Equals(RDFGraph other)
        {
            if (other == null || TriplesCount != other.TriplesCount)
                return false;
            return this.All(other.ContainsTriple);
        }

        /// <summary>
        /// Exposes a typed enumerator on the graph's triples
        /// </summary>
        IEnumerator<RDFTriple> IEnumerable<RDFTriple>.GetEnumerator()
            => TriplesEnumerator;

        /// <summary>
        /// Exposes an untyped enumerator on the graph's triples
        /// </summary>
        IEnumerator IEnumerable.GetEnumerator()
            => TriplesEnumerator;

#if NET8_0_OR_GREATER
        /// <summary>
        /// Asynchronously exposes a typed enumerator on the graph's triples
        /// </summary>
        public IAsyncEnumerator<RDFTriple> GetAsyncEnumerator(CancellationToken cancellationToken=default)
            => GetTriplesAsync(cancellationToken).GetAsyncEnumerator(cancellationToken);

        /// <summary>
        /// Asynchronously iterates the graph's triples, stopping when the given token is cancelled
        /// </summary>
        public ConfiguredCancelableAsyncEnumerable<RDFTriple> WithCancellation(CancellationToken cancellationToken)
            => GetTriplesAsync().WithCancellation(cancellationToken);

        /// <summary>
        /// Asynchronously iterates the graph's triples, resuming or not on the caller's synchronization context
        /// </summary>
        public ConfiguredCancelableAsyncEnumerable<RDFTriple> ConfigureAwait(bool continueOnCapturedContext)
            => GetTriplesAsync().ConfigureAwait(continueOnCapturedContext);
#endif

        /// <summary>
        /// Disposes the graph (IDisposable)
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

#if NET8_0_OR_GREATER
        /// <summary>
        /// Asynchronously disposes the graph (IAsyncDisposable)
        /// </summary>
        ValueTask IAsyncDisposable.DisposeAsync()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
            return ValueTask.CompletedTask;
        }
#endif

        /// <summary>
        /// Disposes the graph
        /// </summary>
        private void Dispose(bool disposing)
        {
            if (Disposed)
                return;

            if (disposing)
            {
                Index?.Dispose();
                Index = null;
            }

            Disposed = true;
        }
        #endregion

        #region Methods

        #region Add
        /// <summary>
        /// Sets the context of the graph to the given absolute Uri
        /// </summary>
        public RDFGraph SetContext(Uri contextUri)
        {
            //The context is printed as written by every writer (@base, GRAPH, xml:base): it must be an IRI that stays inside its delimiters
            if (contextUri?.IsAbsoluteUri == true
                && RDFModelUtilities.GetUriFromString(contextUri.OriginalString) != null
                && !contextUri.OriginalString.StartsWith("bnode:", StringComparison.OrdinalIgnoreCase)
                && !contextUri.OriginalString.StartsWith("xmlns:", StringComparison.OrdinalIgnoreCase))
            {
                Context = contextUri;
            }
            return this;
        }

        /// <summary>
        /// Adds the given triple to the graph, avoiding duplicate insertions
        /// </summary>
        public RDFGraph AddTriple(RDFTriple triple)
        {
            if (triple != null)
                Index.Add(triple);
            return this;
        }

        /// <summary>
        /// Asynchronously adds the given triple to the graph, avoiding duplicate insertions
        /// </summary>
        public Task<RDFGraph> AddTripleAsync(RDFTriple triple)
            => Task.Run(() => AddTriple(triple));

        /// <summary>
        /// Adds the given container to the graph
        /// </summary>
        public RDFGraph AddContainer(RDFContainer container)
        {
            if (container != null)
            {
                //Reify the container to get its graph representation
                foreach (RDFTriple t in container.ReifyContainer())
                    AddTriple(t);
            }
            return this;
        }

        /// <summary>
        /// Asynchronously adds the given container to the graph
        /// </summary>
        public Task<RDFGraph> AddContainerAsync(RDFContainer container)
            => Task.Run(() => AddContainer(container));

        /// <summary>
        /// Adds the given collection to the graph
        /// </summary>
        public RDFGraph AddCollection(RDFCollection collection)
        {
            if (collection != null)
            {
                //Reify the collection to get its graph representation
                foreach (RDFTriple t in collection.ReifyCollection())
                    AddTriple(t);
            }
            return this;
        }

        /// <summary>
        /// Asynchronously adds the given collection to the graph
        /// </summary>
        public Task<RDFGraph> AddCollectionAsync(RDFCollection collection)
            => Task.Run(() => AddCollection(collection));

        /// <summary>
        /// Adds the given datatype to the graph
        /// </summary>
        public RDFGraph AddDatatype(RDFDatatype datatype)
        {
            if (datatype != null)
            {
                //Reify the datatype to get its graph representation
                foreach (RDFTriple t in datatype.ToRDFGraph())
                    AddTriple(t);
            }
            return this;
        }

        /// <summary>
        /// Asynchronously adds the given datatype to the graph
        /// </summary>
        public Task<RDFGraph> AddDatatypeAsync(RDFDatatype datatype)
            => Task.Run(() => AddDatatype(datatype));
        #endregion

        #region Remove
        /// <summary>
        /// Removes the given triple from the graph
        /// </summary>
        public RDFGraph RemoveTriple(RDFTriple triple)
        {
            if (triple != null)
                Index.Remove(triple);
            return this;
        }

        /// <summary>
        /// Asynchronously removes the given triple from the graph
        /// </summary>
        public Task<RDFGraph> RemoveTripleAsync(RDFTriple triple)
            => Task.Run(() => RemoveTriple(triple));

        /// <summary>
        /// Removes the triples which satisfy the given combination of SPOL accessors<br/>
        /// (null values are handled as * selectors. Object and Literal params, if given, must be mutually exclusive!)
        /// </summary>
        public RDFGraph RemoveTriples(RDFResource s=null, RDFResource p=null, RDFResource o=null, RDFLiteral l=null)
        {
            foreach (RDFTriple triple in SelectTriples(s, p, o, l))
                RemoveTriple(triple);
            return this;
        }

        /// <summary>
        /// Asynchronously removes the triples which satisfy the given combination of SPOL accessors<br/>
        /// (null values are handled as * selectors. Object and Literal params, if given, must be mutually exclusive!)
        /// </summary>
        public Task<RDFGraph> RemoveTriplesAsync(RDFResource s=null, RDFResource p=null, RDFResource o=null, RDFLiteral l=null)
            => Task.Run(() => RemoveTriples(s, p, o, l));

        /// <summary>
        /// Clears the triples and metadata of the graph
        /// </summary>
        public void ClearTriples()
            => Index.Clear();

        /// <summary>
        /// Asynchronously clears the triples and metadata of the graph
        /// </summary>
        public Task ClearTriplesAsync()
            => Task.Run(ClearTriples);
        #endregion

        #region Select
        /// <summary>
        /// Checks if the graph contains the given triple
        /// </summary>
        public bool ContainsTriple(RDFTriple triple)
            => triple != null && Index.Hashes.ContainsKey(triple.TripleID);

        /// <summary>
        /// Asynchronously checks if the graph contains the given triple
        /// </summary>
        public Task<bool> ContainsTripleAsync(RDFTriple triple)
            => Task.Run(() => ContainsTriple(triple));

        /// <summary>
        /// Selects the triples which satisfy the given combination of SPOL accessors<br/>
        /// (null values are handled as * selectors. Object and Literal params, if given, must be mutually exclusive!)
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public List<RDFTriple> SelectTriples(RDFResource s=null, RDFResource p=null, RDFResource o=null, RDFLiteral l=null)
        {
            #region Guards
            if (o != null && l != null)
                throw new RDFModelException("Cannot access a graph when both object and literals are given: they must be mutually exclusive!");
            #endregion

            //Collect the live id-sets of the present accessors (each a HashSet<long> of triple IDs from the
            //index). A missing accessor resolves to the shared empty set, short-circuiting to no matches below.
            List<HashSet<long>> idxSets = new List<HashSet<long>>(4);
            if (s != null)
                idxSets.Add(Index.LookupIndexBySubject(s));
            if (p != null)
                idxSets.Add(Index.LookupIndexByPredicate(p));
            if (o != null)
                idxSets.Add(Index.LookupIndexByObject(o));
            if (l != null)
                idxSets.Add(Index.LookupIndexByLiteral(l));

            //No accessor given => return every triple (full scan, in index order)
            if (idxSets.Count == 0)
            {
                List<RDFTriple> allTriples = new List<RDFTriple>(Index.Hashes.Count);
                foreach (RDFHashedTriple hashedTriple in Index.Hashes.Values)
                    allTriples.Add(new RDFTriple(hashedTriple, Index));
                return allTriples;
            }

            //Drive the intersection from the SMALLEST id-set and probe the others with O(1) hash lookups, so the
            //cost is bound by the most selective accessor instead of by the first-declared one. We never copy
            //the larger sets: an RDFTriple is materialized only for the surviving (intersected) ids.
            int driverIndex = 0;
            HashSet<long> smallestSet = idxSets[0];
            for (int i = 1; i < idxSets.Count; i++)
                if (idxSets[i].Count < smallestSet.Count)
                {
                    smallestSet = idxSets[i];
                    driverIndex = i;
                }

            //An empty present set means the intersection is empty
            if (smallestSet.Count == 0)
                return new List<RDFTriple>();

            //Walk only the driver (smallest) set: every triple in the intersection MUST appear here, so any id
            //outside it can be ignored for free. Pre-size the result to the driver count (it is the upper bound).
            List<RDFTriple> matchingTriples = new List<RDFTriple>(smallestSet.Count);
            foreach (long tripleID in smallestSet)
            {
                //A candidate id survives only if it is also present in EVERY other accessor's set. We probe each
                //of them with an O(1) HashSet.Contains and bail out on the first miss (no need to test the rest).
                bool inAllSets = true;
                for (int i = 0; i < idxSets.Count; i++)
                {
                    //Skip the driver itself: it is the set we are iterating, so membership is implied
                    if (i == driverIndex)
                        continue;
                    if (!idxSets[i].Contains(tripleID))
                    {
                        inAllSets = false;
                        break;
                    }
                }

                //Only the surviving ids pay the cost of being rehydrated into a full RDFTriple
                if (inAllSets)
                    matchingTriples.Add(new RDFTriple(Index.Hashes[tripleID], Index));
            }
            return matchingTriples;
        }

        /// <summary>
        /// Asynchronously selects the triples which satisfy the given combination of SPOL accessors<br/>
        /// (null values are handled as * selectors. Object and Literal params, if given, must be mutually exclusive!)
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public Task<List<RDFTriple>> SelectTriplesAsync(RDFResource s=null, RDFResource p=null, RDFResource o=null, RDFLiteral l=null)
            => Task.Run(() => SelectTriples(s,p,o,l));

        /// <summary>
        /// Gets the subgraph containing the triples which satisfy the given combination of SPOL accessors<br/>
        /// (null values are handled as * selectors. Object and Literal params, if given, must be mutually exclusive!)
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public RDFGraph this[RDFResource s=null, RDFResource p=null, RDFResource o=null, RDFLiteral l=null]
            => new RDFGraph(SelectTriples(s, p, o, l));
        #endregion

        #region Set
        /// <summary>
        /// Builds an intersection graph from this graph and a given one
        /// </summary>
        public RDFGraph IntersectWith(RDFGraph graph)
        {
            RDFGraph result = new RDFGraph();
            if (graph != null)
            {
                //Add intersection triples
                foreach (RDFTriple t in this)
                {
                    if (graph.ContainsTriple(t))
                        result.AddTriple(t);
                }
            }
            return result;
        }

        /// <summary>
        /// Asynchronously builds an intersection graph from this graph and a given one
        /// </summary>
        public Task<RDFGraph> IntersectWithAsync(RDFGraph graph)
            => Task.Run(() => IntersectWith(graph));

        /// <summary>
        /// Builds a union graph from this graph and a given one
        /// </summary>
        public RDFGraph UnionWith(RDFGraph graph)
        {
            RDFGraph result = new RDFGraph();

            //Add triples from this graph
            foreach (RDFTriple t in this)
                result.AddTriple(t);

            //Manage the given graph
            if (graph != null)
            {
                //Add triples from the given graph
                foreach (RDFTriple t in graph)
                    result.AddTriple(t);
            }

            return result;
        }

        /// <summary>
        /// Asynchronously builds a union graph from this graph and a given one
        /// </summary>
        public Task<RDFGraph> UnionWithAsync(RDFGraph graph)
            => Task.Run(() => UnionWith(graph));

        /// <summary>
        /// Builds a difference graph from this graph and a given one
        /// </summary>
        public RDFGraph DifferenceWith(RDFGraph graph)
        {
            RDFGraph result = new RDFGraph();

            if (graph != null)
            {
                //Add difference triples
                foreach (RDFTriple t in this)
                {
                    if (!graph.ContainsTriple(t))
                        result.AddTriple(t);
                }
            }
            else
            {
                //Add triples from this graph
                foreach (RDFTriple t in this)
                    result.AddTriple(t);
            }

            return result;
        }

        /// <summary>
        /// Asynchronously builds a difference graph from this graph and a given one
        /// </summary>
        public Task<RDFGraph> DifferenceWithAsync(RDFGraph graph)
            => Task.Run(() => DifferenceWith(graph));
        #endregion

        #region Convert

        #region Export
        /// <summary>
        /// Writes the graph into a file in the given RDF format.
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public void ToFile(RDFModelEnums.RDFFormats rdfFormat, string filepath)
        {
            #region Guards
            if (string.IsNullOrEmpty(filepath))
                throw new RDFModelException("Cannot write RDF graph to file because given \"filepath\" parameter is null or empty.");
            #endregion

            switch (rdfFormat)
            {
                case RDFModelEnums.RDFFormats.NTriples:
                    RDFNTriples.Serialize(this, filepath);
                    break;
                case RDFModelEnums.RDFFormats.RdfXml:
                    RDFXml.Serialize(this, filepath);
                    break;
                case RDFModelEnums.RDFFormats.TriX:
                    RDFTriX.Serialize(this, filepath);
                    break;
                case RDFModelEnums.RDFFormats.Turtle:
                    RDFTurtle.Serialize(this, filepath);
                    break;
            }
        }

        /// <summary>
        /// Asynchronously writes the graph into a file in the given RDF format
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public Task ToFileAsync(RDFModelEnums.RDFFormats rdfFormat, string filepath)
            => Task.Run(() => ToFile(rdfFormat, filepath));

        /// <summary>
        /// Writes the graph into a stream in the given RDF format (at the end the stream is closed)
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public void ToStream(RDFModelEnums.RDFFormats rdfFormat, Stream outputStream)
        {
            #region Guards
            if (outputStream == null)
                throw new RDFModelException("Cannot write RDF graph to stream because given \"outputStream\" parameter is null.");
            #endregion

            switch (rdfFormat)
            {
                case RDFModelEnums.RDFFormats.NTriples:
                    RDFNTriples.Serialize(this, outputStream);
                    break;
                case RDFModelEnums.RDFFormats.RdfXml:
                    RDFXml.Serialize(this, outputStream);
                    break;
                case RDFModelEnums.RDFFormats.TriX:
                    RDFTriX.Serialize(this, outputStream);
                    break;
                case RDFModelEnums.RDFFormats.Turtle:
                    RDFTurtle.Serialize(this, outputStream);
                    break;
            }
        }

        /// <summary>
        /// Asynchronously writes the graph into a stream in the given RDF format (at the end the stream is closed)
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public Task ToStreamAsync(RDFModelEnums.RDFFormats rdfFormat, Stream outputStream)
            => Task.Run(() => ToStream(rdfFormat, outputStream));

        /// <summary>
        /// Writes the graph into a datatable with "Subject-Predicate-Object" columns
        /// </summary>
        public DataTable ToDataTable()
        {
            //Create the structure of the result datatable
            DataTable result = new DataTable(ToString());
            result.Columns.Add("?SUBJECT", typeof(RDFPatternMember));
            result.Columns.Add("?PREDICATE", typeof(RDFPatternMember));
            result.Columns.Add("?OBJECT", typeof(RDFPatternMember));

            //Iterate the triples of the graph to populate the result datatable
            result.BeginLoadData();
            foreach (RDFTriple t in this)
            {
                DataRow newRow = result.NewRow();
                newRow["?SUBJECT"] = t.Subject;
                newRow["?PREDICATE"] = t.Predicate;
                newRow["?OBJECT"] = t.Object;
                result.Rows.Add(newRow);
            }
            result.EndLoadData();

            return result;
        }

        /// <summary>
        /// Asynchronously writes the graph into a datatable with "Subject-Predicate-Object" columns
        /// </summary>
        public Task<DataTable> ToDataTableAsync()
            => Task.Run(ToDataTable);
        #endregion

        #region Import
        /// <summary>
        /// Reads a graph from a file of the given RDF format.
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public static RDFGraph FromFile(RDFModelEnums.RDFFormats rdfFormat, string filepath, bool enableDatatypeDiscovery=false)
        {
            #region Guards
            if (string.IsNullOrEmpty(filepath))
                throw new RDFModelException("Cannot read RDF graph from file because given \"filepath\" parameter is null or empty.");
            if (!File.Exists(filepath))
                throw new RDFModelException("Cannot read RDF graph from file because given \"filepath\" parameter (" + filepath + ") does not indicate an existing file.");
            #endregion

            RDFGraph graph = null;
            switch (rdfFormat)
            {
                case RDFModelEnums.RDFFormats.RdfXml:
                    graph = RDFXml.Deserialize(filepath);
                    break;
                case RDFModelEnums.RDFFormats.Turtle:
                    graph =  RDFTurtle.Deserialize(filepath);
                    break;
                case RDFModelEnums.RDFFormats.NTriples:
                    graph =  RDFNTriples.Deserialize(filepath);
                    break;
                case RDFModelEnums.RDFFormats.TriX:
                    graph =  RDFTriX.Deserialize(filepath);
                    break;
            }

            #region Datatype Discovery
            if (enableDatatypeDiscovery)
                RDFModelUtilities.ExtractAndRegisterDatatypes(graph);
            #endregion

            return graph;
        }

        /// <summary>
        /// Asynchronously reads a graph from a file of the given RDF format
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public static Task<RDFGraph> FromFileAsync(RDFModelEnums.RDFFormats rdfFormat, string filepath, bool enableDatatypeDiscovery = false)
            => Task.Run(() => FromFile(rdfFormat, filepath, enableDatatypeDiscovery));

        /// <summary>
        /// Reads a graph from a stream of the given RDF format.
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public static RDFGraph FromStream(RDFModelEnums.RDFFormats rdfFormat, Stream inputStream, bool enableDatatypeDiscovery=false)
            => FromStream(rdfFormat, inputStream, null, enableDatatypeDiscovery);
        internal static RDFGraph FromStream(RDFModelEnums.RDFFormats rdfFormat, Stream inputStream, Uri graphContext, bool enableDatatypeDiscovery=false)
        {
            #region Guards
            if (inputStream == null)
            {
                throw new RDFModelException("Cannot read RDF graph from stream because given \"inputStream\" parameter is null.");
            }
            #endregion

            RDFGraph graph = null;
            switch (rdfFormat)
            {
                case RDFModelEnums.RDFFormats.RdfXml:
                    graph = RDFXml.Deserialize(inputStream, graphContext);
                    break;
                case RDFModelEnums.RDFFormats.Turtle:
                    graph =  RDFTurtle.Deserialize(inputStream, graphContext);
                    break;
                case RDFModelEnums.RDFFormats.NTriples:
                    graph =  RDFNTriples.Deserialize(inputStream, graphContext);
                    break;
                case RDFModelEnums.RDFFormats.TriX:
                    graph =  RDFTriX.Deserialize(inputStream, graphContext);
                    break;
            }

            #region Datatype Discovery
            if (enableDatatypeDiscovery)
                RDFModelUtilities.ExtractAndRegisterDatatypes(graph);
            #endregion

            return graph;
        }

        /// <summary>
        /// Asynchronously reads a graph from a stream of the given RDF format
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public static Task<RDFGraph> FromStreamAsync(RDFModelEnums.RDFFormats rdfFormat, Stream inputStream, bool enableDatatypeDiscovery = false)
            => Task.Run(() => FromStream(rdfFormat, inputStream, enableDatatypeDiscovery));

        /// <summary>
        /// Reads a graph from a datatable with "Subject-Predicate-Object" columns.
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public static RDFGraph FromDataTable(DataTable table, bool enableDatatypeDiscovery=false)
        {
            #region Guards
            if (table == null)
                throw new RDFModelException("Cannot read RDF graph from datatable because given \"table\" parameter is null.");
            if (!(table.Columns.Contains("?SUBJECT") && table.Columns.Contains("?PREDICATE") && table.Columns.Contains("?OBJECT")))
                throw new RDFModelException("Cannot read RDF graph from datatable because given \"table\" parameter does not have the required columns \"?SUBJECT\", \"?PREDICATE\", \"?OBJECT\".");
            #endregion

            RDFGraph graph = new RDFGraph();

            #region Parse Table

            #region CONTEXT
            //Parse the name of the datatable for Uri, in order to assign the graph name
            if (Uri.TryCreate(table.TableName, UriKind.Absolute, out Uri graphUri))
                graph.SetContext(graphUri);
            #endregion

            #region SUBJECT-PREDICATE-OBJECT
            foreach (DataRow tableRow in table.Rows)
            {
                #region SUBJECT
                if (tableRow.IsNull("?SUBJECT") || string.IsNullOrEmpty(tableRow["?SUBJECT"].ToString()))
                    throw new RDFModelException("Cannot read RDF graph from datatable because given \"table\" parameter contains a row having null or empty value in the \"?SUBJECT\" column.");

                RDFPatternMember rowSubj = tableRow["?SUBJECT"] as RDFPatternMember ?? RDFQueryUtilities.ParseRDFPatternMember(tableRow["?SUBJECT"].ToString());
                if (!(rowSubj is RDFResource subj))
                    throw new RDFModelException("Cannot read RDF graph from datatable because given \"table\" parameter contains a row not having a resource in the \"?SUBJECT\" column.");
                #endregion

                #region PREDICATE
                if (tableRow.IsNull("?PREDICATE") || string.IsNullOrEmpty(tableRow["?PREDICATE"].ToString()))
                    throw new RDFModelException("Cannot read RDF graph from datatable because given \"table\" parameter contains a row having null or empty value in the \"?PREDICATE\" column.");

                RDFPatternMember rowPred = tableRow["?PREDICATE"] as RDFPatternMember ?? RDFQueryUtilities.ParseRDFPatternMember(tableRow["?PREDICATE"].ToString());
                if (!(rowPred is RDFResource pred))
                    throw new RDFModelException("Cannot read RDF graph from datatable because given \"table\" parameter contains a row not having a resource in the \"?PREDICATE\" column.");

                if (pred.IsBlank)
                    throw new RDFModelException("Cannot read RDF graph from datatable because given \"table\" parameter contains a row having a blank resource in the \"?PREDICATE\" column.");
                #endregion

                #region OBJECT
                if (tableRow.IsNull("?OBJECT"))
                    throw new RDFModelException("Cannot read RDF graph from datatable because given \"table\" parameter contains a row having null value in the \"?OBJECT\" column.");

                RDFPatternMember rowObj = tableRow["?OBJECT"] as RDFPatternMember ?? RDFQueryUtilities.ParseRDFPatternMember(tableRow["?OBJECT"].ToString());
                if (rowObj is RDFResource rowObjRes)
                    graph.AddTriple(new RDFTriple(subj, pred, rowObjRes));
                else if (rowObj is RDFLiteral rowObjLit)
                    graph.AddTriple(new RDFTriple(subj, pred, rowObjLit));
                else
                    //Variables and contexts are terms too, but no triple can have them as its object
                    throw new RDFModelException("Cannot read RDF graph from datatable because given \"table\" parameter contains a row not having a resource or a literal in the \"?OBJECT\" column.");
                #endregion
            }
            #endregion

            #endregion

            #region Datatype Discovery
            if (enableDatatypeDiscovery)
                RDFModelUtilities.ExtractAndRegisterDatatypes(graph);
            #endregion

            return graph;
        }

        /// <summary>
        /// Asynchronously reads a graph from a datatable with "Subject-Predicate-Object" columns
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public static Task<RDFGraph> FromDataTableAsync(DataTable table, bool enableDatatypeDiscovery=false)
            => Task.Run(() => FromDataTable(table, enableDatatypeDiscovery));

        /// <summary>
        /// Reads a graph by trying to dereference the given Uri
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public static RDFGraph FromUri(Uri uri, int timeoutMilliseconds=20000, bool enableDatatypeDiscovery=false)
        {
            #region Guards
            if (uri == null)
                throw new RDFModelException("Cannot read RDF graph from Uri because given \"uri\" parameter is null.");
            if (!uri.IsAbsoluteUri)
                throw new RDFModelException("Cannot read RDF graph from Uri because given \"uri\" parameter does not represent an absolute Uri.");
            #endregion

            //Holds the dereferenced graph: it is assigned inside the try because every failure there leaves the method through the catch
            RDFGraph graph;
            try
            {
                //Grab eventual dereference Uri
                Uri remappedUri = RDFModelUtilities.RemapUriForDereference(uri);

                //The request goes to the remapped address because the namespace register may redirect the given Uri to its dereference Uri
                HttpWebRequest webRequest = WebRequest.CreateHttp(remappedUri);

                //Linked data addresses often redirect to the document that serves the representation: a few hops are followed
                webRequest.MaximumAutomaticRedirections = 3;
                webRequest.AllowAutoRedirect = true;

                //The timeout is the one given by the caller: -1 waits indefinitely
                webRequest.Timeout = timeoutMilliseconds;

                //The Accept list tells the server which formats the readers understand
                webRequest.Accept = "application/rdf+xml,text/turtle,application/turtle,application/x-turtle,application/n-triples,application/trix";

                //Disposing the response releases its connection, which .NET Framework caps per host
                using (HttpWebResponse webResponse = (HttpWebResponse)webRequest.GetResponse())
                {
                    //Cascade detection of ContentType from response
                    string responseContentType = webResponse.ContentType;
                    if (string.IsNullOrWhiteSpace(responseContentType))
                        responseContentType = webResponse.Headers["ContentType"] ?? string.Empty;

                    //A missing content type is told apart from a generic one because it still falls back to RDF/XML
                    bool isContentTypeMissing = string.IsNullOrWhiteSpace(responseContentType);

                    //The content types of the supported formats win over the Uri extension
                    RDFModelEnums.RDFFormats rdfFormat;
                    
                    //RDF/XML
                    if (responseContentType.Contains("application/rdf+xml"))
                        rdfFormat = RDFModelEnums.RDFFormats.RdfXml;

                    //TURTLE
                    else if (responseContentType.Contains("text/turtle")
                              || responseContentType.Contains("application/turtle")
                              || responseContentType.Contains("application/x-turtle"))
                        rdfFormat = RDFModelEnums.RDFFormats.Turtle;

                    //N-TRIPLES
                    else if (responseContentType.Contains("application/n-triples"))
                        rdfFormat = RDFModelEnums.RDFFormats.NTriples;

                    //TRIX
                    else if (responseContentType.Contains("application/trix"))
                        rdfFormat = RDFModelEnums.RDFFormats.TriX;

                    //A generic content type (like the one that GitHub raw files get) says nothing about the format: the extension of the Uri tells it
                    else if (isContentTypeMissing
                              || responseContentType.Contains("text/plain")
                              || responseContentType.Contains("application/octet-stream")
                              || responseContentType.Contains("application/xml")
                              || responseContentType.Contains("text/xml"))
                    {
                        //The extension of the remapped address (the query string is not part of the path) names the format of the document
                        string uriExtension = Path.GetExtension(remappedUri.AbsolutePath);

                        //Extensions that name a format of the readers: any other one is handled by the default case
                        switch (uriExtension.ToLowerInvariant())
                        {
                            //RDF/XML
                            case ".rdf":
                            case ".owl":
                                rdfFormat = RDFModelEnums.RDFFormats.RdfXml;
                                break;
 
                            //TURTLE
                            case ".ttl":
                                rdfFormat = RDFModelEnums.RDFFormats.Turtle;
                                break;
 
                            //N-TRIPLES
                            case ".nt":
                                rdfFormat = RDFModelEnums.RDFFormats.NTriples;
                                break;
 
                            //TRIX
                            case ".trix":
                                rdfFormat = RDFModelEnums.RDFFormats.TriX;
                                break;

                            //The extension does not tell an RDF format: only a response without content type is still assumed to be RDF/XML
                            default:
                                if (!isContentTypeMissing)
                                    throw new RDFModelException($"the content type \"{responseContentType}\" is generic and the extension \"{uriExtension}\" of the Uri does not tell an RDF format");
                                rdfFormat = RDFModelEnums.RDFFormats.RdfXml;
                                break;
                        }
                    }

                    //Any other content type (HTML pages or JSON-LD for example) is not an RDF format that the readers understand
                    else
                        throw new RDFModelException($"the content type \"{responseContentType}\" is not an RDF format that can be read");

                    //The body is read with the format that the content type or the extension told
                    graph = FromStream(rdfFormat, webResponse.GetResponseStream(), remappedUri);
                }
            }
            catch (Exception ex)
            {
                //Network failures and unreadable answers reach the application as the library exception
                throw new RDFModelException($"Cannot read RDF graph from Uri {uri} because: " + ex.Message);
            }

            #region Datatype Discovery
            if (enableDatatypeDiscovery)
                RDFModelUtilities.ExtractAndRegisterDatatypes(graph);
            #endregion

            return graph;
        }

        /// <summary>
        /// Asynchronously reads a graph by trying to dereference the given Uri
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public static Task<RDFGraph> FromUriAsync(Uri uri, int timeoutMilliseconds=20000, bool enableDatatypeDiscovery=false)
            => Task.Run(() => FromUri(uri, timeoutMilliseconds, enableDatatypeDiscovery));
        #endregion

        #endregion

        #endregion
    }
}