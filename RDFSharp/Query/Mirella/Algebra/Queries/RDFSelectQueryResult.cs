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
using System.IO;
using System.Threading.Tasks;
using System.Xml;
using RDFSharp.Model;

namespace RDFSharp.Query
{
    /// <summary>
    /// RDFSelectQueryResult is a container for SPARQL "SELECT" query results.
    /// </summary>
    public sealed class RDFSelectQueryResult : RDFQueryResult
    {
        #region Properties
        /// <summary>
        /// Tabular response of the query
        /// </summary>
        public DataTable SelectResults
            //Whoever only counts, serializes or converts the results never pays for their copy as strings
            => _selectResults ?? (_selectResults = ResultTable.ToDataTable());
        private DataTable _selectResults;

        /// <summary>
        /// Table holding the RDF terms of the results, of which the tabular response is a copy as strings
        /// </summary>
        internal RDFTable ResultTable { get; }

        /// <summary>
        /// Gets the number of results produced by the query
        /// </summary>
        public long SelectResultsCount
            => ResultTable.RowsCount;
        #endregion

        #region Ctors
        /// <summary>
        /// Builds an empty SELECT result
        /// </summary>
        internal RDFSelectQueryResult() : this(new RDFTable()) { }

        /// <summary>
        /// Builds a SELECT result on the given table
        /// </summary>
        internal RDFSelectQueryResult(RDFTable resultTable)
            => ResultTable = resultTable;
        #endregion

        #region Methods

