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
using System.IO;
using System.Linq;
using System.Text;
using RDFSharp.Query;

namespace RDFSharp.Model
{
    /// <summary>
    /// RDFTurtle is responsible for managing serialization to and from Turtle data format.
    /// </summary>
    internal static class RDFTurtle
    {
        #region Methods

        #region Write
        /// <summary>
        /// Serializes the given graph to the given filepath using Turtle data format.
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        internal static void Serialize(RDFGraph graph, string filepath)
            => Serialize(graph, new FileStream(filepath, FileMode.Create));

        /// <summary>
        /// Serializes the given graph to the given stream using Turtle data format.
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        internal static void Serialize(RDFGraph graph, Stream outputStream)
        {
            try
            {
                #region serialize
                using (StreamWriter sw = new StreamWriter(outputStream, RDFModelUtilities.UTF8_NoBOM))
                {
                    //Collect namespaces
                    List<RDFNamespace> prefixes = RDFModelUtilities.GetGraphNamespaces(graph);

                    //Write namespaces
                    foreach (RDFNamespace ns in prefixes.OrderBy(n => n.NamespacePrefix))
                        sw.WriteLine($"@prefix {ns.NamespacePrefix}: <{ns.NamespaceUri.OriginalString}>.");
                    sw.WriteLine(string.Concat("@base <", graph.Context.OriginalString, $">.{Environment.NewLine}"));

                    //Write graph
                    WriteTurtleGraph(sw, graph, prefixes, false);
                }
                #endregion
            }
            catch (Exception ex)
            {
                throw new RDFModelException("Cannot serialize Turtle because: " + ex.Message, ex);
            }
        }
        #endregion

        #region Read
        /// <summary>
        /// Deserializes the given Turtle filepath to a graph.
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        internal static RDFGraph Deserialize(string filepath)
            => Deserialize(new FileStream(filepath, FileMode.Open), null);

        /// <summary>
        /// Deserializes the given Turtle stream to a graph
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        internal static RDFGraph Deserialize(Stream inputStream, Uri graphContext)
        {
            RDFGraph result = new RDFGraph().SetContext(graphContext);
            RDFTurtleContext turtleContext = new RDFTurtleContext
            {
                //Term-level parsers resolve base IRI and prefixes through this graph-backed resolver, which
                //reads the graph LIVE so that @base/@prefix directives parsed mid-document are honored
                Resolver = new RDFGraphTermResolver(result)
            };

            try
            {
                #region deserialize
                using (StreamReader sReader = new StreamReader(inputStream, RDFModelUtilities.UTF8_NoBOM))
                {
                    //Wrap the reader so the parser can pull code points on demand
                    //instead of materializing the whole input as a string
                    turtleContext.Reader = new RDFPushbackReader(sReader);

                    //Parse Turtle data
                    int bufferChar = SkipWhitespace(turtleContext);
                    while (bufferChar != -1)
                    {
                        ParseStatement(turtleContext, result);
                        //After parsing of a statement we discard spaces and comments
                        //and seek for the next eventual statement, until finally EOL
                        bufferChar = SkipWhitespace(turtleContext);
                    }
                }
                RDFNamespaceRegister.RemoveTemporaryNamespaces();
                #endregion
            }
            catch (Exception ex)
            {
                throw new RDFModelException("Cannot deserialize Turtle because: " + ex.Message, ex);
            }

            return result;
        }
        #endregion

        #region Utilities

        #region Declarations
        /// <summary>
        /// Represents the context of the Turtle parser
        /// </summary>
        internal class RDFTurtleContext
        {
            #region Properties
            /// <summary>
            /// Pull-style reader over the Turtle input
            /// </summary>
            internal RDFPushbackReader Reader { get; set; }

            /// <summary>
            /// Supplies base IRI and prefix-to-namespace resolution to the term-level parsers, decoupling
            /// them from RDFGraph so the very same parsers can be reused by the SPARQL parser.
            /// </summary>
            internal RDFTermResolver Resolver { get; set; }

            /// <summary>
            /// Indicates the current subject
            /// </summary>
            internal RDFResource Subject { get; set; }

            /// <summary>
            /// Indicates the current predicate
            /// </summary>
            internal RDFResource Predicate { get; set; }

            /// <summary>
            /// Indicates the current object/literal
            /// </summary>
            internal RDFPatternMember Object { get; set; }

            /// <summary>
            /// Context for Uri hashing
            /// </summary>
            internal Dictionary<string, long> HashContext { get; }
            #endregion

            #region Ctors
            internal RDFTurtleContext()
                => HashContext = new Dictionary<string, long>();
            #endregion
        }

        /// <summary>
        /// <para>
        /// Pull-style reader with bounded LIFO pushback over a TextReader.
        /// Lets the Turtle/TriG parser peek and rewind a small number of UTF-16 chars
        /// without ever holding the full input in memory.
        /// </para>
        /// <para>
        /// Capacity is sized for the worst-case parser pushback: ParseStatement reads up
        /// to 8 code points (16 UTF-16 chars if all supplementary) before deciding whether
        /// to rewind. 32 chars gives a 2x safety margin over that worst case.
        /// </para>
        /// </summary>
        internal sealed class RDFPushbackReader
        {
            private const int DefaultPushbackCapacity = 32;

            private readonly TextReader _reader;
            private readonly char[] _pushback;
            private int _pushbackSize;
            private int _line = 1;
            private int _column;

            /// <summary>
            /// 1-based line of the next char to be read from the underlying source.
            /// Pushback re-reads do not move this counter, so error messages reflect
            /// the deepest position reached in the underlying stream.
            /// </summary>
            internal int Line => _line;

            /// <summary>
            /// 1-based column of the next char to be read from the underlying source.
            /// </summary>
            internal int Column => _column;

            internal RDFPushbackReader(TextReader reader, int pushbackCapacity=DefaultPushbackCapacity)
            {
                _reader = reader;
                _pushback = new char[pushbackCapacity];
            }

            /// <summary>
            /// Reads the next UTF-16 char, draining the pushback first.
            /// Returns -1 at EOF.
            /// </summary>
            internal int Read()
            {
                if (_pushbackSize > 0)
                    return _pushback[--_pushbackSize];

                int c = _reader.Read();
                if (c == -1)
                    return -1;

                if (c == '\n')
                {
                    _line++;
                    _column = 0;
                }
                else
                {
                    _column++;
                }
                return c;
            }

            /// <summary>
            /// Pushes a single UTF-16 char back so it will be returned by the next Read().
            /// Throws if the bounded pushback buffer would overflow — that signals a parser bug.
            /// </summary>
            internal void Push(char c)
            {
                if (_pushbackSize >= _pushback.Length)
                    throw new InvalidOperationException(
                        $"RDFPushbackReader pushback buffer overflow (capacity={_pushback.Length}). " +
                        "This indicates a parser bug: too many chars unread without an intervening read.");
                _pushback[_pushbackSize++] = c;
            }
        }
        #endregion

        #region Parse.CodePoint
        /// <summary>
        /// Peeks at the next Unicode code point without advancing the reader
        /// </summary>
        internal static int PeekCodePoint(RDFTurtleContext turtleContext)
        {
            int codePoint = ReadCodePoint(turtleContext);
            UnreadCodePoint(turtleContext, codePoint);
            return codePoint;
        }

        /// <summary>
        /// Reads the next Unicode code point from the reader, assembling
        /// surrogate pairs into a single supplementary code point.
        /// </summary>
        internal static int ReadCodePoint(RDFTurtleContext turtleContext)
        {
            int high = turtleContext.Reader.Read();
            if (high == -1)
                return -1; //EOF

            if (char.IsHighSurrogate((char)high))
            {
                int low = turtleContext.Reader.Read();
                if (low == -1)
                    return high;
                if (char.IsLowSurrogate((char)low))
                    return char.ConvertToUtf32((char)high, (char)low);
                //Lone high surrogate: preserve historical behaviour (the trailing
                //char is consumed and the high surrogate is returned alone)
            }
            return high;
        }

        /// <summary>
        /// Unreads the given Unicode code point so the next ReadCodePoint returns it.
        /// </summary>
        internal static void UnreadCodePoint(RDFTurtleContext turtleContext, int codePoint)
        {
            if (codePoint == -1)
                return;

            if (IsSupplementaryCodePoint(codePoint))
            {
                string surrogatePair = char.ConvertFromUtf32(codePoint);
                //Push low surrogate first so the LIFO buffer pops high before low
                turtleContext.Reader.Push(surrogatePair[1]);
                turtleContext.Reader.Push(surrogatePair[0]);
            }
            else
            {
                turtleContext.Reader.Push((char)codePoint);
            }
        }

