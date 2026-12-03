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
using System.Linq;

namespace RDFSharp.Test.W3C;

/// <summary>
/// Decides if two SELECT result tables are the same solution sequence or multiset up to a bijective renaming of blank nodes.
/// </summary>
internal static class W3CResultComparer
{
    private const string BlankNodePrefix = "bnode:";
    private const string XsdStringSuffix = "^^http://www.w3.org/2001/XMLSchema#string";

    /// <summary>
    /// Gives the readable difference between the two tables or null when they hold the same solutions.
    /// </summary>
    internal static string FindDifference(DataTable expected, DataTable actual, bool ordered)
    {
        // The variables are a set: the order in which a result lists its columns carries no meaning
        List<string> expectedColumns = expected.Columns.Cast<DataColumn>().Select(column => column.ColumnName).OrderBy(name => name, StringComparer.Ordinal).ToList();
        List<string> actualColumns = actual.Columns.Cast<DataColumn>().Select(column => column.ColumnName).OrderBy(name => name, StringComparer.Ordinal).ToList();
        if (!expectedColumns.SequenceEqual(actualColumns, StringComparer.Ordinal))
            return $"variables {string.Join(" ", expectedColumns)} expected but {string.Join(" ", actualColumns)} found";

        // A different amount of solutions rules out any matching without searching
        if (expected.Rows.Count != actual.Rows.Count)
            return $"{expected.Rows.Count} rows expected but {actual.Rows.Count} found";

        // Rows become cell arrays in the order of the sorted columns: a null cell is an unbound variable
        List<string[]> expectedRows = expected.Rows.Cast<DataRow>().Select(row => ToCells(row, expectedColumns)).ToList();
        List<string[]> actualRows = actual.Rows.Cast<DataRow>().Select(row => ToCells(row, expectedColumns)).ToList();

        // The same expected label must always stand for the same actual label across the whole result
        Dictionary<string, string> mapping = new Dictionary<string, string>(StringComparer.Ordinal);
        Dictionary<string, string> reverseMapping = new Dictionary<string, string>(StringComparer.Ordinal);

        if (ordered)
        {
            // An ORDER BY fixes the position of every solution: row i must match row i
            for (int position = 0; position < expectedRows.Count; position++)
            {
                if (!TryUnify(expectedRows[position], actualRows[position], new List<string>()))
                    return $"row {position + 1} expected {Key(expectedRows[position])} but found {Key(actualRows[position])}";
            }
            return null;
        }

        // Rows without blank nodes must match one to one: no renaming can fix them
        List<string[]> expectedGround = expectedRows.Where(row => !HasBlankNode(row)).ToList();
        List<string[]> actualGround = actualRows.Where(row => !HasBlankNode(row)).ToList();
        Dictionary<string, int> expectedCounts = expectedGround.GroupBy(Key).ToDictionary(group => group.Key, group => group.Count());
        Dictionary<string, int> actualCounts = actualGround.GroupBy(Key).ToDictionary(group => group.Key, group => group.Count());
        List<string> missingGround = expectedCounts.SelectMany(count => Enumerable.Repeat(count.Key, Math.Max(0, count.Value - actualCounts.GetValueOrDefault(count.Key)))).ToList();
        List<string> unexpectedGround = actualCounts.SelectMany(count => Enumerable.Repeat(count.Key, Math.Max(0, count.Value - expectedCounts.GetValueOrDefault(count.Key)))).ToList();
        if (missingGround.Count > 0 || unexpectedGround.Count > 0)
            return Describe("missing", missingGround, "unexpected", unexpectedGround);

        // Only the rows with blank nodes are left: they are matched by searching a consistent bijection
        List<string[]> expectedBlank = expectedRows.Where(HasBlankNode).ToList();
        List<string[]> actualBlank = actualRows.Where(HasBlankNode).ToList();
        bool[] usedActualBlank = new bool[actualBlank.Count];
        if (expectedBlank.Count == actualBlank.Count && Match(0))
            return null;

        // No bijection exists: the rows with blank nodes of both sides are reported
        return Describe("not matched in the expected result", expectedBlank.Select(Key).ToList(), "not matched in the actual result", actualBlank.Select(Key).ToList());

        #region Utilities
        // Extends the bijection so that the expected row equals the actual row: false leaves the bijection as it was
        bool TryUnify(string[] expectedRow, string[] actualRow, List<string> boundLabels)
        {
            for (int index = 0; index < expectedRow.Length; index++)
            {
                string expectedCell = expectedRow[index];
                string actualCell = actualRow[index];

                // An unbound variable only equals an unbound variable
                if (expectedCell == null || actualCell == null)
                {
                    if (expectedCell == actualCell)
                        continue;
                }
                // A blank node only equals a blank node that the bijection allows
                else if (IsBlankNode(expectedCell) && IsBlankNode(actualCell))
                {
                    if (mapping.TryGetValue(expectedCell, out string mappedLabel) ? mappedLabel == actualCell : !reverseMapping.ContainsKey(actualCell))
                    {
                        // A new pair is recorded so that every later occurrence of the label has to agree with it
                        if (!mapping.ContainsKey(expectedCell))
                        {
                            mapping[expectedCell] = actualCell;
                            reverseMapping[actualCell] = expectedCell;
                            boundLabels.Add(expectedCell);
                        }
                        continue;
                    }
                }
                // Any other term is a plain match on its text
                else if (string.Equals(expectedCell, actualCell, StringComparison.Ordinal))
                {
                    continue;
                }

                // The row does not fit: the labels that it bound are released for the next candidate
                foreach (string boundLabel in boundLabels)
                {
                    reverseMapping.Remove(mapping[boundLabel]);
                    mapping.Remove(boundLabel);
                }
                boundLabels.Clear();
                return false;
            }
            return true;
        }

        // Pairs the expected row at the given position with an unused actual row and recurses: true when every row is paired
        bool Match(int position)
        {
            // All the expected rows are paired: the bijection is complete
            if (position == expectedBlank.Count)
                return true;

            for (int candidate = 0; candidate < actualBlank.Count; candidate++)
            {
                // A solution of the multiset is consumed by one expected row only
                if (usedActualBlank[candidate])
                    continue;

                List<string> boundLabels = new List<string>();
                if (!TryUnify(expectedBlank[position], actualBlank[candidate], boundLabels))
                    continue;
                usedActualBlank[candidate] = true;
                if (Match(position + 1))
                    return true;

                // The pairing led to a dead end: the row and the labels that it bound are released
                usedActualBlank[candidate] = false;
                foreach (string boundLabel in boundLabels)
                {
                    reverseMapping.Remove(mapping[boundLabel]);
                    mapping.Remove(boundLabel);
                }
            }
            return false;
        }

        // Renders the row as its bound variables sorted by name: the identity of a row for counting and for the messages
        string Key(string[] cells)
            => string.Join(" ", expectedColumns.Select((column, index) => (column, cell: cells[index])).Where(pair => pair.cell != null).Select(pair => $"{pair.column}={pair.cell}"));
        #endregion
    }

