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
using System.Data;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using RDFSharp.Query;

namespace RDFSharp.Model
{
    /// <summary>
    ///  RDFValidationHelper contains utility methods supporting SHACL modeling and validation
    /// </summary>
    internal static class RDFValidationHelper
    {
        #region Modeling
        /// <summary>
        /// Gets the focus nodes of the given shape
        /// </summary>
        internal static List<RDFPatternMember> GetFocusNodesOf(this RDFGraph dataGraph, RDFShape shape)
        {
            List<RDFPatternMember> result = new List<RDFPatternMember>();
            if (shape != null && dataGraph != null)
            {
                foreach (RDFTarget target in shape.Targets)
                    switch (target)
                    {
                        //sh:targetClass
                        case RDFTargetClass _:
                            result.AddRange(dataGraph.GetInstancesOfClass(target.TargetValue)
                                  .OfType<RDFResource>());
                            break;

                        //sh:targetNode
                        case RDFTargetNode targetNode:
                            result.Add((RDFPatternMember)targetNode.TargetLiteral ?? targetNode.TargetValue);
                            break;

                        //sh:targetSubjectsOf
                        case RDFTargetSubjectsOf _:
                            result.AddRange(dataGraph.SelectTriples(p: target.TargetValue)
                                  .Select(x => x.Subject)
                                  .OfType<RDFResource>());
                            break;

                        //sh:targetObjectsOf
                        case RDFTargetObjectsOf _:
                            result.AddRange(dataGraph.SelectTriples(p: target.TargetValue)
                                  .Select(x => x.Object));
                            break;

                        //sh:SPARQLTarget
                        case RDFTargetSPARQL targetSPARQL:
                            DataTable targetResults = targetSPARQL.SelectQuery.ApplyToGraph(dataGraph).SelectResults;
                            if (targetResults.Columns.Contains("?THIS"))
                                foreach (DataRow targetResult in targetResults.Rows)
                                {
                                    //Skip rows where "?this" is unbound (UNDEF/null), since they cannot designate a focus node
                                    if (targetResult.IsNull("?THIS"))
                                        continue;

                                    //Any term bound to "?this" is a focus node, literals included (SHACL 2.1)
                                    result.Add(RDFQueryUtilities.ParseRDFPatternMember(targetResult["?THIS"].ToString()));
                                }
                            break;
                    }
            }
            return RDFQueryUtilities.RemoveDuplicates(result);
        }

        /// <summary>
        /// Gets the value nodes of the given focus node
        /// </summary>
        internal static List<RDFPatternMember> GetValueNodesOf(this RDFGraph dataGraph, RDFShape shape, RDFPatternMember focusNode)
        {
            List<RDFPatternMember> result = new List<RDFPatternMember>();
            if (shape != null && dataGraph != null && focusNode != null)
            {
                switch (shape)
                {
                    //sh:NodeShape
                    case RDFNodeShape _:
                        result.Add(focusNode);
                        break;

                    //sh:PropertyShape
                    case RDFPropertyShape propertyShape:
                        switch (focusNode)
                        {
                            case RDFResource focusNodeResource:
                            {
                                RDFPropertyPathStep pathStep = propertyShape.Path.StepThree;

                                #region single predicate (fast path)
                                //A plain single predicate (possibly inverse) is a ground triple lookup, not a path evaluation
                                if (pathStep.Kind == RDFQueryEnums.RDFPropertyPathStepKinds.Link
                                    && pathStep.Cardinality == RDFQueryEnums.RDFPropertyPathStepCardinalities.ExactlyOne)
                                {
                                    if (pathStep.IsInverse)
                                        result.AddRange(dataGraph.SelectTriples(p: pathStep.Property, o: focusNodeResource)
                                            .Select(t => t.Subject));
                                    else
                                        result.AddRange(dataGraph.SelectTriples(s: focusNodeResource, p: pathStep.Property)
                                            .Select(t => t.Object));
                                }
                                #endregion

                                #region complex path (tree evaluation)
                                //Every other SHACL path (sequence/alternative/inverse-of-group/recursive cardinality)
                                //is evaluated as a binary relation rooted at the focus node, collecting the endpoints
                                else
                                {
                                    //Compute the property path on a fresh copy rooted at the given focus node (sharing the
                                    //immutable path units): the shape's stored path is never touched, so concurrent
                                    //validations stay isolated and the focus node is the only varying boundary term
                                    RDFPropertyPath contextualizedPath = new RDFPropertyPath(focusNode, new RDFVariable("?END"));
                                    propertyShape.Path.Steps.ForEach(pathUnit => contextualizedPath.AddStep(pathUnit));
                                    RDFTable pathResult = new RDFQueryEngine().ApplyPropertyPath(contextualizedPath, dataGraph);
                                    result.AddRange(from RDFTableRow pathResultRow
                                            in pathResult.Rows
                                        select pathResultRow["?END"]
                                        into prValue where !string.IsNullOrEmpty(prValue)
                                        select RDFQueryUtilities.ParseRDFPatternMember(prValue));
                                }
                                #endregion

                                break;
                            }
                            //A literal is never the subject of a triple: the only path leaving a literal focus node
                            //is a plain inverse predicate, back to the subjects having the literal as object
                            case RDFLiteral focusNodeLiteral:
                            {
                                //Exactly one hop backwards along a single predicate, which a triple lookup answers
                                bool isPlainInverseStep = propertyShape.Path.StepThree.Kind == RDFQueryEnums.RDFPropertyPathStepKinds.Link
                                                           && propertyShape.Path.StepThree.Cardinality == RDFQueryEnums.RDFPropertyPathStepCardinalities.ExactlyOne
                                                           && propertyShape.Path.StepThree.IsInverse;
                                if (isPlainInverseStep)
                                    result.AddRange(dataGraph.SelectTriples(p: propertyShape.Path.StepThree.Property, l: focusNodeLiteral)
                                          .Select(t => t.Subject));
                                break;
                            }
                        }
                        break;
                }
            }
            return RDFQueryUtilities.RemoveDuplicates(result);
        }

        /// <summary>
        /// Gets the direct (rdf:type) and indirect (rdfs:subClassOf) instances of the given class within the given data graph
        /// </summary>
        internal static List<RDFPatternMember> GetInstancesOfClass(this RDFGraph dataGraph, RDFResource className, HashSet<long> visitContext=null)
        {
            List<RDFPatternMember> result = new List<RDFPatternMember>();
            if (className != null && dataGraph != null)
            {
                #region visitContext
                if (visitContext == null)
                    visitContext = new HashSet<long> { className.PatternMemberID };
                else if (!visitContext.Add(className.PatternMemberID))
                    return result;
                #endregion

                //rdf:type
                result.AddRange(dataGraph.SelectTriples(p: RDFVocabulary.RDF.TYPE, o: className)
                      .Select(triple => triple.Subject));

                //rdfs:subClassOf
                foreach (RDFTriple triple in dataGraph.SelectTriples(p: RDFVocabulary.RDFS.SUB_CLASS_OF, o: className))
                    result.AddRange(dataGraph.GetInstancesOfClass((RDFResource)triple.Subject, visitContext));
            }
            return result;
        }
        #endregion

