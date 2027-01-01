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
using System.IO;
using System.Linq;
using System.Xml;

namespace RDFSharp.Model
{
    /// <summary>
    /// RDFXml is responsible for managing serialization to and from XML data format.
    /// </summary>
    internal static class RDFXml
    {
        #region Methods

        #region Write
        /// <summary>
        /// Serializes the given graph to the given filepath using XML data format.
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        internal static void Serialize(RDFGraph graph, string filepath)
            => Serialize(graph, new FileStream(filepath, FileMode.Create));

        /// <summary>
        /// Serializes the given graph to the given stream using XML data format.
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        internal static void Serialize(RDFGraph graph, Stream outputStream)
        {
            try
            {
                #region serialize
                XmlWriterSettings rdfxmlSettings = new XmlWriterSettings
                {
                    Encoding = RDFModelUtilities.UTF8_NoBOM,
                    Indent = true,
                    NewLineChars = Environment.NewLine,
                    NamespaceHandling = NamespaceHandling.OmitDuplicates,
                    CloseOutput = true
                };
                using (XmlWriter rdfxmlWriter = XmlWriter.Create(outputStream, rdfxmlSettings))
                {
                    //rdfDoc acts as a DOM node factory only. We never grow its tree:
                    //each subject is built as a detached subtree and immediately written
                    //to rdfxmlWriter via WriteTo, so the heap holds at most one subject's
                    //DOM at a time instead of the full graph's serialised XML.
                    XmlDocument rdfDoc = new XmlDocument();

                    #region xmlDecl + rdf:RDF open
                    rdfxmlWriter.WriteStartDocument();
                    rdfxmlWriter.WriteStartElement("rdf", "RDF", RDFVocabulary.RDF.BASE_URI);

                    #region prefixes
                    //Write the prefixes (except for "rdf" and "base")
                    List<RDFNamespace> autoNamespaces = GetAutomaticNamespaces(graph);
                    foreach (RDFNamespace ns in RDFModelUtilities.GetGraphNamespaces(graph).Union(autoNamespaces))
                    {
                        if (!string.Equals(ns.NamespacePrefix, "rdf", StringComparison.OrdinalIgnoreCase)
                             && !string.Equals(ns.NamespacePrefix, "base", StringComparison.OrdinalIgnoreCase))
                        {
                            rdfxmlWriter.WriteAttributeString("xmlns", ns.NamespacePrefix, null, ns.ToString());
                        }
                    }
                    //Write the graph's base uri to resolve eventual relative #IDs
                    rdfxmlWriter.WriteAttributeString("xml", "base", null, graph.Context.OriginalString);
                    #endregion

                    #region containers/collections
                    RDFGraph rdfType = graph[p:RDFVocabulary.RDF.TYPE];
                    RDFGraph rdfFirst = graph[p:RDFVocabulary.RDF.FIRST];
                    RDFGraph rdfRest = graph[p:RDFVocabulary.RDF.REST];

                    //Use the existing object index to answer "is X used as object somewhere?"
                    //in O(1) instead of scanning the whole hashes dictionary per candidate.
                    Dictionary<long, HashSet<long>> idxObjects = graph.Index.IDXObjects;

                    //Fetch data describing containers of the graph (indexed by subject hash for O(1) lookup)
                    var containersXML = new Dictionary<long, XmlNode>();
                    var containers = rdfType.SelectTriples(o:RDFVocabulary.RDF.ALT)
                                            .Union(rdfType.SelectTriples(o:RDFVocabulary.RDF.BAG))
                                            .Union(rdfType.SelectTriples(o:RDFVocabulary.RDF.SEQ))
                                            .Select(t => new
                                            {
                                                ContainerUri = (RDFResource)t.Subject,
                                                ContainerType = t.Object.Equals(RDFVocabulary.RDF.ALT) ? RDFModelEnums.RDFContainerTypes.Alt :
                                                                t.Object.Equals(RDFVocabulary.RDF.BAG) ? RDFModelEnums.RDFContainerTypes.Bag :
                                                                                                         RDFModelEnums.RDFContainerTypes.Seq,
                                                IsFloatingContainer = CheckIfFloatingContainer((RDFResource)t.Subject, graph)
                                            })
                                            .ToDictionary(c => c.ContainerUri.PatternMemberID);

                    //Fetch data describing collections of the graph (indexed by subject hash for O(1) lookup)
                    var collections = rdfType.SelectTriples(o:RDFVocabulary.RDF.LIST)
                                             .Select(t => new
                                             {
                                                 CollectionUri = (RDFResource)t.Subject,
                                                 CollectionValue = rdfFirst.SelectTriples(s:(RDFResource)t.Subject)
                                                                           .FirstOrDefault()?.Object,
                                                 CollectionNext = rdfRest.SelectTriples(s:(RDFResource)t.Subject)
                                                                         .FirstOrDefault()?.Object,
                                                 IsFloatingCollection = !idxObjects.ContainsKey(t.Subject.PatternMemberID),
                                                 HasAllResourceItems = RDFModelUtilities.DeserializeCollectionFromGraph(graph, (RDFResource)t.Subject, RDFModelEnums.RDFTripleFlavors.SPO, true)
                                                                                        .Items.TrueForAll(collItem => collItem is RDFResource)
                                             })
                                             .ToDictionary(c => c.CollectionUri.PatternMemberID);
                    #endregion

                    #region linq
                    //Pre-compute the set of container subject strings so OrderByDescending
                    //can answer "is this group key a container subject?" in O(1) instead of
                    //scanning the containers list on every comparison.
                    HashSet<string> containerSubjectStrings = containers.Count == 0
                        ? null
                        : new HashSet<string>(containers.Values.Select(c => c.ContainerUri.ToString()));

                    //Group the graph's triples by subject (containers must be handled first)
                    var triplesGroupedBySubject = graph.GroupBy(x => x.Subject.ToString())
                                                       .OrderByDescending(x => containerSubjectStrings != null && containerSubjectStrings.Contains(x.Key));
                    #endregion

                    #region graph
                    //Iterate over the calculated groups
                    foreach (IGrouping<string, RDFTriple> triplesGroup in triplesGroupedBySubject)
                    {
                        #region subject
                        //Check if the current subject is a container/collection and it is not floating: if so,
                        //it must be serialized in abbreviated RDF/XML syntax instead of "rdf:Description"
                        XmlNode subjNode = null;
                        string subj = triplesGroup.Key;
                        long subjHash = RDFModelUtilities.CreateHash(subj);
                        containers.TryGetValue(subjHash, out var subjContainer);
                        collections.TryGetValue(subjHash, out var subjCollection);

                        //It is a container subject and it is not floating => add it to the containersXML pool
                        if (subjContainer?.IsFloatingContainer == false)
                        {
                            switch (subjContainer.ContainerType)
                            {
                                case RDFModelEnums.RDFContainerTypes.Bag:
                                    subjNode = rdfDoc.CreateNode(XmlNodeType.Element, "rdf:Bag", RDFVocabulary.RDF.BASE_URI);
                                    break;
                                case RDFModelEnums.RDFContainerTypes.Seq:
                                    subjNode = rdfDoc.CreateNode(XmlNodeType.Element, "rdf:Seq", RDFVocabulary.RDF.BASE_URI);
                                    break;
                                case RDFModelEnums.RDFContainerTypes.Alt:
                                    subjNode = rdfDoc.CreateNode(XmlNodeType.Element, "rdf:Alt", RDFVocabulary.RDF.BASE_URI);
                                    break;
                            }
                            containersXML.Add(subjHash, subjNode);
                        }

                        //It is a collection subject of resources and it is not floating => do not append its triples because
                        //we will reconstruct the collection later and append it as "rdf:parseType=Collection"
                        else if (subjCollection?.IsFloatingCollection == false && subjCollection.HasAllResourceItems)
                        {
                            continue;
                        }

                        //It is a traditional subject
                        else
                        {
                            subjNode = rdfDoc.CreateNode(XmlNodeType.Element, "rdf:Description", RDFVocabulary.RDF.BASE_URI);
                            //<rdf:Description rdf:nodeID="blankID">
                            XmlAttribute subjNodeDesc;
                            XmlText subjNodeDescText;
                            if (triplesGroup.Key.StartsWith("bnode:", StringComparison.OrdinalIgnoreCase))
                            {
                                subjNodeDescText = rdfDoc.CreateTextNode(triplesGroup.Key.Substring(6));
                                subjNodeDesc = rdfDoc.CreateAttribute("rdf:nodeID", RDFVocabulary.RDF.BASE_URI);
                            }
                            //<rdf:Description rdf:about="subjURI">
                            else
                            {
                                subjNodeDescText = rdfDoc.CreateTextNode(triplesGroup.Key);
                                subjNodeDesc = rdfDoc.CreateAttribute("rdf:about", RDFVocabulary.RDF.BASE_URI);
                            }
                            subjNodeDesc.AppendChild(subjNodeDescText);
                            subjNode.Attributes.Append(subjNodeDesc);
                        }
                        #endregion

                        #region predObjList
                        //Iterate the triples of the current group
                        foreach (RDFTriple triple in triplesGroup)
                            //Do not append the triple if it is "SUBJECT rdf:type rdf:[Bag|Seq|Alt]"
                            if (!(triple.Predicate.Equals(RDFVocabulary.RDF.TYPE) &&
                                  (string.Equals(subjNode.Name, "rdf:Bag", StringComparison.OrdinalIgnoreCase)
                                   || string.Equals(subjNode.Name, "rdf:Seq", StringComparison.OrdinalIgnoreCase)
                                   || string.Equals(subjNode.Name, "rdf:Alt", StringComparison.OrdinalIgnoreCase))))
                            {
                                #region predicate
                                string predString = triple.Predicate.ToString();
                                //"<predPREF:predURI"
                                RDFNamespace predNS = RDFNamespaceRegister.GetByUri(predString) ?? GenerateNamespace(predString, false);
                                string predNSString = predNS.ToString();
                                string effectivePrefix = predNS.NamespacePrefix.Equals("autoNS", StringComparison.OrdinalIgnoreCase)
                                    ? autoNamespaces.Find(ns => ns.NamespaceUri.Equals(predNS.NamespaceUri)).NamespacePrefix
                                    : predNS.NamespacePrefix;
                                //predNS is, by construction of GenerateNamespace, a prefix of predString; substitute
                                //the leading namespace span without the full-string Replace scan.
                                string predUri = (predString.StartsWith(predNSString, StringComparison.Ordinal)
                                        ? string.Concat(effectivePrefix, ":", predString.Substring(predNSString.Length))
                                        : predString.Replace(predNSString, $"{effectivePrefix}:"))
                                    .Replace(":#", ":")
                                    .TrimEnd(':', '/');
                                try
                                {
                                    _ = new RDFTypedLiteral(predUri, RDFModelEnums.RDFDatatypes.XSD_QNAME);
                                }
                                catch
                                {
                                    throw new RDFModelException($"found '{predUri}' predicate which cannot be abbreviated to a valid QName");
                                }
                                XmlNode predNode = rdfDoc.CreateNode(XmlNodeType.Element, predUri, predNS.ToString());
                                #endregion

                                #region object
                                if (triple.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO)
                                {
                                    long objHash = ((RDFResource)triple.Object).PatternMemberID;
                                    containers.TryGetValue(objHash, out var containerObj);
                                    collections.TryGetValue(objHash, out var collectionObj);

                                    //Object is a container subject and it is not floating => append its node saved in containersXML
                                    if (containerObj?.IsFloatingContainer == false)
                                    {
                                        predNode.AppendChild(containersXML[containerObj.ContainerUri.PatternMemberID]);
                                    }

                                    //Object is a collection subject of resources and it is not floating => append its "rdf:parseType=Collection" representation
                                    else if (collectionObj?.IsFloatingCollection == false && collectionObj.HasAllResourceItems)
                                    {
                                        //Append "rdf:parseType=Collection" attribute
                                        XmlAttribute rdfParseType = rdfDoc.CreateAttribute("rdf:parseType", RDFVocabulary.RDF.BASE_URI);
                                        XmlText rdfParseTypeText = rdfDoc.CreateTextNode("Collection");
                                        rdfParseType.AppendChild(rdfParseTypeText);
                                        predNode.Attributes.Append(rdfParseType);

                                        //Append "rdf:parseType=Collection" elements
                                        bool nilFound = false;
                                        RDFResource currentCollItem = (RDFResource)triple.Object;
                                        List<XmlNode> collElements = new List<XmlNode>();
                                        while (!nilFound)
                                        {
                                            collections.TryGetValue(currentCollItem.PatternMemberID, out var collElement);
                                            //Having already written as many items as the cells of the graph means that the collection is cyclic
                                            if (collElement?.CollectionValue == null || collElement.CollectionNext == null || collElements.Count == collections.Count)
                                                throw new RDFModelException($"Collection having '{currentCollItem}' as subject is not well-formed. Please check presence of its 'rdf:type/rdf:first/rdf:rest' triples.");

                                            XmlNode collElementToAppend = rdfDoc.CreateNode(XmlNodeType.Element, "rdf:Description", RDFVocabulary.RDF.BASE_URI);
                                            XmlAttribute collElementAttr;
                                            XmlText collElementAttrText;
                                            string collValueString = collElement.CollectionValue.ToString();
                                            if (collValueString.StartsWith("bnode:", StringComparison.OrdinalIgnoreCase))
                                            {
                                                collElementAttrText = rdfDoc.CreateTextNode(collValueString.Substring(6));
                                                collElementAttr = rdfDoc.CreateAttribute("rdf:nodeID", RDFVocabulary.RDF.BASE_URI);
                                            }
                                            else
                                            {
                                                collElementAttrText = rdfDoc.CreateTextNode(collValueString);
                                                collElementAttr = rdfDoc.CreateAttribute("rdf:about", RDFVocabulary.RDF.BASE_URI);
                                            }
                                            collElementAttr.AppendChild(collElementAttrText);
                                            collElementToAppend.Attributes.Append(collElementAttr);
                                            collElements.Add(collElementToAppend);

                                            //Verify if this is the last element of the collection (pointing to next="rdf:nil")
                                            if (collElement.CollectionNext.Equals(RDFVocabulary.RDF.NIL))
                                                nilFound = true;
                                            else
                                                currentCollItem = (RDFResource)collElement.CollectionNext;
                                        }
                                        collElements.ForEach(c => predNode.AppendChild(c));
                                    }

                                    //Object is traditional
                                    else
                                    {
                                        string objString = triple.Object.ToString();
                                        XmlAttribute predNodeDesc;
                                        XmlText predNodeDescText;
                                        //  rdf:nodeID="blankID">
                                        if (objString.StartsWith("bnode:", StringComparison.OrdinalIgnoreCase))
                                        {
                                            predNodeDescText = rdfDoc.CreateTextNode(objString.Substring(6));
                                            predNodeDesc = rdfDoc.CreateAttribute("rdf:nodeID", RDFVocabulary.RDF.BASE_URI);
                                        }
                                        //  rdf:resource="objURI">
                                        else
                                        {
                                            predNodeDescText = rdfDoc.CreateTextNode(objString);
                                            predNodeDesc = rdfDoc.CreateAttribute("rdf:resource", RDFVocabulary.RDF.BASE_URI);
                                        }
                                        predNodeDesc.AppendChild(predNodeDescText);
                                        predNode.Attributes.Append(predNodeDesc);
                                    }
                                }
                                #endregion

                                #region literal
                                else
                                {
                                    #region plain literal
                                    if (triple.Object is RDFPlainLiteral plitObj)
                                    {
                                        //  xml:lang="plitLANG">
                                        if (plitObj.HasLanguage())
                                        {
                                            XmlAttribute plainLiteralLangNodeDesc = rdfDoc.CreateAttribute("xml:lang", RDFVocabulary.XML.BASE_URI);
                                            XmlText plainLiteralLangNodeDescText = rdfDoc.CreateTextNode(plitObj.Language);
                                            plainLiteralLangNodeDesc.AppendChild(plainLiteralLangNodeDescText);
                                            predNode.Attributes.Append(plainLiteralLangNodeDesc);
                                        }
                                    }
                                    #endregion

                                    #region typed literal
                                    //  rdf:datatype="tlitURI">
                                    else
                                    {
                                        RDFTypedLiteral tLit = (RDFTypedLiteral)triple.Object;
                                        XmlAttribute typedLiteralNodeDesc = rdfDoc.CreateAttribute("rdf:datatype", RDFVocabulary.RDF.BASE_URI);
                                        XmlText typedLiteralNodeDescText = rdfDoc.CreateTextNode(tLit.Datatype.URI.OriginalString);
                                        typedLiteralNodeDesc.AppendChild(typedLiteralNodeDescText);
                                        predNode.Attributes.Append(typedLiteralNodeDesc);
                                    }
                                    #endregion

                                    //litVALUE</predPREF:predURI>"
                                    XmlText litNodeDescText = rdfDoc.CreateTextNode(RDFModelUtilities.EscapeControlCharsForXML(((RDFLiteral)triple.Object).Value));
                                    predNode.AppendChild(litNodeDescText);
                                }
                                #endregion

                                subjNode.AppendChild(predNode);
                            }

                        //Raw containers must not be written as-is, instead they have to be saved
                        //and attached whenever their subject is found as object of a triple.
                        if (!subjNode.Name.Equals("rdf:Bag", StringComparison.OrdinalIgnoreCase)
                              && !subjNode.Name.Equals("rdf:Seq", StringComparison.OrdinalIgnoreCase)
                              && !subjNode.Name.Equals("rdf:Alt", StringComparison.OrdinalIgnoreCase))
                        {
                            subjNode.WriteTo(rdfxmlWriter);
                        }

                        #endregion
                    }
                    #endregion

                    rdfxmlWriter.WriteEndElement();
                    #endregion
                }
                #endregion
            }
            catch (Exception ex)
            {
                throw new RDFModelException("Cannot serialize RDF/Xml because: " + ex.Message, ex);
            }
        }
        #endregion