        #region Write
        /// <summary>
        /// Writes the "SPARQL Query Results XML Format" stream corresponding to the SELECT query result
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public void ToSparqlXmlResult(Stream outputStream)
        {
            try
            {
                #region serialize
                using (XmlTextWriter sparqlWriter = new XmlTextWriter(outputStream, RDFModelUtilities.UTF8_NoBOM))
                {
                    sparqlWriter.Formatting = Formatting.Indented;

                    #region xmlDecl
                    XmlDocument sparqlDoc = new XmlDocument();
                    sparqlDoc.AppendChild(sparqlDoc.CreateXmlDeclaration("1.0", "UTF-8", null));
                    #endregion

                    #region sparqlRoot
                    XmlNode sparqlRoot = sparqlDoc.CreateNode(XmlNodeType.Element, "sparql", null);
                    XmlAttribute sparqlRootNS = sparqlDoc.CreateAttribute("xmlns");
                    XmlText sparqlRootNSText = sparqlDoc.CreateTextNode("http://www.w3.org/2005/sparql-results#");
                    sparqlRootNS.AppendChild(sparqlRootNSText);
                    sparqlRoot.Attributes.Append(sparqlRootNS);

                    //SRX names variables without the leading "?" that the library keeps in its column names
                    string[] srxVariableNames = new string[ResultTable.ColumnsCount];
                    foreach (RDFTableColumn resultColumn in ResultTable.Columns)
                    {
                        srxVariableNames[resultColumn.Ordinal] = resultColumn.Name.StartsWith("?", StringComparison.Ordinal)
                            ? resultColumn.Name.Substring(1)
                            : resultColumn.Name;
                    }

                    #region sparqlHead
                    XmlNode sparqlHeadElement = sparqlDoc.CreateNode(XmlNodeType.Element, "head", null);
                    foreach (RDFTableColumn resultColumn in ResultTable.Columns)
                    {
                        XmlNode variableElement = sparqlDoc.CreateNode(XmlNodeType.Element, "variable", null);
                        XmlAttribute varElName = sparqlDoc.CreateAttribute("name");
                        XmlText varElNameText = sparqlDoc.CreateTextNode(srxVariableNames[resultColumn.Ordinal]);
                        varElName.AppendChild(varElNameText);
                        variableElement.Attributes.Append(varElName);
                        sparqlHeadElement.AppendChild(variableElement);
                    }
                    sparqlRoot.AppendChild(sparqlHeadElement);
                    #endregion

                    #region sparqlResults
                    XmlNode sparqlResultsElement = sparqlDoc.CreateNode(XmlNodeType.Element, "results", null);
                    foreach (RDFTableRow resultRow in ResultTable.Rows)
                    {
                        XmlNode resultElement = sparqlDoc.CreateNode(XmlNodeType.Element, "result", null);
                        foreach (RDFTableColumn resultColumn in ResultTable.Columns)
                        {
                            RDFPatternMember rdfTerm = resultRow[resultColumn.Ordinal];
                            if (rdfTerm != null)
                            {
                                XmlNode bindingElement = sparqlDoc.CreateNode(XmlNodeType.Element, "binding", null);
                                XmlAttribute bindElName = sparqlDoc.CreateAttribute("name");
                                XmlText bindElNameText = sparqlDoc.CreateTextNode(srxVariableNames[resultColumn.Ordinal]);
                                bindElName.AppendChild(bindElNameText);
                                bindingElement.Attributes.Append(bindElName);

                                #region RDFTerm
                                switch (rdfTerm)
                                {
                                    case RDFResource _ when rdfTerm.ToString().StartsWith("bnode:", StringComparison.OrdinalIgnoreCase):
                                    {
                                        XmlNode bnodeElement = sparqlDoc.CreateNode(XmlNodeType.Element, "bnode", null);
                                        //The SRX format carries the bare blank node label: RDFSharp's internal "bnode:" prefix stays out of it
                                        XmlText bnodeElText = sparqlDoc.CreateTextNode(rdfTerm.ToString().Substring(6));
                                        bnodeElement.AppendChild(bnodeElText);
                                        bindingElement.AppendChild(bnodeElement);
                                        break;
                                    }
                                    case RDFResource _:
                                    {
                                        XmlNode uriElement = sparqlDoc.CreateNode(XmlNodeType.Element, "uri", null);
                                        XmlText uriElText = sparqlDoc.CreateTextNode(rdfTerm.ToString());
                                        uriElement.AppendChild(uriElText);
                                        bindingElement.AppendChild(uriElement);
                                        break;
                                    }
                                    case RDFLiteral rdfTermLit:
                                    {
                                        XmlNode litElement = sparqlDoc.CreateNode(XmlNodeType.Element, "literal", null);
                                        if (rdfTermLit is RDFPlainLiteral rdfTermPLit)
                                        {
                                            if (rdfTermPLit.HasLanguage())
                                            {
                                                XmlAttribute xmlLang = sparqlDoc.CreateAttribute($"{RDFVocabulary.XML.PREFIX}:lang", RDFVocabulary.XML.BASE_URI);
                                                XmlText xmlLangText = sparqlDoc.CreateTextNode(rdfTermPLit.Language);
                                                xmlLang.AppendChild(xmlLangText);
                                                litElement.Attributes?.Append(xmlLang);
                                            }
                                        }
                                        else
                                        {
                                            XmlAttribute datatype = sparqlDoc.CreateAttribute("datatype");
                                            XmlText datatypeText = sparqlDoc.CreateTextNode(((RDFTypedLiteral)rdfTermLit).Datatype.URI.OriginalString);
                                            datatype.AppendChild(datatypeText);
                                            litElement.Attributes?.Append(datatype);
                                        }

                                        //An empty literal stays without a text: the indentation of the document would fill it with a newline and spaces
                                        if (rdfTermLit.Value.Length > 0)
                                        {
                                            XmlText literalText = sparqlDoc.CreateTextNode(RDFModelUtilities.EscapeControlCharsForXML(rdfTermLit.Value));
                                            litElement.AppendChild(literalText);
                                        }
                                        bindingElement.AppendChild(litElement);
                                        break;
                                    }
                                }
                                #endregion

                                resultElement.AppendChild(bindingElement);
                            }
                        }
                        sparqlResultsElement.AppendChild(resultElement);
                    }
                    sparqlRoot.AppendChild(sparqlResultsElement);
                    #endregion

                    sparqlDoc.AppendChild(sparqlRoot);
                    #endregion

                    sparqlDoc.Save(sparqlWriter);
                }
                #endregion
            }
            catch (Exception ex)
            {
                throw new RDFQueryException("Cannot serialize SPARQL XML RESULT because: " + ex.Message, ex);
            }
        }

        /// <summary>
        /// Asynchronously writes the "SPARQL Query Results XML Format" stream corresponding to the SELECT query result
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public Task ToSparqlXmlResultAsync(Stream outputStream)
            => Task.Run(() => ToSparqlXmlResult(outputStream));

        /// <summary>
        /// Writes the "SPARQL Query Results XML Format" file corresponding to the SELECT query result
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public void ToSparqlXmlResult(string filepath)
            => ToSparqlXmlResult(new FileStream(filepath, FileMode.Create));

        /// <summary>
        /// Asynchronously writes the "SPARQL Query Results XML Format" file corresponding to the SELECT query result
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public Task ToSparqlXmlResultAsync(string filepath)
            => Task.Run(() => ToSparqlXmlResult(filepath));
        #endregion