        /// <summary>
        /// Unreads each char of the given string so that subsequent reads return
        /// the chars in their original order. Iterates in reverse: the last char
        /// is pushed first so the LIFO buffer pops codePoints[0], codePoints[1], ...
        /// </summary>
        internal static void UnreadCodePoint(RDFTurtleContext turtleContext, string codePoints)
        {
            if (string.IsNullOrEmpty(codePoints))
                return;

            for (int i = codePoints.Length - 1; i >= 0; i--)
                turtleContext.Reader.Push(codePoints[i]);
        }
        #endregion

        #region Parse.TurtleContext
        /// <summary>
        /// Gets the actual coordinates within Turtle context (for error messages).
        /// </summary>
        internal static string GetTurtleContextCoordinates(RDFTurtleContext turtleContext)
            => $"[LINE:{turtleContext.Reader.Line},COL:{turtleContext.Reader.Column}]";
        #endregion

        #region Parse.Grammar
        /// <summary>
        /// Parses the Turtle data in order to detect a valid directive or statement
        /// </summary>
        internal static void ParseStatement(RDFTurtleContext turtleContext, RDFGraph result)
        {
            StringBuilder sb = new StringBuilder(8);
            do
            {
                int codePoint = ReadCodePoint(turtleContext);
                //The IRI can follow its keyword without whitespace: @base<http://ex/>
                bool isStartOfIRI = codePoint == '<' && sb.Length > 0;
                //The empty prefix can do it only after @prefix, since "prefix:" is the name of a prefix
                bool isStartOfEmptyPrefix = codePoint == ':' && sb.Length > 0 && sb[0] == '@';
                if (codePoint == -1 || IsWhitespace(codePoint) || isStartOfIRI || isStartOfEmptyPrefix)
                {
                    UnreadCodePoint(turtleContext, codePoint);
                    break;
                }
                AppendCodePoint(sb, codePoint);
            } while (sb.Length < 8);

            string directive = sb.ToString();
            if (directive[0] == '@'
                 || directive.Equals("prefix", StringComparison.OrdinalIgnoreCase)
                 || directive.Equals("base", StringComparison.OrdinalIgnoreCase)
                 || directive.Equals("version", StringComparison.OrdinalIgnoreCase))
            {
                ParseDirective(turtleContext, result, directive);
                SkipWhitespace(turtleContext);
                // Turtle @base and @prefix directives MUST end with "."
                if (directive[0] == '@')
                {
                    VerifyCharacterOrFail(turtleContext, ReadCodePoint(turtleContext), ".");
                }
                // SPARQL BASE and PREFIX directives MUST NOT end with "."
                else
                {
                    if (PeekCodePoint(turtleContext) == '.')
                        throw new RDFModelException("SPARQL directive '" + directive + "' must not end with '.'" + GetTurtleContextCoordinates(turtleContext));
                }
            }
            else
            {
                UnreadCodePoint(turtleContext, directive);
                ParseTriples(turtleContext, result);
                SkipWhitespace(turtleContext);
                VerifyCharacterOrFail(turtleContext, ReadCodePoint(turtleContext), ".");
            }
        }

        /// <summary>
        /// Parses the Turtle data in order to detect a valid directive
        /// </summary>
        internal static void ParseDirective(RDFTurtleContext turtleContext, RDFGraph result, string directive)
        {
            switch (directive.ToLowerInvariant())
            {
                case "@prefix":
                case "prefix":
                    ParsePrefixID(turtleContext);
                    break;

                case "@base":
                case "base":
                    ParseBase(turtleContext, result);
                    break;

                case "@version":
                case "version":
                    throw new RDFModelException("Found version directive: this announces presence of unsupported RDF-Star/SPARQL-Star data!");

                //Any other directives are not allowed
                default:
                    throw new RDFModelException($"Found unknown directive: {directive} {GetTurtleContextCoordinates(turtleContext)}");
            }
        }

        /// <summary>
        /// Parses the Turtle data in order to detect a valid statement
        /// </summary>
        internal static void ParseTriples(RDFTurtleContext turtleContext, RDFGraph result)
        {
            int bufChar = PeekCodePoint(turtleContext);

            // If the first character is an open bracket we need to decide which of
            // the two parsing methods for blank nodes to use
            if (bufChar == '[')
            {
                ReadCodePoint(turtleContext);
                SkipWhitespace(turtleContext);
                bufChar = PeekCodePoint(turtleContext);
                if (bufChar == ']')
                {
                    ReadCodePoint(turtleContext);
                    turtleContext.Subject = new RDFResource();
                    SkipWhitespace(turtleContext);
                    ParsePredicateObjectList(turtleContext, result);
                }
                else
                {
                    //ParseImplicitBlank expects to read '[' itself, then skip whitespace.
                    //Push '[' back into the pushback buffer (we already consumed the
                    //whitespace; ParseImplicitBlank's own SkipWhitespace will be a no-op).
                    UnreadCodePoint(turtleContext, '[');
                    turtleContext.Subject = ParseImplicitBlank(turtleContext, result);
                }
                SkipWhitespace(turtleContext);
                bufChar = PeekCodePoint(turtleContext);

                // if this is not the end of the statement, recurse into the list of
                // predicate and objects, using the subject parsed above as the subject
                // of the statement.
                if (bufChar != '.')
                    ParsePredicateObjectList(turtleContext, result);
            }
            else
            {
                ParseSubject(turtleContext, result);
                SkipWhitespace(turtleContext);
                ParsePredicateObjectList(turtleContext, result);
            }

            turtleContext.Subject = null;
            turtleContext.Predicate = null;
            turtleContext.Object = null;
        }

        /// <summary>
        /// Parses the Turtle data in order to detect a valid statement subject
        /// </summary>
        internal static void ParseSubject(RDFTurtleContext turtleContext, RDFGraph result)
        {
            switch (PeekCodePoint(turtleContext))
            {
                case '(':
                    turtleContext.Subject = ParseCollection(turtleContext, result);
                    break;
                case '[':
                    turtleContext.Subject = ParseImplicitBlank(turtleContext, result);
                    break;
                default:
                    {
                        object value = ParseValue(turtleContext);
                        switch (value)
                        {
                            case Uri parsedUri:
                                turtleContext.Subject = new RDFResource(parsedUri.OriginalString, turtleContext.HashContext);
                                break;
                            case RDFResource valueResource:
                                turtleContext.Subject = valueResource;
                                break;
                            default:
                                {
                                    if (value != null)
                                        throw new RDFModelException("Illegal subject value: " + value + GetTurtleContextCoordinates(turtleContext));
                                    break;
                                }
                        }
                        break;
                    }
            }
        }

        /// <summary>
        /// Parses the Turtle data in order to detect a valid statement predicate
        /// </summary>
        internal static RDFResource ParsePredicate(RDFTurtleContext turtleContext, RDFGraph result)
        {
            // Check if the short-cut 'a' is used
            int bufChar1 = ReadCodePoint(turtleContext);
            if (bufChar1 == 'a')
            {
                int bufChar2 = ReadCodePoint(turtleContext);

                if (IsWhitespace(bufChar2))
                    // Short-cut is used, return the rdf:type URI
                    return RDFVocabulary.RDF.TYPE;

                // Short-cut is not used, unread all characters
                UnreadCodePoint(turtleContext, bufChar2);
            }
            UnreadCodePoint(turtleContext, bufChar1);

            // Predicate is a normal resource
            object predicate = ParseValue(turtleContext);
            switch (predicate)
            {
                case Uri parsedUri:
                    return new RDFResource(parsedUri.OriginalString, turtleContext.HashContext);
                case RDFResource predRes:
                    return predRes;
                default:
                    throw new RDFModelException("Illegal predicate value: " + predicate + GetTurtleContextCoordinates(turtleContext));
            }
        }

        /// <summary>
        /// Parses the Turtle data in order to detect a valid statement predicate-object list
        /// </summary>
        internal static void ParsePredicateObjectList(RDFTurtleContext turtleContext, RDFGraph result)
        {
            turtleContext.Predicate = ParsePredicate(turtleContext, result);

            SkipWhitespace(turtleContext);

            ParseObjectList(turtleContext, result);

            while (SkipWhitespace(turtleContext) == ';')
            {
                ReadCodePoint(turtleContext);

                int bufChar = SkipWhitespace(turtleContext);
                if (bufChar == '.' || bufChar == ']' || bufChar == '}') break;

                if (bufChar == ';')
                    // empty predicateObjectList, skip to next
                    continue;

                turtleContext.Predicate = ParsePredicate(turtleContext, result);

                SkipWhitespace(turtleContext);

                ParseObjectList(turtleContext, result);
            }
        }