        #region Read
        /// <summary>
        /// Deserializes the given Xml filepath to a graph.
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        internal static RDFGraph Deserialize(string filepath)
            => Deserialize(new FileStream(filepath, FileMode.Open), null);

        /// <summary>
        /// Deserializes the given Xml stream to a graph.
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        internal static RDFGraph Deserialize(Stream inputStream, Uri graphContext)
        {
            RDFGraph result = new RDFGraph().SetContext(graphContext);

            try
            {
                #region deserialize
                using (StreamReader streamReader = new StreamReader(inputStream, RDFModelUtilities.UTF8_NoBOM))
                {
                    using (XmlTextReader xmlReader = new XmlTextReader(streamReader))
                    {
                        xmlReader.DtdProcessing = DtdProcessing.Parse;
                        xmlReader.XmlResolver = null;
                        xmlReader.Normalization = false;

                        //Entities are expanded by the reader, which also computes the namespaces of the elements from the expanded
                        //declarations: xmlns:ex="&ex;" names the namespace the entity stands for, not the text "&ex;". The limit on the
                        //characters produced by entities still applies, so a document made of nested entities is refused
                        xmlReader.EntityHandling = EntityHandling.ExpandEntities;

                        #region document
                        XmlDocument xmlDoc = new XmlDocument { XmlResolver = null };
                        xmlDoc.Load(xmlReader);
                        #endregion

                        #region root
                        //Prepare the namespace table for the Xml selections
                        XmlNamespaceManager nsMgr = new XmlNamespaceManager(new NameTable());
                        nsMgr.AddNamespace(RDFVocabulary.RDF.PREFIX, RDFVocabulary.RDF.BASE_URI);

                        //Select "rdf:RDF" root node
                        XmlNode rdfRDF = GetRdfRootNode(xmlDoc, nsMgr);
                        #endregion

                        #region base
                        //The base of the document is the "xml:base" of rdf:RDF, otherwise its default namespace, otherwise the graph Uri
                        Uri xmlBase = null;
                        XmlAttribute xmlBaseAttr = rdfRDF.Attributes["xml:base"] ?? rdfRDF.Attributes["xmlns"];
                        if (xmlBaseAttr != null)
                            xmlBase = RDFModelUtilities.GetUriFromString(xmlBaseAttr.Value);
                        //Always keep in synch the Context and the xmlBase
                        if (xmlBase != null)
                            result.SetContext(xmlBase);
                        else
                            xmlBase = result.Context;

                        //A base made of the sole authority resolves relative references against "/" (RFC 3986 §5.2.3):
                        //the slash is given to the resolving base only, the graph context keeps the IRI as written
                        if (xmlBase.PathAndQuery == "/" && xmlBase.Fragment.Length == 0 && !xmlBase.OriginalString.EndsWith("/", StringComparison.Ordinal))
                            xmlBase = new Uri($"{xmlBase.OriginalString}/");
                        #endregion

                        #region elements
                        //Parse children of root node
                        if (rdfRDF.HasChildNodes)
                            ParseNodeList(rdfRDF.ChildNodes, result, xmlBase, GetXmlLangAttribute(rdfRDF), new Dictionary<string, long>());
                        #endregion
                    }
                }
                #endregion
            }
            catch (Exception ex)
            {
                throw new RDFModelException("Cannot deserialize RDF/Xml because: " + ex.Message, ex);
            }

            return result;
        }
        #endregion

