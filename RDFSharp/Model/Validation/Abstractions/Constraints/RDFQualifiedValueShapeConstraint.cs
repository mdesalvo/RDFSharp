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
using RDFSharp.Query;

namespace RDFSharp.Model
{
    /// <summary>
    /// RDFQualifiedValueShapeConstraint represents a SHACL constraint requiring min/max occurrencies of the specified shape for a given RDF term
    /// </summary>
    public sealed class RDFQualifiedValueShapeConstraint : RDFConstraint
    {
        #region Properties
        /// <summary>
        /// Identifier of the shape against which the given RDF term must be validated
        /// </summary>
        public RDFResource QualifiedValueShapeUri { get; internal set; }

        /// <summary>
        /// Indicates the minimum required occurrences for a given RDF term
        /// </summary>
        public int? QualifiedValueMinCount { get; internal set; }

        /// <summary>
        /// Indicates the maximum required occurrences for a given RDF term
        /// </summary>
        public int? QualifiedValueMaxCount { get; internal set; }

        /// <summary>
        /// Indicates that the counted values must not conform to the qualified value shapes of the sibling property shapes
        /// </summary>
        public bool QualifiedValueShapesDisjoint { get; internal set; }
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a qualified value shape constraint with the given property shape identifier and min/max counters
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public RDFQualifiedValueShapeConstraint(RDFResource qualifiedValueShapeUri, int? qualifiedValueMinCount, int? qualifiedValueMaxCount)
        {
            QualifiedValueShapeUri = qualifiedValueShapeUri ?? throw new RDFModelException("Cannot create RDFQualifiedValueShapeConstraint because given \"qualifiedValueShapeUri\" parameter is null.");
            if (qualifiedValueMinCount.HasValue)
                QualifiedValueMinCount = qualifiedValueMinCount < 0 ? 0 : qualifiedValueMinCount;
            if (qualifiedValueMaxCount.HasValue)
                QualifiedValueMaxCount = qualifiedValueMaxCount < 0 ? 0 : qualifiedValueMaxCount;
        }

        /// <summary>
        /// Builds a qualified value shape constraint with the given property shape identifier, min/max counters and disjointness flag
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public RDFQualifiedValueShapeConstraint(RDFResource qualifiedValueShapeUri, int? qualifiedValueMinCount, int? qualifiedValueMaxCount, bool qualifiedValueShapesDisjoint)
            : this(qualifiedValueShapeUri, qualifiedValueMinCount, qualifiedValueMaxCount)
            => QualifiedValueShapesDisjoint = qualifiedValueShapesDisjoint;
        #endregion