        /// <summary>
        /// Parses the Turtle data in order to detect a valid statement object list
        /// </summary>
        internal static void ParseObjectList(RDFTurtleContext turtleContext, RDFGraph result)
        {
            ParseObject(turtleContext, result);

            while (SkipWhitespace(turtleContext) == ',')
            {
                ReadCodePoint(turtleContext);
                SkipWhitespace(turtleContext);
                ParseObject(turtleContext, result);
            }
        }

        /// <summary>
        /// Parses the Turtle data in order to detect a valid statement object
        /// </summary>
        internal static void ParseObject(RDFTurtleContext turtleContext, RDFGraph result)
        {
            switch (PeekCodePoint(turtleContext))
            {
                case '(':
                    turtleContext.Object = ParseCollection(turtleContext, result);
                    break;
                case '[':
                    turtleContext.Object = ParseImplicitBlank(turtleContext, result);
                    break;
                default:
                    object value = ParseValue(turtleContext); //Uri or RDFPatternMember
                    switch (value)
                    {
                        case Uri parsedUri:
                            turtleContext.Object = new RDFResource(parsedUri.OriginalString, turtleContext.HashContext);
                            break;
                        case RDFPatternMember pmemberValue:
                            turtleContext.Object = pmemberValue;
                            break;
                    }
                    break;
            }

            //report statement
            if (turtleContext.Object is RDFLiteral tcLit)
                result.AddTriple(new RDFTriple(turtleContext.Subject, turtleContext.Predicate, tcLit));
            else
                result.AddTriple(new RDFTriple(turtleContext.Subject, turtleContext.Predicate, (RDFResource)turtleContext.Object));
        }

        /// <summary>
        /// Parses a collection, e.g. ( item1 item2 item3 )
        /// </summary>
        internal static RDFResource ParseCollection(RDFTurtleContext turtleContext, RDFGraph result)
        {
            VerifyCharacterOrFail(turtleContext, ReadCodePoint(turtleContext), "(");

            int bufChar = SkipWhitespace(turtleContext);
            if (bufChar == ')')
            {
                // Empty list (rdf:Nil)
                ReadCodePoint(turtleContext);
                return RDFVocabulary.RDF.NIL;
            }

            //report statement
            RDFResource listRoot = new RDFResource();
            result.AddTriple(new RDFTriple(listRoot, RDFVocabulary.RDF.TYPE, RDFVocabulary.RDF.LIST));

            // Remember current subject and predicate
            RDFResource oldSubject = turtleContext.Subject;
            RDFResource oldPredicate = turtleContext.Predicate;

            // generated bNode becomes subject, predicate becomes rdf:first
            turtleContext.Subject = listRoot;
            turtleContext.Predicate = RDFVocabulary.RDF.FIRST;

            ParseObject(turtleContext, result);

            RDFResource bNode = listRoot;
            while (SkipWhitespace(turtleContext) != ')')
            {
                // Create another list node and link it to the previous
                RDFResource newNode = new RDFResource();

                //report statement
                result.AddTriple(new RDFTriple(bNode, RDFVocabulary.RDF.TYPE, RDFVocabulary.RDF.LIST));
                result.AddTriple(new RDFTriple(bNode, RDFVocabulary.RDF.REST, newNode));

                // New node becomes the current
                turtleContext.Subject = bNode = newNode;

                ParseObject(turtleContext, result);
            }

            // Skip ')'
            ReadCodePoint(turtleContext);

            // Close the list
            result.AddTriple(new RDFTriple(bNode, RDFVocabulary.RDF.TYPE, RDFVocabulary.RDF.LIST));
            result.AddTriple(new RDFTriple(bNode, RDFVocabulary.RDF.REST, RDFVocabulary.RDF.NIL));

            // Restore previous subject and predicate
            turtleContext.Subject = oldSubject;
            turtleContext.Predicate = oldPredicate;

            return listRoot;
        }

        /// <summary>
        /// Parses an implicit blank node. This method parses the token []
        /// and predicateObjectLists that are surrounded by square brackets.
        /// </summary>
        internal static RDFResource ParseImplicitBlank(RDFTurtleContext turtleContext, RDFGraph result)
        {
            VerifyCharacterOrFail(turtleContext, ReadCodePoint(turtleContext), "[");
            RDFResource bNode = new RDFResource(); // createBNode()

            SkipWhitespace(turtleContext);
            int bufChar = ReadCodePoint(turtleContext);
            if (bufChar != ']')
            {
                UnreadCodePoint(turtleContext, bufChar);

                // Remember current subject and predicate
                RDFResource oldSubject = turtleContext.Subject;
                RDFResource oldPredicate = turtleContext.Predicate;

                // generated bNode becomes subject
                turtleContext.Subject = bNode;

                // Enter recursion with nested predicate-object list
                SkipWhitespace(turtleContext);
                ParsePredicateObjectList(turtleContext, result);
                SkipWhitespace(turtleContext);

                // Read closing bracket
                VerifyCharacterOrFail(turtleContext, ReadCodePoint(turtleContext), "]");

                // Restore previous subject and predicate
                turtleContext.Subject = oldSubject;
                turtleContext.Predicate = oldPredicate;
            }

            return bNode;
        }

        /// <summary>
        /// Parses the Turtle data in order to detect a valid namespace prefix
        /// </summary>
        internal static void ParsePrefixID(RDFTurtleContext turtleContext)
        {
            SkipWhitespace(turtleContext);

            // Read prefix ID (e.g. "rdf:" or ":")
            StringBuilder prefixID = new StringBuilder();
            while (true)
            {
                int bufChar = ReadCodePoint(turtleContext);
                if (bufChar == ':')
                {
                    UnreadCodePoint(turtleContext, bufChar);
                    break;
                }

                if (IsWhitespace(bufChar))
                    break;

                if (bufChar == -1)
                    throw new RDFModelException("Unexpected end of Turtle file" + GetTurtleContextCoordinates(turtleContext));

                AppendCodePoint(prefixID, bufChar);
            }

            SkipWhitespace(turtleContext);
            VerifyCharacterOrFail(turtleContext, ReadCodePoint(turtleContext), ":");
            SkipWhitespace(turtleContext);

            // Read the namespace URI
            Uri nspace = ParseURI(turtleContext);

            // Store and report this namespace mapping
            string prefixStr = prefixID.ToString();
            string namespaceStr = nspace.OriginalString;
            // Record the declaration on the resolver so this prefix always resolves while parsing THIS document,
            // even if AddNamespace below cannot store it (e.g. its IRI collides with an already-registered namespace)
            (turtleContext.Resolver as RDFGraphTermResolver)?.RegisterDeclaredPrefix(prefixStr, namespaceStr);
            // The empty prefix has no name to be registered under: it lives only in this document and, like any other prefix,
            // it leaves the base alone, so <> and the relative IRIs after it still resolve against the document
            if (prefixStr.Length == 0)
                return;

            //Support eventual redefinement of temporary namespaces
            RDFNamespace registerNSpace = RDFNamespaceRegister.GetByPrefix(prefixStr);
            if (registerNSpace == null)
                RDFNamespaceRegister.AddNamespace(new RDFNamespace(prefixStr, namespaceStr).SetTemporary(true));
            else if (registerNSpace.IsTemporary)
            {
                RDFNamespaceRegister.RemoveByPrefix(prefixStr);
                RDFNamespaceRegister.AddNamespace(new RDFNamespace(prefixStr, namespaceStr).SetTemporary(true));
            }
        }

        /// <summary>
        /// Parses the Turtle data in order to detect a valid base directive
        /// </summary>
        internal static void ParseBase(RDFTurtleContext turtleContext, RDFGraph result)
        {
            SkipWhitespace(turtleContext);
            Uri baseURI = ParseURI(turtleContext);
            result.SetContext(baseURI);
        }

