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
using System.Linq;
using static RDFSharp.Query.RDFQueryLexer;

namespace RDFSharp.Query
{
    /// <summary>
    /// SELECT-form half of the SPARQL parser: the body of a SELECT query — the optional DISTINCT/REDUCED
    /// modifier, the projection (<c>*</c> wildcard or variable list), the WHERE clause, and the trailing
    /// solution modifiers — assembled into an RDFSelectQuery once the 'SELECT' keyword has been dispatched.
    /// </summary>
    internal static partial class RDFQueryParser
    {
        #region SelectQuery
        /// <summary>
        /// Parses the body of a SELECT query (the 'SELECT' keyword has already been consumed by the dispatcher):
        /// the optional DISTINCT/REDUCED modifier, the projection (<c>*</c> or a list of variables), the WHERE
        /// clause, and the trailing solution modifiers (ORDER BY / LIMIT / OFFSET). The PREFIX declarations
        /// accumulated by the prologue are re-attached to the query so it re-serializes its prologue identically.
        /// </summary>
        /// <exception cref="RDFQueryException">When a SELECT sub-clause is malformed or when the projection reads an ungrouped variable or assigns a bound one.</exception>
        private static RDFSelectQuery ParseSelectQuery(RDFQueryParserContext parserContext)
        {
            RDFSelectQuery selectQuery = new RDFSelectQuery();

            //Carry the prologue's declared prefixes onto the query so its printed prologue matches the input
            ApplyPrologue(parserContext, selectQuery);

            //DISTINCT and REDUCED are mutually exclusive: DISTINCT becomes a modifier, REDUCED is a ratified no-op
            if (TryConsumeKeyword(parserContext, "DISTINCT"))
                selectQuery.AddModifier(new RDFDistinctModifier());
            else
                TryConsumeKeyword(parserContext, "REDUCED");

            //Aggregates encountered in the projection are parked here: they cannot be attached to their
            //RDFGroupByModifier yet (GROUP BY is parsed later, after WHERE), so a SELECT-scoped list carries
            //them across to ParseSolutionModifiers. A SELECT-local list (NOT the shared parser context) keeps
            //nested subqueries — which reuse the same context — from mixing each other's aggregates.
            List<RDFAggregator> pendingAggregators = new List<RDFAggregator>();

            //Projection: either the '*' wildcard (empty ProjectionVars means "all variables") or a list of variables.
            //The variables it reads are kept aside, since only the GROUP BY parsed later tells which of them have a value
            List<RDFVariable> projectionReadVariables = new List<RDFVariable>();
            ParseSelectProjection(parserContext, selectQuery, pendingAggregators, projectionReadVariables);

            //DatasetClause* (FROM / FROM NAMED): spec-legal between projection and WHERE, but the flat model has
            //no dataset to bind them to (same non-representable limit as ASK) → reject explicitly
            RejectDatasetClause(parserContext);

            //WHERE clause (the keyword itself is optional in SPARQL)
            ParseWhereClause(parserContext, selectQuery);

            //GROUP BY / HAVING / ORDER BY / LIMIT / OFFSET (any order, leniently); GROUP BY absorbs the pending aggregates
            ParseSolutionModifiers(parserContext, modifier => selectQuery.AddModifier(modifier), pendingAggregators);

            //Aggregates left unattached mean the projection used aggregates without a GROUP BY: this is SPARQL
            //implicit grouping (a single group over the whole result set), modeled by an empty-partition GroupBy.
            if (pendingAggregators.Count > 0)
            {
                RDFGroupByModifier implicitGroupByModifier = new RDFGroupByModifier();
                AbsorbPendingAggregators(implicitGroupByModifier, pendingAggregators);
                selectQuery.AddModifier(implicitGroupByModifier);
            }

            //Trailing ValuesClause (SelectQuery ::= ... SolutionModifier ValuesClause): a query-level VALUES,
            //joined with the whole WHERE solution sequence. It is SELECT-only and applies to both the top-level
            //query and a subselect (which reuses this very method), so it is consumed here at the end.
            if (TryConsumeKeyword(parserContext, "VALUES"))
                selectQuery.SetValues(ParseDataBlock(parserContext));

            //The variables that the SELECT assigns with 'AS' come from its computed projections and from its aggregates
            RDFGroupByModifier groupByModifier = selectQuery.GetModifiers().OfType<RDFGroupByModifier>().FirstOrDefault();
            List<RDFVariable> assignedVariables = selectQuery.ProjectionVars.Where(projectionVar => projectionVar.Value.Item2 != null)
                                                                            .Select(projectionVar => projectionVar.Key)
                                                                            .ToList();
            if (groupByModifier != null)
                assignedVariables.AddRange(groupByModifier.ProjectableAggregators.Select(aggregator => aggregator.Metadata.ProjectionVariable));

            //Grouping merges many solutions into 1, which keeps only the grouped variables: without it the projection sees those of the whole WHERE clause
            List<RDFVariable> inScopeVariables = new List<RDFVariable>();
            if (groupByModifier != null)
                inScopeVariables.AddRange(groupByModifier.PartitionConditions.Select(condition => condition.Variable));
            else
                foreach (RDFQueryMember queryMember in selectQuery.QueryMembers)
                    CollectInScopeVariables(queryMember, inScopeVariables);

            //The trailing VALUES is joined after the grouping, so its variables reach the projection in both cases
            if (selectQuery.QueryValues != null)
                inScopeVariables.AddRange(selectQuery.QueryValues.Bindings.Keys.Select(valuesVariable => new RDFVariable(valuesVariable)));

            //A variable already in scope has its own value, which the one assigned by 'AS' would contradict
            RDFVariable reassignedVariable = assignedVariables.Find(assignedVariable => inScopeVariables.Any(inScopeVariable => inScopeVariable.Equals(assignedVariable)));
            if (reassignedVariable != null)
                throw new RDFQueryException("Cannot parse SPARQL SELECT projection: variable '" + reassignedVariable + "' assigned by 'AS' is already bound by the query " + GetCoordinates(parserContext));

            if (groupByModifier != null)
            {
                //With neither variables nor aggregates the projection is the wildcard, which asks also for the variables lost by the grouping
                if (selectQuery.ProjectionVars.Count == 0 && assignedVariables.Count == 0)
                    throw new RDFQueryException("Cannot parse SPARQL SELECT projection: '*' is not allowed with GROUP BY, list the grouped variables instead " + GetCoordinates(parserContext));

                //A variable read by the projection must be in scope or assigned by the SELECT itself, otherwise its column would silently disappear
                RDFVariable ungroupedVariable = projectionReadVariables.Find(readVariable =>
                    !inScopeVariables.Any(inScopeVariable => inScopeVariable.Equals(readVariable))
                     && !assignedVariables.Any(assignedVariable => assignedVariable.Equals(readVariable)));
                if (ungroupedVariable != null)
                    throw new RDFQueryException("Cannot parse SPARQL SELECT projection: variable '" + ungroupedVariable + "' is neither grouped nor used inside an aggregate " + GetCoordinates(parserContext));
            }

            return selectQuery;
        }