    #region Utilities
    /// <summary>
    /// Tells if the encoded term is a blank node.
    /// </summary>
    private static bool IsBlankNode(string cell)
        => cell.StartsWith(BlankNodePrefix, StringComparison.OrdinalIgnoreCase) || cell.StartsWith("_:", StringComparison.Ordinal);

    /// <summary>
    /// Tells if some cell of the row is a blank node.
    /// </summary>
    private static bool HasBlankNode(string[] cells)
        => cells.Any(cell => cell != null && IsBlankNode(cell));

    /// <summary>
    /// Reads the cells of a row in the order of the given columns: unbound variables are null, xsd:string literals lose their datatype and language tags go to lower case.
    /// </summary>
    private static string[] ToCells(DataRow row, List<string> columns)
        => columns.Select(column =>
        {
            // A result table marks an unbound variable with DBNull or an empty text: DBNull gives the empty text when converted
            string cell = row[column]?.ToString();
            if (string.IsNullOrEmpty(cell))
                return null;

            // RDF 1.1 makes a simple literal and an xsd:string literal the same term
            if (cell.EndsWith(XsdStringSuffix, StringComparison.Ordinal))
                return cell.Substring(0, cell.Length - XsdStringSuffix.Length);

            // RDF 1.1 compares language tags without case: RDFSharp writes them in upper case while result documents keep them as written
            int tagStart = cell.LastIndexOf('@');
            return tagStart >= 0 && !cell.Contains("^^", StringComparison.Ordinal) ? cell.Substring(0, tagStart) + cell.Substring(tagStart).ToLowerInvariant() : cell;
        }).ToArray();

    /// <summary>
    /// Builds the failure message from the first rows of the two lists of leftovers.
    /// </summary>
    private static string Describe(string firstLabel, List<string> firstRows, string secondLabel, List<string> secondRows)
    {
        IEnumerable<string> lines = firstRows.Take(5).Select(row => $"{firstLabel} ({firstRows.Count}): {row}")
                                             .Concat(secondRows.Take(5).Select(row => $"{secondLabel} ({secondRows.Count}): {row}"));
        return string.Join(Environment.NewLine, lines);
    }
    #endregion
}
