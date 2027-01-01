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
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using RDFSharp.Query;

namespace RDFSharp.Model
{
    /// <summary>
    /// RDFModelUtilities is a collector of reusable utility methods for RDF model management
    /// </summary>
    public static class RDFModelUtilities
    {
        #region Hashing
        /// <summary>
        /// Per-thread reusable MD5 engine. MD5 is not thread-safe, so each thread keeps its own instance:
        /// this avoids allocating/initializing a fresh crypto provider on every hash (the bulk-load hot path)
        /// while preserving the exact same digest produced by the former per-call MD5CryptoServiceProvider.
        /// </summary>
        [ThreadStatic]
        private static MD5 MD5Engine;

        /// <summary>
        /// Creates a unique long representation of the given string
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public static long CreateHash(string input)
        {
            #region Guards
            if (input == null)
                throw new RDFModelException("Cannot create hash because given \"input\" string parameter is null.");
            #endregion

            MD5 md5Encryptor = MD5Engine ?? (MD5Engine = MD5.Create());
            return BitConverter.ToInt64(md5Encryptor.ComputeHash(UTF8_NoBOM.GetBytes(input)), 0);
        }

        /// <summary>
        /// Creates the random number from which a query or operation derives its new blank nodes
        /// </summary>
        internal static long CreateBlankNodeSeed()
            //Two executions started in the same instant must not share the seed, as they could with a Random initialized from the clock
            => BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 0);
        #endregion

        #region Strings
        /// <summary>
        /// UTF8 encoding which does not emit BOM (for better OS interoperability)
        /// </summary>
        internal static readonly UTF8Encoding UTF8_NoBOM = new UTF8Encoding(false);

        /// <summary>
        /// Backslash as it is written in the literals of N-Triples and N-Quads
        /// </summary>
        internal static readonly string[] EscapedBackslash = { @"\\" };

        /// <summary>
        /// Alternative representations of boolean True
        /// </summary>
        internal static readonly string[] AlternativesBoolTrue  = { "1", "one", "yes", "y", "t", "on", "ok", "up" };
        /// <summary>
        /// Alternative representations of boolean False
        /// </summary>
        internal static readonly string[] AlternativesBoolFalse = { "0", "zero", "no", "n", "f", "off", "ko", "down" };

        /// <summary>
        /// Characters whose presence is forbidden inside xsd:normalizedString literals
        /// </summary>
        internal static readonly char[] NormalizedStringForbiddenChars = { '\n', '\r', '\t' };

        /// <summary>
        /// Characters that an IRI cannot contain besides controls and space (RFC 3987, IRIREF of Turtle and SPARQL)
        /// </summary>
        internal static readonly char[] IriForbiddenChars = { '<', '>', '"', '{', '}', '|', '^', '`', '\\' };

        /// <summary>
        /// Gets the Uri corresponding to the given string
        /// </summary>
        internal static Uri GetUriFromString(string uriString)
        {
            // Whitespace around an IRI is not part of it: System.Uri always ignored it, so callers may still pass it
            uriString = uriString?.Trim();

            // blank node detection and normalization
            if (uriString?.StartsWith("bnode:", StringComparison.OrdinalIgnoreCase) ?? false)
                uriString = $"bnode:{uriString.Substring(6)}";
            else if (uriString?.StartsWith("_:", StringComparison.Ordinal) ?? false)
                uriString = $"bnode:{uriString.Substring(2)}";

            // An IRI with a control, a space or one of the forbidden characters is refused: printed as written,
            // it would leave its <...> delimiters in Turtle, N-Triples and SPARQL and change the meaning of the text
            if (uriString == null || uriString.IndexOfAny(IriForbiddenChars) >= 0 || uriString.Any(uriChar => uriChar <= ' '))
                return null;

            _ = Uri.TryCreate(uriString, UriKind.Absolute, out Uri tempUri);
            return tempUri;
        }