        /// <summary>
        /// Parses the SELECT projection: a single <c>*</c> wildcard, or a non-empty whitespace-separated list whose
        /// items are either a bare variable (<c>?v</c> / <c>$v</c>) or a computed <c>(expr AS ?var)</c> projection
        /// expression. The two item kinds may be freely interleaved, exactly as SPARQL's
        /// <c>SelectClause ::= 'SELECT' ('DISTINCT'|'REDUCED')? ( ( Var | '(' Expression 'AS' Var ')' )+ | '*' )</c> allows.
        /// </summary>
        /// <exception cref="RDFQueryException">When the projection is empty, or an '(expr AS ?var)' item is malformed.</exception>
        private static void ParseSelectProjection(RDFQueryParserContext parserContext, RDFSelectQuery selectQuery, List<RDFAggregator> pendingAggregators, List<RDFVariable> projectionReadVariables)
        {
            //The '*' wildcard projects every in-scope variable: it is modeled by leaving ProjectionVars empty
            if (TryConsumeChar(parserContext, '*'))
                return;

            //Otherwise we expect one or more projection items (bare variables and/or '(expr AS ?var)' expressions)
            bool foundAtLeastOneProjectionVariable = false;
            while (true)
            {
                int nextCodePoint = SkipWhitespace(parserContext);

                //A '?' or '$' sigil starts a bare projection variable
                if (nextCodePoint == '?' || nextCodePoint == '$')
                {
                    RDFVariable projectionVariable = ParseVariable(parserContext);
                    selectQuery.AddProjectionVariable(projectionVariable);
                    projectionReadVariables.Add(projectionVariable);
                    foundAtLeastOneProjectionVariable = true;
                    continue;
                }

                //A '(' opens either an aggregate '(AGG(?v) AS ?var)' or an ordinary '(expr AS ?var)' computed
                //projection expression: parse and attach it (aggregates are parked, not added as projection vars)
                if (nextCodePoint == '(')
                {
                    ParseProjectionExpression(parserContext, selectQuery, pendingAggregators, projectionReadVariables);
                    foundAtLeastOneProjectionVariable = true;
                    continue;
                }

                //Anything else (typically the WHERE keyword or '{') ends the projection list
                break;
            }

            if (!foundAtLeastOneProjectionVariable)
                throw new RDFQueryException("Cannot parse SPARQL SELECT projection: expected '*' or at least one variable " + GetCoordinates(parserContext));
        }