        /// <summary>
        /// Parses an IRIREF ("&lt;...&gt;"), resolving it against the current base Uri if relative
        /// </summary>
        internal static Uri ParseURI(RDFTurtleContext turtleContext)
        {
            StringBuilder uriBuf = new StringBuilder();

            // First character should be '<'
            int bufChar = ReadCodePoint(turtleContext);
            VerifyCharacterOrFail(turtleContext, bufChar, "<");

            // Read up to the next '>' character
            while (true)
            {
                bufChar = ReadCodePoint(turtleContext);
                if (bufChar == '>')
                    break;

                if (bufChar == -1)
                    throw new RDFModelException("Unexpected end of Turtle file" + GetTurtleContextCoordinates(turtleContext));

                //Control chars (space included) and '<"{}|^`' are illegal unescaped inside an IRIREF
                if (bufChar <= 0x20 || bufChar == '<' || bufChar == '"' || bufChar == '{' || bufChar == '}' || bufChar == '|' || bufChar == '^' || bufChar == '`')
                    throw new RDFModelException("Uri included an illegal character: '" + char.ConvertFromUtf32(bufChar) + "'" + GetTurtleContextCoordinates(turtleContext));

                AppendCodePoint(uriBuf, bufChar);

                if (bufChar == '\\')
                {
                    // This escapes the next character, which might be a '>'
                    bufChar = ReadCodePoint(turtleContext);
                    if (bufChar == -1)
                        throw new RDFModelException("Unexpected end of Turtle file" + GetTurtleContextCoordinates(turtleContext));
                    if (bufChar != 'u' && bufChar != 'U')
                        throw new RDFModelException("Uri includes string escapes: '\\" + bufChar + "'" + GetTurtleContextCoordinates(turtleContext));

                    AppendCodePoint(uriBuf, bufChar);
                }
            }

            string uriString = DecodeString(turtleContext, uriBuf.ToString());

            //An IRI cannot hold controls, space or <>"{}|^`\, not even through \u escapes: a base or a prefix made of
            //them would be printed back outside its <...> delimiters (Turtle, TriG and SPARQL all read IRIs here)
            if (uriString.IndexOfAny(RDFModelUtilities.IriForbiddenChars) >= 0 || uriString.Any(uriChar => uriChar <= ' '))
                throw new RDFModelException("Uri is not well-formed" + GetTurtleContextCoordinates(turtleContext));

            //An IRI reference is absolute per RFC 3986 iff it opens with a genuine "scheme:" prefix
            if (HasSchemePrefix(uriString))
            {
                //Uri.TryCreate(..., UriKind.Absolute) alone is not enough here: it also accepts scheme-less
                //OS-style paths like "/x" or "//host/x" by silently assigning them an implicit "file" scheme
                if (!Uri.TryCreate(uriString, UriKind.Absolute, out Uri absoluteUri))
                    throw new RDFModelException("Uri is not well-formed" + GetTurtleContextCoordinates(turtleContext));
                return absoluteUri;
            }

            //No scheme: it is a relative reference, resolvable only against a base Uri
            if (string.IsNullOrEmpty(turtleContext.Resolver.BaseUri)
                 || !Uri.TryCreate(turtleContext.Resolver.BaseUri, UriKind.Absolute, out _))
                throw new RDFModelException("Found relative Uri reference '" + uriString + "' with no usable base Uri to resolve it against" + GetTurtleContextCoordinates(turtleContext));

            //The reference resolves against the base as RFC 3986 defines, on the IRIs as written: System.Uri would decode
            //escapes like "%20", add a "/" after a bare authority and keep the dot segments of "/./g" in its original string
            string resolvedUriString = RDFModelUtilities.ResolveRelativeIri(turtleContext.Resolver.BaseUri, uriString);

            //A network-path reference may bring an authority that is no valid host or port, like "//[x" or "//a:99999"
            if (!Uri.TryCreate(resolvedUriString, UriKind.Absolute, out Uri resolvedUri))
                throw new RDFModelException("Uri is not well-formed" + GetTurtleContextCoordinates(turtleContext));
            return resolvedUri;

            #region Utilities
            //True iff the string opens with an RFC 3986 scheme ("ALPHA *(ALPHA / DIGIT / '+' / '-' / '.') ':'")
            bool HasSchemePrefix(string candidateUriString)
            {
                int colonIndex = candidateUriString.IndexOf(':');
                if (colonIndex <= 0)
                    return false;

                //First scheme character must be a letter
                char firstChar = candidateUriString[0];
                if ((firstChar < 'a' || firstChar > 'z') && (firstChar < 'A' || firstChar > 'Z'))
                    return false;

                //The rest may also contain digits, '+', '-', '.'
                for (int i = 1; i < colonIndex; i++)
                {
                    char c = candidateUriString[i];
                    bool isSchemeChar = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')
                                         || c == '+' || c == '-' || c == '.';
                    if (!isSchemeChar)
                        return false;
                }
                return true;
            }
            #endregion
        }

        /// <summary>
        /// Parses an RDF value. This method parses uriref, qname, node ID, quoted
        /// literal, integer, double and boolean.
        /// </summary>
        internal static object ParseValue(RDFTurtleContext turtleContext)
        {
            int bufChar = PeekCodePoint(turtleContext);
            if (bufChar == '<')
                return ParseURI(turtleContext); // uriref, e.g. <foo://bar>
            if (bufChar == ':' || IsPrefixStartChar(bufChar))
                return ParseQNameOrBoolean(turtleContext); // qname or boolean

            switch (bufChar)
            {
                case '_':
                    return ParseNodeID(turtleContext); // node ID, e.g. _:n1
                case '"':
                case '\'':
                    return ParseQuotedLiteral(turtleContext); // quoted literal, e.g. "foo" or """foo""" or 'foo' or '''foo'''
            }
            if (IsNumber(bufChar) || bufChar == '.' || bufChar == '+' || bufChar == '-')
                return ParseNumber(turtleContext); // integer or double, e.g. 123 or 1.2e3

            if (bufChar == -1)
                throw new RDFModelException("Unexpected end of Turtle file" + GetTurtleContextCoordinates(turtleContext));

            throw new RDFModelException("Expected an RDF value here, found '" + char.ConvertFromUtf32(bufChar) + "'" + GetTurtleContextCoordinates(turtleContext));
        }

        /// <summary>
        /// Parses a blank node ID, e.g. _:node1
        /// </summary>
        internal static RDFResource ParseNodeID(RDFTurtleContext turtleContext)
        {
            // Node ID should start with "_:"
            VerifyCharacterOrFail(turtleContext, ReadCodePoint(turtleContext), "_");
            VerifyCharacterOrFail(turtleContext, ReadCodePoint(turtleContext), ":");

            // Read the node ID
            int bufChar = ReadCodePoint(turtleContext);
            if (bufChar == -1)
                throw new RDFModelException("Unexpected end of Turtle file" + GetTurtleContextCoordinates(turtleContext));
            if (!IsBLANK_NODE_LABEL_StartChar(bufChar))
                throw new RDFModelException("Expected a letter, found '" + (char)bufChar + "'" + GetTurtleContextCoordinates(turtleContext));

            StringBuilder name = new StringBuilder();
            AppendCodePoint(name, bufChar);

            // Read all following letter and numbers, they are part of the name
            bufChar = ReadCodePoint(turtleContext);

            // If we would never go into the loop we must unread now
            if (!IsBLANK_NODE_LABEL_Char(bufChar))
                UnreadCodePoint(turtleContext, bufChar);

            while (IsBLANK_NODE_LABEL_Char(bufChar))
            {
                int previous = bufChar;
                bufChar = ReadCodePoint(turtleContext);
                if (previous == '.' && (bufChar == -1 || IsWhitespace(bufChar) || bufChar == '<' || bufChar == '_'))
                {
                    UnreadCodePoint(turtleContext, bufChar);
                    UnreadCodePoint(turtleContext, previous);
                    break;
                }
                //Characters beyond U+FFFF take two UTF-16 units: a cast to char would cut them into a different character
                AppendCodePoint(name, previous);
                if (!IsBLANK_NODE_LABEL_Char(bufChar))
                    UnreadCodePoint(turtleContext, bufChar);
            }

            return new RDFResource($"bnode:{name}");
        }

