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
using System.Globalization;
using System.Linq;
using RDFSharp.Model;
using RDFSharp.Query;
using RDFSharp.Store;

namespace RDFSharp.Test.W3C;

/// <summary>
/// One statement of a graph or of a dataset: terms are encoded strings (blank nodes start with "_:") and the default graph has an empty name.
/// </summary>
internal readonly record struct W3CQuad(string Subject, string Predicate, string Object, string Graph)
{
    /// <summary>
    /// Tells if the statement has a blank node in subject, object or graph name position.
    /// </summary>
    internal bool HasBlankNode => IsBlankNode(Subject) || IsBlankNode(Object) || IsBlankNode(Graph);

    /// <summary>
    /// Tells if the given encoded term is a blank node.
    /// </summary>
    internal static bool IsBlankNode(string term) => term.StartsWith("_:", StringComparison.Ordinal);

    /// <summary>
    /// Gives the statement in an N-Quads like form for the failure messages.
    /// </summary>
    public override string ToString() => Graph.Length == 0 ? $"{Subject} {Predicate} {Object}" : $"{Subject} {Predicate} {Object} {Graph}";
}

/// <summary>
/// Decides if two graphs or datasets are isomorphic in the sense of RDF 1.1 Concepts: equal up to a bijective renaming of blank nodes.
/// </summary>
internal static class W3CGraphComparer
{
    /// <summary>
    /// Converts a graph to quads of the default graph.
    /// </summary>
    internal static List<W3CQuad> ToQuads(RDFGraph graph)
        => graph.Select(triple => new W3CQuad(Encode(triple.Subject), Encode(triple.Predicate), Encode(triple.Object), string.Empty)).ToList();

    /// <summary>
    /// Converts a store to quads: the context that RDFSharp gives to statements without a graph name becomes the default graph.
    /// </summary>
    internal static List<W3CQuad> ToQuads(RDFMemoryStore store)
    {
        string defaultContext = new RDFContext().ToString();
        return store.Select(quadruple => new W3CQuad(Encode(quadruple.Subject), Encode(quadruple.Predicate), Encode(quadruple.Object),
                                                     quadruple.Context.ToString() == defaultContext ? string.Empty : Encode(quadruple.Context))).ToList();
    }

