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
using System.Text;

namespace RDFSharp.Query
{
    /// <summary>
    /// RDFTableRow is a lightweight, read-only view over a single row of an RDFTable.
    /// It carries no change-tracking, no versioning and no per-cell boxing: a cell is
    /// either a bound RDF term or null (UNBOUND).
    /// The struct only references the backing storage of its owning table, so enumerating
    /// rows does not allocate one object per physical row.
    /// </summary>
    internal readonly struct RDFTableRow
    {
        #region Fields
        /// <summary>
        /// Backing cells of the row (null entries represent UNBOUND variables)
        /// </summary>
        private readonly RDFPatternMember[] _cells;

        /// <summary>
        /// Shared map (column name => ordinal) of the owning table
        /// </summary>
        private readonly Dictionary<string, int> _ordinals;
        #endregion

        #region Properties
        /// <summary>
        /// Number from which BNODE derives the blank nodes of the solution held by the row, different in every solution
        /// </summary>
        /// <remarks>It is 0 in the rows read directly from a table, since only the evaluation of an expression assigns it.</remarks>
        internal long BlankNodeSeed { get; }
        #endregion

        #region Ctor
        /// <summary>
        /// Builds a view over the given backing cells, using the owning table's ordinal map
        /// </summary>
        internal RDFTableRow(RDFPatternMember[] cells, Dictionary<string, int> ordinals)
        {
            _cells = cells;
            _ordinals = ordinals;
            BlankNodeSeed = 0;
        }

        /// <summary>
        /// Builds a view over the cells of the given row, giving its solution the seed of its own blank nodes
        /// </summary>
        internal RDFTableRow(RDFTableRow row, long blankNodeSeed)
        {
            //The expression reads the same bindings that the row has in its table
            _cells = row._cells;
            _ordinals = row._ordinals;

            //The cells cannot tell 2 solutions with equal bindings apart, while BNODE must give each of them its own nodes
            BlankNodeSeed = blankNodeSeed;
        }
        #endregion

        #region Indexers
        /// <summary>
        /// Gets the term bound to the given column (null if the variable is UNBOUND)
        /// </summary>
        /// <exception cref="RDFQueryException">the column is null or does not belong to the table</exception>
        internal RDFPatternMember this[string column]
        {
            get
            {
                int ordinal = ResolveOrdinal(column);
                return _cells[ordinal];
            }
        }

        /// <summary>
        /// Gets the term at the given ordinal (null if the variable is UNBOUND)
        /// </summary>
        internal RDFPatternMember this[int ordinal]
            => _cells[ordinal];
        #endregion

        #region Methods
        /// <summary>
        /// Gets the key which only the rows with the same terms in the given columns have (every column when none is given)
        /// </summary>
        internal string GetKey(int[] ordinals = null)
        {
            int keyWidth = ordinals?.Length ?? _cells.Length;

            //A term takes up to 23 characters: its kind, its identifier and the separators
            StringBuilder keyBuilder = new StringBuilder(keyWidth * 23);
            for (int i = 0; i < keyWidth; i++)
            {
                //The kind goes along with the identifier, which is shared by the terms written with the same text
                RDFPatternMember cell = _cells[ordinals?[i] ?? i];
                if (cell != null)
                    keyBuilder.Append((int)cell.TermKind).Append(':').Append(cell.PatternMemberID);

                //An UNBOUND cell leaves its place empty, as no term does: it is equal only to another UNBOUND cell
                keyBuilder.Append(';');
            }
            return keyBuilder.ToString();
        }

        /// <summary>
        /// Tells whether the row's table owns a column with the given (possibly non-normalized) name.
        /// </summary>
        internal bool HasColumn(string column)
            => column != null && _ordinals.ContainsKey(RDFTable.NormalizeColumnName(column));

        /// <summary>
        /// Tells whether the given column is UNBOUND in this row
        /// </summary>
        /// <exception cref="RDFQueryException">the column is null or does not belong to the table</exception>
        internal bool IsUnbound(string column)
            => _cells[ResolveOrdinal(column)] == null;

        /// <summary>
        /// Tells whether the given column is bound to a value in this row
        /// </summary>
        /// <exception cref="RDFQueryException">the column is null or does not belong to the table</exception>
        internal bool IsBound(string column)
            => _cells[ResolveOrdinal(column)] != null;

        /// <summary>
        /// Gets the term bound to the given variable in this solution (null when the variable is UNBOUND)
        /// </summary>
        /// <exception cref="RDFQueryException">the column is null or does not belong to the table</exception>
        internal RDFPatternMember GetPatternMember(string column)
            => this[column];

        /// <summary>
        /// Resolves the ordinal of the given (possibly non-normalized) column name,
        /// throwing an RDFQueryException when the column is unknown
        /// </summary>
        private int ResolveOrdinal(string column)
        {
            //Every misuse surfaces as RDFQueryException, distinguishing a null name from a name
            //not belonging to the table. The null guard also avoids feeding a null key to the dictionary.
            if (column == null)
                throw new RDFQueryException("Cannot access table cell because given \"column\" parameter is null.");

            return _ordinals.TryGetValue(RDFTable.NormalizeColumnName(column), out int ordinal)
                ? ordinal
                : throw new RDFQueryException($"Cannot access table cell because column '{column}' does not belong to the table.");
        }
        #endregion
    }
}