        /// <summary>
        /// Parses a number
        /// </summary>
        internal static RDFTypedLiteral ParseNumber(RDFTurtleContext turtleContext)
        {
            StringBuilder value = new StringBuilder();
            RDFModelEnums.RDFDatatypes dt = RDFModelEnums.RDFDatatypes.XSD_INTEGER;

            int bufChar = ReadCodePoint(turtleContext);

            // read optional sign character
            if (bufChar == '+' || bufChar == '-')
            {
                AppendCodePoint(value, bufChar);
                bufChar = ReadCodePoint(turtleContext);
            }

            while (IsNumber(bufChar))
            {
                AppendCodePoint(value, bufChar);
                bufChar = ReadCodePoint(turtleContext);
            }

            if (bufChar == '.' || bufChar == 'e' || bufChar == 'E')
            {
                // read optional fractional digits
                if (bufChar == '.')
                {
                    int next = PeekCodePoint(turtleContext);
                    // Treat '.' as statement terminator at EOF only when we already parsed at least one digit
                    // (e.g., "30.") or when whitespace follows. Otherwise, attempt to parse as decimal
                    // which will surface a useful error for a stray '.' token.
                    if ((value.Length > 0 && next == -1) || IsWhitespace(PeekCodePoint(turtleContext)))
                    {
                        // We're parsing an integer that did not have a space before the period to end the statement
                    }
                    else
                    {
                        AppendCodePoint(value, bufChar);

                        bufChar = ReadCodePoint(turtleContext);

                        while (IsNumber(bufChar))
                        {
                            AppendCodePoint(value, bufChar);
                            bufChar = ReadCodePoint(turtleContext);
                        }

                        if (value.Length == 1)
                            // We've only parsed a '.'
                            throw new RDFModelException("Object for statement missing" + GetTurtleContextCoordinates(turtleContext));

                        // We're parsing a decimal or a double
                        dt = RDFModelEnums.RDFDatatypes.XSD_DECIMAL;
                    }
                }
                else
                {
                    if (value.Length == 0)
                        // We've only parsed a '.'
                        throw new RDFModelException("Object for statement missing" + GetTurtleContextCoordinates(turtleContext));
                }

                // read optional exponent
                if (bufChar == 'e' || bufChar == 'E')
                {
                    dt = RDFModelEnums.RDFDatatypes.XSD_DOUBLE;
                    AppendCodePoint(value, bufChar);

                    bufChar = ReadCodePoint(turtleContext);
                    if (bufChar == '+' || bufChar == '-')
                    {
                        AppendCodePoint(value, bufChar);
                        bufChar = ReadCodePoint(turtleContext);
                    }

                    if (!IsNumber(bufChar))
                        throw new RDFModelException("Exponent value missing" + GetTurtleContextCoordinates(turtleContext));

                    AppendCodePoint(value, bufChar);

                    bufChar = ReadCodePoint(turtleContext);
                    while (IsNumber(bufChar))
                    {
                        AppendCodePoint(value, bufChar);
                        bufChar = ReadCodePoint(turtleContext);
                    }
                }
            }

            // Unread last character, it isn't part of the number
            UnreadCodePoint(turtleContext, bufChar);

            // Return result as a typed literal
            return new RDFTypedLiteral(value.ToString(), dt);
        }

        /// <summary>
        /// Parses qnames and boolean values, which have equivalent starting characters
        /// </summary>
        internal static object ParseQNameOrBoolean(RDFTurtleContext turtleContext)
        {
            // First character should be a ':' or a letter
            int bufChar = ReadCodePoint(turtleContext);
            if (bufChar == -1)
                throw new RDFModelException("Unexpected end of Turtle file" + GetTurtleContextCoordinates(turtleContext));
            if (bufChar != ':' && !IsPrefixStartChar(bufChar))
                throw new RDFModelException("Expected a ':' or a letter, found '" + char.ConvertFromUtf32(bufChar) + "'" + GetTurtleContextCoordinates(turtleContext));

            int previousChar;
            string nspace;
            // The qname's prefix label (empty for the default ':local' form), kept for a precise error message when it cannot be resolved
            string prefixLabel = string.Empty;
            if (bufChar == ':')
            {
                // qname using default namespace (empty prefix label resolves to the default namespace)
                nspace = turtleContext.Resolver.ResolveNamespace(string.Empty);
            }
            else
            {
                // bufChar is the first letter of the prefix
                StringBuilder prefix = new StringBuilder();
                AppendCodePoint(prefix, bufChar);

                previousChar = bufChar;
                bufChar = ReadCodePoint(turtleContext);
                while (IsPrefixChar(bufChar))
                {
                    AppendCodePoint(prefix, bufChar);
                    previousChar = bufChar;
                    bufChar = ReadCodePoint(turtleContext);
                }

                while (previousChar == '.' && prefix.Length > 0)
                {
                    // '.' is a legal prefix name char, but can not appear at the end
                    UnreadCodePoint(turtleContext, bufChar);
                    bufChar = previousChar;
                    prefix.Remove(prefix.Length - 1, 1);
                    previousChar = prefix.ToString().Last();
                }

                if (bufChar != ':')
                {
                    // prefix may actually be a boolean value
                    string value = prefix.ToString();
                    if (value.Equals("true", StringComparison.OrdinalIgnoreCase)
                         || value.Equals("false", StringComparison.OrdinalIgnoreCase))
                    {
                        UnreadCodePoint(turtleContext, bufChar);
                        return new RDFTypedLiteral(value, RDFModelEnums.RDFDatatypes.XSD_BOOLEAN);
                    }
                }
                else
                {
                    if (previousChar == '.')
                        // '.' is a legal prefix name char, but can not appear at the end
                        throw new RDFModelException("prefix can not end with with '.'" + GetTurtleContextCoordinates(turtleContext));
                }

                VerifyCharacterOrFail(turtleContext, bufChar, ":");

                prefixLabel = prefix.ToString();
                nspace = turtleContext.Resolver.ResolveNamespace(prefixLabel);
            }

            // bufChar == ':', read optional local name
            StringBuilder localName = new StringBuilder();
            bufChar = ReadCodePoint(turtleContext);
            if (IsNameStartChar(bufChar))
            {
                if (bufChar == '\\')
                    localName.Append(ReadLocalEscapedChar(turtleContext));
                else
                    AppendCodePoint(localName, bufChar);

                previousChar = bufChar;
                bufChar = ReadCodePoint(turtleContext);
                while (IsNameChar(bufChar))
                {
                    if (bufChar == '\\')
                        localName.Append(ReadLocalEscapedChar(turtleContext));
                    else
                        AppendCodePoint(localName, bufChar);
                    previousChar = bufChar;
                    bufChar = ReadCodePoint(turtleContext);
                }

                // Unread last character
                UnreadCodePoint(turtleContext, bufChar);

                if (previousChar == '.')
                {
                    // '.' is a legal name char, but can not appear at the end, so is not actually part of the name
                    UnreadCodePoint(turtleContext, previousChar);
                    localName.Remove(localName.Length - 1, 1);
                }
            }
            else
            {
                // Unread last character
                UnreadCodePoint(turtleContext, bufChar);
            }

            // An unresolved namespace must NOT silently fall back to the default namespace: doing so would turn an
            // undeclared prefix (e.g. 'nope:x' with a declared default ':') into a wrong-but-silent IRI. An undeclared
            // prefix is illegal in both Turtle and SPARQL, so surface it as an explicit parse error.
            if (nspace == null)
                throw new RDFModelException((prefixLabel.Length == 0
                    ? "Cannot resolve qname using the default namespace because it was never declared"
                    : "Cannot resolve qname because its namespace prefix '" + prefixLabel + "' was never declared") + GetTurtleContextCoordinates(turtleContext));

            string localNameString = localName.ToString();
            return localNameString.Where((t, i) => t == '%' && (i > localNameString.Length - 3
                                                                || !Uri.IsHexDigit(localNameString[i + 1])
                                                                || !Uri.IsHexDigit(localNameString[i + 2]))).Any()
                ? throw new RDFModelException("Found incomplete percent-encoded sequence: " + localNameString + GetTurtleContextCoordinates(turtleContext))
                : new Uri(string.Concat(nspace, localNameString));
        }

