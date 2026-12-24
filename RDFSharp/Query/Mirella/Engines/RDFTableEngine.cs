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
using System.Text;
using RDFSharp.Model;
using RDFSharp.Store;

namespace RDFSharp.Query
{
    /// <summary>
    /// RDFTableEngine is the engine for the relational algebra over Mirella's RDFTable
    /// </summary>
    internal static class RDFTableEngine
    {
        #region Methods
        /// <summary>
        /// Adds a new column to the given table, avoiding duplicates
        /// </summary>
        internal static void AddColumn(DataTable table, string columnName)
        {
            string colName = columnName.Trim().ToUpperInvariant();
            if (!table.Columns.Contains(colName))
                table.Columns.Add(colName, typeof(string));
        }

        /// <summary>
        /// Adds a new row to the given table
        /// </summary>
        internal static void AddRow(DataTable table, Dictionary<string, string> bindings)
        {
            bool rowAdded = false;

            DataRow resultRow = table.NewRow();
            foreach (KeyValuePair<string, string> binding in bindings)
            {
                if (table.Columns.Contains(binding.Key))
                {
                    resultRow[binding.Key] = binding.Value;
                    rowAdded = true;
                }
            }

            //A row without bindings is a valid solution in which no variable is bound (the only solution of a variable-less query)
            if (rowAdded || bindings.Count == 0)
                table.Rows.Add(resultRow);
        }

        /// <summary>
        /// Builds the table results of the pattern with values from the given graph
        /// </summary>
        internal static void PopulateTable(RDFPattern pattern, List<RDFTriple> triples, RDFTable resultTable)
        {
            //Resolve the target ordinal of each variable position once (-1 for non-variable positions, whose
            //ToString() is not a column name). Positions binding the same variable resolve to the same ordinal,
            //so the inequality checks apply "first key wins" dedup (in S,P,O order).
            int colS = resultTable.OrdinalOf(pattern.Subject.ToString());
            int colP = resultTable.OrdinalOf(pattern.Predicate.ToString());
            int colO = resultTable.OrdinalOf(pattern.Object.ToString());
            bool writeS = colS >= 0;
            bool writeP = colP >= 0 && colP != colS;
            bool writeO = colO >= 0 && colO != colS && colO != colP;
            int width = resultTable.ColumnsCount;

            //Iterate result graph's triples
            foreach (RDFTriple triple in triples)
            {
                string[] cells = new string[width];
                if (writeS)
                    cells[colS] = triple.Subject.ToString();
                if (writeP)
                    cells[colP] = triple.Predicate.ToString();
                if (writeO)
                    cells[colO] = triple.Object.ToString();
                resultTable.AddRow(cells);
            }

            //Every row binds all pattern variables (the table's columns ARE the pattern variables), so the result
            //carries no UNBOUND cell: raise the safe hint enabling the pure-inner fast-path in CombineTables.
            resultTable.IsFullyBound = true;
        }

        /// <summary>
        /// Builds the table results of the pattern with values from the given store
        /// </summary>
        internal static void PopulateTable(RDFPattern pattern, List<RDFQuadruple> quadruples, RDFTable resultTable)
        {
            //Resolve the target ordinal of each variable position once (-1 for non-variable positions).
            //Positions binding the same variable resolve to the same ordinal, so the inequality checks
            //apply "first key wins" dedup (in C,S,P,O order).
            string patternContext = pattern.Context?.ToString();
            int colC = patternContext != null ? resultTable.OrdinalOf(patternContext) : -1;
            int colS = resultTable.OrdinalOf(pattern.Subject.ToString());
            int colP = resultTable.OrdinalOf(pattern.Predicate.ToString());
            int colO = resultTable.OrdinalOf(pattern.Object.ToString());
            bool writeC = colC >= 0;
            bool writeS = colS >= 0 && colS != colC;
            bool writeP = colP >= 0 && colP != colC && colP != colS;
            bool writeO = colO >= 0 && colO != colC && colO != colS && colO != colP;
            int width = resultTable.ColumnsCount;

            //Iterate result store's quadruples
            foreach (RDFQuadruple quadruple in quadruples)
            {
                string[] cells = new string[width];
                if (writeC)
                    cells[colC] = quadruple.Context.ToString();
                if (writeS)
                    cells[colS] = quadruple.Subject.ToString();
                if (writeP)
                    cells[colP] = quadruple.Predicate.ToString();
                if (writeO)
                    cells[colO] = quadruple.Object.ToString();
                resultTable.AddRow(cells);
            }

            //Every row binds all pattern variables (the table's columns ARE the pattern variables), so the result
            //carries no UNBOUND cell: raise the safe hint enabling the pure-inner fast-path in CombineTables.
            resultTable.IsFullyBound = true;
        }