        #region Read
        /// <summary>
        /// Reads the given "SPARQL Query Results XML Format" file into a SELECT query result
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public static RDFSelectQueryResult FromSparqlXmlResult(string filepath)
            => FromSparqlXmlResult(new FileStream(filepath, FileMode.Open));

        /// <summary>
        /// Asynchronously reads the given "SPARQL Query Results XML Format" file into a SELECT query result
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public static Task<RDFSelectQueryResult> FromSparqlXmlResultAsync(string filepath)
            => Task.Run(() => FromSparqlXmlResult(filepath));

        /// <summary>
        /// Reads the given "SPARQL Query Results XML Format" stream into a SELECT query result
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public static RDFSelectQueryResult FromSparqlXmlResult(Stream inputStream)
        {
            RDFSelectQueryResult result = new RDFSelectQueryResult();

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

                        #region document
                        XmlDocument srxDoc = new XmlDocument { XmlResolver = null };
                        srxDoc.Load(xmlReader);
                        #endregion

                        #region results
                        bool foundHead = false;
                        bool foundResults = false;
                        foreach (XmlNode node in srxDoc.DocumentElement.ChildNodes)
                        {
                            #region HEAD
                            if (string.Equals(node.Name, "HEAD", StringComparison.OrdinalIgnoreCase))
                            {
                                foundHead = true;
                                foreach (XmlNode varNode in node.ChildNodes)
                                {
                                    #region VARIABLE
                                    if (string.Equals(varNode.Name, "VARIABLE", StringComparison.OrdinalIgnoreCase))
                                    {
                                        if (varNode.Attributes == null || varNode.Attributes.Count == 0)
                                            throw new Exception("one \"variable\" node was found without attributes.");
                                        if (string.IsNullOrEmpty(varNode.Attributes["name"]?.Value))
                                            throw new Exception("one \"variable\" node was found without, or with empty, \"name\" attribute.");

                                        result.ResultTable.AddColumn(ToColumnName(varNode.Attributes["name"].Value));
                                    }
                                    #endregion
                                }
                            }
                            #endregion

                            #region RESULTS
                            else if (string.Equals(node.Name, "RESULTS", StringComparison.OrdinalIgnoreCase))
                            {
                                if (!foundHead)
                                    throw new Exception("\"head\" node was not found, or was after \"results\" node.");

                                foundResults = true;
                                foreach (XmlNode resNode in node.ChildNodes)
                                {
                                    #region RESULT
                                    if (string.Equals(resNode.Name, "RESULT", StringComparison.OrdinalIgnoreCase))
                                    {
                                        Dictionary<string, RDFPatternMember> results = new Dictionary<string, RDFPatternMember>();
                                        foreach (XmlNode bindingNode in resNode.ChildNodes)
                                        {
                                            bool foundUri = false;
                                            bool foundLit = false;

                                            #region BINDING
                                            if (string.Equals(bindingNode.Name, "BINDING", StringComparison.OrdinalIgnoreCase))
                                            {
                                                if (bindingNode.Attributes == null || bindingNode.Attributes.Count == 0)
                                                    throw new Exception("one \"binding\" node was found without attributes.");
                                                if (string.IsNullOrEmpty(bindingNode.Attributes["name"]?.Value))
                                                    throw new Exception("one \"binding\" node was found without, or with empty, \"name\" attribute.");
                                                if (!bindingNode.HasChildNodes)
                                                    throw new Exception("one \"binding\" node was found without children.");

                                                //The result row is keyed by column names so the binding name gets the same normalization as the head variables
                                                string bindingColumnName = ToColumnName(bindingNode.Attributes["name"].Value);

                                                #region URI
                                                if (string.Equals(bindingNode.FirstChild.Name, "URI", StringComparison.OrdinalIgnoreCase))
                                                {
                                                    //A "uri" node holds the resource itself so it must be an absolute Uri
                                                    if (RDFModelUtilities.GetUriFromString(bindingNode.InnerText) == null)
                                                        throw new Exception("one \"uri\" node contained data not corresponding to a valid Uri.");

                                                    foundUri = true;
                                                    results.Add(bindingColumnName, new RDFResource(bindingNode.InnerText));
                                                }
                                                #endregion

                                                #region BNODE
                                                else if (string.Equals(bindingNode.FirstChild.Name, "BNODE", StringComparison.OrdinalIgnoreCase))
                                                {
                                                    //A "bnode" node holds a blank node label (e.g. "b0") which is not a Uri: RDFSharp names blank nodes with the "bnode:" prefix,
                                                    //that the documents it writes already carry whereas other SPARQL endpoints answer the bare label
                                                    string blankNodeValue = bindingNode.InnerText.StartsWith("bnode:", StringComparison.OrdinalIgnoreCase)
                                                                                ? bindingNode.InnerText
                                                                                : "bnode:" + bindingNode.InnerText;

                                                    //The label becomes part of the blank node Uri so it must not contain spaces or characters forbidden in a Uri
                                                    if (RDFModelUtilities.GetUriFromString(blankNodeValue) == null)
                                                        throw new Exception("one \"bnode\" node contained a label not usable as a blank node.");

                                                    //The binding carries a resource, so the row needs no "literal" child
                                                    foundUri = true;
                                                    //The row holds the blank node under its RDFSharp name, as every other reader gives it
                                                    results.Add(bindingColumnName, new RDFResource(blankNodeValue));
                                                }
                                                #endregion

                                                #region LITERAL
                                                else if (string.Equals(bindingNode.FirstChild.Name, "LITERAL", StringComparison.OrdinalIgnoreCase))
                                                {
                                                    foundLit = true;
                                                    if (bindingNode.FirstChild.Attributes == null || bindingNode.FirstChild.Attributes.Count == 0)
                                                        results.Add(bindingColumnName, new RDFPlainLiteral(bindingNode.InnerText));
                                                    else if (!string.IsNullOrEmpty(bindingNode.FirstChild.Attributes["datatype"]?.Value))
                                                        results.Add(bindingColumnName, ToTypedLiteral(bindingNode.FirstChild.InnerText, bindingNode.FirstChild.Attributes["datatype"].Value));
                                                    else if (!string.IsNullOrEmpty(bindingNode.FirstChild.Attributes["xml:lang"]?.Value))
                                                        results.Add(bindingColumnName, new RDFPlainLiteral(bindingNode.FirstChild.InnerText, bindingNode.FirstChild.Attributes["xml:lang"].Value));
                                                    else
                                                        throw new Exception("one \"literal\" node was found with attribute different from \"datatype\" or \"xml:lang\".");
                                                }
                                                #endregion
                                            }
                                            #endregion

                                            if (!foundUri && !foundLit)
                                                throw new Exception("one \"binding\" node was found without mandatory child \"uri\" or \"literal\".");
                                        }
                                        result.ResultTable.AddRow(results);
                                    }
                                    #endregion
                                }
                            }
                            #endregion
                        }

                        if (!foundHead)
                            throw new Exception("mandatory \"head\" node was not found");
                        if (!foundResults)
                            throw new Exception("mandatory \"results\" node was not found");
                        #endregion
                    }
                }
                #endregion
            }
            catch (Exception ex)
            {
                throw new RDFQueryException("Cannot read given \"SPARQL Query Results XML Format\" source because: " + ex.Message, ex);
            }

            return result;

            #region Utilities
            //SRX names variables without "?" while the library columns require it: documents written with it are accepted as they are
            string ToColumnName(string srxVariableName)
                => srxVariableName.StartsWith("?", StringComparison.Ordinal) ? srxVariableName : $"?{srxVariableName}";

            RDFTypedLiteral ToTypedLiteral(string literalValue, string datatypeIri)
            {
                RDFDatatype literalDatatype = RDFDatatypeRegister.GetDatatype(datatypeIri);
                if (literalDatatype != null)
                {
                    try { return new RDFTypedLiteral(literalValue, literalDatatype); }
                    catch (RDFModelException) { /* The value is malformed: it is given below without being interpreted */ }
                }

                //An endpoint may answer with a datatype unknown to the library or with a malformed value like "abc"^^xsd:integer:
                //one of them must not lose all the other results, so the literal keeps the value and the datatype it came with
                return new RDFTypedLiteral(literalValue, new RDFDatatype(new Uri(datatypeIri), RDFModelEnums.RDFDatatypes.RDFS_LITERAL, null));
            }
            #endregion
        }

        /// <summary>
        /// Asynchronously reads the given "SPARQL Query Results XML Format" stream into a SELECT query result
        /// </summary>
        /// <exception cref="RDFQueryException"></exception>
        public static Task<RDFSelectQueryResult> FromSparqlXmlResultAsync(Stream inputStream)
            => Task.Run(() => FromSparqlXmlResult(inputStream));
        #endregion

        #endregion
    }
}