        /// <summary>
        /// Parses a single <c>(expr AS ?var)</c> projection expression and attaches it to the query as a COMPUTED
        /// projection variable: the result variable carries the value-expression so the engine evaluates it
        /// per-solution and the printer re-emits the very same <c>(expr AS ?var)</c> form.
        /// SPARQL grammar: <c>'(' Expression 'AS' Var ')'</c>. The full expression grammar (boolean / comparison /
        /// arithmetic / built-ins / GeoSPARQL) is reused verbatim via <see cref="ParseExpression"/>.
        /// </summary>
        /// <exception cref="RDFQueryException">When the parentheses, the mandatory 'AS' keyword, or the result variable are missing/malformed.</exception>
        private static void ParseProjectionExpression(RDFQueryParserContext parserContext, RDFSelectQuery selectQuery, List<RDFAggregator> pendingAggregators, List<RDFVariable> projectionReadVariables)
        {
            //Opening parenthesis of the projection item
            ExpectChar(parserContext, '(', "SELECT projection expression");

            //The value-expression to compute: the same expression grammar used by FILTER and BIND. An aggregate inside it
            //(e.g. 'MAX(?x) - MIN(?x)') is resolved to a reference over a hidden aggregator column, parked like any other
            //aggregate so GROUP BY (explicit or implicit) absorbs it.
            RDFExpression projectionExpression;

            //An aggregate that turns out to be the whole item is built again under the name chosen by the author, known only after 'AS'
            RDFParsedAggregator lastParsedAggregate = null;
            parserContext.AggregateExpressionSink = parsedAggregate =>
            {
                lastParsedAggregate = parsedAggregate;
                return ResolveProjectionAggregateReference(pendingAggregators, parsedAggregate);
            };
            parserContext.ProjectionReadVariables = projectionReadVariables;
            try
            {
                projectionExpression = ParseExpression(parserContext);
            }
            finally
            {
                parserContext.AggregateExpressionSink = null;
                parserContext.ProjectionReadVariables = null;
            }

            //The mandatory 'AS' keyword separating the expression/aggregate from the variable it binds
            if (!TryConsumeKeyword(parserContext, "AS"))
                throw new RDFQueryException("Cannot parse SPARQL SELECT projection: expected 'AS' inside '(expr AS ?var)' " + GetCoordinates(parserContext));

            //The result variable: it must be introduced by a '?'/'$' sigil
            int sigilCodePoint = SkipWhitespace(parserContext);
            if (sigilCodePoint != '?' && sigilCodePoint != '$')
                throw new RDFQueryException("Cannot parse SPARQL SELECT projection: expected a variable after 'AS' inside '(expr AS ?var)' " + GetCoordinates(parserContext));
            RDFVariable projectionVariable = ParseVariable(parserContext);

            //The SELECT can give a variable only 1 value: another item with the same name would be lost
            bool isAlreadyProjected = selectQuery.ProjectionVars.Any(projectionVar => projectionVar.Key.Equals(projectionVariable))
                                       || pendingAggregators.Any(pendingAggregator => pendingAggregator.Metadata.ProjectionVariable.Equals(projectionVariable));
            if (isAlreadyProjected)
                throw new RDFQueryException("Cannot parse SPARQL SELECT projection: variable '" + projectionVariable + "' is projected more than once " + GetCoordinates(parserContext));

            //Closing parenthesis of the projection item
            ExpectChar(parserContext, ')', "SELECT projection expression");

            //An expression that only reads a hidden aggregate is an aggregate alone, as in '(COUNT(?x) AS ?c)': nothing is left to compute over it
            RDFAggregator loneAggregator = projectionExpression is RDFVariableExpression variableExpression
                ? pendingAggregators.Find(pendingAggregator => pendingAggregator.Metadata.IsHidden && pendingAggregator.Metadata.ProjectionVariable.Equals(variableExpression.LeftArgument))
                : null;
            if (loneAggregator != null)
            {
                //The aggregate becomes visible under the name chosen by the author. It is NOT added as a projection variable:
                //the GroupBy modifier owns the projected columns
                pendingAggregators.Remove(loneAggregator);
                pendingAggregators.Add(BuildAggregator(lastParsedAggregate, projectionVariable));
            }
            else
                //Computed projection: the variable carries its expression so the engine evaluates it per-solution
                selectQuery.AddProjectionVariable(projectionVariable, projectionExpression);
        }