        /// <summary>
        /// Parses a quoted string, optionally followed by a language tag or datatype.
        /// </summary>
        internal static RDFLiteral ParseQuotedLiteral(RDFTurtleContext turtleContext)
        {
            string label = ParseQuotedString(turtleContext);

            // Check for presence of a language tag or datatype
            int bufChar = PeekCodePoint(turtleContext);
            switch (bufChar)
            {
                case '@':
                    {
                        ReadCodePoint(turtleContext);

                        bufChar = ReadCodePoint(turtleContext);
                        if (bufChar == -1)
                            throw new RDFModelException("Unexpected end of Turtle file" + GetTurtleContextCoordinates(turtleContext));
                        if (!IsLanguageStartChar(bufChar))
                            throw new RDFModelException("Expected a letter, found '" + char.ConvertFromUtf32(bufChar) + "'" + GetTurtleContextCoordinates(turtleContext));

                        // Read language
                        StringBuilder lang = new StringBuilder();
                        AppendCodePoint(lang, bufChar);

                        bufChar = ReadCodePoint(turtleContext);
                        while (!IsWhitespace(bufChar))
                        {
                            if (bufChar == '.' || bufChar == ';' || bufChar == ',' || bufChar == ')' || bufChar == ']' || bufChar == -1)
                                break;

                            if (!IsLanguageChar(bufChar))
                                throw new RDFModelException("Illegal language tag char: '" + char.ConvertFromUtf32(bufChar) + "'" + GetTurtleContextCoordinates(turtleContext));

                            AppendCodePoint(lang, bufChar);
                            bufChar = ReadCodePoint(turtleContext);
                        }

                        UnreadCodePoint(turtleContext, bufChar);

                        return new RDFPlainLiteral(label, lang.ToString());
                    }
                case '^':
                    {
                        ReadCodePoint(turtleContext);

                        // next character should be another '^'
                        VerifyCharacterOrFail(turtleContext, ReadCodePoint(turtleContext), "^");

                        SkipWhitespace(turtleContext);

                        // Read datatype
                        object datatype = ParseValue(turtleContext);
                        if (datatype is Uri datatypeUri)
                            return new RDFTypedLiteral(label, RDFDatatypeRegister.GetDatatype(datatypeUri.OriginalString));

                        throw new RDFModelException("Illegal datatype value: " + datatype + GetTurtleContextCoordinates(turtleContext));
                    }
                default:
                    return new RDFPlainLiteral(label);
            }
        }

        /// <summary>
        /// Parses a quoted string, which is either a "normal string" or a """long string"""
        /// </summary>
        internal static string ParseQuotedString(RDFTurtleContext turtleContext)
        {
            string result;

            int c1 = ReadCodePoint(turtleContext);

            // First character should be '"' or "'"
            VerifyCharacterOrFail(turtleContext, c1, "\"\'");

            // Check for long-string, which starts and ends with three double quotes
            int c2 = ReadCodePoint(turtleContext);
            int c3 = ReadCodePoint(turtleContext);

            if ((c1 == '"' && c2 == '"' && c3 == '"') || (c1 == '\'' && c2 == '\'' && c3 == '\''))
            {
                // Long string
                result = ParseLongString(turtleContext, c2);
            }
            else
            {
                // Normal string
                UnreadCodePoint(turtleContext, c3);
                UnreadCodePoint(turtleContext, c2);

                result = ParseString(turtleContext, c1);
            }

            // Unescape any escape sequences
            return DecodeString(turtleContext, result);
        }

        /// <summary>
        /// Parses a "normal string". This method requires that the opening character has already been parsed.
        /// </summary>
        internal static string ParseString(RDFTurtleContext turtleContext, int closingCharacter)
        {
            StringBuilder sb = new StringBuilder();

            while (true)
            {
                int bufChar = ReadCodePoint(turtleContext);
                if (bufChar == closingCharacter)
                    break;

                switch (bufChar)
                {
                    case -1:
                        throw new RDFModelException("Unexpected end of Turtle file" + GetTurtleContextCoordinates(turtleContext));
                    //Unquoted literals cannot contain carriage return
                    case '\r':
                    case '\n':
                        throw new RDFModelException("Illegal carriage return or new line in literal");
                }
                AppendCodePoint(sb, bufChar);

                if (bufChar == '\\')
                {
                    // This escapes the next character, which might be a '"'
                    bufChar = ReadCodePoint(turtleContext);
                    if (bufChar == -1)
                        throw new RDFModelException("Unexpected end of Turtle file" + GetTurtleContextCoordinates(turtleContext));

                    AppendCodePoint(sb, bufChar);
                }
            }

            return sb.ToString();
        }

        /// <summary>
        /// Parses a """long string""". This method requires that the first three characters have already been parsed.
        /// </summary>
        internal static string ParseLongString(RDFTurtleContext turtleContext, int closingCharacter)
        {
            StringBuilder sb = new StringBuilder();

            int doubleQuoteCount = 0;
            while (doubleQuoteCount < 3)
            {
                int bufChar = ReadCodePoint(turtleContext);
                if (bufChar == -1)
                    throw new RDFModelException("Unexpected end of Turtle file" + GetTurtleContextCoordinates(turtleContext));

                if (bufChar == closingCharacter)
                    doubleQuoteCount++;
                else
                    doubleQuoteCount = 0;

                AppendCodePoint(sb, bufChar);

                if (bufChar == '\\')
                {
                    // This escapes the next character, which might be a '"'
                    bufChar = ReadCodePoint(turtleContext);
                    if (bufChar == -1)
                        throw new RDFModelException("Unexpected end of Turtle file" + GetTurtleContextCoordinates(turtleContext));

                    AppendCodePoint(sb, bufChar);
                }
            }

            return sb.ToString().Substring(0, sb.Length - 3);
        }

        /// <summary>
        /// Decodes an encoded Turtle string. Any \-escape sequences are substituted with their decoded value.
        /// </summary>
        internal static string DecodeString(RDFTurtleContext turtleContext, string s)
        {
            int backSlashIdx = s.IndexOf('\\');
            if (backSlashIdx == -1)
                return s; // No escaped characters found

            int startIdx = 0;
            int sLength = s.Length;
            StringBuilder sb = new StringBuilder();

            while (backSlashIdx != -1)
            {
                sb.Append(s, startIdx, backSlashIdx - startIdx);

                if (backSlashIdx + 1 >= sLength)
                    throw new RDFModelException("Unescaped backslash in: " + s + GetTurtleContextCoordinates(turtleContext));

                switch (s[backSlashIdx + 1])
                {
                    case 't':
                        sb.Append('\t');
                        startIdx = backSlashIdx + 2;
                        break;
                    case 'r':
                        sb.Append('\r');
                        startIdx = backSlashIdx + 2;
                        break;
                    case 'n':
                        sb.Append('\n');
                        startIdx = backSlashIdx + 2;
                        break;
                    case 'b':
                        sb.Append('\b');
                        startIdx = backSlashIdx + 2;
                        break;
                    case 'f':
                        sb.Append('\f');
                        startIdx = backSlashIdx + 2;
                        break;
                    case '"':
                        sb.Append('"');
                        startIdx = backSlashIdx + 2;
                        break;
                    case '\'':
                        sb.Append('\'');
                        startIdx = backSlashIdx + 2;
                        break;
                    case '>':
                        sb.Append('>');
                        startIdx = backSlashIdx + 2;
                        break;
                    case '\\':
                        sb.Append('\\');
                        startIdx = backSlashIdx + 2;
                        break;
                    /*  \\uxxxx  */
                    case 'u' when backSlashIdx + 5 >= sLength:
                        throw new RDFModelException("Incomplete Unicode escape sequence in: " + s + GetTurtleContextCoordinates(turtleContext));
                    case 'u':
                        {
                            string uValue = s.Substring(backSlashIdx + 2, 4);
                            try
                            {
                                int cp = int.Parse(uValue, NumberStyles.AllowHexSpecifier);
                                AppendCodePoint(sb, cp);
                                startIdx = backSlashIdx + 6;
                            }
                            catch
                            {
                                throw new RDFModelException("Illegal Unicode escape sequence '\\u" + uValue + "' in: " + s + GetTurtleContextCoordinates(turtleContext));
                            }

                            break;
                        }
                    /*  \\Uxxxxxxxx  */
                    case 'U' when backSlashIdx + 9 >= sLength:
                        throw new RDFModelException("Incomplete Unicode escape sequence in: " + s + GetTurtleContextCoordinates(turtleContext));
                    case 'U':
                        {
                            string UValue = s.Substring(backSlashIdx + 2, 8);
                            try
                            {
                                int cp = int.Parse(UValue, NumberStyles.AllowHexSpecifier);
                                AppendCodePoint(sb, cp);
                                startIdx = backSlashIdx + 10;
                            }
                            catch
                            {
                                throw new RDFModelException("Illegal Unicode escape sequence '\\U" + UValue + "' in: " + s + GetTurtleContextCoordinates(turtleContext));
                            }

                            break;
                        }
                    default:
                        throw new RDFModelException("Unescaped backslash in: " + s + GetTurtleContextCoordinates(turtleContext));
                }

                backSlashIdx = s.IndexOf('\\', startIdx);
            }

            sb.Append(s, startIdx, s.Length - startIdx);

            return sb.ToString();
        }

        /// <summary>
        /// Consumes any whitespace characters (space, tab, line feed, newline) and comments(#-style) from the Turtle data.
        /// After this method has been called, the first character that is returned is either a non-ignorable character or EOF.
        /// </summary>
        internal static int SkipWhitespace(RDFTurtleContext turtleContext)
        {
            int bufChar = ReadCodePoint(turtleContext);
            while (IsWhitespace(bufChar) || bufChar == '#')
            {
                if (bufChar == '#')
                    SkipComment(turtleContext);
                bufChar = ReadCodePoint(turtleContext);
            }
            UnreadCodePoint(turtleContext, bufChar);
            return bufChar;
        }