        /// <summary>
        /// Resolves the given IRI reference against the given base IRI, as RFC 3986 section 5.2 defines
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        internal static string ResolveRelativeIri(string baseIri, string iriReference)
        {
            #region Guards
            if (baseIri == null)
                throw new RDFModelException("Cannot resolve IRI reference because given \"baseIri\" parameter is null.");
            if (iriReference == null)
                throw new RDFModelException("Cannot resolve IRI reference because given \"iriReference\" parameter is null.");
            #endregion

            //The reference is split into scheme, authority, path, query and fragment (RFC 3986 Appendix B).
            //Every part of the pattern is optional and the path takes any run of characters, so the split
            //succeeds on any string, a malformed one included: a missing part is just a group without success
            GroupCollection referenceComponents = RDFShims.IriReferenceRegex.Value.Match(iriReference).Groups;

            //The path of the reference decides how much of the base path survives in the target
            string referencePath = referenceComponents["path"].Value;

            //The target starts from the scheme and the authority of the reference: the base fills them in below when they are missing
            Group targetScheme = referenceComponents["scheme"];
            Group targetAuthority = referenceComponents["authority"];

            //A "?" with nothing after it is still a query, so its presence is read from the group and never from its text
            Group targetQuery = referenceComponents["query"];

            //The fragment always comes from the reference: the one of the base never survives, so "" names the base document itself
            Group targetFragment = referenceComponents["fragment"];

            //Each kind of reference below builds the path of the target in its own way
            string targetPath;

            //A reference with its own scheme is already an absolute IRI, so it only loses its dot segments
            if (targetScheme.Success)
                targetPath = RemoveDotSegments(referencePath);

            //A network-path reference ("//host/x") brings its own authority and path, so it takes only the scheme of the base
            else if (targetAuthority.Success)
            {
                targetScheme = RDFShims.IriReferenceRegex.Value.Match(baseIri).Groups["scheme"];
                targetPath = RemoveDotSegments(referencePath);
            }

            //Any other reference stays on the scheme and the authority of the base
            else
            {
                //The base is split like the reference: only these references read it, a full IRI never pays for it
                GroupCollection baseComponents = RDFShims.IriReferenceRegex.Value.Match(baseIri).Groups;
                string basePath = baseComponents["path"].Value;

                //Scheme and authority of the base pass to the target unchanged
                targetScheme = baseComponents["scheme"];
                targetAuthority = baseComponents["authority"];

                //A same-document reference ("", "#frag", "?query") keeps the base path
                if (referencePath.Length == 0)
                {
                    targetPath = basePath;

                    //It keeps the base query too, unless it brings its own: "#frag" stays in the same query, "?query" moves away from it
                    if (!targetQuery.Success)
                        targetQuery = baseComponents["query"];
                }

                //An absolute-path reference ("/x") replaces the whole base path, starting again from the root of the authority
                else if (referencePath[0] == '/')
                    targetPath = RemoveDotSegments(referencePath);

                //A relative-path reference against a base made of the sole authority hangs from its root (RFC 3986 section 5.2.3)
                else if (targetAuthority.Success && basePath.Length == 0)
                    targetPath = RemoveDotSegments($"/{referencePath}");

                //A relative-path reference replaces the last segment of the base path, which is everything after its last "/":
                //"doc1" against "/dir/doc2" gives "/dir/doc1", while a base path with no "/" is replaced entirely
                else
                    targetPath = RemoveDotSegments(string.Concat(basePath.Substring(0, basePath.LastIndexOf('/') + 1), referencePath));
            }

            //The target is written back from its components (RFC 3986 section 5.3), in a buffer sized on the two IRIs it comes from
            StringBuilder targetIri = new StringBuilder(baseIri.Length + iriReference.Length);

            //Only a relative base leaves the target without a scheme: it then stays a relative reference, never a broken ":path"
            if (targetScheme.Success)
                targetIri.Append(targetScheme.Value).Append(':');

            //The authority keeps its "//" even when empty, as the one of "file:///etc" does
            if (targetAuthority.Success)
                targetIri.Append("//").Append(targetAuthority.Value);

            //The path needs no delimiter: after an authority it is either empty or opened by its own "/"
            targetIri.Append(targetPath);

            //A query or a fragment present but empty, as in "x?" or "x#", keeps its delimiter: dropping it would give another IRI
            if (targetQuery.Success)
                targetIri.Append('?').Append(targetQuery.Value);
            if (targetFragment.Success)
                targetIri.Append('#').Append(targetFragment.Value);

            //The resolved IRI goes back as text: whoever builds a resource from it still validates it as an absolute Uri
            return targetIri.ToString();

            #region Utilities
            //Removes the "." and ".." segments of the given path, walking it once as the input buffer of RFC 3986 section 5.2.4
            string RemoveDotSegments(string inputPath)
            {
                //A dot segment either opens the path or follows a "/": a path with neither, like "/dir/file.rdf", is already clean
                if (!inputPath.StartsWith(".", StringComparison.Ordinal) && inputPath.IndexOf("/.", StringComparison.Ordinal) < 0)
                    return inputPath;

                //The rules only drop characters or turn two of them into one, so the output never outgrows the input
                StringBuilder outputPath = new StringBuilder(inputPath.Length);

                //The input buffer of the RFC is the rest of the path from this position on
                int inputPosition = 0;

                //Every rule consumes at least one character of the input, so the walk ends within one pass over the path
                while (inputPosition < inputPath.Length)
                {
                    //Rules B, C and D need to tell a dot segment that closes the path from one followed by more segments
                    int remainingLength = inputPath.Length - inputPosition;

                    //Rule A: a leading "../" or "./" of a relative path has no directory to climb or to stay in, so it is dropped
                    if (string.CompareOrdinal(inputPath, inputPosition, "../", 0, 3) == 0)
                        inputPosition += 3;
                    else if (string.CompareOrdinal(inputPath, inputPosition, "./", 0, 2) == 0)
                        inputPosition += 2;

                    //Rule B: a "/." segment stays in the same directory, so only its "/" is left
                    else if (string.CompareOrdinal(inputPath, inputPosition, "/.", 0, 2) == 0
                              && (remainingLength == 2 || inputPath[inputPosition + 2] == '/'))
                    {
                        //Closing the path, it leaves the output on a directory: "/a/." stands for "/a/"
                        if (remainingLength == 2)
                        {
                            outputPath.Append('/');
                            inputPosition = inputPath.Length;
                        }

                        //Followed by a segment, it is skipped up to the "/" that opens that segment
                        else
                            inputPosition += 2;
                    }

                    //Rule C: a "/.." segment climbs to the parent directory
                    else if (string.CompareOrdinal(inputPath, inputPosition, "/..", 0, 3) == 0
                              && (remainingLength == 3 || inputPath[inputPosition + 3] == '/'))
                    {
                        //The last segment already written goes away with its leading "/": with no "/" in the output, all of it goes away
                        int lastSlashPosition = outputPath.Length - 1;
                        while (lastSlashPosition >= 0 && outputPath[lastSlashPosition] != '/')
                            lastSlashPosition--;
                        outputPath.Length = Math.Max(lastSlashPosition, 0);

                        //Closing the path, it leaves the output on the parent directory: "/a/b/.." stands for "/a/"
                        if (remainingLength == 3)
                        {
                            outputPath.Append('/');
                            inputPosition = inputPath.Length;
                        }

                        //Followed by a segment, it is skipped up to the "/" that opens that segment
                        else
                            inputPosition += 3;
                    }

                    //Rule D: a relative path left with a lone "." or ".." names no segment, so nothing more is written
                    else if ((remainingLength == 1 && inputPath[inputPosition] == '.')
                              || (remainingLength == 2 && inputPath[inputPosition] == '.' && inputPath[inputPosition + 1] == '.'))
                        inputPosition = inputPath.Length;

                    //Rule E: an ordinary segment is copied to the output with its leading "/", if any
                    else
                    {
                        //The segment ends where the next one opens: the search starts past its first character, which may be its own "/"
                        int nextSlashPosition = inputPath.IndexOf('/', inputPosition + 1);

                        //The last segment of the path runs to its end
                        if (nextSlashPosition < 0)
                            nextSlashPosition = inputPath.Length;

                        //The segment passes to the output as written, while the walk moves on to the "/" of the next one
                        outputPath.Append(inputPath, inputPosition, nextSlashPosition - inputPosition);
                        inputPosition = nextSlashPosition;
                    }
                }

                //The cleaned path goes back to the target in place of the one written in the reference
                return outputPath.ToString();
            }
            #endregion
        }

        /// <summary>
        /// Checks that the given prefix follows the PN_PREFIX grammar of Turtle, TriG and SPARQL, with the openings RDFSharp always admitted
        /// </summary>
        internal static bool FollowsPrefixGrammar(string prefix)
        {
            //An empty prefix names no namespace, while a final dot would close the prefixed name before its colon in Turtle
            if (string.IsNullOrEmpty(prefix) || prefix[prefix.Length - 1] == '.')
                return false;

            //The prefix is read by Unicode code points, because letters of the higher planes are lawful in it
            for (int charIndex = 0; charIndex < prefix.Length; charIndex++)
            {
                //A lone surrogate is half of a character, so a prefix holding one is no name
                bool isSurrogatePair = char.IsSurrogatePair(prefix, charIndex);
                if (char.IsSurrogate(prefix, charIndex) && !isSurrogatePair)
                    return false;

                //The opening character decides how the prefix may start, the others form its body
                bool isOpeningChar = charIndex == 0;

                //A letter outside the Basic Multilingual Plane spans two UTF-16 units, read together as one code point
                int codePoint = char.ConvertToUtf32(prefix, charIndex);
                if (isSurrogatePair)
                    charIndex++;

                //PN_PREFIX opens with a letter: an ASCII digit, "_" or "-" are admitted too, as RDFSharp never refused them.
                //The body adds digits, "_", "-", the middle dot, combining marks and inner dots to the letters
                bool isPrefixChar = isOpeningChar ? RDFTurtle.IsPN_CHARS_BASE(codePoint) || (codePoint >= '0' && codePoint <= '9') || codePoint == '_' || codePoint == '-'
                                                  : RDFTurtle.IsPN_CHARS(codePoint) || codePoint == '.';
                if (!isPrefixChar)
                    return false;
            }

            //Every character of the prefix belongs to the grammar
            return true;
        }

        /// <summary>
        /// Searches the given Uri in the namespace register for getting its dereferenceable representation;<br/>
        /// if not found, just returns the given Uri
        /// </summary>
        internal static Uri RemapUriForDereference(Uri uri)
        {
            string uriString = uri?.OriginalString ?? string.Empty;

            return RDFNamespaceRegister.GetByUri(uriString)?.DereferenceUri ?? uri;
        }

        /// <summary>
        /// Turns back ASCII-encoded Unicodes into Unicodes.
        /// </summary>
        public static string ASCII_To_Unicode(string asciiString)
        {
            if (string.IsNullOrEmpty(asciiString))
                return asciiString;

            //Fast-path: ASCII-encoded Unicodes are introduced by a backslash ("\u"/"\U"),
            //so a string without any backslash cannot carry escapes and is returned as-is,
            //skipping both regex passes (the dominant case for plain URIs/literals)
            if (asciiString.IndexOf('\\') == -1)
                return asciiString;

            //UNICODE (UTF-16)
            string u8Replaced = RDFShims.EightBytesUnicodeRegex.Value.Replace(asciiString,
                match => char.ConvertFromUtf32(int.Parse(match.Groups[1].Value, NumberStyles.HexNumber)));

            //UNICODE (UTF-8)
            return RDFShims.FourBytesUnicodeRegex.Value.Replace(u8Replaced,
                match => char.ConvertFromUtf32(int.Parse(match.Groups[1].Value, NumberStyles.HexNumber)));
        }