        /// <summary>
        /// Builds a collision-free Ordinal key over the row's common columns, or null if any of them is UNBOUND
        /// (an UNBOUND column can never take part in an equality match)
        /// </summary>
        private static string BuildJoinKey(RDFTableRow row, int[] commonOrdinals)
        {
            StringBuilder keyBuilder = new StringBuilder();
            foreach (int ordinal in commonOrdinals)
            {
                string cell = row[ordinal];
                if (cell == null)
                    return null;
                keyBuilder.Append(cell.Length)
                          .Append(':')
                          .Append(cell);
            }
            return keyBuilder.ToString();
        }

        /// <summary>
        /// Tells whether two rows are join-compatible on their common columns: for each of them either side
        /// is UNBOUND, or both are bound to the same value (Ordinal).
        /// </summary>
        private static bool AreJoinCompatible(RDFTableRow leftRow, int[] leftCommonOrdinals, RDFTableRow rightRow, int[] rightCommonOrdinals)
        {
            for (int i = 0; i < leftCommonOrdinals.Length; i++)
            {
                string leftCell = leftRow[leftCommonOrdinals[i]];
                string rightCell = rightRow[rightCommonOrdinals[i]];
                if (leftCell != null && rightCell != null && !string.Equals(leftCell, rightCell, StringComparison.Ordinal))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Resolves the names of the columns shared by both tables (already normalized, Ordinal comparison)
        /// </summary>
        private static List<string> CommonColumnNames(RDFTable leftTable, RDFTable rightTable)
        {
            return (from leftColumn
                    in leftTable.Columns
                    where rightTable.HasColumn(leftColumn.Name)
                    select leftColumn.Name).ToList();
        }

        /// <summary>
        /// Joins two tables WITHOUT support for OPTIONAL/UNION (strict inner-join, or product when no common column)
        /// </summary>
        internal static RDFTable InnerJoinTables(RDFTable leftTable, RDFTable rightTable)
        {
            RDFTable joinTable = new RDFTable();
            //An inner-join only copies existing cells (common columns taken from left, never synthesized), so the
            //result has no UNBOUND cell exactly when both inputs are fully bound. Computed once here and stamped on
            //every return, so a fully-bound BGP combine keeps the hint and the fast-path propagates upward.
            bool resultIsFullyBound = leftTable.IsFullyBound && rightTable.IsFullyBound;
            List<string> commonNames = CommonColumnNames(leftTable, rightTable);

            //PRODUCT-JOIN (no common columns): full cartesian product, left-major
            if (commonNames.Count == 0)
            {
                foreach (RDFTableColumn leftColumn in leftTable.Columns)
                    joinTable.AddColumn(leftColumn.Name);
                foreach (RDFTableColumn rightColumn in rightTable.Columns)
                    joinTable.AddColumn(rightColumn.Name);

                int leftWidth = leftTable.ColumnsCount;
                int rightWidth = rightTable.ColumnsCount;
                foreach (RDFTableRow leftRow in leftTable.Rows)
                    foreach (RDFTableRow rightRow in rightTable.Rows)
                    {
                        string[] cells = new string[leftWidth + rightWidth];
                        for (int i = 0; i < leftWidth; i++)
                            cells[i] = leftRow[i];
                        for (int i = 0; i < rightWidth; i++)
                            cells[leftWidth + i] = rightRow[i];
                        joinTable.AddRow(cells);
                    }
                joinTable.IsFullyBound = resultIsFullyBound;
                return joinTable;
            }

            //INNER-JOIN: result columns = left columns + right non-common columns (common columns kept from left)
            foreach (RDFTableColumn leftColumn in leftTable.Columns)
                joinTable.AddColumn(leftColumn.Name);
            List<int> rightNonCommonOrdinals = new List<int>();
            foreach (RDFTableColumn rightColumn in rightTable.Columns)
                if (!leftTable.HasColumn(rightColumn.Name))
                {
                    joinTable.AddColumn(rightColumn.Name);
                    rightNonCommonOrdinals.Add(rightColumn.Ordinal);
                }

            int leftColumnsWidth = leftTable.ColumnsCount;
            int joinColumnsWidth = joinTable.ColumnsCount;
            int[] leftCommonOrdinals = commonNames.Select(leftTable.OrdinalOf).ToArray();
            int[] rightCommonOrdinals = commonNames.Select(rightTable.OrdinalOf).ToArray();

            //Hash the right table by its common-column key (rows with any UNBOUND common cell can never match)
            RDFTableRowCollection rightRows = rightTable.Rows;
            Dictionary<string, List<int>> rightIndex = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            for (int ri = 0; ri < rightRows.Count; ri++)
            {
                string key = BuildJoinKey(rightRows[ri], rightCommonOrdinals);
                if (key != null)
                {
                    if (!rightIndex.TryGetValue(key, out List<int> bucket))
                        rightIndex[key] = bucket = new List<int>();
                    bucket.Add(ri);
                }
            }

            //Probe with the left table, preserving left-major then right order
            foreach (RDFTableRow leftRow in leftTable.Rows)
            {
                string key = BuildJoinKey(leftRow, leftCommonOrdinals);
                if (key == null || !rightIndex.TryGetValue(key, out List<int> matches))
                    continue;
                foreach (int ri in matches)
                {
                    RDFTableRow rightRow = rightRows[ri];
                    string[] cells = new string[joinColumnsWidth];
                    for (int i = 0; i < leftColumnsWidth; i++)
                        cells[i] = leftRow[i];
                    for (int k = 0; k < rightNonCommonOrdinals.Count; k++)
                        cells[leftColumnsWidth + k] = rightRow[rightNonCommonOrdinals[k]];
                    joinTable.AddRow(cells);
                }
            }
            joinTable.IsFullyBound = resultIsFullyBound;
            return joinTable;
        }

        /// <summary>
        /// Partitions the right table's rows for a compatible-mappings join (OPTIONAL/UNION/MINUS): rows whose
        /// common cells are ALL bound are hash-indexed by their join key (so a fully-bound left row finds its
        /// exact matches in O(1)); rows carrying at least one UNBOUND common cell are kept apart as "wildcard"
        /// rows, because an UNBOUND cell is compatible with any value and so would escape a plain hash lookup.
        /// </summary>
        private static void PartitionRightRowsForCompatibleJoin(
            RDFTableRowCollection rightRows,
            int[] rightCommonOrdinals,
            out Dictionary<string, List<int>> boundRightRowsByKey,
            out List<int> wildcardRightRows)
        {
            boundRightRowsByKey = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            wildcardRightRows = new List<int>();

            for (int rightRowIndex = 0; rightRowIndex < rightRows.Count; rightRowIndex++)
            {
                //A null key means at least one common cell is UNBOUND => the row joins as a wildcard
                string joinKey = BuildJoinKey(rightRows[rightRowIndex], rightCommonOrdinals);
                if (joinKey == null)
                {
                    wildcardRightRows.Add(rightRowIndex);
                }
                else
                {
                    if (!boundRightRowsByKey.TryGetValue(joinKey, out List<int> sameKeyRows))
                        boundRightRowsByKey[joinKey] = sameKeyRows = new List<int>();
                    sameKeyRows.Add(rightRowIndex);
                }
            }
        }

        /// <summary>
        /// Returns, in ascending original order, the indexes of the right rows join-compatible with the given
        /// left row, using the partitioned index. A fully-bound left row resolves its exact matches via the
        /// hash and only scans the (typically empty) wildcard rows; a left row with an UNBOUND common cell is
        /// itself a wildcard, so it falls back to scanning every right row. The ascending order reproduces the
        /// left-major/right-minor emission order of the former nested-loop join.
        /// </summary>
        private static List<int> FindCompatibleRightRows(
            RDFTableRow leftRow,
            int[] leftCommonOrdinals,
            RDFTableRowCollection rightRows,
            int[] rightCommonOrdinals,
            Dictionary<string, List<int>> boundRightRowsByKey,
            List<int> wildcardRightRows)
        {
            string leftKey = BuildJoinKey(leftRow, leftCommonOrdinals);

            //Left row is itself a wildcard (some common cell UNBOUND): it can match broadly => scan all right
            if (leftKey == null)
            {
                List<int> scannedMatches = new List<int>();
                for (int rightRowIndex = 0; rightRowIndex < rightRows.Count; rightRowIndex++)
                {
                    if (AreJoinCompatible(leftRow, leftCommonOrdinals, rightRows[rightRowIndex], rightCommonOrdinals))
                        scannedMatches.Add(rightRowIndex);
                }
                return scannedMatches;
            }

            //Left row is fully bound: the exact-key right rows are guaranteed compatible (all common cells equal)
            boundRightRowsByKey.TryGetValue(leftKey, out List<int> exactMatches);

            //Fast path: no wildcard right rows => the exact bucket is already the (ascending) answer
            if (wildcardRightRows.Count == 0)
                return exactMatches ?? new List<int>();

            //Otherwise merge the exact matches with the compatible wildcard rows, restoring ascending order
            List<int> matches = exactMatches != null ? new List<int>(exactMatches) : new List<int>();
            foreach (int wildcardRowIndex in wildcardRightRows)
            {
                if (AreJoinCompatible(leftRow, leftCommonOrdinals, rightRows[wildcardRowIndex], rightCommonOrdinals))
                    matches.Add(wildcardRowIndex);
            }
            matches.Sort();
            return matches;
        }

        /// <summary>
        /// Tells whether the given left row has a right row that MINUS subtracts from it, using the partitioned index.
        /// </summary>
        private static bool HasCompatibleRightRow(
            RDFTableRow leftRow,
            int[] leftCommonOrdinals,
            RDFTableRowCollection rightRows,
            int[] rightCommonOrdinals,
            Dictionary<string, List<int>> boundRightRowsByKey,
            List<int> wildcardRightRows)
        {
            string leftKey = BuildJoinKey(leftRow, leftCommonOrdinals);

            //Fully-bound left: an exact-key right row binds every common variable to the same value, so it subtracts
            if (leftKey != null && boundRightRowsByKey.ContainsKey(leftKey))
                return true;

            //A wildcard left row may meet any right row, a fully-bound one only the wildcard right rows
            IEnumerable<int> candidateRightRows = leftKey == null ? Enumerable.Range(0, rightRows.Count) : wildcardRightRows;
            foreach (int rightRowIndex in candidateRightRows)
            {
                RDFTableRow rightRow = rightRows[rightRowIndex];
                bool isCompatible = true;
                bool sharesBoundVariable = false;
                for (int i = 0; i < leftCommonOrdinals.Length && isCompatible; i++)
                {
                    string leftCell = leftRow[leftCommonOrdinals[i]];
                    string rightCell = rightRow[rightCommonOrdinals[i]];
                    //A variable bound on both sides must agree, else the solutions are incompatible
                    if (leftCell != null && rightCell != null)
                    {
                        isCompatible = string.Equals(leftCell, rightCell, StringComparison.Ordinal);
                        sharesBoundVariable = true;
                    }
                }

                //SPARQL 1.1 §8.3: a compatible right solution subtracts only when it binds a variable the left binds too,
                //so a right side whose OPTIONAL parts left the shared variables unbound removes nothing
                if (isCompatible && sharesBoundVariable)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Joins two tables WITH support for OPTIONAL/UNION (compatible-mappings outer-join with coalescing)
        /// </summary>
        internal static RDFTable OuterJoinTables(RDFTable leftTable, RDFTable rightTable)
        {
            RDFTable joinTable = new RDFTable();
            bool rightIsOptional = rightTable.IsOptional;
            List<string> commonNames = CommonColumnNames(leftTable, rightTable);

            //Result columns = left columns + right non-common columns
            foreach (RDFTableColumn leftColumn in leftTable.Columns)
                joinTable.AddColumn(leftColumn.Name);
            List<int> rightNonCommonOrdinals = new List<int>();
            foreach (RDFTableColumn rightColumn in rightTable.Columns)
                if (!leftTable.HasColumn(rightColumn.Name))
                {
                    joinTable.AddColumn(rightColumn.Name);
                    rightNonCommonOrdinals.Add(rightColumn.Ordinal);
                }

            int leftColumnsWidth = leftTable.ColumnsCount;
            int joinColumnsWidth = joinTable.ColumnsCount;
            int[] leftCommonOrdinals = commonNames.Select(leftTable.OrdinalOf).ToArray();
            int[] rightCommonOrdinals = commonNames.Select(rightTable.OrdinalOf).ToArray();

            //Hash the right rows once (bound rows by key + wildcard rows apart) to avoid the O(n*m) nested scan
            RDFTableRowCollection rightRows = rightTable.Rows;
            PartitionRightRowsForCompatibleJoin(
                rightRows,
                rightCommonOrdinals,
                out Dictionary<string, List<int>> boundRightRowsByKey,
                out List<int> wildcardRightRows);

            foreach (RDFTableRow leftRow in leftTable.Rows)
            {
                List<int> compatibleRightRows = FindCompatibleRightRows(
                    leftRow, leftCommonOrdinals, rightRows, rightCommonOrdinals, boundRightRowsByKey, wildcardRightRows);

                foreach (int rightRowIndex in compatibleRightRows)
                {
                    RDFTableRow rightRow = rightRows[rightRowIndex];
                    string[] cells = new string[joinColumnsWidth];
                    //Left part (includes common columns, taken from left)
                    for (int i = 0; i < leftColumnsWidth; i++)
                        cells[i] = leftRow[i];
                    //Coalesce common columns: when left is UNBOUND but right is bound, take right
                    for (int c = 0; c < leftCommonOrdinals.Length; c++)
                    {
                        int leftOrdinal = leftCommonOrdinals[c];
                        if (cells[leftOrdinal] == null)
                            cells[leftOrdinal] = rightRow[rightCommonOrdinals[c]];
                    }
                    //Right non-common columns
                    for (int k = 0; k < rightNonCommonOrdinals.Count; k++)
                        cells[leftColumnsWidth + k] = rightRow[rightNonCommonOrdinals[k]];
                    joinTable.AddRow(cells);
                }

                //No related rows but right table is OPTIONAL => keep left row, right non-common stay UNBOUND
                if (compatibleRightRows.Count == 0 && rightIsOptional)
                {
                    string[] cells = new string[joinColumnsWidth];
                    for (int i = 0; i < leftColumnsWidth; i++)
                        cells[i] = leftRow[i];
                    joinTable.AddRow(cells);
                }
            }
            return joinTable;
        }

        /// <summary>
        /// Computes the difference between left table and right table (MINUS): keeps each left row that no right row
        /// is compatible with while binding a common variable the left row binds too.
        /// </summary>
        internal static RDFTable DiffJoinTables(RDFTable leftTable, RDFTable rightTable)
        {
            RDFTable diffTable = new RDFTable();
            foreach (RDFTableColumn leftColumn in leftTable.Columns)
                diffTable.AddColumn(leftColumn.Name);

            List<string> commonNames = CommonColumnNames(leftTable, rightTable);
            int width = leftTable.ColumnsCount;

            //No common columns => keep all left rows
            if (commonNames.Count == 0)
            {
                foreach (RDFTableRow leftRow in leftTable.Rows)
                {
                    string[] cells = new string[width];
                    for (int i = 0; i < width; i++)
                        cells[i] = leftRow[i];
                    diffTable.AddRow(cells);
                }
                return diffTable;
            }

            int[] leftCommonOrdinals = commonNames.Select(leftTable.OrdinalOf).ToArray();
            int[] rightCommonOrdinals = commonNames.Select(rightTable.OrdinalOf).ToArray();

            //Hash the right rows once to answer "has a compatible right row?" without the O(n*m) nested scan
            RDFTableRowCollection rightRows = rightTable.Rows;
            PartitionRightRowsForCompatibleJoin(
                rightRows,
                rightCommonOrdinals,
                out Dictionary<string, List<int>> boundRightRowsByKey,
                out List<int> wildcardRightRows);

            foreach (RDFTableRow leftRow in leftTable.Rows)
                //Keep the left row only when no right row subtracts it
                if (!HasCompatibleRightRow(leftRow, leftCommonOrdinals, rightRows, rightCommonOrdinals, boundRightRowsByKey, wildcardRightRows))
                {
                    string[] cells = new string[width];
                    for (int i = 0; i < width; i++)
                        cells[i] = leftRow[i];
                    diffTable.AddRow(cells);
                }
            return diffTable;
        }

        /// <summary>
        /// Merges the source table into the target table (UNION, MissingSchemaAction.Add): columns of source
        /// missing in target are added (existing target rows get UNBOUND there), then source rows are appended.
        /// </summary>
        internal static void MergeTable(RDFTable targetTable, RDFTable sourceTable)
        {
            foreach (RDFTableColumn sourceColumn in sourceTable.Columns)
                targetTable.AddColumn(sourceColumn.Name);

            int targetWidth = targetTable.ColumnsCount;
            int[] sourceToTarget = new int[sourceTable.ColumnsCount];
            for (int i = 0; i < sourceTable.ColumnsCount; i++)
                sourceToTarget[i] = targetTable.OrdinalOf(sourceTable.Columns[i].Name);

            foreach (RDFTableRow sourceRow in sourceTable.Rows)
            {
                string[] cells = new string[targetWidth];
                for (int i = 0; i < sourceToTarget.Length; i++)
                    cells[sourceToTarget[i]] = sourceRow[i];
                targetTable.AddRow(cells);
            }
        }

        /// <summary>
        /// Combines the given tables by joining them. Each step uses the cheaper strict inner-join when the join
        /// is provably pure-inner (the right table is non-optional and BOTH operands are fully bound, so there is
        /// no UNBOUND cell in the common columns); otherwise it falls back to the safe outer-join, which honors
        /// OPTIONAL and the compatible-mappings semantics (UNBOUND in a common column joins as a wildcard). The
        /// two produce identical results (same rows, same order) under that guard, so this is a pure fast-path.
        /// An empty list yields the empty solution: one row binding no variable, the identity of every join.
        /// </summary>
        internal static RDFTable CombineTables(List<RDFTable> dataTables)
        {
            switch (dataTables.Count)
            {
                case 0:
                    //The join of nothing is the empty solution of SPARQL (an empty group has exactly one solution). It is built
                    //fresh because callers extend it in place (BIND) and it has no UNBOUND cell, so it stays eligible for the inner-join fast-path.
                    RDFTable emptySolutionTable = new RDFTable { IsFullyBound = true };
                    emptySolutionTable.AddRow(Array.Empty<string>());
                    return emptySolutionTable;
                case 1: return dataTables[0];
            }

            RDFTable finalTable = dataTables[0];
            for (int i = 1; i < dataTables.Count; i++)
            {
                RDFTable rightTable = dataTables[i];
                finalTable = !rightTable.IsOptional && finalTable.IsFullyBound && rightTable.IsFullyBound
                    ? InnerJoinTables(finalTable, rightTable)
                    : OuterJoinTables(finalTable, rightTable);
            }
            return finalTable;
        }

        /// <summary>
        /// Compares two cells for sorting by SPARQL 1.1 order: UNBOUND first, then blank nodes, IRIs and literals, with terms of the same kind ordered by value.
        /// </summary>
        private static int CompareCells(string leftCell, RDFPatternMember leftTerm, string rightCell, RDFPatternMember rightTerm)
        {
            //UNBOUND is the smallest value of all
            if (leftCell == null)
                //Two UNBOUND cells tie, letting the stable sort keep their original order
                return rightCell == null ? 0 : -1;
            //A bound left cell follows an UNBOUND right cell
            if (rightCell == null)
                return 1;

            //SPARQL 1.1 orders terms by kind first: blank node (0), IRI (1) then literal (2)
            int leftKindRank = leftTerm is RDFResource leftResource ? (leftResource.IsBlank ? 0 : 1) : 2;
            int rightKindRank = rightTerm is RDFResource rightResource ? (rightResource.IsBlank ? 0 : 1) : 2;
            //Terms of different kinds never reach the value comparison
            if (leftKindRank != rightKindRank)
                return leftKindRank < rightKindRank ? -1 : 1;

            //Terms of the same kind are ordered by value (numerically for numbers and chronologically for dates)
            int valueComparison = RDFQueryUtilities.CompareRDFPatternMembers(leftTerm, rightTerm);
            //A type error means the two values are incomparable and must be ordered by the fallback below
            if (valueComparison != RDFQueryUtilities.ComparisonTypeError)
                return Math.Sign(valueComparison);

            //SPARQL leaves the relative order of incomparable terms undefined but the sort needs a fixed one
            return Math.Sign(string.CompareOrdinal(leftCell, rightCell));
        }

        /// <summary>
        /// Returns a new table with the rows ordered by the given keys (column name + descending flag) following the SPARQL 1.1 order of terms.
        /// The sort is STABLE (rows equal on all keys keep their original order), UNBOUND sorts first when
        /// ascending and last when descending, and keys whose column is absent are ignored.
        /// </summary>
        internal static RDFTable SortTable(RDFTable table, IList<(string column, bool descending)> sortKeys)
        {
            //Resolve sort-key ordinals once, dropping keys whose column is not in the table
            List<(int ordinal, bool descending)> keys = (
                from sortKey
                in sortKeys
                let ordinal = table.OrdinalOf(sortKey.column)
                where ordinal >= 0
                select (ordinal, sortKey.@descending)).ToList();

            RDFTable sortedTable = new RDFTable();
            foreach (RDFTableColumn column in table.Columns)
                sortedTable.AddColumn(column.Name, isSynthetic: column.IsSynthetic);

            //Snapshot rows as cell arrays so they can be reordered
            int width = table.ColumnsCount;
            int rowCount = table.RowsCount;
            RDFTableRowCollection sourceRows = table.Rows;
            string[][] rows = new string[rowCount][];
            for (int i = 0; i < rowCount; i++)
            {
                string[] cells = new string[width];
                RDFTableRow sourceRow = sourceRows[i];
                for (int c = 0; c < width; c++)
                    cells[c] = sourceRow[c];
                rows[i] = cells;
            }

            if (keys.Count > 0)
            {
                //Each sort-key column is parsed once up front, so that the comparisons never parse during the sort
                Dictionary<int, RDFPatternMember[]> termsByOrdinal = new Dictionary<int, RDFPatternMember[]>();
                foreach ((int ordinal, bool descending) key in keys)
                {
                    //Two keys on the same column share the terms already parsed for it
                    if (!termsByOrdinal.ContainsKey(key.ordinal))
                        //An UNBOUND cell has no term to parse
                        termsByOrdinal[key.ordinal] = rows.Select(row => row[key.ordinal] == null ? null : RDFQueryUtilities.ParseRDFPatternMember(row[key.ordinal])).ToArray();
                }

                //Sort an index array; the original index is the final tie-break, making the sort stable
                int[] order = Enumerable.Range(0, rowCount).ToArray();
                Array.Sort(order, (x, y) =>
                {
                    foreach ((int ordinal, bool descending) key in keys)
                    {
                        //The terms of this key column are the ones parsed before the sort started
                        RDFPatternMember[] keyTerms = termsByOrdinal[key.ordinal];
                        //The comparison needs both the cell (for the fallback order) and its parsed term (for the value order)
                        int comparison = CompareCells(rows[x][key.ordinal], keyTerms[x], rows[y][key.ordinal], keyTerms[y]);
                        if (comparison != 0)
                            return key.descending ? -comparison : comparison;
                    }
                    return x.CompareTo(y);
                });

                string[][] reordered = new string[rowCount][];
                for (int i = 0; i < rowCount; i++)
                    reordered[i] = rows[order[i]];
                rows = reordered;
            }

            foreach (string[] cells in rows)
                sortedTable.AddRow(cells);

            //Sorting only reorders rows (same columns, same cells), so it preserves the fully-bound hint
            sortedTable.IsFullyBound = table.IsFullyBound;
            return sortedTable;
        }

        /// <summary>
        /// Returns a new table with duplicate rows removed (preserving first-occurrence order). Two rows are
        /// equal when every cell matches with Ordinal comparison and UNBOUND equals UNBOUND.
        /// </summary>
        internal static RDFTable DistinctTable(RDFTable table)
        {
            RDFTable distinctTable = new RDFTable();
            foreach (RDFTableColumn column in table.Columns)
                distinctTable.AddColumn(column.Name);

            int width = table.ColumnsCount;
            HashSet<string> seenKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (RDFTableRow row in table.Rows)
            {
                string[] cells = new string[width];
                StringBuilder keyBuilder = new StringBuilder();
                for (int c = 0; c < width; c++)
                {
                    string cell = row[c];
                    cells[c] = cell;
                    //UNBOUND gets a marker distinct from any bound value; bound values are length-prefixed
                    if (cell == null)
                        keyBuilder.Append(" ;");
                    else
                        keyBuilder.Append(cell.Length).Append(':').Append(cell).Append(';');
                }

                if (seenKeys.Add(keyBuilder.ToString()))
                    distinctTable.AddRow(cells);
            }

            //Dedup only drops duplicate rows (same columns, same cells), so it preserves the fully-bound hint
            distinctTable.IsFullyBound = table.IsFullyBound;
            return distinctTable;
        }

        /// <summary>
        /// Applies the projection operator: rebuilds the table keeping only the query's projection variables in
        /// their target ordinal order (values taken from the matching source column when present, otherwise UNBOUND)
        /// </summary>
        internal static RDFTable ProjectColumns(RDFSelectQuery query, RDFTable table)
        {
            if (query.ProjectionVars.Count > 0)
            {
                List<KeyValuePair<RDFVariable, (int, RDFExpression)>> orderedProjections = query.ProjectionVars
                    .OrderBy(pv => pv.Value.Item1)
                    .ToList();

                RDFTable projectedTable = new RDFTable();
                int projCount = orderedProjections.Count;
                int[] sourceOrdinals = new int[projCount];
                for (int i = 0; i < projCount; i++)
                {
                    string projVarString = orderedProjections[i].Key.ToString();
                    projectedTable.AddColumn(projVarString);
                    sourceOrdinals[i] = table.OrdinalOf(projVarString);
                }

                foreach (RDFTableRow sourceRow in table.Rows)
                {
                    string[] cells = new string[projCount];
                    for (int i = 0; i < projCount; i++)
                        cells[i] = sourceOrdinals[i] >= 0 ? sourceRow[sourceOrdinals[i]] : null;
                    projectedTable.AddRow(cells);
                }

                //The projection only copies existing cells: the result stays fully bound iff the source was AND
                //every projected variable resolved to a real source column (an unresolved one would be all-UNBOUND).
                projectedTable.IsFullyBound = table.IsFullyBound && Array.TrueForAll(sourceOrdinals, ordinal => ordinal >= 0);
                table = projectedTable;
            }
            return table;
        }

        /// <summary>
        /// Fills the given table with new columns from the given query's projection expressions
        /// </summary>
        internal static void ProjectExpressions(RDFSelectQuery query, RDFTable table)
        {
            //All the expressions of the SELECT start from the same seed: in (BNODE(?x) AS ?a) (BNODE(?x) AS ?b) each solution must have ?a equal to ?b.
            //It is random because the nodes may enter a store that already holds those of an earlier query, which must stay distinct
            long blankNodeSeed = RDFModelUtilities.CreateBlankNodeSeed();

            //The expressions are evaluated in the order of the SELECT, since each one can read the variables assigned before it
            foreach (KeyValuePair<RDFVariable, (int, RDFExpression)> projectionExpression in query.ProjectionVars.Where(pv => pv.Value.Item2 != null)
                                                                                                                 .OrderBy(pv => pv.Value.Item1))
                EvaluateExpression(projectionExpression.Value.Item2, projectionExpression.Key, table, blankNodeSeed: blankNodeSeed);
        }

        /// <summary>
        /// Fills the given table with new column from the given bind's variable
        /// </summary>
        internal static void ProjectBind(RDFBind bind, RDFTable table)
            //Each BIND has its own seed, since it makes new solutions out of those before it: BNODE gives 2 of them different nodes even for the same string
            => EvaluateExpression(bind.Expression, bind.Variable, table, blankNodeSeed: RDFModelUtilities.CreateBlankNodeSeed());

        /// <summary>
        /// Evaluates the given expression on every row of the given table and projects the given variable. When
        /// <paramref name="isSynthetic"/> is true the projected column is flagged synthetic (internal scratch
        /// not meant to surface in the results), e.g. for ORDER BY over a non-variable expression. The solutions take
        /// their blank nodes from consecutive seeds starting at <paramref name="blankNodeSeed"/>.
        /// </summary>
        internal static void EvaluateExpression(RDFExpression expression, RDFVariable variable, RDFTable table, bool isSynthetic = false, long blankNodeSeed = 0)
        {
            string bindVariable = variable.ToString();
            if (!table.HasColumn(bindVariable))
            {
                //Project bind column
                table.AddColumn(bindVariable, isSynthetic: isSynthetic);
                int bindOrdinal = table.OrdinalOf(bindVariable);

                //Valorize bind column: an expression that fails on a row leaves its cell UNBOUND and keeps the row,
                //while a table without rows stays without rows (an expression never creates a solution)
                int rowCount = table.RowsCount;
                RDFTableRowCollection rows = table.Rows;
                for (int i = 0; i < rowCount; i++)
                {
                    //Row i has the same seed in every expression evaluated from the same start, so BNODE finds its nodes again
                    RDFTableRow solution = new RDFTableRow(rows[i], blankNodeSeed + i);
                    string[] cells = table.GetRowArray(i);
                    cells[bindOrdinal] = expression.ApplyExpression(solution)?.ToString();
                }
            }
        }
        #endregion
    }
}