        #region Methods
        /// <summary>
        /// Evaluates this constraint against the given data graph
        /// </summary>
        internal override RDFValidationReport ValidateConstraint(RDFShapesGraph shapesGraph, RDFGraph dataGraph, RDFShape shape, RDFPatternMember focusNode, List<RDFPatternMember> valueNodes)
        {
            RDFValidationReport report = new RDFValidationReport();
            RDFPropertyShape pShape = shape as RDFPropertyShape;

            //Search for given qualified value shape
            RDFShape qualifiedValueShape = shapesGraph.SelectShape(QualifiedValueShapeUri.ToString());
            if (qualifiedValueShape == null)
                return report;

            //In case no shape messages have been provided, this constraint emits a default one (for usability)
            List<RDFLiteral> shapeMessages = new List<RDFLiteral>(shape.Messages);
            if (shapeMessages.Count == 0)
            {
                if (QualifiedValueMinCount.HasValue && QualifiedValueMaxCount.HasValue)
                    shapeMessages.Add(new RDFPlainLiteral($"Must have a minimum of {QualifiedValueMinCount} and a maximum of {QualifiedValueMaxCount} conforming values for the shape <{QualifiedValueShapeUri}>"));
                else if (QualifiedValueMinCount.HasValue)
                    shapeMessages.Add(new RDFPlainLiteral($"Must have a minimum of {QualifiedValueMinCount} conforming values for the shape <{QualifiedValueShapeUri}>"));
                else if (QualifiedValueMaxCount.HasValue)
                    shapeMessages.Add(new RDFPlainLiteral($"Must have a maximum of {QualifiedValueMaxCount} conforming values for the shape <{QualifiedValueShapeUri}>"));
            }

            #region Evaluation
            if (QualifiedValueMinCount.HasValue || QualifiedValueMaxCount.HasValue)
            {
                //The siblings are the qualified value shapes of the property shapes that share a parent shape with this one (SHACL 4.7.3)
                List<RDFShape> siblingShapes = new List<RDFShape>();
                if (QualifiedValueShapesDisjoint)
                    siblingShapes = shapesGraph.Where(parentShape => parentShape.Constraints.OfType<RDFPropertyConstraint>()
                                                                                .Any(propertyConstraint => propertyConstraint.PropertyShapeUri.PatternMemberID == shape.PatternMemberID))
                                               .SelectMany(parentShape => parentShape.Constraints.OfType<RDFPropertyConstraint>())
                                               .Select(propertyConstraint => shapesGraph.SelectShape(propertyConstraint.PropertyShapeUri.ToString()))
                                               .Where(propertyShape => propertyShape != null)
                                               .SelectMany(propertyShape => propertyShape.Constraints.OfType<RDFQualifiedValueShapeConstraint>())
                                               .Where(qualifiedConstraint => qualifiedConstraint.QualifiedValueShapeUri.PatternMemberID != QualifiedValueShapeUri.PatternMemberID)
                                               .Select(qualifiedConstraint => shapesGraph.SelectShape(qualifiedConstraint.QualifiedValueShapeUri.ToString()))
                                               .Where(siblingShape => siblingShape != null)
                                               .Distinct()
                                               .ToList();

                int conformingValues = 0;
                foreach (RDFPatternMember valueNode in valueNodes)
                {
                    List<RDFPatternMember> singleValueNode = new List<RDFPatternMember>(1) { valueNode };

                    //A value node is counted when it conforms to the qualified value shape and to none of the siblings
                    if (RDFValidationEngine.ValidateShape(shapesGraph, dataGraph, qualifiedValueShape, singleValueNode).Conforms
                          && !siblingShapes.Any(siblingShape => RDFValidationEngine.ValidateShape(shapesGraph, dataGraph, siblingShape, singleValueNode).Conforms))
                        conformingValues++;
                }

                if (conformingValues < QualifiedValueMinCount)
                    report.AddResult(new RDFValidationResult(shape,
                                                             RDFVocabulary.SHACL.QUALIFIED_MIN_COUNT_CONSTRAINT_COMPONENT,
                                                             focusNode,
                                                             pShape?.Path,
                                                             null,
                                                             shapeMessages,
                                                             shape.Severity));

                if (conformingValues > QualifiedValueMaxCount)
                    report.AddResult(new RDFValidationResult(shape,
                                                             RDFVocabulary.SHACL.QUALIFIED_MAX_COUNT_CONSTRAINT_COMPONENT,
                                                             focusNode,
                                                             pShape?.Path,
                                                             null,
                                                             shapeMessages,
                                                             shape.Severity));
            }
            #endregion

            return report;
        }

        /// <summary>
        /// Gets a graph representation of this constraint
        /// </summary>
        internal override RDFGraph ToRDFGraph(RDFShape shape)
        {
            RDFGraph result = new RDFGraph();
            if (shape != null)
            {
                //sh:qualifiedValueShape
                result.AddTriple(new RDFTriple(shape, RDFVocabulary.SHACL.QUALIFIED_VALUE_SHAPE, QualifiedValueShapeUri));

                //sh:qualifiedMinCount
                if (QualifiedValueMinCount.HasValue)
                    result.AddTriple(new RDFTriple(shape, RDFVocabulary.SHACL.QUALIFIED_MIN_COUNT, new RDFTypedLiteral(QualifiedValueMinCount.ToString(), RDFModelEnums.RDFDatatypes.XSD_INTEGER)));

                //sh:qualifiedMaxCount
                if (QualifiedValueMaxCount.HasValue)
                    result.AddTriple(new RDFTriple(shape, RDFVocabulary.SHACL.QUALIFIED_MAX_COUNT, new RDFTypedLiteral(QualifiedValueMaxCount.ToString(), RDFModelEnums.RDFDatatypes.XSD_INTEGER)));

                //sh:qualifiedValueShapesDisjoint
                if (QualifiedValueShapesDisjoint)
                    result.AddTriple(new RDFTriple(shape, RDFVocabulary.SHACL.QUALIFIED_VALUE_SHAPES_DISJOINT, new RDFTypedLiteral("true", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN)));
            }
            return result;
        }
        #endregion
    }
}