        /// <summary>
        /// Turns Unicodes into ASCII-encoded Unicodes.
        /// </summary>
        /// <exception cref="RDFModelException"></exception>
        public static string Unicode_To_ASCII(string unicodeString)
        {
            if (string.IsNullOrEmpty(unicodeString))
                return unicodeString;

            //Fast-path: when every character is already ASCII (the dominant case for URIs)
            //the output equals the input, so we avoid allocating/filling the StringBuilder
            int firstNonAscii = 0;
            while (firstNonAscii < unicodeString.Length && unicodeString[firstNonAscii] <= 127)
                firstNonAscii++;
            if (firstNonAscii == unicodeString.Length)
                return unicodeString;

            //https://docs.microsoft.com/en-us/dotnet/api/system.text.rune?view=net-5.0&viewFallbackFrom=netstandard-2.0
            StringBuilder b = new StringBuilder();
            b.Append(unicodeString, 0, firstNonAscii);
            for (int i = firstNonAscii; i < unicodeString.Length; i++)
            {
                //ASCII
                if (unicodeString[i] <= 127)
                    b.Append(unicodeString[i]);

                //UNICODE (UTF-8)
                else if (!char.IsSurrogate(unicodeString[i]))
                    b.Append($"\\u{(int)unicodeString[i]:X4}");

                //UNICODE (UTF-16)
                else if (i + 1 < unicodeString.Length && char.IsSurrogatePair(unicodeString[i], unicodeString[i + 1]))
                {
                    int codePoint = char.ConvertToUtf32(unicodeString[i], unicodeString[i + 1]);
                    b.Append($"\\U{codePoint:X8}");
                    i++;
                }

                //ERROR
                else
                    throw new RDFModelException("Cannot convert string '" + unicodeString + "' to ASCII because it is not well-formed UTF-16");
            }
            return b.ToString();
        }

        /// <summary>
        /// Replaces character controls for XML compatibility
        /// </summary>
        internal static string EscapeControlCharsForXML(string data)
        {
            if (string.IsNullOrEmpty(data))
                return data;

            StringBuilder b = new StringBuilder();
            foreach (char c in data)
            {
                if (char.IsControl(c) && c != '\u0009' && c != '\u000A' && c != '\u000D')
                    b.Append($"\\u{(int)c:X4}");
                else
                    b.Append(c);
            }
            return b.ToString();
        }

        /// <summary>
        /// Trims the end of the given source string searching for the given value
        /// </summary>
        internal static string TrimEnd(this string source, string value)
        {
            if (string.IsNullOrEmpty(source)
                 || string.IsNullOrEmpty(value)
                 || !source.EndsWith(value, StringComparison.Ordinal))
            {
                return source;
            }

            return source.Remove(source.LastIndexOf(value, StringComparison.Ordinal));
        }

        /// <summary>
        /// Gets the length of the given value: octets for a binary datatype and characters for any other
        /// </summary>
        internal static int GetValueLength(string value, RDFModelEnums.RDFDatatypes datatype)
        {
            //The length of an empty or null string is zero
            if (string.IsNullOrEmpty(value))
                return 0;

            switch (datatype)
            {
                //Each octet is written with 2 hexadecimal digits
                case RDFModelEnums.RDFDatatypes.XSD_HEXBINARY:
                    return value.Length / 2;

                //Every 4 digits write 3 octets: padding and spaces are not digits
                case RDFModelEnums.RDFDatatypes.XSD_BASE64BINARY:
                    long base64DigitsCount = 0;
                    foreach (char base64Char in value)
                    {
                        if (base64Char != '=' && !char.IsWhiteSpace(base64Char))
                            base64DigitsCount++;
                    }
                    return (int)(base64DigitsCount * 3 / 4);

                //An emoji or a rare ideogram is 1 character written with 2 UTF-16 units: leaving out the second unit counts it once
                default:
                    int charactersCount = 0;
                    foreach (char utf16Unit in value)
                    {
                        if (!char.IsLowSurrogate(utf16Unit))
                            charactersCount++;
                    }
                    return charactersCount;
            }
        }

        /// <summary>
        /// Gets the short representation of the given Uri
        /// </summary>
        internal static string GetShortUri(this Uri uri)
        {
            if (uri == null)
                return null;
            if (!string.IsNullOrEmpty(uri.Fragment))
                return uri.Fragment.TrimStart('#');

            return uri.Segments.Length > 1 ? uri.Segments.Last() : uri.OriginalString;
        }
        #endregion

        #region Graph
        internal static readonly HashSet<long> EmptyHashSet = new HashSet<long>();
        internal static readonly List<RDFNamespace> EmptyNamespaceList = new List<RDFNamespace>();