        #region Utilities
        /// <summary>
        /// Parses the given list of nodes
        /// </summary>
        private static List<RDFResource> ParseNodeList(XmlNodeList nodeList, RDFGraph result, Uri xmlBase, XmlAttribute xmlLangParent,
            Dictionary<string, long> hashContext, RDFResource subjectParent = null)
        {
            List<RDFResource> subjects = new List<RDFResource>();
            foreach (XmlNode subjNode in nodeList)
            {
                #region subject
                //Skip subject if it is not an element
                if (subjNode.NodeType != XmlNodeType.Element)
                    continue;

                //The node element resolves its subject, its property attributes and its property elements against its own base
                Uri subjBase = GetElementBase(subjNode, xmlBase);

                //Assert resource as subject: an enclosing rdf:parseType="Resource" element gives its blank node, otherwise the
                //node element names its own subject, which is a fresh blank node when it names none
                XmlAttribute xmlLangSubj = GetXmlLangAttribute(subjNode) ?? xmlLangParent;
                RDFResource subj = subjectParent ?? GetSubjectNode(subjNode, subjBase, result, hashContext);
                subjects.Add(subj);
                #endregion

                #region predObjList
                //Parse subject attributes
                if (subjNode.Attributes?.Count > 0)
                {
                    foreach (XmlAttribute subjAttr in subjNode.Attributes.OfType<XmlAttribute>())
                    {
                        //The IRI of the attribute decides its role: namespace declarations and "xml*" attributes have none
                        string attrUri = GetAttributeUri(subjAttr);
                        if (attrUri == null)
                            continue;

                        //The local name of an attribute in the RDF namespace, legacy unqualified forms included, tells its syntactic role
                        string rdfTerm = attrUri.StartsWith(RDFVocabulary.RDF.BASE_URI, StringComparison.Ordinal) ? attrUri.Substring(RDFVocabulary.RDF.BASE_URI.Length) : null;

                        //The syntax attributes name the subject or shape the element: they are read where the subject is built
                        if (string.Equals(rdfTerm, "about", StringComparison.OrdinalIgnoreCase)
                             || string.Equals(rdfTerm, "resource", StringComparison.OrdinalIgnoreCase)
                             || string.Equals(rdfTerm, "parseType", StringComparison.OrdinalIgnoreCase)
                             || string.Equals(rdfTerm, "ID", StringComparison.OrdinalIgnoreCase)
                             || string.Equals(rdfTerm, "nodeID", StringComparison.OrdinalIgnoreCase)
                             || string.Equals(rdfTerm, "datatype", StringComparison.OrdinalIgnoreCase))
                            continue;

                        //Treat rdf:type attribute as SPO
                        if (string.Equals(rdfTerm, "type", StringComparison.OrdinalIgnoreCase))
                        {
                            Uri rdfTypeValue = RDFModelUtilities.GetUriFromString(subjAttr.Value);
                            if (rdfTypeValue != null)
                            {
                                RDFResource obj = new RDFResource(rdfTypeValue.OriginalString, hashContext);
                                result.AddTriple(new RDFTriple(subj, RDFVocabulary.RDF.TYPE, obj));
                            }
                            continue;
                        }

                        //Treat other attributes as SPL, whose predicate is the IRI of the attribute
                        RDFResource subjAttrPred = new RDFResource(attrUri, hashContext);
                        RDFPlainLiteral plit = new RDFPlainLiteral(RDFModelUtilities.ASCII_To_Unicode(subjAttr.Value), xmlLangSubj?.Value);
                        result.AddTriple(new RDFTriple(subj, subjAttrPred, plit));
                    }
                }

                //Parse subject children (predicates)
                int itemsCount = 0;
                if (subjNode.HasChildNodes)
                    foreach (XmlNode predNode in subjNode.ChildNodes)
                    {
                        #region predicate

                        //Skip predicate if it is not an element
                        if (predNode.NodeType != XmlNodeType.Element)
                            continue;

                        //The property element resolves its object, its reification and the descriptions nested in it against its own base
                        Uri predBase = GetElementBase(predNode, subjBase);

                        //A property element is named by its namespace followed by its local name (section 6.1.2):
                        //without a namespace it names no predicate, so the document is not RDF/XML
                        if (predNode.NamespaceURI.Length == 0)
                            throw new RDFModelException($"Found property element '{predNode.Name}' without namespace, which names no predicate in RDF/XML");

                        //The attributes of the property element are read by name below: a forbidden unqualified one stops the parse here,
                        //instead of being silently ignored
                        foreach (XmlAttribute predAttr in predNode.Attributes)
                            GetAttributeUri(predAttr);

                        //The predicate is the namespace of the property element followed by its local name, whatever that name looks like
                        XmlAttribute xmlLangPred = GetXmlLangAttribute(predNode) ?? xmlLangSubj;
                        RDFResource pred = new RDFResource(string.Concat(predNode.NamespaceURI, predNode.LocalName), hashContext);

                        //The rdf:li elements are the items of the subject in document order: the first one means rdf:_1, the second one rdf:_2...
                        if (pred.Equals(RDFVocabulary.RDF.LI))
                            pred = new RDFResource($"{RDFVocabulary.RDF.BASE_URI}_{++itemsCount}", hashContext);
                        #endregion

                        #region objList

                        #region collection

                        //Check if predicate has "rdf:parseType=Collection" attribute
                        XmlAttribute rdfCollect = GetParseTypeCollectionAttribute(predNode);
                        if (rdfCollect != null)
                        {
                            ParseCollectionElements(predBase, predNode, subj, pred, result, xmlLangPred, hashContext);
                            continue;
                        }
                        #endregion

                        #region container

                        //Check if predicate has "rdf:[Bag|Seq|Alt]" child node
                        XmlNode containerNode = GetContainerNode(predNode);
                        if (containerNode != null)
                        {
                            XmlAttribute xmlLangCont = GetXmlLangAttribute(containerNode) ?? xmlLangPred;

                            //The container element is rdf:Bag, rdf:Seq or rdf:Alt, already checked in the RDF namespace: its local name gives the kind
                            RDFModelEnums.RDFContainerTypes containerType = string.Equals(containerNode.LocalName, "Bag", StringComparison.OrdinalIgnoreCase) ? RDFModelEnums.RDFContainerTypes.Bag
                                                                          : string.Equals(containerNode.LocalName, "Seq", StringComparison.OrdinalIgnoreCase) ? RDFModelEnums.RDFContainerTypes.Seq
                                                                          : RDFModelEnums.RDFContainerTypes.Alt;

                            //Its items resolve their references against the base in scope inside the property element
                            ParseContainerElements(containerType, containerNode, subj, pred, predBase, result, xmlLangCont, hashContext);
                            continue;
                        }
                        #endregion

                        #region object

                        //Check if predicate has one of these specific attributes:
                        //"rdf:about", "rdf:resource", "rdf:nodeID", "rdf:ID", "rdf:parseType=Resource"
                        XmlAttribute rdfObject = GetRdfAboutAttribute(predNode)
                                                 ?? GetRdfResourceAttribute(predNode)
                                                 ?? GetParseTypeResourceAttribute(predNode);
                        if (rdfObject != null)
                        {
                            #region rdf:parseType=Resource
                            if (string.Equals(rdfObject.LocalName, "parseType", StringComparison.OrdinalIgnoreCase))
                            {
                                //"rdf:parseType=Resource" appends a triple with blank object,
                                //which represents the subject of nested resource descriptions
                                RDFResource parsetypeResource = new RDFResource();
                                RDFTriple parsetypeResourceTriple = new RDFTriple(subj, pred, parsetypeResource);
                                result.AddTriple(parsetypeResourceTriple);

                                //Check if predicate has children (nested resource descriptions): they are parsed on the property element
                                //itself, which applies its own "xml:base" there, so they start from the base of the node element
                                if (predNode.HasChildNodes)
                                    ParseNodeList(predNode.SelectNodes("."), result, subjBase, xmlLangPred, hashContext, parsetypeResource);
                            }
                            #endregion

                            #region rdf:about,rdf:resource,rdf:ID,rdf:nodeID
                            else
                            {
                                #region rdf:ID
                                XmlAttribute rdfId = GetRdfIdAttribute(predNode);
                                if (rdfId != null)
                                {
                                    //"rdf:ID" at predicate level appends the parsed triple and also its reification statements;
                                    //The subject of reification is the value of "rdf:ID" attribute resolved against the base of the property element
                                    RDFTriple rdfIdTriple = GetRdfIdTriple(predNode, subj, pred, subjBase, predBase, xmlLangPred, result, hashContext);
                                    if (rdfIdTriple != null)
                                    {
                                        result.AddTriple(rdfIdTriple);
                                        RDFResource rdfIdReificationSubject = new RDFResource(ResolveRelativeNode(rdfId, predBase), hashContext);
                                        foreach (RDFTriple reifRDFIdTriple in ReifyRdfIdPredicateTriple(rdfIdReificationSubject, rdfIdTriple))
                                            result.AddTriple(reifRDFIdTriple);
                                    }
                                    else
                                    {
                                        throw new RDFModelException($"Found rdf:ID attribute '{rdfId.Value}' at predicate level, but none of supported attributes (rdf:resource/rdf:nodeID/rdf:datatype/xml:lang) were found with him, so the described triple cannot be created.");
                                    }
                                }
                                #endregion

                                #region rdf:about,rdf:resource,rdf:nodeID
                                else
                                {
                                    string objValue = ResolveRelativeNode(rdfObject, predBase);
                                    RDFResource obj = new RDFResource(objValue, hashContext);
                                    RDFTriple objTriple = new RDFTriple(subj, pred, obj);
                                    result.AddTriple(objTriple);

                                    //<ex:author rdf:resource="http://ex/anna" ex:name="Anna"/> also gives a name to http://ex/anna:
                                    //the attributes next to rdf:resource are triples about the object, not about the subject
                                    if (!predNode.HasChildNodes && predNode.Attributes.Count > 1)
                                        ParseNodeList(predNode.SelectNodes("."), result, subjBase, xmlLangPred, hashContext, obj);
                                }
                                #endregion
                            }
                            #endregion

                            continue;
                        }
                        #endregion

                        #region typed literal

                        //Check if predicate has "rdf:datatype" attribute
                        XmlAttribute rdfDatatype = GetRdfDatatypeAttribute(predNode);
                        if (rdfDatatype != null)
                        {
                            //The datatype is an IRI reference like rdf:about and rdf:resource, so it resolves against the base of the element (section 2.14)
                            string datatypeUri = RDFModelUtilities.ResolveRelativeIri(predBase.OriginalString, rdfDatatype.Value);
                            RDFTypedLiteral tLit = new RDFTypedLiteral(RDFModelUtilities.ASCII_To_Unicode(predNode.InnerText), RDFDatatypeRegister.GetDatatype(datatypeUri));
                            result.AddTriple(new RDFTriple(subj, pred, tLit));
                            continue;
                        }

                        //Check if predicate has "rdf:parseType=Literal" attribute
                        XmlAttribute parseLiteral = GetParseTypeLiteralAttribute(predNode);
                        if (parseLiteral != null)
                        {
                            RDFTypedLiteral tLit = new RDFTypedLiteral(RDFModelUtilities.ASCII_To_Unicode(predNode.InnerXml), RDFModelEnums.RDFDatatypes.RDF_XMLLITERAL);
                            result.AddTriple(new RDFTriple(subj, pred, tLit));
                            continue;
                        }
                        #endregion

                        #region plain literal

                        //Content without elements is the text of a literal, even when CDATA sections or comments split it in more pieces:
                        //<ex:name>Ro<!-- note --><![CDATA[ma]]></ex:name> means "Roma"
                        bool hasOnlyText = predNode.HasChildNodes && !predNode.ChildNodes.OfType<XmlElement>().Any();
                        if (hasOnlyText)
                        {
                            RDFPlainLiteral pLit = new RDFPlainLiteral(RDFModelUtilities.ASCII_To_Unicode(predNode.InnerText), xmlLangPred?.Value);
                            result.AddTriple(new RDFTriple(subj, pred, pLit));
                            continue;
                        }

                        //An empty property element whose attributes are only "xml*" ones stands for the empty literal (section 7.2.21),
                        //as does one whose content was an entity expanding to nothing: with property attributes it would describe
                        //a blank node instead, which is left to the nested description below
                        if (!predNode.HasChildNodes && predNode.Attributes.OfType<XmlAttribute>().All(predAttr => GetAttributeUri(predAttr) == null))
                        {
                            result.AddTriple(new RDFTriple(subj, pred, new RDFPlainLiteral(string.Empty, xmlLangPred?.Value)));
                            continue;
                        }
                        #endregion

                        #region nested description

                        //At last, check if predicate has children (nested resource descriptions)
                        if (predNode.HasChildNodes)
                        {
                            foreach (RDFResource nestedResource in ParseNodeList(predNode.ChildNodes, result, predBase, xmlLangPred, hashContext))
                                result.AddTriple(new RDFTriple(subj, pred, nestedResource));
                        }

                        //<ex:author ex:name="Anna"/> names no object: the author is a blank node, described by the attributes
                        else
                        {
                            RDFResource describedResource = new RDFResource();
                            ParseNodeList(predNode.SelectNodes("."), result, subjBase, xmlLangPred, hashContext, describedResource);

                            //The blank node becomes the object only if the attributes say something about it: an unknown rdf:parseType does not
                            if (result.SelectTriples(s: describedResource).Count > 0)
                                result.AddTriple(new RDFTriple(subj, pred, describedResource));
                        }
                        #endregion

                        #endregion
                    }

                #endregion
            }
            return subjects;
        }