        /// <summary>
        /// Resolves an aggregate nested inside a projection expression (e.g. the <c>COUNT(?y)</c> in
        /// <c>?x + COUNT(?y)</c>) to a reference over a HIDDEN aggregator column: a freshly built aggregator is
        /// parked in <paramref name="pendingAggregators"/> (so GROUP BY — explicit or implicit — absorbs it) and
        /// flagged hidden, so the engine keeps its column out of the output projection while the surrounding
        /// expression reads it. The returned <see cref="RDFExpression"/> re-prints the original
        /// aggregate call instead of the synthetic column name.
        /// </summary>
        private static RDFExpression ResolveProjectionAggregateReference(List<RDFAggregator> pendingAggregators, RDFParsedAggregator parsedAggregate)
        {
            //The aggregates parked so far by the whole SELECT number the hidden column, so 2 of its expressions never claim the same one
            RDFAggregator hiddenAggregator = BuildAggregator(parsedAggregate, MakeHiddenProjectionVariable(pendingAggregators.Count));
            hiddenAggregator.Metadata.IsHidden = true;
            pendingAggregators.Add(hiddenAggregator);
            //Reference the synthetic column it produces; the printer re-prints that column as the original aggregate call
            return new RDFVariableExpression(hiddenAggregator.Metadata.ProjectionVariable);
        }

        /// <summary>
        /// Builds the internal projection variable backing a HIDDEN projection aggregator (an aggregate nested inside
        /// a projection expression): a reserved '__PROJAGG_n' name that never surfaces as an output column.
        /// </summary>
        private static RDFVariable MakeHiddenProjectionVariable(int index)
            => new RDFVariable("?__PROJAGG_" + index);
        #endregion
    }
}