        /// <summary>
        /// Extracts the datatype definitions contained in the given graphs (both faceted and aliases)
        /// </summary>
        public static List<RDFDatatype> ExtractDatatypeDefinitions(this RDFGraph graph)
        {
            if (graph == null)
                return new List<RDFDatatype>();

            List<RDFDatatype> datatypes = new List<RDFDatatype>();
            foreach (RDFTriple datatypeTriple in graph.SelectTriples(p: RDFVocabulary.RDF.TYPE, o: RDFVocabulary.RDFS.DATATYPE))
            {
                RDFResource datatypeIRI = (RDFResource)datatypeTriple.Subject;

                //Try detect a faceted datatype
                if (graph.SelectTriples(s: datatypeIRI, p: RDFVocabulary.OWL.WITH_RESTRICTIONS).FirstOrDefault()?.Object is RDFResource facetsRepresentative
                     && graph.SelectTriples(s: datatypeIRI, p: RDFVocabulary.OWL.ON_DATATYPE).FirstOrDefault()?.Object is RDFResource onDatatype)
                {
                    //Detect the target datatype (fallback to rdfs:Literal in case not found)
                    RDFDatatype targetDatatype = RDFDatatypeRegister.GetDatatype(onDatatype.ToString())
                                                  ?? RDFDatatypeRegister.RDFSLiteral;
                    RDFModelEnums.RDFDatatypes targetDatatypeEnum = targetDatatype.ToString().GetEnumFromDatatype();

                    //Detect the constraining facets
                    RDFCollection facetsCollection = DeserializeCollectionFromGraph(graph, facetsRepresentative, RDFModelEnums.RDFTripleFlavors.SPO);
                    RDFResource[] facets = facetsCollection.Items.Cast<RDFResource>().ToArray();
                    List<RDFFacet> targetFacets = new List<RDFFacet>(facets.Length);
                    foreach (RDFResource facet in facets)
                    {
                        //xsd:length
                        if (graph.SelectTriples(s: facet, p: RDFVocabulary.XSD.LENGTH).FirstOrDefault()?.Object is RDFTypedLiteral facetLength
                             && facetLength.HasDecimalDatatype() && uint.TryParse(facetLength.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint facetLengthValue))
                        {
                            targetFacets.Add(new RDFLengthFacet(facetLengthValue));
                            continue;
                        }
                        //xsd:maxExclusive
                        if (graph.SelectTriples(s: facet, p: RDFVocabulary.XSD.MAX_EXCLUSIVE).FirstOrDefault()?.Object is RDFTypedLiteral facetMaxExclusive
                             && RDFBoundFacet.HasOrderedDatatype(facetMaxExclusive))
                        {
                            targetFacets.Add(new RDFMaxExclusiveFacet(facetMaxExclusive));
                            continue;
                        }
                        //xsd:maxInclusive
                        if (graph.SelectTriples(s: facet, p: RDFVocabulary.XSD.MAX_INCLUSIVE).FirstOrDefault()?.Object is RDFTypedLiteral facetMaxInclusive
                             && RDFBoundFacet.HasOrderedDatatype(facetMaxInclusive))
                        {
                            targetFacets.Add(new RDFMaxInclusiveFacet(facetMaxInclusive));
                            continue;
                        }
                        //xsd:maxLength
                        if (graph.SelectTriples(s: facet, p: RDFVocabulary.XSD.MAX_LENGTH).FirstOrDefault()?.Object is RDFTypedLiteral facetMaxLength
                             && facetMaxLength.HasDecimalDatatype() && uint.TryParse(facetMaxLength.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint facetMaxLengthValue))
                        {
                            targetFacets.Add(new RDFMaxLengthFacet(facetMaxLengthValue));
                            continue;
                        }
                        //xsd:minExclusive
                        if (graph.SelectTriples(s: facet, p: RDFVocabulary.XSD.MIN_EXCLUSIVE).FirstOrDefault()?.Object is RDFTypedLiteral facetMinExclusive
                             && RDFBoundFacet.HasOrderedDatatype(facetMinExclusive))
                        {
                            targetFacets.Add(new RDFMinExclusiveFacet(facetMinExclusive));
                            continue;
                        }
                        //xsd:minInclusive
                        if (graph.SelectTriples(s: facet, p: RDFVocabulary.XSD.MIN_INCLUSIVE).FirstOrDefault()?.Object is RDFTypedLiteral facetMinInclusive
                             && RDFBoundFacet.HasOrderedDatatype(facetMinInclusive))
                        {
                            targetFacets.Add(new RDFMinInclusiveFacet(facetMinInclusive));
                            continue;
                        }
                        //xsd:minLength
                        if (graph.SelectTriples(s: facet, p: RDFVocabulary.XSD.MIN_LENGTH).FirstOrDefault()?.Object is RDFTypedLiteral facetMinLength
                             && facetMinLength.HasDecimalDatatype() && uint.TryParse(facetMinLength.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint facetMinLengthValue))
                        {
                            targetFacets.Add(new RDFMinLengthFacet(facetMinLengthValue));
                            continue;
                        }
                        //xsd:pattern
                        if (graph.SelectTriples(s: facet, p: RDFVocabulary.XSD.PATTERN).FirstOrDefault()?.Object is RDFTypedLiteral facetPattern
                             && facetPattern.HasStringDatatype())
                        {
                            targetFacets.Add(new RDFPatternFacet(facetPattern.Value));
                        }
                    }

                    //Finally collect the datatype
                    datatypes.Add(new RDFDatatype(datatypeIRI.URI, targetDatatypeEnum, targetFacets));
                }

                //Try detect an alias datatype
                else if (graph.SelectTriples(s: datatypeIRI, p: RDFVocabulary.OWL.EQUIVALENT_CLASS).FirstOrDefault()?.Object is RDFResource equivalentDatatype)
                {
                    //Detect the target datatype (fallback to rdfs:Literal in case not found)
                    RDFDatatype targetDatatype = RDFDatatypeRegister.GetDatatype(equivalentDatatype.ToString())
                                                  ?? RDFDatatypeRegister.RDFSLiteral;
                    RDFModelEnums.RDFDatatypes targetDatatypeEnum = targetDatatype.ToString().GetEnumFromDatatype();

                    //Finally collect the datatype
                    datatypes.Add(new RDFDatatype(datatypeIRI.URI, targetDatatypeEnum, null));
                }
            }
            return datatypes;
        }
        #endregion

        #region Collections
        /// <summary>
        /// Rebuilds the collection represented by the given resource within the given graph
        /// </summary>
        internal static RDFCollection DeserializeCollectionFromGraph(RDFGraph graph, RDFResource collRepresentative, RDFModelEnums.RDFTripleFlavors expectedFlavor, bool acceptDuplicates=false)
        {
            RDFCollection collection = new RDFCollection(expectedFlavor == RDFModelEnums.RDFTripleFlavors.SPO ? RDFModelEnums.RDFItemTypes.Resource : RDFModelEnums.RDFItemTypes.Literal, acceptDuplicates);
            RDFGraph rdfFirst = graph[p: RDFVocabulary.RDF.FIRST];
            RDFGraph rdfRest = graph[p: RDFVocabulary.RDF.REST];

            #region Deserialization
            bool nilFound = false;
            RDFResource itemRest = collRepresentative;
            HashSet<long> itemRestVisitCache = new HashSet<long> { itemRest.PatternMemberID };
            while (!nilFound)
            {
                #region rdf:first
                RDFTriple first = rdfFirst.SelectTriples(s: itemRest).FirstOrDefault();
                if (first != null)
                {
                    if (first.Object is RDFResource firstObjRes)
                    {
                        //Avoid rdf:nil to be collected...
                        if (!firstObjRes.Equals(RDFVocabulary.RDF.NIL))
                            collection.AddItemInternal(firstObjRes);
                    }
                    else
                    {
                        collection.AddItemInternal((RDFLiteral)first.Object);
                    }
                }
                else
                {
                    nilFound = true;
                }
                #endregion

                #region rdf:rest
                //Ensure considering exit signal from bad-formed rdf:first
                if (!nilFound)
                {
                    RDFTriple rest = rdfRest.SelectTriples(s: itemRest).FirstOrDefault();
                    if (rest != null)
                    {
                        if (rest.Object.Equals(RDFVocabulary.RDF.NIL))
                        {
                            nilFound = true;
                        }
                        else
                        {
                            itemRest = (RDFResource)rest.Object;
                            //Avoid bad-formed cyclic lists to generate infinite loops
                            if (!itemRestVisitCache.Add(itemRest.PatternMemberID))
                                nilFound = true;
                        }
                    }
                    else
                    {
                        nilFound = true;
                    }
                }
                #endregion
            }
            #endregion

            return collection;
        }

        /// <summary>
        /// Detects the flavor (SPO/SPL) of the collection represented by the given resource within the given graph
        /// </summary>
        internal static RDFModelEnums.RDFTripleFlavors DetectCollectionFlavorFromGraph(RDFGraph graph, RDFResource collRepresentative)
            => graph.SelectTriples(s: collRepresentative, p: RDFVocabulary.RDF.FIRST).FirstOrDefault()?.TripleFlavor ?? RDFModelEnums.RDFTripleFlavors.SPO;
        #endregion

        #region Namespaces
        /// <summary>
        /// Gets the list of namespaces used within the triples of the given graph
        /// </summary>
        internal static List<RDFNamespace> GetGraphNamespaces(RDFGraph graph)
        {
            //Snapshot the register once and pre-materialize each namespace's string form
            List<RDFNamespace> register = RDFNamespaceRegister.Instance.Register;
            int registerCount = register.Count;
            string[] registerStrings = new string[registerCount];
            for (int i = 0; i < registerCount; i++)
                registerStrings[i] = register[i].ToString();

            //Deduplicate as we go, so the result never grows to one entry per matching triple.
            //The "seen" check also skips namespaces already collected, shrinking the scan as more of them are found
            List<RDFNamespace> graphNamespaces = new List<RDFNamespace>();
            HashSet<RDFNamespace> visitedNamespaces = new HashSet<RDFNamespace>();

            #region Utilities
            //Records every still-unseen namespace that is a prefix of the given term
            void CollectNamespacesPrefixing(string term)
            {
                if (string.IsNullOrEmpty(term))
                    return;
                for (int i = 0; i < registerCount; i++)
                {
                    RDFNamespace ns = register[i];
                    if (!visitedNamespaces.Contains(ns)
                         && term.StartsWith(registerStrings[i], StringComparison.Ordinal))
                    {
                        visitedNamespaces.Add(ns);
                        graphNamespaces.Add(ns);
                    }
                }
            }
            #endregion

            foreach (RDFTriple triple in graph)
            {
                //Every registered namespace already collected: nothing more can be discovered
                if (visitedNamespaces.Count == registerCount)
                    break;

                //Collect the namespaces used by the components of the current triple
                CollectNamespacesPrefixing(triple.Subject.ToString());
                CollectNamespacesPrefixing(triple.Predicate.ToString());
                CollectNamespacesPrefixing(triple.TripleFlavor == RDFModelEnums.RDFTripleFlavors.SPO
                    ? triple.Object.ToString()
                    : triple.Object is RDFTypedLiteral tlitObj ? tlitObj.Datatype.ToString() : null);
            }
            return graphNamespaces;
        }
        #endregion