        /// <summary>
        /// Gives the "rdf:RDF" root node of the document
        /// </summary>
        private static XmlNode GetRdfRootNode(XmlDocument xmlDoc, XmlNamespaceManager nsMgr)
        {
            //The document element must be rdf:RDF in the RDF namespace: an "RDF" element without namespace is no RDF/XML
            return xmlDoc.SelectSingleNode("rdf:RDF", nsMgr)
                    ?? throw new Exception("Given file has not a valid \"rdf:RDF\" root node");
        }

        /// <summary>
        /// Generates an automatic prefix for a namespace
        /// </summary>
        private static RDFNamespace GenerateNamespace(string namespaceString, bool isDatatypeNamespace)
        {
            if (!string.IsNullOrWhiteSpace(namespaceString?.Trim()))
            {
                //Extract the prefixable part from the Uri
                Uri uriNS = RDFModelUtilities.GetUriFromString(namespaceString)
                             ?? throw new RDFModelException("Cannot create RDFNamespace because given \"namespaceString\" (" + namespaceString + ") parameter cannot be converted to a valid Uri");
                string nspace = uriNS.OriginalString;

                // e.g.:  "http://www.w3.org/2001/XMLSchema#integer"
                if (uriNS.Fragment.Length > 0)
                {
                    string fragment = uriNS.Fragment.Replace("#", string.Empty);
                    //The fragment is, by definition, the suffix of the absolute Uri after '#';
                    //strip it via Substring instead of compiling a regex per call.
                    if (fragment.Length > 0 && nspace.EndsWith(fragment, StringComparison.Ordinal))
                        nspace = nspace.Substring(0, nspace.Length - fragment.Length); //"http://www.w3.org/2001/XMLSchema#"
                }
                else
                {
                    // e.g.:  "http://example.org/integer"
                    if (uriNS.LocalPath != "/" && !isDatatypeNamespace)
                    {
                        string lastSegment = uriNS.Segments[uriNS.Segments.Length - 1];
                        //The last URI segment is, by definition, the suffix of the absolute Uri;
                        //strip it via Substring instead of compiling a regex per call.
                        if (nspace.EndsWith(lastSegment, StringComparison.Ordinal))
                            nspace = nspace.Substring(0, nspace.Length - lastSegment.Length);
                    }
                }

                //Check if a namespace with the extracted Uri is in the register, or generate an automatic one
                return RDFNamespaceRegister.GetByUri(nspace) ?? new RDFNamespace("autoNS", nspace);
            }
            throw new RDFModelException("Cannot create RDFNamespace because given \"namespaceString\" parameter is null or empty");
        }