        /// <summary>
        /// Consumes characters from reader until the first EOL has been read.
        /// </summary>
        internal static void SkipComment(RDFTurtleContext turtleContext)
        {
            int bufChar = ReadCodePoint(turtleContext);
            while (bufChar != -1 && bufChar != 0xD && bufChar != 0xA)
                bufChar = ReadCodePoint(turtleContext);

            // bufChar is equal to -1, \r or \n.
            // In case bufChar is equal to \r, we should also read a following \n.
            if (bufChar == 0xD)
            {
                bufChar = ReadCodePoint(turtleContext);
                if (bufChar != 0xA)
                    UnreadCodePoint(turtleContext, bufChar);
            }
        }

        /// <summary>
        /// Verifies that the supplied character code point is one of the expected chars.
        /// This method will throw an exception if this is not the case.
        /// </summary>
        internal static void VerifyCharacterOrFail(RDFTurtleContext turtleContext, int codePoint, string expected)
        {
            if (codePoint == -1)
                throw new RDFModelException("Unexpected end of Turtle file" + GetTurtleContextCoordinates(turtleContext));

            //Fast path: BMP code point matched against the expected ASCII set without
            //allocating a temporary string. Supplementary code points fall back to the
            //surrogate-pair string only if needed (and they never match the ASCII sets
            //actually used by the parser anyway).
            bool matched = codePoint <= char.MaxValue
                ? expected.IndexOf((char)codePoint) >= 0
                : expected.IndexOf(char.ConvertFromUtf32(codePoint), StringComparison.Ordinal) >= 0;
            if (matched)
                return;

            //Slow path: build the diagnostic message
            StringBuilder msg = new StringBuilder("Unexpected character found" + GetTurtleContextCoordinates(turtleContext) + ": expected ");
            for (int i = 0; i < expected.Length; i++)
            {
                if (i > 0)
                    msg.Append(" or ");
                msg.Append('\'');
                msg.Append(expected[i]);
                msg.Append('\'');
            }
            msg.Append(", found '");
            AppendCodePoint(msg, codePoint);
            msg.Append('\'');
            throw new RDFModelException(msg.ToString());
        }

        internal static char ReadLocalEscapedChar(RDFTurtleContext turtleContext)
        {
            int bufChar = ReadCodePoint(turtleContext);
            if (IsLocalEscapedChar(bufChar))
                return (char)bufChar;

            throw new RDFModelException("Found '" + char.ConvertFromUtf32(bufChar) + "', expected one of: _~.-!$&\'()*+,;=/?#@%" + GetTurtleContextCoordinates(turtleContext));
        }
        #endregion

        #region Parse.Check
        /// <summary>
        /// Check if the supplied code point represents a whitespace character
        /// </summary>
        internal static bool IsWhitespace(int codePoint)
            => codePoint == 0x20 || codePoint == 0x9 || codePoint == 0xA || codePoint == 0xD; // Whitespace character are space, tab, newline and carriage return

        /// <summary>
        /// Check if the supplied code point represents a numeric character
        /// </summary>
        internal static bool IsNumber(int codePoint)
            => char.IsNumber((char)codePoint);

        /// <summary>
        /// Determines whether the given scalar value is in the supplementary plane and thus
        /// requires 2 characters to be represented in UTF-16 (as a surrogate pair).
        /// </summary>
        internal static bool IsSupplementaryCodePoint(int codePoint)
            => (codePoint & ~char.MaxValue) != 0;

        /// <summary>
        /// Appends the given Unicode code point to the StringBuilder.
        /// For BMP code points (the >99% case in real Turtle/TriG inputs) this is a
        /// straight char append with no allocation; only supplementary code points
        /// fall back to char.ConvertFromUtf32 which builds a 2-char string.
        /// </summary>
        internal static void AppendCodePoint(StringBuilder sb, int codePoint)
        {
            if (codePoint <= char.MaxValue)
                sb.Append((char)codePoint);
            else
                sb.Append(char.ConvertFromUtf32(codePoint));
        }

        /// <summary>
        /// Check if the supplied code point represents a valid name start character
        /// </summary>
        internal static bool IsNameStartChar(int codePoint)
            => IsPN_CHARS_U(codePoint)
                || codePoint == ':'
                || IsNumber(codePoint)
                || codePoint == '\\'
                || codePoint == '%';

        /// <summary>
        /// Check if the supplied code point represents a valid name character
        /// </summary>
        internal static bool IsNameChar(int codePoint)
            => IsPN_CHARS(codePoint)
                || codePoint == '.'
                || codePoint == ':'
                || codePoint == '\\'
                || codePoint == '%';

        /// <summary>
        /// Check if the supplied code point represents a valid prefixed name start character
        /// </summary>
        internal static bool IsPrefixStartChar(int codePoint)
            => IsPN_CHARS_BASE(codePoint);

        /// <summary>
        /// Check if the supplied code point represents a valid prefix character
        /// </summary>
        internal static bool IsPrefixChar(int codePoint)
            => IsPN_CHARS_BASE(codePoint)
                || IsPN_CHARS(codePoint)
                || codePoint == '.';

        /// <summary>
        /// Check if the supplied code point represents a valid language tag start character
        /// </summary>
        internal static bool IsLanguageStartChar(int codePoint)
            => char.IsLetter((char)codePoint);

        /// <summary>
        /// Check if the supplied code point represents a valid language tag character
        /// </summary>
        internal static bool IsLanguageChar(int codePoint)
            => char.IsLetter((char)codePoint)
                || char.IsNumber((char)codePoint)
                || codePoint == '-';

        /// <summary>
        /// Check if the supplied code point represents a valid local escaped character.
        /// </summary>
        internal static bool IsLocalEscapedChar(int codePoint)
            => "_~.-!$&\'()*+,;=/?#@%".IndexOf((char)codePoint) > -1;

        /// <summary>
        /// Check if the supplied code point represents a valid prefixed name start character
        /// (it also permits "-" in order to accept hashed blank node labels)
        /// </summary>
        internal static bool IsBLANK_NODE_LABEL_StartChar(int codePoint)
            => IsPN_CHARS_U(codePoint) || char.IsNumber((char)codePoint) || codePoint == '-';

        /// <summary>
        /// Check if the supplied code point represents a valid blank node label character
        /// </summary>
        internal static bool IsBLANK_NODE_LABEL_Char(int codePoint)
            => IsPN_CHARS(codePoint) || codePoint == '.';

        /// <summary>
        /// Check if the supplied code point represents a valid prefixed name character
        /// </summary>
        internal static bool IsPN_CHARS(int codePoint)
            => IsPN_CHARS_U(codePoint)
                //A code point above the Basic Multilingual Plane is no digit: cut to 16 bits, U+F0031 would read as "1"
                || (codePoint <= char.MaxValue && char.IsNumber((char)codePoint))
                || codePoint == '-'
                || codePoint == 0x00B7
                || (codePoint >= 0x0300 && codePoint <= 0x036F)
                || (codePoint >= 0x203F && codePoint <= 0x2040);

        /// <summary>
        /// Check if the supplied code point represents either a valid prefixed name base character or an underscore
        /// </summary>
        internal static bool IsPN_CHARS_U(int codePoint)
            => IsPN_CHARS_BASE(codePoint) || codePoint == '_';

        /// <summary>
        /// Check if the supplied code point represents a valid prefixed name base character
        /// </summary>
        internal static bool IsPN_CHARS_BASE(int codePoint)
            //A code point above the Basic Multilingual Plane is judged by the ranges below: cut to 16 bits, U+F0041 would read as "A"
            => (codePoint <= char.MaxValue && char.IsLetter((char)codePoint))
                || (codePoint >= 0x00C0 && codePoint <= 0x00D6)
                || (codePoint >= 0x00D8 && codePoint <= 0x00F6)
                || (codePoint >= 0x00F8 && codePoint <= 0x02FF)
                || (codePoint >= 0x0370 && codePoint <= 0x037D)
                || (codePoint >= 0x037F && codePoint <= 0x1FFF)
                || (codePoint >= 0x200C && codePoint <= 0x200D)
                || (codePoint >= 0x2070 && codePoint <= 0x218F)
                || (codePoint >= 0x2C00 && codePoint <= 0x2FEF)
                || (codePoint >= 0x3001 && codePoint <= 0xD7FF)
                || (codePoint >= 0xF900 && codePoint <= 0xFDCF)
                || (codePoint >= 0xFDF0 && codePoint <= 0xFFFD)
                || (codePoint >= 0x10000 && codePoint <= 0xEFFFF);
        #endregion