        #region Datatypes
        private readonly struct DateTimeFormatPair
        {
            internal readonly string InputFormat;
            internal readonly string OutputFormat;

            public DateTimeFormatPair(string inputFormat, string outputFormat)
            {
                InputFormat = inputFormat;
                OutputFormat = outputFormat;
            }
        }
        private static readonly DateTimeFormatPair[] SupportedDateTimeFormats = {
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss", "yyyy-MM-ddTHH:mm:ssZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ssZ", "yyyy-MM-ddTHH:mm:ssZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:sszzz", "yyyy-MM-ddTHH:mm:ssZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.f", "yyyy-MM-ddTHH:mm:ss.fZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.fZ", "yyyy-MM-ddTHH:mm:ss.fZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.fzzz", "yyyy-MM-ddTHH:mm:ss.fZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.ff", "yyyy-MM-ddTHH:mm:ss.ffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.ffZ", "yyyy-MM-ddTHH:mm:ss.ffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.ffzzz", "yyyy-MM-ddTHH:mm:ss.ffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.fff", "yyyy-MM-ddTHH:mm:ss.fffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.fffZ", "yyyy-MM-ddTHH:mm:ss.fffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.fffzzz", "yyyy-MM-ddTHH:mm:ss.fffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.ffff", "yyyy-MM-ddTHH:mm:ss.ffffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.ffffZ", "yyyy-MM-ddTHH:mm:ss.ffffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.ffffzzz", "yyyy-MM-ddTHH:mm:ss.ffffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.fffff", "yyyy-MM-ddTHH:mm:ss.fffffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.fffffZ", "yyyy-MM-ddTHH:mm:ss.fffffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.fffffzzz", "yyyy-MM-ddTHH:mm:ss.fffffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.ffffff", "yyyy-MM-ddTHH:mm:ss.ffffffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.ffffffZ", "yyyy-MM-ddTHH:mm:ss.ffffffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.ffffffzzz", "yyyy-MM-ddTHH:mm:ss.ffffffZ")
        };
        private static readonly DateTimeFormatPair[] SupportedDateTimeStampFormats = {
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ssZ", "yyyy-MM-ddTHH:mm:ssZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:sszzz", "yyyy-MM-ddTHH:mm:ssZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.fZ", "yyyy-MM-ddTHH:mm:ss.fZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.fzzz", "yyyy-MM-ddTHH:mm:ss.fZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.ffZ", "yyyy-MM-ddTHH:mm:ss.ffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.ffzzz", "yyyy-MM-ddTHH:mm:ss.ffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.fffZ", "yyyy-MM-ddTHH:mm:ss.fffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.fffzzz", "yyyy-MM-ddTHH:mm:ss.fffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.ffffZ", "yyyy-MM-ddTHH:mm:ss.ffffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.ffffzzz", "yyyy-MM-ddTHH:mm:ss.ffffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.fffffZ", "yyyy-MM-ddTHH:mm:ss.fffffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.fffffzzz", "yyyy-MM-ddTHH:mm:ss.fffffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.ffffffZ", "yyyy-MM-ddTHH:mm:ss.ffffffZ"),
            new DateTimeFormatPair("yyyy-MM-ddTHH:mm:ss.ffffffzzz", "yyyy-MM-ddTHH:mm:ss.ffffffZ")
        };
        private static readonly DateTimeFormatPair[] SupportedDateFormats = {
            new DateTimeFormatPair("yyyy-MM-dd", "yyyy-MM-ddZ"),
            new DateTimeFormatPair("yyyy-MM-ddZ", "yyyy-MM-ddZ"),
            new DateTimeFormatPair("yyyy-MM-ddzzz", "yyyy-MM-ddZ")
        };
        private static readonly DateTimeFormatPair[] SupportedTimeFormats = {
            new DateTimeFormatPair("HH:mm:ss", "HH:mm:ssZ"),
            new DateTimeFormatPair("HH:mm:ssZ", "HH:mm:ssZ"),
            new DateTimeFormatPair("HH:mm:sszzz", "HH:mm:ssZ"),
            new DateTimeFormatPair("HH:mm:ss.f", "HH:mm:ss.fZ"),
            new DateTimeFormatPair("HH:mm:ss.fZ", "HH:mm:ss.fZ"),
            new DateTimeFormatPair("HH:mm:ss.fzzz", "HH:mm:ss.fZ"),
            new DateTimeFormatPair("HH:mm:ss.ff", "HH:mm:ss.ffZ"),
            new DateTimeFormatPair("HH:mm:ss.ffZ", "HH:mm:ss.ffZ"),
            new DateTimeFormatPair("HH:mm:ss.ffzzz", "HH:mm:ss.ffZ"),
            new DateTimeFormatPair("HH:mm:ss.fff", "HH:mm:ss.fffZ"),
            new DateTimeFormatPair("HH:mm:ss.fffZ", "HH:mm:ss.fffZ"),
            new DateTimeFormatPair("HH:mm:ss.fffzzz", "HH:mm:ss.fffZ"),
            new DateTimeFormatPair("HH:mm:ss.ffff", "HH:mm:ss.ffffZ"),
            new DateTimeFormatPair("HH:mm:ss.ffffZ", "HH:mm:ss.ffffZ"),
            new DateTimeFormatPair("HH:mm:ss.ffffzzz", "HH:mm:ss.ffffZ"),
            new DateTimeFormatPair("HH:mm:ss.fffff", "HH:mm:ss.fffffZ"),
            new DateTimeFormatPair("HH:mm:ss.fffffZ", "HH:mm:ss.fffffZ"),
            new DateTimeFormatPair("HH:mm:ss.fffffzzz", "HH:mm:ss.fffffZ"),
            new DateTimeFormatPair("HH:mm:ss.ffffff", "HH:mm:ss.ffffffZ"),
            new DateTimeFormatPair("HH:mm:ss.ffffffZ", "HH:mm:ss.ffffffZ"),
            new DateTimeFormatPair("HH:mm:ss.ffffffzzz", "HH:mm:ss.ffffffZ")
        };
        private static readonly DateTimeFormatPair[] SupportedGMonthDayFormats = {
            new DateTimeFormatPair("--MM-dd", "--MM-ddZ"),
            new DateTimeFormatPair("--MM-ddZ", "--MM-ddZ"),
            new DateTimeFormatPair("--MM-ddzzz", "--MM-ddZ")
        };
        private static readonly DateTimeFormatPair[] SupportedGYearMonthFormats = {
            new DateTimeFormatPair("yyyy-MM", "yyyy-MMZ"),
            new DateTimeFormatPair("yyyy-MMZ", "yyyy-MMZ"),
            new DateTimeFormatPair("yyyy-MMzzz", "yyyy-MMZ")
        };
        private static readonly DateTimeFormatPair[] SupportedGYearFormats = {
            new DateTimeFormatPair("yyyy", "yyyyZ"),
            new DateTimeFormatPair("yyyyZ", "yyyyZ"),
            new DateTimeFormatPair("yyyyzzz", "yyyyZ")
        };
        private static readonly DateTimeFormatPair[] SupportedGMonthFormats = {
            new DateTimeFormatPair("--MM", "--MMZ"),
            new DateTimeFormatPair("--MMZ", "--MMZ"),
            new DateTimeFormatPair("--MMzzz", "--MMZ")
        };
        private static readonly DateTimeFormatPair[] SupportedGDayFormats = {
            new DateTimeFormatPair("---dd", "---ddZ"),
            new DateTimeFormatPair("---ddZ", "---ddZ"),
            new DateTimeFormatPair("---ddzzz", "---ddZ")
        };