        /// <summary>
        /// Gets the list of automatic namespaces used within the predicates of the triples of the given graph
        /// </summary>
        private static List<RDFNamespace> GetAutomaticNamespaces(RDFGraph graph)
        {
            List<RDFNamespace> result = new List<RDFNamespace>();
            foreach (string pred in graph.Index.Hashes.Select(x => graph.Index.Resources[x.Value.PredicateID].ToString()).Distinct())
            {
                RDFNamespace nspace = GenerateNamespace(pred, false);

                //Check if the predicate can be abbreviated to a valid QName
                if (!string.Equals(nspace.NamespaceUri.OriginalString, pred))
                {
                    if (nspace.NamespacePrefix.StartsWith("autoNS", StringComparison.OrdinalIgnoreCase) && !result.Contains(nspace))
                        result.Add(new RDFNamespace($"autoNS{result.Count + 1}", nspace.NamespaceUri.OriginalString));
                }
                else
                {
                    throw new RDFModelException($"found '{pred}' predicate which cannot be abbreviated to a valid QName.");
                }
            }
            return result.ToList();
        }

        /// <summary>
        /// Gives the IRI that RDF/XML builds for the given attribute (section 6.1.4): null when the attribute is no RDF/XML attribute
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        private static string GetAttributeUri(XmlAttribute attr)
        {
            //Namespace declarations and the attributes whose prefix or unprefixed name starts with "xml" are dropped before
            //RDF/XML reads the element (section 6.1.2): "xmlns:ex", "xml:lang" and "xml:base" never become properties
            if (attr.Prefix.StartsWith("xml", StringComparison.OrdinalIgnoreCase)
                 || (attr.Prefix.Length == 0 && attr.LocalName.StartsWith("xml", StringComparison.OrdinalIgnoreCase)))
                return null;

            //A namespaced attribute is named by its namespace followed by its local name
            if (attr.NamespaceURI.Length > 0)
                return string.Concat(attr.NamespaceURI, attr.LocalName);

            //Five unqualified names survive from the first RDF/XML and stand for their "rdf:" forms, whatever their case
            if (string.Equals(attr.LocalName, "ID", StringComparison.OrdinalIgnoreCase) || string.Equals(attr.LocalName, "about", StringComparison.OrdinalIgnoreCase)
                 || string.Equals(attr.LocalName, "resource", StringComparison.OrdinalIgnoreCase) || string.Equals(attr.LocalName, "parseType", StringComparison.OrdinalIgnoreCase)
                 || string.Equals(attr.LocalName, "type", StringComparison.OrdinalIgnoreCase))
                return string.Concat(RDFVocabulary.RDF.BASE_URI, attr.LocalName);

            //Any other attribute without a namespace is forbidden
            throw new RDFModelException($"Found attribute '{attr.Name}' without namespace, which RDF/XML forbids");
        }

