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

namespace RDFSharp.Model
{
    /// <summary>
    /// RDFTargetNode represents a SHACL target of type "Node" within a shape.
    /// </summary>
    public sealed class RDFTargetNode : RDFTarget
    {
        #region Properties
        /// <summary>
        /// Indicates the literal targeted by this node target, in place of a resource (SHACL 2.1.3.1)
        /// </summary>
        public RDFLiteral TargetLiteral { get; internal set; }
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a node target on the given resource
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public RDFTargetNode(RDFResource targetResource)
            => TargetValue = targetResource ?? throw new RDFModelException("Cannot create RDFTargetNode because given \"targetResource\" parameter is null.");

        /// <summary>
        /// Builds a node target on the given literal
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public RDFTargetNode(RDFLiteral targetLiteral)
            => TargetLiteral = targetLiteral ?? throw new RDFModelException("Cannot create RDFTargetNode because given \"targetLiteral\" parameter is null.");
        #endregion

        #region Methods
        /// <summary>
        /// Gets a graph representation of this target
        /// </summary>
        internal override RDFGraph ToRDFGraph(RDFShape shape)
        {
            RDFGraph result = new RDFGraph();

            //sh:targetNode
            if (shape != null)
                result.AddTriple(TargetLiteral != null ? new RDFTriple(shape, RDFVocabulary.SHACL.TARGET_NODE, TargetLiteral)
                                                       : new RDFTriple(shape, RDFVocabulary.SHACL.TARGET_NODE, TargetValue));

            return result;
        }
        #endregion
    }
}