        #region Conversion
        /// <summary>
        /// Gets ths SHACL shapes graph definition encoded in the given RDF graph
        /// </summary>
        internal static RDFShapesGraph FromRDFGraph(RDFGraph graph)
        {
            if (graph != null)
            {
                RDFShapesGraph result = new RDFShapesGraph(new RDFResource(graph.Context.OriginalString));

                DetectShapes(graph, result);

                return result;
            }
            return null;
        }

        /// <summary>
        /// Detects the shapes encoded in the given RDF graph according to SHACL section 2.1 and populates the shapes graph with their definition
        /// </summary>
        private static void DetectShapes(RDFGraph graph, RDFShapesGraph shapesGraph)
        {
            //Parameters other than sh:property whose values are shapes (SHACL 2.1 rule 4)
            RDFResource[] shapeValuedParameters = { RDFVocabulary.SHACL.NODE, RDFVocabulary.SHACL.NOT, RDFVocabulary.SHACL.QUALIFIED_VALUE_SHAPE };

            //Parameters whose values are rdf:Lists of shapes (SHACL 2.1 rule 5)
            RDFResource[] shapeListParameters = { RDFVocabulary.SHACL.AND, RDFVocabulary.SHACL.OR, RDFVocabulary.SHACL.XONE };

            //Target predicates (SHACL 2.1 rule 2): the subject of a target is a shape
            RDFResource[] targetPredicates =
            {
                RDFVocabulary.SHACL.TARGET_CLASS, RDFVocabulary.SHACL.TARGET_NODE, RDFVocabulary.SHACL.TARGET_SUBJECTS_OF,
                RDFVocabulary.SHACL.TARGET_OBJECTS_OF, RDFVocabulary.SHACL.TARGET
            };

            //Constraint parameters that DetectShapeConstraints is able to read (SHACL 2.1 rule 3): their subject is a shape
            RDFResource[] constraintParameters =
            {
                RDFVocabulary.SHACL.AND, RDFVocabulary.SHACL.CLASS, RDFVocabulary.SHACL.CLOSED, RDFVocabulary.SHACL.DATATYPE,
                RDFVocabulary.SHACL.DISJOINT, RDFVocabulary.SHACL.EQUALS, RDFVocabulary.SHACL.HAS_VALUE, RDFVocabulary.SHACL.IN,
                RDFVocabulary.SHACL.LANGUAGE_IN, RDFVocabulary.SHACL.LESS_THAN, RDFVocabulary.SHACL.LESS_THAN_OR_EQUALS,
                RDFVocabulary.SHACL.MAX_COUNT, RDFVocabulary.SHACL.MAX_EXCLUSIVE, RDFVocabulary.SHACL.MAX_INCLUSIVE,
                RDFVocabulary.SHACL.MAX_LENGTH, RDFVocabulary.SHACL.MIN_COUNT, RDFVocabulary.SHACL.MIN_EXCLUSIVE,
                RDFVocabulary.SHACL.MIN_INCLUSIVE, RDFVocabulary.SHACL.MIN_LENGTH, RDFVocabulary.SHACL.NODE,
                RDFVocabulary.SHACL.NODE_KIND, RDFVocabulary.SHACL.NOT, RDFVocabulary.SHACL.OR, RDFVocabulary.SHACL.PATTERN,
                RDFVocabulary.SHACL.PROPERTY, RDFVocabulary.SHACL.QUALIFIED_VALUE_SHAPE, RDFVocabulary.SHACL.UNIQUE_LANG,
                RDFVocabulary.SHACL.XONE, RDFVocabulary.SHACL.SPARQL
            };

            //Values of sh:property are shapes (SHACL 2.1 rule 4) that must declare a sh:path to be well-formed
            List<RDFResource> propertyShapeValues = graph.SelectTriples(p: RDFVocabulary.SHACL.PROPERTY)
                                                         .Select(triple => triple.Object)
                                                         .OfType<RDFResource>()
                                                         .ToList();

            //Remembering which nodes are values of sh:property allows skipping those lacking a sh:path
            HashSet<long> propertyShapeValueIDs = new HashSet<long>(propertyShapeValues.Select(value => value.PatternMemberID));

            //Every node that SHACL 2.1 recognizes as a shape (rules 1 to 5): a node is a shape if any rule holds for it
            List<RDFResource> discoveredNodes = graph.SelectTriples(p: RDFVocabulary.RDF.TYPE, o: RDFVocabulary.SHACL.NODE_SHAPE)
                                                     .Select(triple => triple.Subject)
                                                     .OfType<RDFResource>()
                                                     .Concat(graph.SelectTriples(p: RDFVocabulary.RDF.TYPE, o: RDFVocabulary.SHACL.PROPERTY_SHAPE)
                                                                  .Select(triple => triple.Subject)
                                                                  .OfType<RDFResource>())
                                                     .Concat(propertyShapeValues)
                                                     .Concat(shapeValuedParameters.SelectMany(parameter => graph.SelectTriples(p: parameter))
                                                                                  .Select(triple => triple.Object)
                                                                                  .OfType<RDFResource>())
                                                     .Concat(shapeListParameters.SelectMany(parameter => graph.SelectTriples(p: parameter))
                                                                                .Select(triple => triple.Object)
                                                                                .OfType<RDFResource>()
                                                                                .SelectMany(listHead => RDFModelUtilities.DeserializeCollectionFromGraph(graph, listHead, RDFModelEnums.RDFTripleFlavors.SPO)
                                                                                                                         .Items.OfType<RDFResource>()))
                                                     .Concat(targetPredicates.Concat(constraintParameters)
                                                                             .SelectMany(predicate => graph.SelectTriples(p: predicate))
                                                                             .Select(triple => triple.Subject)
                                                                             .OfType<RDFResource>())
                                                     .ToList();

            //SHACL instances of rdfs:Class: when they are also shapes they target their own instances (SHACL 2.1.3.3)
            HashSet<long> classNodeIDs = new HashSet<long>(graph.GetInstancesOfClass(RDFVocabulary.RDFS.CLASS).Select(classNode => classNode.PatternMemberID));

            //A node reached through more than one rule must yield a single shape
            HashSet<long> processedNodeIDs = new HashSet<long>();

            foreach (RDFResource discoveredNode in discoveredNodes)
            {
                //Skip the nodes that an earlier rule has already turned into a shape
                if (!processedNodeIDs.Add(discoveredNode.PatternMemberID))
                    continue;

                //The sh:path of the node decides whether it is a property shape (SHACL 2.3.1: exactly one sh:path)
                RDFTriple discoveredNodePath = graph.SelectTriples(s: discoveredNode, p: RDFVocabulary.SHACL.PATH).FirstOrDefault();

                RDFShape shape;
                //An explicit sh:NodeShape type wins over a sh:path, as the shape is then a node shape by declaration
                if (graph.ContainsTriple(new RDFTriple(discoveredNode, RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.NODE_SHAPE)))
                    shape = new RDFNodeShape(discoveredNode);
                //A node with a sh:path is a property shape even when it is not typed (SHACL 2.1 rules 2 to 5)
                else if (discoveredNodePath?.Object is RDFResource discoveredNodePathObject)
                    shape = new RDFPropertyShape(discoveredNode, DetectShapePath(graph, discoveredNodePathObject));
                //A property shape (declared or referenced by sh:property) without sh:path is ill-formed: it cannot select value nodes
                else if (graph.ContainsTriple(new RDFTriple(discoveredNode, RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.PROPERTY_SHAPE))
                          || propertyShapeValueIDs.Contains(discoveredNode.PatternMemberID))
                    continue;
                //Any other node reached by SHACL 2.1 rules 2 to 5 is a shape without a sh:path: a node shape
                else
                    shape = new RDFNodeShape(discoveredNode);

                //Targets select the focus nodes of the shape (sh:targetClass, sh:targetNode, ...)
                DetectShapeTargets(graph, shape);

                //A shape that is also a class targets its own instances unless sh:targetClass already says so
                if (classNodeIDs.Contains(discoveredNode.PatternMemberID)
                      && (graph.ContainsTriple(new RDFTriple(discoveredNode, RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.NODE_SHAPE))
                            || graph.ContainsTriple(new RDFTriple(discoveredNode, RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.PROPERTY_SHAPE)))
                      && !shape.Targets.Any(target => target is RDFTargetClass && target.TargetValue.PatternMemberID == discoveredNode.PatternMemberID))
                    shape.AddTarget(new RDFTargetClass(discoveredNode));

                //Attributes (severity, deactivation, messages) shape how the validation results are reported
                DetectShapeAttributes(graph, shape);

                //Non validating attributes (descriptions, names, order, group) exist only on property shapes
                if (shape is RDFPropertyShape propertyShape)
                    DetectShapeNonValidatingAttributes(graph, propertyShape);

                //Constraints are the conditions that the value nodes of the shape must satisfy
                DetectShapeConstraints(graph, shape);

                //The fully defined shape becomes part of the shapes graph
                shapesGraph.AddShape(shape);
            }
        }