        /// <summary>
        /// Gives the base in scope on the given element: its own "xml:base" resolved against the base of its parent, otherwise that base
        /// </summary>
        private static Uri GetElementBase(XmlNode element, Uri parentBase)
        {
            //An element without its own "xml:base" inherits the base of its parent, which is the case of almost every element
            XmlAttribute xmlBaseAttr = element.Attributes["xml:base"];
            if (xmlBaseAttr == null)
                return parentBase;

            //A relative "xml:base" resolves against the base of the parent like any other reference of the document (XML Base section 4.2):
            //"sub/" inside "http://ex.org/dir/file" gives "http://ex.org/dir/sub/", while "" keeps the parent base without its fragment
            string elementBase = RDFModelUtilities.ResolveRelativeIri(parentBase.OriginalString, xmlBaseAttr.Value);

            //The resolved base becomes the base of everything inside the element, so it has to be a valid absolute IRI
            return RDFModelUtilities.GetUriFromString(elementBase)
                    ?? throw new RDFModelException($"Cannot resolve xml:base '{xmlBaseAttr.Value}' to a valid absolute Uri");
        }

        /// <summary>
        /// Gives the subj node extracted from the attribute list of the current element
        /// </summary>
        private static RDFResource GetSubjectNode(XmlNode subjNode, Uri xmlBase, RDFGraph result, Dictionary<string, long> hashContext)
        {
            //A node element is named by its namespace followed by its local name (section 6.1.2): without a namespace
            //it is neither rdf:Description nor a type, so the document is not RDF/XML
            if (subjNode.NamespaceURI.Length == 0)
                throw new RDFModelException($"Found node element '{subjNode.Name}' without namespace, which names no type in RDF/XML");

            RDFResource subj = null;

            //If there are attributes, search for the one describing the subject
            if (subjNode.Attributes?.Count > 0)
            {
                //We are interested in finding the "rdf:about" or "rdf:resource"
                XmlAttribute rdfAbout = GetRdfAboutAttribute(subjNode) ?? GetRdfResourceAttribute(subjNode);
                if (rdfAbout != null)
                {
                    //Attribute found, but we must check if it is "rdf:ID", "rdf:nodeID" or a relative Uri:
                    //in this case it must be resolved against the xmlBase namespace, or else it remains the same
                    string rdfAboutValue = ResolveRelativeNode(rdfAbout, xmlBase);
                    subj = new RDFResource(rdfAboutValue, hashContext);
                }
            }
            if (subj == null)
                subj = new RDFResource();

            //We must check if the node is not a standard "rdf:Description": this is
            //the case we can directly build a triple with "rdf:type" pred
            if (!CheckIfRdfDescriptionNode(subjNode))
            {
                RDFResource obj = new RDFResource(string.Concat(subjNode.NamespaceURI, subjNode.LocalName), hashContext);
                result.AddTriple(new RDFTriple(subj, RDFVocabulary.RDF.TYPE, obj));
            }

            return subj;
        }

        /// <summary>
        /// Gives the IRI or the blank node named by the given "rdf:about", "rdf:resource", "rdf:ID" or "rdf:nodeID" attribute
        /// </summary>
        private static string ResolveRelativeNode(XmlAttribute attr, Uri xmlBase)
        {
            //The value is read as written: the parser has already chosen the attribute, so it is never missing here
            string attrValue = attr.Value;

            //"rdf:nodeID" names a blank node of this document, which takes the "bnode:" prefix and has nothing to do with the base
            if (string.Equals(attr.LocalName, "nodeID", StringComparison.OrdinalIgnoreCase))
                return attrValue.StartsWith("bnode:", StringComparison.OrdinalIgnoreCase) ? attrValue : $"bnode:{attrValue}";

            //"rdf:ID" stands for the fragment "#name" of the base: a value already written with its "#" is still accepted
            if (string.Equals(attr.LocalName, "ID", StringComparison.OrdinalIgnoreCase) && !attrValue.StartsWith("#", StringComparison.Ordinal))
                attrValue = $"#{attrValue}";

            //"rdf:about", "rdf:resource" and "rdf:ID" are IRI references, so they resolve against the base as RFC 3986 defines:
            //"doc1#A" or "../up#C" replace the last segments of the base path instead of being glued after it
            return RDFModelUtilities.ResolveRelativeIri(xmlBase.OriginalString, attrValue);
        }