        #region Write.Graph
        /// <summary>
        /// Writes the given graph into the given stream writer in Turtle format
        /// </summary>
        internal static void WriteTurtleGraph(StreamWriter sw, RDFGraph graph, List<RDFNamespace> prefixes, bool needsTrigIndentation)
        {
            #region linq
            //Group the graph's triples by subject and predicate
            var triplesGroupedBySubjectAndPredicate =
                (from triple in graph
                 orderby triple.Subject.ToString(), triple.Predicate.ToString()
                 group triple by new
                 {
                     subj = triple.Subject.ToString(),
                     pred = triple.Predicate.ToString()
                 }).ToList();
            var lastGroupOfTriples = triplesGroupedBySubjectAndPredicate.LastOrDefault();
            #endregion

            #region triples
            string actualSubject = string.Empty;
            string abbreviatedSubject = string.Empty;
            string actualPredicate = string.Empty;
            string abbreviatedPredicate = string.Empty;
            const string spaceConst = " ";
            StringBuilder result = new StringBuilder();

            //Iterate over the calculated groups
            foreach (var triplesGroup in triplesGroupedBySubjectAndPredicate)
            {
                RDFTriple lastTripleOfGroup = triplesGroup.Last();

                #region subj
                //Reset the flag of subj printing for the new iteration
                bool subjectHasBeenPrinted = false;

                //New subject found
                if (!string.Equals(actualSubject, triplesGroup.Key.subj, StringComparison.Ordinal))
                {
                    //Write the subject's Turtle token
                    if (result.Length > 0)
                    {
                        result.Replace(";", ".", result.Length - (2 + Environment.NewLine.Length), 1);
                        sw.Write(result.ToString());
                        result.Clear();
                    }

                    //Start collecting the new subject's one
                    actualSubject = triplesGroup.Key.subj;
                    actualPredicate = string.Empty;
                    abbreviatedSubject = RDFQueryPrinter.PrintPatternMember(
                        RDFQueryUtilities.ParseRDFPatternMember(actualSubject), prefixes);
                    result.Append(needsTrigIndentation ? string.Concat(spaceConst, spaceConst, abbreviatedSubject, spaceConst)
                                                       : string.Concat(abbreviatedSubject, spaceConst));
                    subjectHasBeenPrinted = true;
                }
                #endregion

                #region predObjList
                //Iterate over the triples of the current group
                foreach (RDFTriple triple in triplesGroup)
                {
                    #region pred
                    //New predicate found
                    if (!string.Equals(actualPredicate, triple.Predicate.ToString(), StringComparison.Ordinal))
                    {
                        //Write the predicate's Turtle token
                        if (!subjectHasBeenPrinted)
                            result.Append(needsTrigIndentation ? spaceConst.PadRight(abbreviatedSubject.Length + 3)
                                                               : spaceConst.PadRight(abbreviatedSubject.Length + 1));
                        actualPredicate = triple.Predicate.ToString();
                        abbreviatedPredicate = RDFQueryPrinter.PrintPatternMember(RDFQueryUtilities.ParseRDFPatternMember(actualPredicate), prefixes);

                        //Turtle goody for "rdf:type" shortcutting to "a"
                        if (string.Equals(abbreviatedPredicate, "rdf:type", StringComparison.Ordinal))
                            abbreviatedPredicate = "a";

                        result.Append(string.Concat(abbreviatedPredicate, spaceConst));
                    }
                    #endregion

                    #region object
                    //Collect the object to the Turtle token
                    if (triple.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO)
                    {
                        //Write the object's Turtle token
                        result.Append(RDFQueryPrinter.PrintPatternMember(
                            RDFQueryUtilities.ParseRDFPatternMember(triple.Object.ToString()), prefixes));
                    }
                    #endregion

                    #region literal
                    //Collect the literal to the Turtle token
                    else
                    {
                        //Detect presence of long-literals in order to write proper delimiter
                        string litValDelim = "\"";
                        if (RDFShims.LongLiteralRegex.Value.IsMatch(triple.Object.ToString()))
                            litValDelim = "\"\"\"";

                        //Write the literal's Turtle token: backslashes and quotes are escaped, otherwise a value
                        //ending with a quote or holding """ would end the string and turn the rest into statements
                        switch (triple.Object)
                        {
                            case RDFTypedLiteral tLitObj:
                                string dtype = RDFQueryPrinter.PrintPatternMember(
                                    RDFQueryUtilities.ParseRDFPatternMember(tLitObj.Datatype.URI.OriginalString), prefixes);
                                string tLit = $"{litValDelim}{tLitObj.Value.Replace("\\", @"\\").Replace("\"", "\\\"")}{litValDelim}^^{dtype}";
                                result.Append(tLit);
                                break;

                            case RDFPlainLiteral pLitObj:
                                string pLit = string.Concat(litValDelim, pLitObj.Value.Replace("\\", @"\\").Replace("\"", "\\\""), litValDelim);
                                if (pLitObj.HasLanguage())
                                    pLit = $"{pLit}@{pLitObj.Language}";
                                result.Append(pLit);
                                break;
                        }
                    }
                    #endregion

                    #region continuation goody
                    //Then append appropriate Turtle continuation goody ("," or ";")
                    if (!triple.Equals(lastTripleOfGroup))
                        result.Append(", ");
                    else
                        result.AppendLine("; ");
                    #endregion
                }
                #endregion

                #region last group
                //This is only for the last group, which is not written into the cycle as the others
                if (triplesGroup.Key.Equals(lastGroupOfTriples.Key))
                {
                    result.Replace(";", ".", result.Length - (2 + Environment.NewLine.Length), 1);
                    sw.Write(result.ToString());
                }
                #endregion
            }
            #endregion
        }
        #endregion

        #endregion

        #endregion
    }

    /// <summary>
    /// RDFGraphTermResolver is the graph-backed implementation of RDFTermResolver used while deserializing
    /// Turtle/TriG data into an RDFGraph. It reads from the wrapped graph LIVE (at call time): this is
    /// required because Turtle "@base"/"@prefix" directives mutate the graph context and the global
    /// namespace register WHILE the document is being parsed, and subsequent relative IRIs and prefixed
    /// names must resolve against the most recent state.
    /// </summary>
    internal sealed class RDFGraphTermResolver : RDFTermResolver
    {
        #region Properties
        /// <summary>
        /// The graph being populated during deserialization, whose context is the base of the document.
        /// </summary>
        private readonly RDFGraph graph;

        /// <summary>
        /// Per-document prefix declarations (prefix label → namespace IRI), recorded as the document's @prefix/PREFIX
        /// directives are parsed and consulted BEFORE the global namespace register. This guarantees that a prefix
        /// declared in THIS document always resolves — even when it could not be added to the register (e.g. its IRI
        /// collides with an already-registered/reserved namespace), which would otherwise make a legitimately-declared
        /// prefix look undeclared and be wrongly rejected.
        /// </summary>
        private readonly Dictionary<string, string> declaredPrefixes = new Dictionary<string, string>();
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a graph-backed term resolver wrapping the given graph.
        /// </summary>
        internal RDFGraphTermResolver(RDFGraph graph)
            => this.graph = graph;
        #endregion

        #region Methods
        /// <summary>
        /// The base IRI is the graph's current context.
        /// </summary>
        internal override string BaseUri
            => graph.ToString();

        /// <summary>
        /// Records a prefix declaration found in the document being deserialized, so it resolves regardless of
        /// whether it could also be added to the global namespace register.
        /// </summary>
        internal void RegisterDeclaredPrefix(string prefixLabel, string namespaceUri)
            => declaredPrefixes[prefixLabel ?? string.Empty] = namespaceUri;

        /// <summary>
        /// Gives the namespace of a prefix label: null when the label is neither declared in the document nor registered.
        /// </summary>
        internal override string ResolveNamespace(string prefixLabel)
        {
            string label = prefixLabel ?? string.Empty;

            //The declarations of the document win over the register, which may know the same prefix under another namespace
            if (declaredPrefixes.TryGetValue(label, out string declaredNamespace))
                return declaredNamespace;

            //The register knows the prefixes of the common vocabularies, never the empty one: an undeclared ":name" has no
            //namespace, so the caller refuses it instead of giving it an IRI that nobody wrote
            return RDFNamespaceRegister.GetByPrefix(label)?.ToString();
        }
        #endregion
    }
}