    /// <summary>
    /// Gives the readable difference between the two quad sets or null when they are isomorphic.
    /// </summary>
    internal static string FindDifference(IEnumerable<W3CQuad> expectedQuads, IEnumerable<W3CQuad> actualQuads)
    {
        // A graph is a set: duplicate statements that a parser emits twice are not a difference
        HashSet<W3CQuad> expected = new HashSet<W3CQuad>(expectedQuads);
        HashSet<W3CQuad> actual = new HashSet<W3CQuad>(actualQuads);

        // Statements without blank nodes must match one to one: no renaming can fix them
        List<W3CQuad> missingGround = expected.Where(quad => !quad.HasBlankNode && !actual.Contains(quad)).ToList();
        List<W3CQuad> unexpectedGround = actual.Where(quad => !quad.HasBlankNode && !expected.Contains(quad)).ToList();
        if (missingGround.Count > 0 || unexpectedGround.Count > 0)
            return Describe("missing", missingGround, "unexpected", unexpectedGround);

        // A different amount of blank statements rules out any bijection without searching
        List<W3CQuad> expectedBlank = expected.Where(quad => quad.HasBlankNode).ToList();
        List<W3CQuad> actualBlank = actual.Where(quad => quad.HasBlankNode).ToList();
        if (expectedBlank.Count != actualBlank.Count)
            return $"{expectedBlank.Count} statements with blank nodes expected but {actualBlank.Count} found";

        // Two nodes can only be images of each other when they have the same colour: refinement tells them apart by the colours of their neighbours
        Dictionary<string, List<W3CQuad>> expectedByNode = IndexByBlankNode(expectedBlank);
        Dictionary<string, List<W3CQuad>> actualByNode = IndexByBlankNode(actualBlank);
        Dictionary<string, string> colourIds = new Dictionary<string, string>();
        Dictionary<string, string> expectedColours = Colour(expectedByNode, null);
        Dictionary<string, string> actualColours = Colour(actualByNode, null);
        int distinctColours = colourIds.Count;

        // Every round splits the colours that the neighbourhood tells apart: it ends when a round splits nothing (at the latest after one round per node)
        for (int round = 0; round < Math.Max(expectedByNode.Count, actualByNode.Count); round++)
        {
            // The ids of a round are shared by the two sides so that equal colours get equal ids
            colourIds = new Dictionary<string, string>();
            expectedColours = Colour(expectedByNode, expectedColours);
            actualColours = Colour(actualByNode, actualColours);
            if (colourIds.Count == distinctColours)
                break;
            distinctColours = colourIds.Count;
        }

        // A colour that the two sides do not have the same number of times rules out any bijection without searching
        Dictionary<string, int> expectedColourCounts = expectedColours.Values.GroupBy(colour => colour).ToDictionary(group => group.Key, group => group.Count());
        Dictionary<string, int> actualColourCounts = actualColours.Values.GroupBy(colour => colour).ToDictionary(group => group.Key, group => group.Count());
        HashSet<string> unbalancedColours = new HashSet<string>(expectedColourCounts.Keys.Concat(actualColourCounts.Keys)
            .Where(colour => expectedColourCounts.GetValueOrDefault(colour) != actualColourCounts.GetValueOrDefault(colour)));
        if (unbalancedColours.Count > 0)
            return Describe("not matched in the expected graph", expectedBlank.Where(quad => BlankNodesOf(quad).Any(node => unbalancedColours.Contains(expectedColours[node]))).ToList(),
                            "not matched in the actual graph", actualBlank.Where(quad => BlankNodesOf(quad).Any(node => unbalancedColours.Contains(actualColours[node]))).ToList());

        // The candidates of a blank node are the nodes of the other side with its final colour
        Dictionary<string, List<string>> candidates = expectedByNode.ToDictionary(
            node => node.Key,
            node => actualColours.Where(candidate => candidate.Value == expectedColours[node.Key]).Select(candidate => candidate.Key).ToList());

        // The nodes with fewest candidates are bound first: the search then fails early on the tight spots
        List<string> searchOrder = expectedByNode.Keys.OrderBy(node => candidates[node].Count).ToList();
        Dictionary<string, string> mapping = new Dictionary<string, string>();
        Dictionary<string, string> deepestMapping = new Dictionary<string, string>();
        if (Bind(0))
            return null;

        // The deepest partial bijection shows where the two graphs part: its leftovers are reported
        HashSet<W3CQuad> explained = new HashSet<W3CQuad>(expectedBlank.Select(quad => Rename(quad, deepestMapping)));
        return Describe("not matched in the expected graph", expectedBlank.Where(quad => !actual.Contains(Rename(quad, deepestMapping))).ToList(),
                        "not matched in the actual graph", actualBlank.Where(quad => !explained.Contains(quad)).ToList());

        #region Utilities
        // Gives every node the id of its previous colour joined to the shape of its statements: the first round starts from the shape alone
        Dictionary<string, string> Colour(Dictionary<string, List<W3CQuad>> quadsByNode, Dictionary<string, string> previousColours)
        {
            Dictionary<string, string> colours = new Dictionary<string, string>();
            foreach (KeyValuePair<string, List<W3CQuad>> node in quadsByNode)
            {
                string colour = (previousColours == null ? string.Empty : previousColours[node.Key] + "|") + Signature(node.Key, node.Value, previousColours);

                // The colour text grows with every round: a short id keeps it from doing so in the next one
                if (!colourIds.TryGetValue(colour, out string colourId))
                {
                    colourId = colourIds.Count.ToString(CultureInfo.InvariantCulture);
                    colourIds[colour] = colourId;
                }
                colours[node.Key] = colourId;
            }
            return colours;
        }

        // Tries every candidate for the node at the given position and recurses: true when all the nodes are bound consistently
        bool Bind(int position)
        {
            // Nodes left to bind: the mapping is complete and every expected statement has been verified on the way
            if (position == searchOrder.Count)
                return true;

            string node = searchOrder[position];
            foreach (string candidate in candidates[node])
            {
                // A bijection never sends two expected nodes to the same actual node
                if (mapping.ContainsValue(candidate))
                    continue;
                mapping[node] = candidate;

                // Every statement of this node whose other blank nodes are already bound must exist in the actual graph
                bool consistent = expectedByNode[node].All(quad => BlankNodesOf(quad).Any(other => !mapping.ContainsKey(other)) || actual.Contains(Rename(quad, mapping)));
                if (consistent)
                {
                    if (mapping.Count > deepestMapping.Count)
                        deepestMapping = new Dictionary<string, string>(mapping);
                    if (Bind(position + 1))
                        return true;
                }

                // The candidate led to a dead end: the node is released for the next candidate
                mapping.Remove(node);
            }
            return false;
        }
        #endregion
    }