        //Single source of truth about which lexical formats belong to which date/time datatype: validation uses it
        //to normalize the literal and value extraction uses it to read the instant back (time:general* has no formats)
        private static readonly Dictionary<RDFModelEnums.RDFDatatypes, DateTimeFormatPair[]> DateTimeFormatsByDatatype
            = new Dictionary<RDFModelEnums.RDFDatatypes, DateTimeFormatPair[]>
        {
            { RDFModelEnums.RDFDatatypes.XSD_DATETIME, SupportedDateTimeFormats },
            { RDFModelEnums.RDFDatatypes.XSD_DATETIMESTAMP, SupportedDateTimeStampFormats },
            { RDFModelEnums.RDFDatatypes.XSD_DATE, SupportedDateFormats },
            { RDFModelEnums.RDFDatatypes.XSD_TIME, SupportedTimeFormats },
            { RDFModelEnums.RDFDatatypes.XSD_GMONTHDAY, SupportedGMonthDayFormats },
            { RDFModelEnums.RDFDatatypes.XSD_GYEARMONTH, SupportedGYearMonthFormats },
            { RDFModelEnums.RDFDatatypes.XSD_GYEAR, SupportedGYearFormats },
            { RDFModelEnums.RDFDatatypes.XSD_GMONTH, SupportedGMonthFormats },
            { RDFModelEnums.RDFDatatypes.XSD_GDAY, SupportedGDayFormats }
        };

        //Bidirectional datatype<->description maps, built once by reflecting over the enum's
        //DescriptionAttributes, so the two lookups below become O(1) dictionary hits instead of a
        //per-call reflection scan. The maps are populated in enum declaration order, so when two
        //members were to share a description the first one wins (preserving the former FirstOrDefault).
        private static readonly Dictionary<RDFModelEnums.RDFDatatypes, string> DatatypeDescriptionByEnum;
        private static readonly Dictionary<string, RDFModelEnums.RDFDatatypes> DatatypeEnumByDescription;

        static RDFModelUtilities()
        {
            Type enumType = typeof(RDFModelEnums.RDFDatatypes);
            Array enumValues = enumType.GetEnumValues();
            DatatypeDescriptionByEnum = new Dictionary<RDFModelEnums.RDFDatatypes, string>(enumValues.Length);
            DatatypeEnumByDescription = new Dictionary<string, RDFModelEnums.RDFDatatypes>(enumValues.Length, StringComparer.Ordinal);
            foreach (RDFModelEnums.RDFDatatypes enumValue in enumValues)
            {
                string description = ((DescriptionAttribute)enumType
                    .GetField(enumValue.ToString())
                    .GetCustomAttributes(typeof(DescriptionAttribute), false)[0]).Description;
                DatatypeDescriptionByEnum[enumValue] = description;
                if (!DatatypeEnumByDescription.ContainsKey(description))
                    DatatypeEnumByDescription.Add(description, enumValue);
            }
        }

        /// <summary>
        /// Gives the string representation of the given datatype
        /// </summary>
        public static string GetDatatypeFromEnum(this RDFModelEnums.RDFDatatypes datatype)
            => DatatypeDescriptionByEnum[datatype];

        /// <summary>
        /// Gives the Enum representation of the given datatype
        /// </summary>
        public static RDFModelEnums.RDFDatatypes GetEnumFromDatatype(this string datatype)
            => DatatypeEnumByDescription.TryGetValue(datatype ?? string.Empty, out RDFModelEnums.RDFDatatypes enumValue)
                ? enumValue
                : default; //RDFS_LITERAL (=0)

        /// <summary>
        /// Gives the UTC instant stored in the given date/time typed literal, false when its datatype has no format table
        /// </summary>
        internal static bool TryGetDateTimeValue(RDFTypedLiteral typedLiteral, out DateTime dateTimeValue)
        {
            //Datatypes without a format table (the time:general* family) have no instant to give back
            if (DateTimeFormatsByDatatype.TryGetValue(typedLiteral.Datatype.TargetDatatype, out DateTimeFormatPair[] datetimeFormatPairs))
            {
                //The stored value is the normalized output form, which the input formats of its datatype accept
                foreach (DateTimeFormatPair formatPair in datetimeFormatPairs)
                    //The first format that matches gives the instant, exactly as validation reads the literal
                    if (DateTime.TryParseExact(typedLiteral.Value, formatPair.InputFormat, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out dateTimeValue))
                        return true;
            }

            //No format matched: the caller must not use the value
            dateTimeValue = default;
            return false;
        }