        /// <summary>
        /// Verify if we are on a standard rdf:Description element
        /// </summary>
        private static bool CheckIfRdfDescriptionNode(XmlNode subjNode)
            => string.Equals(subjNode.NamespaceURI, RDFVocabulary.RDF.BASE_URI, StringComparison.Ordinal)
                && string.Equals(subjNode.LocalName, "Description", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Given an element, return the attribute which can correspond to the RDF subject
        /// </summary>
        private static XmlAttribute GetRdfAboutAttribute(XmlNode subjNode)
            => subjNode.Attributes?["rdf:about"]
                ?? subjNode.Attributes?["about"]
                ?? subjNode.Attributes?["rdf:nodeID"]
                ?? subjNode.Attributes?["rdf:ID"]
                ?? subjNode.Attributes?["ID"];

        /// <summary>
        /// Given an element, return the attribute which can correspond to the RDF object
        /// </summary>
        private static XmlAttribute GetRdfResourceAttribute(XmlNode predNode)
            => predNode.Attributes?["rdf:resource"]
                ?? predNode.Attributes?["resource"]
                ?? predNode.Attributes?["rdf:nodeID"];

        /// <summary>
        /// Given an element, return the attribute which can correspond to the RDF ID
        /// </summary>
        private static XmlAttribute GetRdfIdAttribute(XmlNode subjNode)
            => subjNode.Attributes?["rdf:ID"]
                ?? subjNode.Attributes?["ID"];

        /// <summary>
        /// Given an element, return the attribute which can correspond to the RDF typed literal datatype
        /// </summary>
        private static XmlAttribute GetRdfDatatypeAttribute(XmlNode predNode)
            => predNode.Attributes["rdf:datatype"];

        /// <summary>
        /// Given an element, return the attribute which can correspond to the RDF plain literal language
        /// </summary>
        private static XmlAttribute GetXmlLangAttribute(XmlNode predNode)
            => predNode.Attributes?["xml:lang"]
                ?? predNode.Attributes?["lang"];

        /// <summary>
        /// Given an element, return the attribute which can correspond to the RDF parseType "Collection"
        /// </summary>
        private static XmlAttribute GetParseTypeCollectionAttribute(XmlNode predNode)
        {
            XmlAttribute rdfCollection = predNode.Attributes?["rdf:parseType"] ?? predNode.Attributes?["parseType"];
            return string.Equals(rdfCollection?.Value, "Collection", StringComparison.OrdinalIgnoreCase) ? rdfCollection : null;
        }

        /// <summary>
        /// Given an element, return the attribute which can correspond to the RDF parseType "Literal"
        /// </summary>
        private static XmlAttribute GetParseTypeLiteralAttribute(XmlNode predNode)
        {
            XmlAttribute rdfLiteral = predNode.Attributes?["rdf:parseType"] ?? predNode.Attributes?["parseType"];
            return string.Equals(rdfLiteral?.Value, "Literal", StringComparison.OrdinalIgnoreCase) ? rdfLiteral : null;
        }

        /// <summary>
        /// Given an element, return the attribute which can correspond to the RDF parseType "Resource"
        /// </summary>
        private static XmlAttribute GetParseTypeResourceAttribute(XmlNode predNode)
        {
            XmlAttribute rdfResource = predNode.Attributes?["rdf:parseType"] ?? predNode.Attributes?["parseType"];
            return string.Equals(rdfResource?.Value, "Resource", StringComparison.OrdinalIgnoreCase) ? rdfResource : null;
        }

        /// <summary>
        /// Given an element, return the triple corresponding to the RDF ID
        /// </summary>
        private static RDFTriple GetRdfIdTriple(XmlNode predNode, RDFResource subject, RDFResource predicate, Uri subjBase, Uri xmlBase,
            XmlAttribute xmlLangPred, RDFGraph result, Dictionary<string, long> hashContext)
        {
            //Try to resolve SPO triple by "rdf:Resource" or "rdf:nodeID" attributes
            XmlAttribute resOrNodeIdAttr = GetRdfResourceAttribute(predNode);
            if (resOrNodeIdAttr != null)
            {
                //The attributes next to rdf:resource are triples about the object: they are not part of the reified triple
                RDFResource obj = new RDFResource(ResolveRelativeNode(resOrNodeIdAttr, xmlBase), hashContext);
                if (!predNode.HasChildNodes)
                    ParseNodeList(predNode.SelectNodes("."), result, subjBase, xmlLangPred, hashContext, obj);
                return new RDFTriple(subject, predicate, obj);
            }

            //Try to resolve SPLT triple by "rdf:datatype" or "rdf:parseType=Literal" attributes
            XmlAttribute rdfDatatypeAttr = GetRdfDatatypeAttribute(predNode);
            if (rdfDatatypeAttr != null)
            {
                //The datatype is an IRI reference like rdf:about and rdf:resource, so it resolves against the base of the element (section 2.14)
                string datatypeUri = RDFModelUtilities.ResolveRelativeIri(xmlBase.OriginalString, rdfDatatypeAttr.Value);
                RDFTypedLiteral tLit = new RDFTypedLiteral(RDFModelUtilities.ASCII_To_Unicode(predNode.InnerText), RDFDatatypeRegister.GetDatatype(datatypeUri));
                return new RDFTriple(subject, predicate, tLit);
            }
            XmlAttribute parseLiteral = GetParseTypeLiteralAttribute(predNode);
            if (parseLiteral != null)
            {
                RDFTypedLiteral tLit = new RDFTypedLiteral(RDFModelUtilities.ASCII_To_Unicode(predNode.InnerXml), RDFModelEnums.RDFDatatypes.RDF_XMLLITERAL);
                return new RDFTriple(subject, predicate, tLit);
            }

            //Try to resolve SPL triple (SPLL by "xml:lang")
            //Content without elements is the text of a literal, unless rdf:parseType="Resource" declares a blank node having just a comment inside
            bool hasOnlyText = predNode.HasChildNodes && !predNode.ChildNodes.OfType<XmlElement>().Any();
            if (hasOnlyText && GetParseTypeResourceAttribute(predNode) == null)
            {
                RDFPlainLiteral pLit = new RDFPlainLiteral(RDFModelUtilities.ASCII_To_Unicode(predNode.InnerText), xmlLangPred?.Value);
                return new RDFTriple(subject, predicate, pLit);
            }

            //Try to resolve SPL triple by an empty element having no other attribute than "rdf:ID"
            if (!predNode.HasChildNodes && predNode.Attributes.OfType<XmlAttribute>()
                                                              .All(predAttr => GetAttributeUri(predAttr) == null || predAttr == GetRdfIdAttribute(predNode)))
            {
                return new RDFTriple(subject, predicate, new RDFPlainLiteral(string.Empty, xmlLangPred?.Value));
            }

            //Try to resolve SPO triple by "rdf:parseType=Resource" or by the property attributes of an empty element, which describe a blank node
            bool hasParseTypeResource = GetParseTypeResourceAttribute(predNode) != null;
            bool hasPropertyAttributes = !predNode.HasChildNodes
                                           && predNode.Attributes["rdf:about"] == null
                                           && predNode.Attributes["rdf:parseType"] == null;
            if (hasParseTypeResource || hasPropertyAttributes)
            {
                RDFResource describedResource = new RDFResource();
                ParseNodeList(predNode.SelectNodes("."), result, subjBase, xmlLangPred, hashContext, describedResource);
                return new RDFTriple(subject, predicate, describedResource);
            }

            //Try to resolve SPO triple by the nested description, which must be the only one
            List<RDFResource> nestedResources = ParseNodeList(predNode.ChildNodes, result, xmlBase, xmlLangPred, hashContext);
            return nestedResources.Count == 1 ? new RDFTriple(subject, predicate, nestedResources[0]) : null;
        }

        /// <summary>
        /// Builds the reification graph of the special triple obtained from rdf:ID found at predicate level
        /// </summary>
        private static RDFGraph ReifyRdfIdPredicateTriple(RDFResource reificationSubject, RDFTriple triple)
        {
            RDFGraph reifGraph = new RDFGraph();

            reifGraph.AddTriple(new RDFTriple(reificationSubject, RDFVocabulary.RDF.TYPE, RDFVocabulary.RDF.STATEMENT));
            reifGraph.AddTriple(new RDFTriple(reificationSubject, RDFVocabulary.RDF.SUBJECT, (RDFResource)triple.Subject));
            reifGraph.AddTriple(new RDFTriple(reificationSubject, RDFVocabulary.RDF.PREDICATE, (RDFResource)triple.Predicate));
            reifGraph.AddTriple(triple.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO
                ? new RDFTriple(reificationSubject, RDFVocabulary.RDF.OBJECT, (RDFResource)triple.Object)
                : new RDFTriple(reificationSubject, RDFVocabulary.RDF.OBJECT, (RDFLiteral)triple.Object));

            return reifGraph;
        }

        /// <summary>
        /// Given an attribute representing a RDF collection, iterates on its constituent elements
        /// to build its standard reification triples.
        /// </summary>
        private static void ParseCollectionElements(Uri xmlBase, XmlNode predNode, RDFResource subj, RDFResource pred,
            RDFGraph result, XmlAttribute xmlLangSubj, Dictionary<string, long> hashContext)
        {
            //The language declared on the collection element reaches the literals of its items, unless they declare their own
            XmlAttribute xmlLangPred = GetXmlLangAttribute(predNode) ?? xmlLangSubj;

            //Parse the collection items: since parseType="Collection" is a
            //RDF/XML syntactic sugar available *only* for resource collections,
            //we can iterate detected collection items as resources
            List<RDFResource> elems = ParseNodeList(predNode.ChildNodes, result, xmlBase, xmlLangPred, hashContext);

            //Attach the collection as the object of the current predicate: its first list node, or "rdf:nil" when
            //it lists no node element, since the empty list is "rdf:nil" itself (RDF/XML Syntax §7.2.19)
            RDFResource obj = elems.Count > 0 ? new RDFResource() : RDFVocabulary.RDF.NIL;
            result.AddTriple(new RDFTriple(subj, pred, obj));

            //Each item gets its own list node, chained in document order: items are told apart by their
            //position, since a collection may list the same resource more than once
            for (int i = 0; i < elems.Count; i++)
            {
                // obj -> rdf:type -> rdf:list
                result.AddTriple(new RDFTriple(obj, RDFVocabulary.RDF.TYPE, RDFVocabulary.RDF.LIST));

                // obj -> rdf:first -> res
                result.AddTriple(new RDFTriple(obj, RDFVocabulary.RDF.FIRST, elems[i]));

                //Last element of a collection must give a triple to a "rdf:nil" object
                RDFResource newObj = i < elems.Count - 1
                    ? new RDFResource()      // obj -> rdf:rest -> newObj
                    : RDFVocabulary.RDF.NIL; // obj -> rdf:rest -> rdf:nil
                result.AddTriple(new RDFTriple(obj, RDFVocabulary.RDF.REST, newObj));
                obj = newObj;
            }
        }

        /// <summary>
        /// Verify if the given container is floating: it is written on its own, instead of inside the property having it as object
        /// </summary>
        private static bool CheckIfFloatingContainer(RDFResource container, RDFGraph graph)
        {
            //Floating: it has an IRI or it is not the object of exactly one triple
            List<RDFTriple> containerUsages = graph.SelectTriples(o: container);
            if (!container.IsBlank || containerUsages.Count != 1)
                return true;

            //Floating: it is an item of a collection
            RDFTriple containerUsage = containerUsages[0];
            if (containerUsage.Predicate.Equals(RDFVocabulary.RDF.FIRST))
                return true;

            //Floating: it is an item of another container
            return graph.SelectTriples(s: (RDFResource)containerUsage.Subject, p: RDFVocabulary.RDF.TYPE)
                        .Exists(t => t.Object.Equals(RDFVocabulary.RDF.ALT) || t.Object.Equals(RDFVocabulary.RDF.BAG) || t.Object.Equals(RDFVocabulary.RDF.SEQ));
        }

        /// <summary>
        /// Verify if we are on a standard rdf:[Bag|Seq|Alt] element
        /// </summary>
        private static bool CheckIfRdfContainerNode(XmlNode containerNode)
            => string.Equals(containerNode.NamespaceURI, RDFVocabulary.RDF.BASE_URI, StringComparison.Ordinal)
                && (string.Equals(containerNode.LocalName, "Bag", StringComparison.OrdinalIgnoreCase)
                     || string.Equals(containerNode.LocalName, "Seq", StringComparison.OrdinalIgnoreCase)
                     || string.Equals(containerNode.LocalName, "Alt", StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// Given an element, return the child element which can correspond to the RDF container
        /// </summary>
        private static XmlNode GetContainerNode(XmlNode predNode)
        {
            //A container is the first child of the given node.
            //Its localname must be the canonical "rdf:[Bag|Seq|Alt]", so we check for this.
            if (predNode.HasChildNodes)
            {
                XmlNode containerNode = predNode.FirstChild;
                bool isRdfContainer = CheckIfRdfContainerNode(containerNode);
                if (isRdfContainer)
                    return containerNode;
            }
            return null;
        }

        /// <summary>
        /// Given an element representing a RDF container, iterates on its constituent elements
        /// to build its standard reification triples.
        /// </summary>
        private static void ParseContainerElements(RDFModelEnums.RDFContainerTypes contType, XmlNode container, RDFResource subj, RDFResource pred,
            Uri xmlBase, RDFGraph result, XmlAttribute xmlLangPred, Dictionary<string, long> hashContext)
        {
            //The container element may carry its own "xml:base", which its items inherit
            Uri containerBase = GetElementBase(container, xmlBase);

            //Attach the container as the object of the current pred: it is blank, unless it has a name
            XmlAttribute containerName = GetRdfAboutAttribute(container);
            RDFResource obj = containerName == null ? new RDFResource() : new RDFResource(ResolveRelativeNode(containerName, containerBase), hashContext);
            result.AddTriple(new RDFTriple(subj, pred, obj));

            //obj -> rdf:type -> rdf:[Bag|Seq|Alt]
            switch (contType)
            {
                case RDFModelEnums.RDFContainerTypes.Bag:
                    result.AddTriple(new RDFTriple(obj, RDFVocabulary.RDF.TYPE, RDFVocabulary.RDF.BAG));
                    break;
                case RDFModelEnums.RDFContainerTypes.Seq:
                    result.AddTriple(new RDFTriple(obj, RDFVocabulary.RDF.TYPE, RDFVocabulary.RDF.SEQ));
                    break;
                case RDFModelEnums.RDFContainerTypes.Alt:
                    result.AddTriple(new RDFTriple(obj, RDFVocabulary.RDF.TYPE, RDFVocabulary.RDF.ALT));
                    break;
            }

            //Iterate on the container items
            if (container.HasChildNodes)
            {
                int itemsCount = 0;
                List<string> elemVals = new List<string>();
                foreach (XmlNode elem in container.ChildNodes)
                {
                    //Skip container item if it is not an element
                    if (elem.NodeType != XmlNodeType.Element)
                        continue;

                    //An item is a property element of the container (rdf:li, rdf:_1...), so it is named by its namespace and local name:
                    //without a namespace it names no property
                    if (elem.NamespaceURI.Length == 0)
                        throw new RDFModelException($"Found container item '{elem.Name}' without namespace, which names no property in RDF/XML");
                    RDFResource itemPred = new RDFResource(string.Concat(elem.NamespaceURI, elem.LocalName), hashContext);

                    //The rdf:li elements are numbered in document order, as for any other node element
                    if (itemPred.Equals(RDFVocabulary.RDF.LI))
                        itemPred = new RDFResource($"{RDFVocabulary.RDF.BASE_URI}_{++itemsCount}", hashContext);

                    //The attributes of the item are read by name below, as for any property element: a forbidden unqualified one stops the parse
                    foreach (XmlAttribute itemAttr in elem.Attributes)
                        GetAttributeUri(itemAttr);

                    //The item resolves its references against its own "xml:base", otherwise against the base of the container
                    Uri itemBase = GetElementBase(elem, containerBase);
                    XmlAttribute elemUri = GetRdfResourceAttribute(elem);
                    XmlAttribute xmlLangItem = GetXmlLangAttribute(elem) ?? xmlLangPred;

                    //An item without rdf:resource may describe its resource with attributes or with a node element, unless it is declared as literal:
                    //its rdf:ID describes nothing, since it names the statement having the item as object
                    bool isLiteralItem = GetRdfDatatypeAttribute(elem) != null
                                          || GetParseTypeLiteralAttribute(elem) != null;
                    bool hasPropertyAttributes = !isLiteralItem
                                                  && !elem.HasChildNodes
                                                  && elem.Attributes.OfType<XmlAttribute>().Any(itemAttr => GetAttributeUri(itemAttr) != null && itemAttr != GetRdfIdAttribute(elem));
                    bool hasNodeElement = !isLiteralItem
                                           && elem.ChildNodes.OfType<XmlNode>().FirstOrDefault(child => child.NodeType != XmlNodeType.Comment)?.NamespaceURI.Length > 0;

                    #region Container of resources
                    //This is a container of resources, whose rdf:resource resolves against the base and whose rdf:nodeID names a blank node
                    if (elemUri != null)
                    {
                        string itemValue = ResolveRelativeNode(elemUri, itemBase);

                        //obj -> rdf:_N -> VALUE, where an rdf:Alt keeps only the first of equal alternatives
                        if (contType == RDFModelEnums.RDFContainerTypes.Alt)
                        {
                            if (!elemVals.Contains(itemValue))
                            {
                                elemVals.Add(itemValue);
                                result.AddTriple(new RDFTriple(obj, itemPred, new RDFResource(itemValue, hashContext)));
                            }
                        }
                        else
                        {
                            result.AddTriple(new RDFTriple(obj, itemPred, new RDFResource(itemValue, hashContext)));
                        }
                    }
                    #endregion

                    #region Container of nested elements
                    //This is a container of collections
                    else if (GetParseTypeCollectionAttribute(elem) != null)
                        ParseCollectionElements(itemBase, elem, obj, itemPred, result, xmlLangItem, hashContext);

                    //This is a container of blank nodes having properties: <rdf:li ex:name="Roma"/>
                    else if (hasPropertyAttributes || GetParseTypeResourceAttribute(elem) != null)
                    {
                        RDFResource describedItem = new RDFResource();
                        result.AddTriple(new RDFTriple(obj, itemPred, describedItem));
                        ParseNodeList(elem.SelectNodes("."), result, containerBase, xmlLangItem, hashContext, describedItem);
                    }

                    //This is a container of node elements: <rdf:li><ex:City rdf:about="http://ex/roma"/></rdf:li>
                    else if (hasNodeElement)
                    {
                        foreach (RDFResource describedItem in ParseNodeList(elem.ChildNodes, result, itemBase, xmlLangItem, hashContext))
                            result.AddTriple(new RDFTriple(obj, itemPred, describedItem));
                    }
                    #endregion

                    #region Container of literals
                    //This is a container of literals
                    else
                    {
                        //Parse the literal contained in the item
                        RDFLiteral literal;
                        XmlAttribute attr = GetRdfDatatypeAttribute(elem);
                        if (attr != null)
                        {
                            //The datatype is an IRI reference, so it resolves against the base of the item (section 2.14)
                            string datatypeUri = RDFModelUtilities.ResolveRelativeIri(itemBase.OriginalString, attr.Value);
                            literal = new RDFTypedLiteral(elem.InnerText, RDFDatatypeRegister.GetDatatype(datatypeUri));
                        }
                        else
                        {
                            attr = GetXmlLangAttribute(elem) ?? xmlLangPred;
                            literal = new RDFPlainLiteral(elem.InnerText, attr?.InnerText ?? string.Empty);
                        }

                        //obj -> rdf:_N -> VALUE
                        if (contType == RDFModelEnums.RDFContainerTypes.Alt)
                        {
                            if (!elemVals.Contains(literal.ToString()))
                            {
                                elemVals.Add(literal.ToString());
                                result.AddTriple(new RDFTriple(obj, itemPred, literal));
                            }
                        }
                        else
                        {
                            result.AddTriple(new RDFTriple(obj, itemPred, literal));
                        }
                    }
                    #endregion
                }
            }
        }
        #endregion

        #endregion
    }
}