    #region Utilities
    /// <summary>
    /// Encodes a term so that blank nodes start with "_:" and no other term can.
    /// </summary>
    private static string Encode(RDFPatternMember term)
        => term switch
        {
            // A blank node is told apart by its bnode: scheme: its label is meaningless outside its own graph
            RDFResource { IsBlank: true } => "_:" + term,
            RDFResource => "<" + term + ">",
            RDFContext => "<" + term + ">",
            // Both sides are parsed by RDFSharp: the string form of a literal carries its language or datatype
            _ => "\"" + term
        };

    /// <summary>
    /// Lists the distinct blank nodes of a statement.
    /// </summary>
    private static IEnumerable<string> BlankNodesOf(W3CQuad quad)
        => new[] { quad.Subject, quad.Object, quad.Graph }.Where(W3CQuad.IsBlankNode).Distinct();

    /// <summary>
    /// Groups the statements by the blank nodes that they mention.
    /// </summary>
    private static Dictionary<string, List<W3CQuad>> IndexByBlankNode(List<W3CQuad> quads)
        => quads.SelectMany(quad => BlankNodesOf(quad).Select(node => (node, quad)))
                .GroupBy(pair => pair.node, pair => pair.quad)
                .ToDictionary(group => group.Key, group => group.ToList());

    /// <summary>
    /// Describes the shape of a blank node: its statements with the node itself as "#" and every other blank node as "_" followed by its colour when there is one.
    /// </summary>
    private static string Signature(string node, List<W3CQuad> quads, Dictionary<string, string> colours)
    {
        // The shape ignores how other blank nodes are named: two nodes that are images of each other always agree on it
        IEnumerable<string> shapes = quads.Select(quad => new W3CQuad(Shape(quad.Subject), quad.Predicate, Shape(quad.Object), Shape(quad.Graph)).ToString());
        return string.Join("\n", shapes.OrderBy(shape => shape, StringComparer.Ordinal));

        #region Utilities
        string Shape(string term) => !W3CQuad.IsBlankNode(term) ? term : term == node ? "#" : colours == null ? "_" : "_" + colours[term];
        #endregion
    }

    /// <summary>
    /// Replaces the blank nodes of a statement as the mapping says and leaves the unmapped ones with a marker that no actual statement has.
    /// </summary>
    private static W3CQuad Rename(W3CQuad quad, Dictionary<string, string> mapping)
    {
        return new W3CQuad(Map(quad.Subject), quad.Predicate, Map(quad.Object), Map(quad.Graph));

        #region Utilities
        string Map(string term) => !W3CQuad.IsBlankNode(term) ? term : mapping.TryGetValue(term, out string renamed) ? renamed : "_:unmapped";
        #endregion
    }

    /// <summary>
    /// Builds the failure message from the first statements of the two lists of leftovers.
    /// </summary>
    private static string Describe(string firstLabel, List<W3CQuad> firstQuads, string secondLabel, List<W3CQuad> secondQuads)
    {
        IEnumerable<string> lines = firstQuads.Take(5).Select(quad => $"{firstLabel} ({firstQuads.Count}): {quad}")
                                              .Concat(secondQuads.Take(5).Select(quad => $"{secondLabel} ({secondQuads.Count}): {quad}"));
        return string.Join(Environment.NewLine, lines);
    }
    #endregion
}