        /// <summary>
        /// Reads an xsd:double or xsd:float lexical form into a double, accepting the XSD special values INF, +INF and -INF
        /// </summary>
        internal static bool TryParseFloatingPoint(string lexicalValue, out double value)
        {
            //XSD spells the infinities in upper case only: the .NET parser does not know them
            if (string.Equals(lexicalValue, "INF", StringComparison.Ordinal) || string.Equals(lexicalValue, "+INF", StringComparison.Ordinal))
            {
                value = double.PositiveInfinity;
                return true;
            }
            if (string.Equals(lexicalValue, "-INF", StringComparison.Ordinal))
            {
                value = double.NegativeInfinity;
                return true;
            }

            //NaN and the exponent forms are read by the .NET parser together with the legacy Infinity spellings that stored data may still hold
            return double.TryParse(lexicalValue, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        /// <summary>
        /// Gives the SPARQL effective boolean value of the given term (null when the term has none, which is a type error)
        /// </summary>
        internal static bool? GetEffectiveBooleanValue(RDFPatternMember patternMember)
        {
            //SPARQL 17.2.2 gives a truth value only to strings, booleans and numbers: every other term is a type error
            switch (patternMember)
            {
                //Plain literals (with or without language) and xsd:string literals are true unless they are empty
                case RDFPlainLiteral plainLiteral:
                    return plainLiteral.Value.Length > 0;
                case RDFTypedLiteral stringLiteral when stringLiteral.Datatype.TargetDatatype == RDFModelEnums.RDFDatatypes.XSD_STRING:
                    return stringLiteral.Value.Length > 0;

                //Booleans are their own truth value: the literal was normalized to "true" or "false" at creation
                case RDFTypedLiteral booleanLiteral when booleanLiteral.HasBooleanDatatype():
                    return bool.Parse(booleanLiteral.Value);

                //Floating point numbers are false when they are zero or NaN (the literal was validated at creation, so it always reads back)
                case RDFTypedLiteral floatingPointLiteral when floatingPointLiteral.Datatype.TargetDatatype == RDFModelEnums.RDFDatatypes.XSD_DOUBLE
                                                               || floatingPointLiteral.Datatype.TargetDatatype == RDFModelEnums.RDFDatatypes.XSD_FLOAT:
                    TryParseFloatingPoint(floatingPointLiteral.Value, out double floatingPointValue);
                    return floatingPointValue != 0 && !double.IsNaN(floatingPointValue);

                //Every other number has an exact lexical form without exponent: it is zero when no digit from 1 to 9 appears
                //before the fraction bar of an owl:rational (or in the whole value), so no number ever needs parsing
                case RDFTypedLiteral numericLiteral when numericLiteral.HasDecimalDatatype():
                    return numericLiteral.Value.TakeWhile(lexicalChar => lexicalChar != '/').Any(lexicalChar => lexicalChar >= '1' && lexicalChar <= '9');

                //IRIs, blank nodes, literals of other datatypes and unbound values have no truth value
                default:
                    return null;
            }
        }

        /// <summary>
        /// Validates the value of the given typed literal against its datatype
        /// </summary>
        internal static (bool,string) ValidateTypedLiteral(string literalValue, RDFModelEnums.RDFDatatypes datatype)
        {
            //Tries to parse the given value into a DateTime having exactly the specified input/output formats.
            //RDFSharp datetime-based typed literals are automatically converted in UTC timezone (Z)
            (bool, string) TryParseDateTime(string value, DateTimeFormatPair[] datetimeFormatPairs, bool isCalendarPeriod)
            {
                foreach (DateTimeFormatPair formatPair in datetimeFormatPairs)
                {
                    //A value that matches none of the input formats of its datatype is not well-formed
                    if (!DateTime.TryParseExact(value, formatPair.InputFormat, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out DateTime parsedDateTime))
                        continue;

                    //The offset of a calendar period only tells where the period is reckoned: moving it to UTC would change its day,
                    //month or year (2021+02:00 would become 2020), so the calendar fields are kept as written and the offset becomes Z
                    if (isCalendarPeriod && formatPair.InputFormat.EndsWith("zzz", StringComparison.Ordinal))
                        return (true, string.Concat(value.Substring(0, value.LastIndexOfAny(new[] { '+', '-' })), "Z"));

                    //An instant moves to UTC keeping the same point in time, a value without offset or in Z keeps its fields
                    return (true, parsedDateTime.ToString(formatPair.OutputFormat, CultureInfo.InvariantCulture));
                }
                return (false, value);
            }

            switch (datatype)
            {
                #region STRING CATEGORY
                case RDFModelEnums.RDFDatatypes.RDF_XMLLITERAL:
                    //An XML literal is a fragment of element content (RDF 1.1 Concepts, 5.1), so it may hold several top-level elements
                    //or bare text: it is well-balanced and self-contained when wrapping it in an arbitrary element gives a namespace-conformant
                    //document, which also keeps out an XML declaration, a doctype, an unbalanced tag and an undeclared prefix or entity
                    try
                    {
                        _ = XDocument.Parse(string.Concat("<XMLLiteral>", literalValue, "</XMLLiteral>"));
                        return (true, literalValue);
                    }
                    //Content that breaks the wrapping document lies outside the lexical space, so the literal is ill-typed
                    catch (XmlException) { return (false, literalValue); }

                case RDFModelEnums.RDFDatatypes.RDF_JSON:
                    bool isValidJson = (literalValue.StartsWith("{", StringComparison.Ordinal) && literalValue.EndsWith("}", StringComparison.Ordinal))
                                        || (literalValue.StartsWith("[", StringComparison.Ordinal) && literalValue.EndsWith("]", StringComparison.Ordinal));
                    return (isValidJson, literalValue);

                case RDFModelEnums.RDFDatatypes.XSD_ANYURI:
                    //The value stays as written: System.Uri would rewrite it (decoded escapes, lower-cased host, added slash)
                    return (Uri.TryCreate(literalValue, UriKind.Absolute, out _), literalValue);

                case RDFModelEnums.RDFDatatypes.XSD_NAME:
                    try
                    {
                        _ = XmlConvert.VerifyName(literalValue);
                        return (true, literalValue);
                    }
                    catch { return (false, literalValue); }

                case RDFModelEnums.RDFDatatypes.XSD_QNAME:
                    string[] prefixedQName = literalValue.Split(':');
                    switch (prefixedQName.Length)
                    {
                        case 1:
                            try
                            {
                                _ = XmlConvert.VerifyNCName(prefixedQName[0]);
                                return (true, literalValue);
                            }
                            catch { return (false, literalValue); }

                        case 2:
                            try
                            {
                                _ = XmlConvert.VerifyNCName(prefixedQName[0]);
                                _ = XmlConvert.VerifyNCName(prefixedQName[1]);
                                return (true, literalValue);
                            }
                            catch { return (false, literalValue); }

                        default:
                            return (false, literalValue);
                    }

                case RDFModelEnums.RDFDatatypes.XSD_NCNAME:
                case RDFModelEnums.RDFDatatypes.XSD_ID:
                    try
                    {
                        _ = XmlConvert.VerifyNCName(literalValue);
                        return (true, literalValue);
                    }
                    catch { return (false, literalValue); }

                case RDFModelEnums.RDFDatatypes.XSD_TOKEN:
                    try
                    {
                        _ = XmlConvert.VerifyTOKEN(literalValue);
                        return (true, literalValue);
                    }
                    catch { return (false, literalValue); }

                case RDFModelEnums.RDFDatatypes.XSD_NMTOKEN:
                    try
                    {
                        _ = XmlConvert.VerifyNMTOKEN(literalValue);
                        return (true, literalValue);
                    }
                    catch { return (false, literalValue); }

                case RDFModelEnums.RDFDatatypes.XSD_NORMALIZEDSTRING:
                    return (literalValue.IndexOfAny(NormalizedStringForbiddenChars) == -1, literalValue);

                case RDFModelEnums.RDFDatatypes.XSD_LANGUAGE:
                    return (RDFShims.LangTagRegex.Value.IsMatch(literalValue), literalValue);

                case RDFModelEnums.RDFDatatypes.XSD_BASE64BINARY:
                    try
                    {
                        _ = Convert.FromBase64String(literalValue);
                        return (true, literalValue);
                    }
                    catch { return (false, literalValue); }

                case RDFModelEnums.RDFDatatypes.XSD_HEXBINARY:
                    return (RDFShims.HexBinaryRegex.Value.IsMatch(literalValue), literalValue);
                #endregion

                #region GEOGRAPHIC CATEGORY
                case RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT:
                    try
                    {
                        _ = RDFGeoExpression.ReadWKT(literalValue, out _);
                        return (true, literalValue);
                    }
                    catch { return (false, literalValue); }

                case RDFModelEnums.RDFDatatypes.GEOSPARQL_GML:
                    try
                    {
                        _ = RDFGeoExpression.GMLReader.Read(literalValue);
                        return (true, literalValue);
                    }
                    catch { return (false, literalValue); }
                #endregion

                #region BOOLEAN CATEGORY
                case RDFModelEnums.RDFDatatypes.XSD_BOOLEAN:
                    if (bool.TryParse(literalValue, out bool outBool))
                    {
                        literalValue = outBool ? "true" : "false";
                    }
                    else
                    {
                        //Support intelligent detection of alternative boolean representations
                        if (AlternativesBoolTrue.Any(tl => tl.Equals(literalValue, StringComparison.OrdinalIgnoreCase)))
                            literalValue = "true";
                        else if (AlternativesBoolFalse.Any(tl => tl.Equals(literalValue, StringComparison.OrdinalIgnoreCase)))
                            literalValue = "false";
                        else
                            return (false, literalValue);
                    }
                    return (true, literalValue);
                #endregion

                #region DATETIME CATEGORY
                //Instants are normalized against the formats registered for them, converting an offset to the same instant in UTC
                case RDFModelEnums.RDFDatatypes.XSD_DATETIME:
                case RDFModelEnums.RDFDatatypes.XSD_DATETIMESTAMP:
                case RDFModelEnums.RDFDatatypes.XSD_TIME:
                    return TryParseDateTime(literalValue, DateTimeFormatsByDatatype[datatype], false);

                //Calendar periods are normalized against the formats registered for them, keeping the calendar fields as written
                case RDFModelEnums.RDFDatatypes.XSD_DATE:
                case RDFModelEnums.RDFDatatypes.XSD_GMONTHDAY:
                case RDFModelEnums.RDFDatatypes.XSD_GYEARMONTH:
                case RDFModelEnums.RDFDatatypes.XSD_GYEAR:
                case RDFModelEnums.RDFDatatypes.XSD_GMONTH:
                case RDFModelEnums.RDFDatatypes.XSD_GDAY:
                    return TryParseDateTime(literalValue, DateTimeFormatsByDatatype[datatype], true);

                case RDFModelEnums.RDFDatatypes.TIME_GENERALDAY:
                    return (RDFShims.TimeGeneralDayRegex.Value.IsMatch(literalValue), literalValue);

                case RDFModelEnums.RDFDatatypes.TIME_GENERALMONTH:
                    return (RDFShims.TimeGeneralMonthRegex.Value.IsMatch(literalValue), literalValue);

                case RDFModelEnums.RDFDatatypes.TIME_GENERALYEAR:
                    return (RDFShims.TimeGeneralYearRegex.Value.IsMatch(literalValue), literalValue);
                #endregion

                #region TIMESPAN CATEGORY
                case RDFModelEnums.RDFDatatypes.XSD_DURATION:
                    try
                    {
                        _ = XmlConvert.ToTimeSpan(literalValue);
                        return (true, literalValue);
                    }
                    catch { return (false, literalValue); }

                case RDFModelEnums.RDFDatatypes.XSD_DAYTIMEDURATION:
                    if (!RDFShims.DayTimeDurationRegex.Value.IsMatch(literalValue))
                        return (false, literalValue);
                    try
                    {
                        _ = XmlConvert.ToTimeSpan(literalValue);
                        return (true, literalValue);
                    }
                    catch { return (false, literalValue); }
                #endregion

                #region NUMERIC CATEGORY
                case RDFModelEnums.RDFDatatypes.XSD_DECIMAL:
                case RDFModelEnums.RDFDatatypes.OWL_REAL:
                    return decimal.TryParse(literalValue, NumberStyles.Integer | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal outDecimal)
                        ? (true, Convert.ToString(outDecimal, CultureInfo.InvariantCulture))
                        : (false, literalValue);

                case RDFModelEnums.RDFDatatypes.OWL_RATIONAL:
                    //Numerator and denominator have the same limits as xsd:integer: a greater number would be accepted here and then break every comparison
                    bool isValidRational = RDFShims.OWLRationalRegex.Value.IsMatch(literalValue)
                                            && literalValue.Split('/').All(rationalPart => decimal.TryParse(rationalPart, NumberStyles.Integer, CultureInfo.InvariantCulture, out _));
                    return (isValidRational, literalValue);

                case RDFModelEnums.RDFDatatypes.XSD_DOUBLE:
                case RDFModelEnums.RDFDatatypes.XSD_FLOAT:
                {
                    if (!TryParseFloatingPoint(literalValue, out double outFloatingPoint))
                        return (false, literalValue);

                    //A value beyond the float range narrows to INF or -INF instead of failing
                    if (datatype == RDFModelEnums.RDFDatatypes.XSD_FLOAT)
                        outFloatingPoint = (float)outFloatingPoint;

                    //The stored form of the special values is the XSD one: the .NET spellings Infinity and -Infinity are not valid lexical forms
                    if (double.IsNaN(outFloatingPoint))
                        return (true, "NaN");
                    if (double.IsPositiveInfinity(outFloatingPoint))
                        return (true, "INF");
                    if (double.IsNegativeInfinity(outFloatingPoint))
                        return (true, "-INF");

                    //Finite values keep their shortest round-trip form: a float is written as a float since widening it to double would print the noise digits of its binary expansion
                    return datatype == RDFModelEnums.RDFDatatypes.XSD_FLOAT
                        ? (true, Convert.ToString((float)outFloatingPoint, CultureInfo.InvariantCulture))
                        : (true, Convert.ToString(outFloatingPoint, CultureInfo.InvariantCulture));
                }

                case RDFModelEnums.RDFDatatypes.XSD_INTEGER:
                    return decimal.TryParse(literalValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out decimal outInteger)
                        ? (true, Convert.ToString(outInteger, CultureInfo.InvariantCulture))
                        : (false, literalValue);

                case RDFModelEnums.RDFDatatypes.XSD_LONG:
                    return long.TryParse(literalValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out long outLong)
                        ? (true, Convert.ToString(outLong, CultureInfo.InvariantCulture))
                        : (false, literalValue);

                case RDFModelEnums.RDFDatatypes.XSD_INT:
                    return int.TryParse(literalValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out int outInt)
                        ? (true, Convert.ToString(outInt, CultureInfo.InvariantCulture))
                        : (false, literalValue);

                case RDFModelEnums.RDFDatatypes.XSD_SHORT:
                    return short.TryParse(literalValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out short outShort)
                        ? (true, Convert.ToString(outShort, CultureInfo.InvariantCulture))
                        : (false, literalValue);

                case RDFModelEnums.RDFDatatypes.XSD_BYTE:
                    return sbyte.TryParse(literalValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out sbyte outSByte)
                        ? (true, Convert.ToString(outSByte, CultureInfo.InvariantCulture))
                        : (false, literalValue);

                case RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDLONG:
                    return ulong.TryParse(literalValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out ulong outULong)
                        ? (true, Convert.ToString(outULong, CultureInfo.InvariantCulture))
                        : (false, literalValue);

                case RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDINT:
                    return uint.TryParse(literalValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint outUInt)
                        ? (true, Convert.ToString(outUInt, CultureInfo.InvariantCulture))
                        : (false, literalValue);

                case RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDSHORT:
                    return ushort.TryParse(literalValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out ushort outUShort)
                        ? (true, Convert.ToString(outUShort, CultureInfo.InvariantCulture))
                        : (false, literalValue);

                case RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDBYTE:
                    return byte.TryParse(literalValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out byte outByte)
                        ? (true, Convert.ToString(outByte, CultureInfo.InvariantCulture))
                        : (false, literalValue);

                case RDFModelEnums.RDFDatatypes.XSD_NONPOSITIVEINTEGER:
                    if (decimal.TryParse(literalValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out decimal outNPInteger))
                        return outNPInteger > 0 ? (false, literalValue)
                                                : (true, Convert.ToString(outNPInteger, CultureInfo.InvariantCulture));

                    return (false, literalValue);

                case RDFModelEnums.RDFDatatypes.XSD_NEGATIVEINTEGER:
                    if (decimal.TryParse(literalValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out decimal outNInteger))
                        return outNInteger > -1 ? (false, literalValue)
                                                : (true, Convert.ToString(outNInteger, CultureInfo.InvariantCulture));

                    return (false, literalValue);

                case RDFModelEnums.RDFDatatypes.XSD_NONNEGATIVEINTEGER:
                    if (decimal.TryParse(literalValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out decimal outNNInteger))
                        return outNNInteger < 0 ? (false, literalValue)
                                                : (true, Convert.ToString(outNNInteger, CultureInfo.InvariantCulture));

                    return (false, literalValue);

                case RDFModelEnums.RDFDatatypes.XSD_POSITIVEINTEGER:
                    if (decimal.TryParse(literalValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out decimal outPInteger))
                        return outPInteger < 1 ? (false, literalValue)
                                               : (true, Convert.ToString(outPInteger, CultureInfo.InvariantCulture));

                    return (false, literalValue);
                #endregion

                default: return (true, literalValue);
            }
        }

        /// <summary>
        /// Extracts and registers the datatypes contained in the given graph
        /// </summary>
        internal static void ExtractAndRegisterDatatypes(RDFGraph graph)
        {
            foreach (RDFDatatype datatypeDefinition in graph.ExtractDatatypeDefinitions())
                RDFDatatypeRegister.AddDatatype(datatypeDefinition);
        }
        #endregion
    }
}