        /// <summary>
        /// Detects the targets of the given shape
        /// </summary>
        private static void DetectShapeTargets(RDFGraph graph, RDFShape shape)
        {
            RDFGraph shapeDefinition = graph[s: shape];

            //sh:TargetClass (accepted occurrences: N)
            foreach (RDFTriple targetClass in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.TARGET_CLASS)
                                                             .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
                shape.AddTarget(new RDFTargetClass((RDFResource)targetClass.Object));

            //sh:TargetNode (accepted occurrences: N)
            foreach (RDFTriple targetNode in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.TARGET_NODE))
                shape.AddTarget(targetNode.Object is RDFLiteral targetNodeLiteral ? new RDFTargetNode(targetNodeLiteral)
                                                                                  : new RDFTargetNode((RDFResource)targetNode.Object));

            //sh:TargetSubjectsOf (accepted occurrences: N)
            foreach (RDFTriple targetSubjectOf in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.TARGET_SUBJECTS_OF)
                                                                 .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
                shape.AddTarget(new RDFTargetSubjectsOf((RDFResource)targetSubjectOf.Object));

            //sh:TargetObjectsOf (accepted occurrences: N)
            foreach (RDFTriple targetObjectOf in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.TARGET_OBJECTS_OF)
                                                                .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
                shape.AddTarget(new RDFTargetObjectsOf((RDFResource)targetObjectOf.Object));

            //sh:SPARQLTarget via sh:target (accepted occurrences: N)
            foreach (RDFTriple target in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.TARGET)
                                                        .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
            {
                RDFGraph targetDefinition = graph[s: (RDFResource)target.Object];
                if (targetDefinition.ContainsTriple(new RDFTriple((RDFResource)target.Object, RDFVocabulary.RDF.TYPE, RDFVocabulary.SHACL.SPARQL_TARGET)))
                {
                    RDFSelectQuery targetQuery = DetectSPARQLSelectQuery(graph, targetDefinition);
                    if (targetQuery != null)
                        shape.AddTarget(new RDFTargetSPARQL(targetQuery));
                }
            }
        }

        /// <summary>
        /// Detects the attributes of the given shape
        /// </summary>
        private static void DetectShapeAttributes(RDFGraph graph, RDFShape shape)
        {
            RDFGraph shapeDefinition = graph[s: shape];

            //sh:severity (accepted occurrences: 1)
            RDFTriple shapeSeverity = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.SEVERITY_PROPERTY).FirstOrDefault();
            if (shapeSeverity != null)
            {
                if (shapeSeverity.Object.Equals(RDFVocabulary.SHACL.INFO))
                    shape.SetSeverity(RDFValidationEnums.RDFShapeSeverity.Info);
                else if (shapeSeverity.Object.Equals(RDFVocabulary.SHACL.WARNING))
                    shape.SetSeverity(RDFValidationEnums.RDFShapeSeverity.Warning);
            }

            //sh:deactivated (accepted occurrences: 1)
            RDFTriple shapeDeactivated = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.DEACTIVATED).FirstOrDefault();
            if (shapeDeactivated?.Object is RDFTypedLiteral shapeDeactivatedLiteral
                    && shapeDeactivatedLiteral.HasBooleanDatatype()
                    && bool.Parse(shapeDeactivatedLiteral.Value))
                shape.Deactivate();

            //sh:message (accepted occurrences: N)
            foreach (RDFTriple shapeMessage in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.MESSAGE)
                                                              .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPL))
                shape.AddMessage((RDFLiteral)shapeMessage.Object);
        }

        /// <summary>
        /// Detects the non validating attributes of the given property shape
        /// </summary>
        private static void DetectShapeNonValidatingAttributes(RDFGraph graph, RDFPropertyShape shape)
        {
            RDFGraph shapeDefinition = graph[s: shape];

            //sh:description (accepted occurrences: N)
            foreach (RDFTriple shapeDescription in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.DESCRIPTION)
                                                                  .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPL))
                shape.AddDescription((RDFLiteral)shapeDescription.Object);

            //sh:name (accepted occurrences: N)
            foreach (RDFTriple shapeName in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.NAME)
                                                           .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPL))
                shape.AddName((RDFLiteral)shapeName.Object);

            //sh:group (accepted occurrences: 1)
            RDFTriple shapeGroup = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.GROUP).FirstOrDefault();
            if (shapeGroup?.Object is RDFResource shapeGroupObject)
                shape.SetGroup(shapeGroupObject);

            //sh:order (accepted occurrences: 1)
            RDFTriple shapeOrder = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.ORDER).FirstOrDefault();
            if (shapeOrder?.Object is RDFTypedLiteral shapeOrderLiteral
                  && shapeOrderLiteral.Datatype.ToString().Equals(RDFVocabulary.XSD.INTEGER.ToString()))
                shape.SetOrder(int.Parse(shapeOrderLiteral.Value));
        }

        /// <summary>
        /// Detects the constraints of the given shape
        /// </summary>
        private static void DetectShapeConstraints(RDFGraph graph, RDFShape shape)
        {
            RDFGraph shapeDefinition = graph[s: shape];

            //sh:and (accepted occurrences: N)
            foreach (RDFTriple shapeAndConstraint in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.AND)
                                                                    .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
            {
                RDFAndConstraint andConstraint = new RDFAndConstraint();
                RDFCollection andConstraintCollection = RDFModelUtilities.DeserializeCollectionFromGraph(graph, (RDFResource)shapeAndConstraint.Object, RDFModelEnums.RDFTripleFlavors.SPO);
                andConstraintCollection.Items.ForEach(item => andConstraint.AddShape((RDFResource)item));
                shape.AddConstraint(andConstraint);
            }

            //sh:class (accepted occurrences: N)
            foreach (RDFTriple shapeClassConstraint in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.CLASS)
                                                                      .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
                shape.AddConstraint(new RDFClassConstraint((RDFResource)shapeClassConstraint.Object));

            //sh:closed (accepted occurrences: 1)
            RDFTriple shapeClosedConstraint = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.CLOSED).FirstOrDefault();
            if (shapeClosedConstraint?.Object is RDFTypedLiteral shapeClosedConstraintLiteral
                 && shapeClosedConstraintLiteral.HasBooleanDatatype())
            {
                RDFClosedConstraint closedConstraint = new RDFClosedConstraint(bool.Parse(shapeClosedConstraintLiteral.Value));

                //sh:ignoredProperties (accepted occurrences: 1)
                RDFTriple shapeIgnoredPropertiesConstraint = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.IGNORED_PROPERTIES).FirstOrDefault();
                if (shapeIgnoredPropertiesConstraint?.Object is RDFResource shapeIgnoredPropertiesConstraintResource)
                {
                    RDFCollection shapeIgnoredPropertiesConstraintCollection = RDFModelUtilities.DeserializeCollectionFromGraph(graph, shapeIgnoredPropertiesConstraintResource, RDFModelEnums.RDFTripleFlavors.SPO);
                    shapeIgnoredPropertiesConstraintCollection.Items.ForEach(item => closedConstraint.AddIgnoredProperty((RDFResource)item));
                }

                shape.AddConstraint(closedConstraint);
            }

            //sh:datatype (accepted occurrences: N)
            foreach (RDFTriple shapeDatatypeConstraint in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.DATATYPE)
                                                                         .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
            {
                //The SPO flavor guarantees that the required datatype is given as an IRI
                RDFResource shapeDatatypeIRI = (RDFResource)shapeDatatypeConstraint.Object;
                //A datatype unknown to the register (e.g. rdf:langString, which only language-tagged literals have)
                //keeps its IRI: the constraint would otherwise fall back to rdfs:Literal and require another datatype
                RDFDatatype shapeDatatype = RDFDatatypeRegister.GetDatatype(shapeDatatypeIRI.ToString())
                                             ?? new RDFDatatype(shapeDatatypeIRI.URI, RDFModelEnums.RDFDatatypes.RDFS_LITERAL, null);
                //Every value node of the shape must then have exactly that datatype
                shape.AddConstraint(new RDFDatatypeConstraint(shapeDatatype));
            }

            //sh:disjoint (accepted occurrences: N)
            foreach (RDFTriple shapeDisjointConstraint in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.DISJOINT)
                                                                         .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
                shape.AddConstraint(new RDFDisjointConstraint((RDFResource)shapeDisjointConstraint.Object));

            //sh:equals (accepted occurrences: N)
            foreach (RDFTriple shapeEqualsConstraint in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.EQUALS)
                                                                       .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
                shape.AddConstraint(new RDFEqualsConstraint((RDFResource)shapeEqualsConstraint.Object));

            //sh:hasValue (accepted occurrences: N)
            foreach (RDFTriple shapeHasValueConstraint in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.HAS_VALUE))
                switch (shapeHasValueConstraint.Object)
                {
                    case RDFResource shapeHasValueConstraintObject:
                        shape.AddConstraint(new RDFHasValueConstraint(shapeHasValueConstraintObject));
                        break;
                    case RDFLiteral shapeHasValueConstraintLiteral:
                        shape.AddConstraint(new RDFHasValueConstraint(shapeHasValueConstraintLiteral));
                        break;
                }

            //sh:in (accepted occurrences: N)
            foreach (RDFTriple shapeInConstraint in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.IN)
                                                                   .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
            {
                RDFModelEnums.RDFTripleFlavors shapeInConstraintCollectionFlavor = RDFModelUtilities.DetectCollectionFlavorFromGraph(graph, (RDFResource)shapeInConstraint.Object);
                RDFCollection shapeInConstraintCollection = RDFModelUtilities.DeserializeCollectionFromGraph(graph, (RDFResource)shapeInConstraint.Object, shapeInConstraintCollectionFlavor);
                RDFInConstraint inConstraint = new RDFInConstraint(shapeInConstraintCollection.ItemType);
                shapeInConstraintCollection.Items.ForEach(item =>
                {
                    switch (item)
                    {
                        case RDFResource itemRes:
                            inConstraint.AddValue(itemRes);
                            break;
                        case RDFLiteral itemLit:
                            inConstraint.AddValue(itemLit);
                            break;
                    }
                });
                shape.AddConstraint(inConstraint);
            }

            //sh:languageIn (accepted occurrences: N)
            foreach (RDFTriple shapeLanguageInConstraint in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.LANGUAGE_IN)
                                                                           .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
            {
                RDFCollection shapeLanguageInConstraintCollection = RDFModelUtilities.DeserializeCollectionFromGraph(graph, (RDFResource)shapeLanguageInConstraint.Object, RDFModelEnums.RDFTripleFlavors.SPL);
                shape.AddConstraint(new RDFLanguageInConstraint(shapeLanguageInConstraintCollection.Select(x => x.ToString()).ToList()));
            }

            //sh:lessThan (accepted occurrences: N)
            foreach (RDFTriple shapeLessThanConstraint in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.LESS_THAN)
                                                                         .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
                shape.AddConstraint(new RDFLessThanConstraint((RDFResource)shapeLessThanConstraint.Object));

            //sh:lessThanOrEquals (accepted occurrences: N)
            foreach (RDFTriple shapeLessThanOrEqualsConstraint in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.LESS_THAN_OR_EQUALS)
                                                                                 .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
                shape.AddConstraint(new RDFLessThanOrEqualsConstraint((RDFResource)shapeLessThanOrEqualsConstraint.Object));

            //sh:maxCount (accepted occurrences: 1)
            RDFTriple shapeMaxCountConstraint = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.MAX_COUNT).FirstOrDefault();
            if (shapeMaxCountConstraint?.Object is RDFTypedLiteral shaclMaxCountConstraintLiteral
                  && shaclMaxCountConstraintLiteral.Datatype.ToString().Equals(RDFVocabulary.XSD.INTEGER.ToString()))
                shape.AddConstraint(new RDFMaxCountConstraint(int.Parse(shaclMaxCountConstraintLiteral.Value)));

            //sh:maxExclusive (accepted occurrences: 1)
            RDFTriple shapeMaxExclusiveConstraint = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.MAX_EXCLUSIVE).FirstOrDefault();
            if (shapeMaxExclusiveConstraint?.Object is RDFLiteral shapeMaxExclusiveConstraintLiteral)
                shape.AddConstraint(new RDFMaxExclusiveConstraint(shapeMaxExclusiveConstraintLiteral));

            //sh:maxInclusive (accepted occurrences: 1)
            RDFTriple shapeMaxInclusiveConstraint = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.MAX_INCLUSIVE).FirstOrDefault();
            if (shapeMaxInclusiveConstraint?.Object is RDFLiteral shapeMaxInclusiveConstraintLiteral)
                shape.AddConstraint(new RDFMaxInclusiveConstraint(shapeMaxInclusiveConstraintLiteral));

            //sh:maxLength (accepted occurrences: 1)
            RDFTriple shapeMaxLengthConstraint = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.MAX_LENGTH).FirstOrDefault();
            if (shapeMaxLengthConstraint?.Object is RDFTypedLiteral shaclMaxLengthConstraintLiteral
                  && shaclMaxLengthConstraintLiteral.Datatype.ToString().Equals(RDFVocabulary.XSD.INTEGER.ToString()))
                shape.AddConstraint(new RDFMaxLengthConstraint(int.Parse(shaclMaxLengthConstraintLiteral.Value)));

            //sh:minCount (accepted occurrences: 1)
            RDFTriple shapeMinCountConstraint = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.MIN_COUNT).FirstOrDefault();
            if (shapeMinCountConstraint?.Object is RDFTypedLiteral shaclMinCountConstraintLiteral
                  && shaclMinCountConstraintLiteral.Datatype.ToString().Equals(RDFVocabulary.XSD.INTEGER.ToString()))
                shape.AddConstraint(new RDFMinCountConstraint(int.Parse(shaclMinCountConstraintLiteral.Value)));

            //sh:minExclusive (accepted occurrences: 1)
            RDFTriple shapeMinExclusiveConstraint = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.MIN_EXCLUSIVE).FirstOrDefault();
            if (shapeMinExclusiveConstraint?.Object is RDFLiteral shapeMinExclusiveConstraintLiteral)
                shape.AddConstraint(new RDFMinExclusiveConstraint(shapeMinExclusiveConstraintLiteral));

            //sh:minInclusive (accepted occurrences: 1)
            RDFTriple shapeMinInclusiveConstraint = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.MIN_INCLUSIVE).FirstOrDefault();
            if (shapeMinInclusiveConstraint?.Object is RDFLiteral shapeMinInclusiveConstraintLiteral)
                shape.AddConstraint(new RDFMinInclusiveConstraint(shapeMinInclusiveConstraintLiteral));

            //sh:minLength (accepted occurrences: 1)
            RDFTriple shapeMinLengthConstraint = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.MIN_LENGTH).FirstOrDefault();
            if (shapeMinLengthConstraint?.Object is RDFTypedLiteral shaclMinLengthConstraintLiteral
                  && shaclMinLengthConstraintLiteral.Datatype.ToString().Equals(RDFVocabulary.XSD.INTEGER.ToString()))
                shape.AddConstraint(new RDFMinLengthConstraint(int.Parse(shaclMinLengthConstraintLiteral.Value)));

            //sh:node (accepted occurrences: N)
            foreach (RDFTriple shapeNodeConstraint in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.NODE)
                                                                     .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
                shape.AddConstraint(new RDFNodeConstraint((RDFResource)shapeNodeConstraint.Object));

            //sh:nodeKind (accepted occurrences: 1)
            RDFTriple shapeNodeKindConstraint = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.NODE_KIND).FirstOrDefault();
            if (shapeNodeKindConstraint?.Object.Equals(RDFVocabulary.SHACL.BLANK_NODE) ?? false)
                shape.AddConstraint(new RDFNodeKindConstraint(RDFValidationEnums.RDFNodeKinds.BlankNode));
            else if (shapeNodeKindConstraint?.Object.Equals(RDFVocabulary.SHACL.BLANK_NODE_OR_IRI) ?? false)
                shape.AddConstraint(new RDFNodeKindConstraint(RDFValidationEnums.RDFNodeKinds.BlankNodeOrIRI));
            else if (shapeNodeKindConstraint?.Object.Equals(RDFVocabulary.SHACL.BLANK_NODE_OR_LITERAL) ?? false)
                shape.AddConstraint(new RDFNodeKindConstraint(RDFValidationEnums.RDFNodeKinds.BlankNodeOrLiteral));
            else if (shapeNodeKindConstraint?.Object.Equals(RDFVocabulary.SHACL.IRI) ?? false)
                shape.AddConstraint(new RDFNodeKindConstraint(RDFValidationEnums.RDFNodeKinds.IRI));
            else if (shapeNodeKindConstraint?.Object.Equals(RDFVocabulary.SHACL.IRI_OR_LITERAL) ?? false)
                shape.AddConstraint(new RDFNodeKindConstraint(RDFValidationEnums.RDFNodeKinds.IRIOrLiteral));
            else if (shapeNodeKindConstraint?.Object.Equals(RDFVocabulary.SHACL.LITERAL) ?? false)
                shape.AddConstraint(new RDFNodeKindConstraint(RDFValidationEnums.RDFNodeKinds.Literal));

            //sh:not (accepted occurrences: N)
            foreach (RDFTriple shapeNotConstraint in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.NOT)
                                                                    .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
                shape.AddConstraint(new RDFNotConstraint((RDFResource)shapeNotConstraint.Object));

            //sh:or (accepted occurrences: N)
            foreach (RDFTriple shapeOrConstraint in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.OR)
                                                                   .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
            {
                RDFOrConstraint orConstraint = new RDFOrConstraint();
                RDFCollection orConstraintCollection = RDFModelUtilities.DeserializeCollectionFromGraph(graph, (RDFResource)shapeOrConstraint.Object, RDFModelEnums.RDFTripleFlavors.SPO);
                orConstraintCollection.Items.ForEach(item => orConstraint.AddShape((RDFResource)item));
                shape.AddConstraint(orConstraint);
            }

            //sh:pattern (accepted occurrences: 1)
            //RDF 1.1: a simple literal is an xsd:string literal, so the usual Turtle "^ok$" is a pattern as much as "^ok$"^^xsd:string
            RDFTriple shapePatternConstraint = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.PATTERN).FirstOrDefault();
            if (shapePatternConstraint?.Object is RDFLiteral shapePatternConstraintLiteral
                  && (shapePatternConstraintLiteral is RDFPlainLiteral shapePatternPlainLiteral ? !shapePatternPlainLiteral.HasLanguage()
                                                                                               : ((RDFTypedLiteral)shapePatternConstraintLiteral).Datatype.TargetDatatype == RDFModelEnums.RDFDatatypes.XSD_STRING))
            {
                //sh:flags (accepted occurrences: 1), a simple literal or an xsd:string literal as sh:pattern
                RegexOptions regexOptions = RegexOptions.None;
                RDFTriple shapeFlagsConstraint = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.FLAGS).FirstOrDefault();
                if (shapeFlagsConstraint?.Object is RDFLiteral shapeFlagsConstraintLiteral
                      && (shapeFlagsConstraintLiteral is RDFPlainLiteral shapeFlagsPlainLiteral ? !shapeFlagsPlainLiteral.HasLanguage()
                                                                                             : ((RDFTypedLiteral)shapeFlagsConstraintLiteral).Datatype.TargetDatatype == RDFModelEnums.RDFDatatypes.XSD_STRING))
                {
                    if (shapeFlagsConstraintLiteral.Value.Contains('i'))
                        regexOptions |= RegexOptions.IgnoreCase;
                    if (shapeFlagsConstraintLiteral.Value.Contains('s'))
                        regexOptions |= RegexOptions.Singleline;
                    if (shapeFlagsConstraintLiteral.Value.Contains('m'))
                        regexOptions |= RegexOptions.Multiline;
                    if (shapeFlagsConstraintLiteral.Value.Contains('x'))
                        regexOptions |= RegexOptions.IgnorePatternWhitespace;
                }
                shape.AddConstraint(new RDFPatternConstraint(new Regex(shapePatternConstraintLiteral.Value, regexOptions)));
            }

            //sh:property (accepted occurrences: N)
            foreach (RDFTriple shapePropertyConstraint in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.PROPERTY)
                                                                         .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
                shape.AddConstraint(new RDFPropertyConstraint((RDFResource)shapePropertyConstraint.Object));

            //sh:qualifiedValueShape (accepted occurrences: 1)
            RDFTriple shapeQualifiedValueConstraint = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.QUALIFIED_VALUE_SHAPE).FirstOrDefault();
            if (shapeQualifiedValueConstraint?.Object is RDFResource qualifiedValueShapeUri)
            {
                //sh:qualifiedMinCount (accepted occurrences: 1)
                int? qualifiedMinCountValue = null;
                RDFTriple shapeQualifiedMinCountConstraint = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.QUALIFIED_MIN_COUNT).FirstOrDefault();
                if (shapeQualifiedMinCountConstraint?.Object is RDFTypedLiteral shapeQualifiedMinCountConstraintLiteral
                      && shapeQualifiedMinCountConstraintLiteral.Datatype.ToString().Equals(RDFVocabulary.XSD.INTEGER.ToString()))
                    qualifiedMinCountValue = int.Parse(shapeQualifiedMinCountConstraintLiteral.Value);

                //sh:qualifiedMaxCount (accepted occurrences: 1)
                int? qualifiedMaxCountValue = null;
                RDFTriple shapeQualifiedMaxCountConstraint = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.QUALIFIED_MAX_COUNT).FirstOrDefault();
                if (shapeQualifiedMaxCountConstraint?.Object is RDFTypedLiteral shapeQualifiedMaxCountConstraintLiteral
                      && shapeQualifiedMaxCountConstraintLiteral.Datatype.ToString().Equals(RDFVocabulary.XSD.INTEGER.ToString()))
                    qualifiedMaxCountValue = int.Parse(shapeQualifiedMaxCountConstraintLiteral.Value);

                //sh:qualifiedValueShapesDisjoint (accepted occurrences: 1)
                bool qualifiedValueShapesDisjointValue = false;
                RDFTriple shapeQualifiedValueShapesDisjointConstraint = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.QUALIFIED_VALUE_SHAPES_DISJOINT).FirstOrDefault();
                if (shapeQualifiedValueShapesDisjointConstraint?.Object is RDFTypedLiteral shapeQualifiedValueShapesDisjointConstraintLiteral
                      && shapeQualifiedValueShapesDisjointConstraintLiteral.HasBooleanDatatype())
                    qualifiedValueShapesDisjointValue = bool.Parse(shapeQualifiedValueShapesDisjointConstraintLiteral.Value);

                shape.AddConstraint(new RDFQualifiedValueShapeConstraint(qualifiedValueShapeUri, qualifiedMinCountValue, qualifiedMaxCountValue, qualifiedValueShapesDisjointValue));
            }

            //sh:uniqueLang (accepted occurrences: 1)
            RDFTriple shapeUniqueLangConstraint = shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.UNIQUE_LANG).FirstOrDefault();
            if (shapeUniqueLangConstraint?.Object is RDFTypedLiteral shapeUniqueLangConstraintLiteral
                  && shapeUniqueLangConstraintLiteral.HasBooleanDatatype())
                shape.AddConstraint(new RDFUniqueLangConstraint(bool.Parse(shapeUniqueLangConstraintLiteral.Value)));

            //sh:xone (accepted occurrences: N)
            foreach (RDFTriple shapeXoneConstraint in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.XONE)
                                                                     .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
            {
                RDFXoneConstraint xoneConstraint = new RDFXoneConstraint();
                //A shape listed twice in sh:xone counts twice, so the list keeps its repeated items
                RDFCollection xoneConstraintCollection = RDFModelUtilities.DeserializeCollectionFromGraph(graph, (RDFResource)shapeXoneConstraint.Object, RDFModelEnums.RDFTripleFlavors.SPO, true);
                xoneConstraintCollection.Items.ForEach(item => xoneConstraint.AddShape((RDFResource)item));
                shape.AddConstraint(xoneConstraint);
            }

            //sh:sparql (accepted occurrences: N)
            foreach (RDFTriple shapeSparqlConstraint in shapeDefinition.SelectTriples(p: RDFVocabulary.SHACL.SPARQL)
                                                                       .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
            {
                //The sh:sparql object needs no sh:SPARQLConstraint type (SHACL 5.2): it only has to carry an sh:select query
                RDFGraph sparqlConstraintDefinition = graph[s: (RDFResource)shapeSparqlConstraint.Object];
                RDFSelectQuery sparqlConstraintQuery = DetectSPARQLSelectQuery(graph, sparqlConstraintDefinition, (shape as RDFPropertyShape)?.Path);
                if (sparqlConstraintQuery != null)
                {
                    //The constraint keeps the identity of its sh:sparql node: results name it as sh:sourceConstraint
                    //and the shape written back to RDF keeps the same node
                    RDFSPARQLConstraint sparqlConstraint = new RDFSPARQLConstraint(sparqlConstraintQuery);
                    sparqlConstraint.URI = ((RDFResource)shapeSparqlConstraint.Object).URI;
                    //The sh:message of the sh:sparql node explains its own violations (SHACL 5.3.2)
                    foreach (RDFTriple sparqlConstraintMessage in sparqlConstraintDefinition.SelectTriples(p: RDFVocabulary.SHACL.MESSAGE)
                                                                                            .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPL))
                        sparqlConstraint.AddMessage((RDFLiteral)sparqlConstraintMessage.Object);
                    shape.AddConstraint(sparqlConstraint);
                }
            }
        }

        /// <summary>
        /// Parses the sh:select query of the given SHACL-SPARQL definition, giving it the prefixes declared through sh:prefixes
        /// </summary>
        private static RDFSelectQuery DetectSPARQLSelectQuery(RDFGraph graph, RDFGraph sparqlDefinition, RDFPropertyPath shapePath=null)
        {
            //The query text is the sh:select literal: a definition without it has no query to run
            RDFTriple sparqlSelect = sparqlDefinition.SelectTriples(p: RDFVocabulary.SHACL.SELECT)
                                                     .FirstOrDefault(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPL);
            if (sparqlSelect == null)
                return null;

            //SHACL 5.2.1: the query may use prefixed names without declaring them, because the shapes graph declares them
            //as sh:prefix/sh:namespace pairs under the sh:declare of the sh:prefixes values; they are prepended as PREFIX lines,
            //so that a PREFIX written in the query comes later and still wins for its own label
            StringBuilder sparqlText = new StringBuilder();
            foreach (RDFTriple sparqlPrefixes in sparqlDefinition.SelectTriples(p: RDFVocabulary.SHACL.PREFIXES)
                                                                 .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
            {
                //The sh:prefixes value is the node that groups the declarations, often the IRI of the shapes graph itself
                foreach (RDFTriple prefixesDeclare in graph.SelectTriples(s: (RDFResource)sparqlPrefixes.Object, p: RDFVocabulary.SHACL.DECLARE)
                                                           .Where(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO))
                {
                    //Each declaration binds one label to one namespace, both written as literals
                    RDFGraph prefixDeclaration = graph[s: (RDFResource)prefixesDeclare.Object];
                    RDFTriple declarationPrefix = prefixDeclaration.SelectTriples(p: RDFVocabulary.SHACL.PREFIX_PROPERTY)
                                                                   .FirstOrDefault(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPL);
                    RDFTriple declarationNamespace = prefixDeclaration.SelectTriples(p: RDFVocabulary.SHACL.NAMESPACE)
                                                                      .FirstOrDefault(t => t.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPL);

                    //A declaration missing its label or its namespace binds nothing, so it gives no PREFIX line
                    if (declarationPrefix != null && declarationNamespace != null)
                        sparqlText.Append("PREFIX ")
                                  .Append(((RDFLiteral)declarationPrefix.Object).Value)
                                  .Append(": <")
                                  .Append(((RDFLiteral)declarationNamespace.Object).Value)
                                  .AppendLine(">");
                }
            }

            //The query as the shape author wrote it
            string sparqlSelectText = ((RDFLiteral)sparqlSelect.Object).Value;
            //SHACL 5.3: in a property shape $PATH stands for the path of the shape, written into the text before parsing
            if (shapePath != null)
            {
                //The path in SPARQL surface syntax, with full IRIs because the query may not declare the prefixes of the shapes graph
                string shapePathText = RDFQueryPrinter.PrintPathStep(shapePath.StepThree, RDFModelUtilities.EmptyNamespaceList);
                //Every $PATH becomes that text verbatim: an IRI of the path may contain "$", which must not be read as a group reference
                sparqlSelectText = RDFShims.SHACLPathVariableRegex.Value.Replace(sparqlSelectText, pathVariable => shapePathText);
            }
            //The declared prefixes stay on the parsed query, so its sh:select written back by ToGraph needs no sh:prefixes
            sparqlText.Append(sparqlSelectText);
            return RDFSelectQuery.FromString(sparqlText.ToString());
        }
        
        /// <summary>
        /// Detects the path rooted at the given node
        /// </summary>
        private static RDFPropertyPath DetectShapePath(RDFGraph graph, RDFResource node)
            => new RDFPropertyPath(new RDFVariable("?START"), new RDFVariable("?END"))
                    .AddStep(DetectShapePathStep(graph, node));

        /// <summary>
        /// Detects a single node of the path definition, turning it into the equivalent path step
        /// </summary>
        private static RDFPropertyPathStep DetectShapePathStep(RDFGraph graph, RDFResource node)
        {
            //A bare predicate IRI is a plain Link
            if (!node.IsBlank)
                return RDFPropertyPathStep.Link(node);

            RDFGraph pathDefinition = graph[s: node];

            //sh:inversePath O -> ^(...)
            if (pathDefinition.SelectTriples(p: RDFVocabulary.SHACL.INVERSE_PATH).FirstOrDefault()?.Object is RDFResource inversePathObject)
                return DetectShapePathStep(graph, inversePathObject).Inverse();

            //sh:zeroOrMorePath O -> (...)*
            if (pathDefinition.SelectTriples(p: RDFVocabulary.SHACL.ZERO_OR_MORE_PATH).FirstOrDefault()?.Object is RDFResource zeroOrMorePathObject)
                return DetectShapePathStep(graph, zeroOrMorePathObject).ZeroOrMore();

            //sh:oneOrMorePath O -> (...)+
            if (pathDefinition.SelectTriples(p: RDFVocabulary.SHACL.ONE_OR_MORE_PATH).FirstOrDefault()?.Object is RDFResource oneOrMorePathObject)
                return DetectShapePathStep(graph, oneOrMorePathObject).OneOrMore();

            //sh:zeroOrOnePath O -> (...)?
            if (pathDefinition.SelectTriples(p: RDFVocabulary.SHACL.ZERO_OR_ONE_PATH).FirstOrDefault()?.Object is RDFResource zeroOrOnePathObject)
                return DetectShapePathStep(graph, zeroOrOnePathObject).ZeroOrOne();

            //sh:alternativePath L -> (...|...)
            if (pathDefinition.SelectTriples(p: RDFVocabulary.SHACL.ALTERNATIVE_PATH).FirstOrDefault()?.Object is RDFResource alternativePathObject)
            {
                RDFCollection alternativeList = RDFModelUtilities.DeserializeCollectionFromGraph(graph, alternativePathObject, RDFModelEnums.RDFTripleFlavors.SPO);
                return RDFPropertyPathStep.Alternative(alternativeList.Items.OfType<RDFResource>()
                                                                                  .Select(item => DetectShapePathStep(graph, item))
                                                                                  .ToList());
            }

            //Otherwise the node is an rdf:List (sequence) -> P1/P2/...: a repeated step is another hop
            //along the same property, as ( ex:parent ex:parent ) walks to the grandparent
            RDFCollection sequenceList = RDFModelUtilities.DeserializeCollectionFromGraph(graph, node, RDFModelEnums.RDFTripleFlavors.SPO, true);
            List<RDFPropertyPathStep> sequenceSteps = sequenceList.Items.OfType<RDFResource>()
                                                                              .Select(item => DetectShapePathStep(graph, item))
                                                                              .ToList();
            return sequenceSteps.Count == 1 ? sequenceSteps[0] : RDFPropertyPathStep.Sequence(sequenceSteps);
        }
        #endregion

        #region Serialization
        /// <summary>
        /// Builds the single-predicate property path equivalent to the given predicate IRI: this is the
        /// bare-predicate result path reported by SHACL-SPARQL and closed-shape constraints (a single violating
        /// predicate, not a property shape's path). Returns null when the IRI is null.
        /// </summary>
        internal static RDFPropertyPath SinglePredicatePath(RDFResource predicate)
            => predicate != null
                ? new RDFPropertyPath(new RDFVariable("?START"), new RDFVariable("?END"))
                        .AddStep(RDFPropertyPathStep.Link(predicate))
                : null;

        /// <summary>
        /// Serializes the given path step into RDF, returning its path node (the bare predicate IRI for
        /// a plain single predicate, otherwise the blank node rooting the structure) and adding the structure triples
        /// to the given graph.
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        internal static RDFResource SerializeShapePath(RDFGraph graph, RDFPropertyPathStep step)
        {
            #region Utilities
            //Builds the rdf:List of the SHACL path nodes of the given children, returning the list head
            RDFResource SerializeShaclPathList(List<RDFPropertyPathStep> pathSteps)
            {
                //A step written twice stays twice: ( ex:parent ex:parent ) must not shrink to the parent
                RDFCollection pathNodes = new RDFCollection(RDFModelEnums.RDFItemTypes.Resource, true);
                pathSteps.ForEach(pathStep => pathNodes.AddItem(SerializeShapePath(graph, pathStep)));
                graph.AddCollection(pathNodes);
                return pathNodes.ReificationSubject;
            }
            
            //Wraps the given inner path node in a fresh blank node carrying the given SHACL path predicate
            RDFResource WrapShaclPath(RDFResource shaclPathPredicate, RDFResource innerPathNode)
            {
                RDFResource wrapperNode = new RDFResource();
                graph.AddTriple(new RDFTriple(wrapperNode, shaclPathPredicate, innerPathNode));
                return wrapperNode;
            }
            #endregion

            //Undecorated core (the node kind)
            RDFResource pathNode;
            switch (step.Kind)
            {
                //A single predicate: the path node is the bare IRI
                case RDFQueryEnums.RDFPropertyPathStepKinds.Link:
                    pathNode = step.Property;
                    break;

                //A sequence P1/P2/...: the path node is the rdf:List of the child path nodes
                case RDFQueryEnums.RDFPropertyPathStepKinds.Sequence:
                    pathNode = SerializeShaclPathList(step.Children);
                    break;

                //An alternative P1|P2|...: bnode sh:alternativePath -> rdf:List of the child path nodes
                case RDFQueryEnums.RDFPropertyPathStepKinds.Alternative:
                    pathNode = new RDFResource();
                    graph.AddTriple(new RDFTriple(pathNode, RDFVocabulary.SHACL.ALTERNATIVE_PATH, SerializeShaclPathList(step.Children)));
                    break;

                //A negated property set has no SHACL representation (SHACL paths do not include negation)
                default:
                    throw new RDFModelException("Cannot serialize SHACL property path because it contains a negated property set, which is not representable in SHACL.");
            }

            //Cardinality decoration: ?/+/* -> bnode sh:zeroOrOnePath/oneOrMorePath/zeroOrMorePath
            switch (step.Cardinality)
            {
                case RDFQueryEnums.RDFPropertyPathStepCardinalities.ZeroOrOne:
                    pathNode = WrapShaclPath(RDFVocabulary.SHACL.ZERO_OR_ONE_PATH, pathNode);
                    break;
                case RDFQueryEnums.RDFPropertyPathStepCardinalities.OneOrMore:
                    pathNode = WrapShaclPath(RDFVocabulary.SHACL.ONE_OR_MORE_PATH, pathNode);
                    break;
                case RDFQueryEnums.RDFPropertyPathStepCardinalities.ZeroOrMore:
                    pathNode = WrapShaclPath(RDFVocabulary.SHACL.ZERO_OR_MORE_PATH, pathNode);
                    break;
            }

            //Inverse decoration: ^ -> bnode sh:inversePath
            if (step.IsInverse)
                pathNode = WrapShaclPath(RDFVocabulary.SHACL.INVERSE_PATH, pathNode);

            return pathNode;
        }
        #endregion
    }
}