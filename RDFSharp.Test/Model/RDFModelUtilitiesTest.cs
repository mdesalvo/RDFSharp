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

using Microsoft.VisualStudio.TestTools.UnitTesting;
using RDFSharp.Model;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace RDFSharp.Test.Model;

[TestClass]
public class RDFModelUtilitiesTest
{
    #region Tests
    [TestMethod]
    public void ShouldCreateHash()
    {
        long hash = RDFModelUtilities.CreateHash("hello!");
        Assert.AreEqual(4443177098358787418, hash);
    }

    [TestMethod]
    public void ShouldNotCreateHash()
        => Assert.ThrowsExactly<RDFModelException>(() => RDFModelUtilities.CreateHash(null));

    [TestMethod]
    public void ShouldCreateDifferentBlankNodeSeeds()
        => Assert.AreNotEqual(RDFModelUtilities.CreateBlankNodeSeed(), RDFModelUtilities.CreateBlankNodeSeed());

    [TestMethod]
    [DataRow("http://example.org/test#")]
    public void ShouldGetUriFromString(string uriString)
    {
        Uri result = RDFModelUtilities.GetUriFromString(uriString);
        Assert.IsNotNull(result);
        Assert.IsTrue(result.Equals(new Uri(uriString)));
    }

    [TestMethod]
    [DataRow("bnode://example.org/test#")]
    [DataRow("bNoDE://example.org/test#")]
    [DataRow("_://example.org/test#")]
    public void ShouldGetBlankUriFromString(string uriString)
    {
        Uri result = RDFModelUtilities.GetUriFromString(uriString);
        Assert.IsNotNull(result);
        Assert.IsTrue(result.Equals(new Uri("bnode://example.org/test#")));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("example")]
    [DataRow("http:/example.org")]
    public void ShouldNotGetUriFromString(string uriString)
    {
        Uri result = RDFModelUtilities.GetUriFromString(uriString);
        Assert.IsNull(result);
    }

    [TestMethod]
    [DataRow("http://example.org/a b")]
    [DataRow("http://example.org/a\tb")]
    [DataRow("http://example.org/a\nb")]
    [DataRow("http://example.org/a<b")]
    [DataRow("http://example.org/a>b")]
    [DataRow("http://example.org/a\"b")]
    [DataRow("http://example.org/a{b")]
    [DataRow("http://example.org/a}b")]
    [DataRow("http://example.org/a|b")]
    [DataRow("http://example.org/a^b")]
    [DataRow("http://example.org/a`b")]
    [DataRow("http://example.org/a\\b")]
    public void ShouldNotGetUriFromStringBecauseForbiddenIriCharacter(string uriString)
        => Assert.IsNull(RDFModelUtilities.GetUriFromString(uriString));

    [TestMethod]
    public void ShouldGetUriFromStringTrimmingSurroundingWhitespace()
    {
        Uri result = RDFModelUtilities.GetUriFromString(" http://example.org/a ");

        Assert.IsNotNull(result);
        Assert.AreEqual("http://example.org/a", result.OriginalString);
    }

    //Normal and abnormal examples of RFC 3986 sections 5.4.1 and 5.4.2, all against the same base
    [TestMethod]
    [DataRow("g:h", "g:h")]
    [DataRow("g", "http://a/b/c/g")]
    [DataRow("./g", "http://a/b/c/g")]
    [DataRow("g/", "http://a/b/c/g/")]
    [DataRow("/g", "http://a/g")]
    [DataRow("//g", "http://g")]
    [DataRow("?y", "http://a/b/c/d;p?y")]
    [DataRow("g?y", "http://a/b/c/g?y")]
    [DataRow("#s", "http://a/b/c/d;p?q#s")]
    [DataRow("g#s", "http://a/b/c/g#s")]
    [DataRow("g?y#s", "http://a/b/c/g?y#s")]
    [DataRow(";x", "http://a/b/c/;x")]
    [DataRow("g;x", "http://a/b/c/g;x")]
    [DataRow("g;x?y#s", "http://a/b/c/g;x?y#s")]
    [DataRow("", "http://a/b/c/d;p?q")]
    [DataRow(".", "http://a/b/c/")]
    [DataRow("./", "http://a/b/c/")]
    [DataRow("..", "http://a/b/")]
    [DataRow("../", "http://a/b/")]
    [DataRow("../g", "http://a/b/g")]
    [DataRow("../..", "http://a/")]
    [DataRow("../../", "http://a/")]
    [DataRow("../../g", "http://a/g")]
    [DataRow("../../../g", "http://a/g")]
    [DataRow("../../../../g", "http://a/g")]
    [DataRow("/./g", "http://a/g")]
    [DataRow("/../g", "http://a/g")]
    [DataRow("g.", "http://a/b/c/g.")]
    [DataRow(".g", "http://a/b/c/.g")]
    [DataRow("g..", "http://a/b/c/g..")]
    [DataRow("..g", "http://a/b/c/..g")]
    [DataRow("./../g", "http://a/b/g")]
    [DataRow("./g/.", "http://a/b/c/g/")]
    [DataRow("g/./h", "http://a/b/c/g/h")]
    [DataRow("g/../h", "http://a/b/c/h")]
    [DataRow("g;x=1/./y", "http://a/b/c/g;x=1/y")]
    [DataRow("g;x=1/../y", "http://a/b/c/y")]
    [DataRow("g?y/./x", "http://a/b/c/g?y/./x")]
    [DataRow("g?y/../x", "http://a/b/c/g?y/../x")]
    [DataRow("g#s/./x", "http://a/b/c/g#s/./x")]
    [DataRow("g#s/../x", "http://a/b/c/g#s/../x")]
    [DataRow("http:g", "http:g")]
    public void ShouldResolveRelativeIriAsRFC3986Examples(string iriReference, string expectedIri)
        => Assert.AreEqual(expectedIri, RDFModelUtilities.ResolveRelativeIri("http://a/b/c/d;p?q", iriReference));

    //Cases met by RDF parsers: bases with a fragment or without a path, empty components, escapes and non-ASCII characters
    [TestMethod]
    [DataRow("http://example.org/dir/file#frag", "", "http://example.org/dir/file")]
    [DataRow("http://example.org/dir/file#frag", "#foo", "http://example.org/dir/file#foo")]
    [DataRow("http://example.org/dir/file#frag", "relpath", "http://example.org/dir/relpath")]
    [DataRow("http://example.org/dir/doc2", "doc1#A", "http://example.org/dir/doc1#A")]
    [DataRow("http://example.org/dir/doc2", "other/doc3#B", "http://example.org/dir/other/doc3#B")]
    [DataRow("http://example.org/dir/doc2", "../up#C", "http://example.org/up#C")]
    [DataRow("http://example.org/dir/", "/x", "http://example.org/x")]
    [DataRow("http://example.org/ns#", "#A", "http://example.org/ns#A")]
    [DataRow("http://example.org", "x", "http://example.org/x")]
    [DataRow("http://example.org", "#x", "http://example.org#x")]
    [DataRow("http://example.org/", "#x", "http://example.org/#x")]
    [DataRow("http://example.org/b", "c?", "http://example.org/c?")]
    [DataRow("http://example.org/b", "c#", "http://example.org/c#")]
    [DataRow("http://example.org/b?q", "#", "http://example.org/b?q#")]
    [DataRow("file:///etc/hosts", "passwd", "file:///etc/passwd")]
    [DataRow("http://example.org/a%20b/c", "d%2Fe", "http://example.org/a%20b/d%2Fe")]
    [DataRow("http://example.org/dir/c", "è#à", "http://example.org/dir/è#à")]
    [DataRow("http://example.org/", "http://other.org/a/./b/../c", "http://other.org/a/c")]
    [DataRow("http://example.org/", "bnode:12345", "bnode:12345")]
    [DataRow("urn:example:base", "#frag", "urn:example:base#frag")]
    [DataRow("urn:example:base", "rel", "urn:rel")]
    public void ShouldResolveRelativeIri(string baseIri, string iriReference, string expectedIri)
        => Assert.AreEqual(expectedIri, RDFModelUtilities.ResolveRelativeIri(baseIri, iriReference));

    //Malformed IRIs never break the split into components: they resolve to some text, which the caller then validates
    [TestMethod]
    [DataRow("http://a/b/c/d;p?q", ":", "http://a/b/c/:")]
    [DataRow("http://a/b/c/d;p?q", "::", "http://a/b/c/::")]
    [DataRow("http://a/b/c/d;p?q", "?", "http://a/b/c/d;p?")]
    [DataRow("http://a/b/c/d;p?q", "#", "http://a/b/c/d;p?q#")]
    [DataRow("http://a/b/c/d;p?q", "?#", "http://a/b/c/d;p?#")]
    [DataRow("http://a/b/c/d;p?q", "//", "http://")]
    [DataRow("http://a/b/c/d;p?q", "///", "http:///")]
    [DataRow("http://a/b/c/d;p?q", "/..", "http://a/")]
    [DataRow("http://a/b/c/d;p?q", "....", "http://a/b/c/....")]
    [DataRow("http://a/b/c/d;p?q", "%%", "http://a/b/c/%%")]
    [DataRow("http://a/b/c/d;p?q", "a\nb", "http://a/b/c/a\nb")]
    [DataRow("http://a/b/c/d;p?q", "x#a\nb", "http://a/b/c/x#a\nb")]
    [DataRow("http://a/b/c/d;p?q", "x?a\nb", "http://a/b/c/x?a\nb")]
    [DataRow("http://a/b/c/d;p?q", "\0", "http://a/b/c/\0")]
    [DataRow("", "x", "x")]
    [DataRow("", "", "")]
    [DataRow("not an iri", "../x", "x")]
    [DataRow("http:", "x", "http:x")]
    [DataRow("dir/file", "x", "dir/x")]
    public void ShouldResolveRelativeIriFromMalformedInput(string baseIri, string iriReference, string expectedIri)
        => Assert.AreEqual(expectedIri, RDFModelUtilities.ResolveRelativeIri(baseIri, iriReference));

    //Paths that do not start with "/" reach the dot-segment rules meant for relative paths: a relative base or a reference with a scheme
    [TestMethod]
    [DataRow("", "./x", "x")]
    [DataRow("", ".", "")]
    [DataRow("", "..", "")]
    [DataRow("", "../..", "")]
    [DataRow("", "a/../b", "/b")]
    [DataRow("", "a/./b/.", "a/b/")]
    [DataRow("http://example.org/", "urn:./x", "urn:x")]
    [DataRow("http://example.org/", "urn:..", "urn:")]
    public void ShouldResolveRelativeIriRemovingDotSegmentsOfRelativePaths(string baseIri, string iriReference, string expectedIri)
        => Assert.AreEqual(expectedIri, RDFModelUtilities.ResolveRelativeIri(baseIri, iriReference));

    //Lawful IRIs that stress the split and the walk: IPv6 hosts, user information, ports, colons inside segments, delimiters inside
    //queries and fragments, escaped dots, empty segments, letter case, bases without authority and Windows file bases
    [TestMethod]
    [DataRow("http://[::1]:8080/a/b", "../c", "http://[::1]:8080/c")]
    [DataRow("http://user:pw@host/a/b", "c", "http://user:pw@host/a/c")]
    [DataRow("http://user@host:8080/a/b", "//other:9090/x/./y", "http://other:9090/x/y")]
    [DataRow("http://a/b/c/d;p?q", "./g:h", "http://a/b/c/g:h")]
    [DataRow("http://a/b/c/d;p?q", "g?y/x?z#s?t#u", "http://a/b/c/g?y/x?z#s?t#u")]
    [DataRow("http://a/b?", "#f", "http://a/b?#f")]
    [DataRow("http://a/b/c/d;p?q", "%2E%2E/g", "http://a/b/c/%2E%2E/g")]
    [DataRow("http://a/b/c/d;p?q", "g//h/../i", "http://a/b/c/g//i")]
    [DataRow("http://a/b/c/d;p?q", "//g/./h/../i?y", "http://g/i?y")]
    [DataRow("http://a/b/c/d;p?q", "//g?y", "http://g?y")]
    [DataRow("http://a/b/c/d;p?q", "HTTP://X.ORG/A/../B", "HTTP://X.ORG/B")]
    [DataRow("http://a/b/c/d;p?q", "http:", "http:")]
    [DataRow("http://a/b/c/d;p?q", "/", "http://a/")]
    [DataRow("http://a/b/c/d;p?q#frag", "?y", "http://a/b/c/d;p?y")]
    [DataRow("http://a/b/c/d;p?q", "g;x=1/../../y", "http://a/b/y")]
    [DataRow("http://a/b/c/d;p?q", "ü/../x", "http://a/b/c/x")]
    [DataRow("http://a/b/c/", "..", "http://a/b/")]
    [DataRow("http://a/b/../c/d", "e", "http://a/c/e")]
    [DataRow("http://a", "?y", "http://a?y")]
    [DataRow("http://a", "../../x", "http://a/x")]
    [DataRow("mailto:someone@example.org", "#x", "mailto:someone@example.org#x")]
    [DataRow("file:///C:/dir/file.ttl", "../other.ttl", "file:///C:/other.ttl")]
    public void ShouldResolveRelativeIriInHardCases(string baseIri, string iriReference, string expectedIri)
        => Assert.AreEqual(expectedIri, RDFModelUtilities.ResolveRelativeIri(baseIri, iriReference));

    [TestMethod]
    public void ShouldResolveRelativeIriClimbingOutOfDeepPath()
    {
        //Ten thousand segments climbed back one by one land on the directory of the base, in a single pass over the path
        string deepReference = string.Concat(string.Concat(Enumerable.Repeat("x/", 10000)), string.Concat(Enumerable.Repeat("../", 10000)), "y");

        Assert.AreEqual("http://a/b/c/y", RDFModelUtilities.ResolveRelativeIri("http://a/b/c/d;p?q", deepReference));
    }

    //PN_PREFIX of Turtle, TriG and SPARQL, plus the openings RDFSharp always admitted (ASCII digit, "_" and "-")
    [TestMethod]
    [DataRow("ex", true)]
    [DataRow("j.0", true)]
    [DataRow("e.g", true)]
    [DataRow("a·̀ͯ‿.⁀", true)]
    [DataRow("città", true)]
    [DataRow("a\U00010000", true)]
    [DataRow("\U00010000a", true)]
    [DataRow("1ex", true)]
    [DataRow("_ex", true)]
    [DataRow("-ex", true)]
    [DataRow("x-y_z9", true)]
    [DataRow("", false)]
    [DataRow(null, false)]
    [DataRow("ex.", false)]
    [DataRow(".ex", false)]
    [DataRow("·ex", false)]
    [DataRow("e x", false)]
    [DataRow("e:x", false)]
    [DataRow("e/x", false)]
    [DataRow("e#x", false)]
    [DataRow("a\U000F0041", false)]
    [DataRow("\U000F0041", false)]
    [DataRow("a\U000F0031", false)]
    public void ShouldCheckPrefixGrammar(string prefix, bool expectedResult)
        => Assert.AreEqual(expectedResult, RDFModelUtilities.FollowsPrefixGrammar(prefix));

    [TestMethod]
    public void ShouldNotFollowPrefixGrammarBecauseLoneSurrogate()
    {
        //Half of a character outside the Basic Multilingual Plane is no character: built here, since test data would turn it into U+FFFD
        string highSurrogate = ((char)0xD800).ToString();
        string lowSurrogate = ((char)0xDC00).ToString();

        Assert.IsFalse(RDFModelUtilities.FollowsPrefixGrammar($"a{highSurrogate}"));
        Assert.IsFalse(RDFModelUtilities.FollowsPrefixGrammar($"{lowSurrogate}a"));
        Assert.IsFalse(RDFModelUtilities.FollowsPrefixGrammar($"a{highSurrogate}b"));
    }

    [TestMethod]
    public void ShouldNotResolveRelativeIriBecauseNullBase()
        => Assert.ThrowsExactly<RDFModelException>(() => RDFModelUtilities.ResolveRelativeIri(null, "x"));

    [TestMethod]
    public void ShouldNotResolveRelativeIriBecauseNullReference()
        => Assert.ThrowsExactly<RDFModelException>(() => RDFModelUtilities.ResolveRelativeIri("http://example.org/", null));

    [TestMethod]
    [DataRow("http://example.org")]
    [DataRow("HTTP://Example.ORG/a")]
    [DataRow("http://example.org/a%20b")]
    public void ShouldGetUriFromStringKeepingTheIriAsWritten(string uriString)
        => Assert.AreEqual(uriString, RDFModelUtilities.GetUriFromString(uriString).OriginalString);

    [TestMethod]
    [DataRow("\\U09AFaf90")]
    public void ShouldMatchRegexU8(string input)
        => Assert.IsTrue(RDFShims.EightBytesUnicodeRegex.Value.IsMatch(input));

    [TestMethod]
    [DataRow("\\u09AFaf90")]
    [DataRow("\\U09AFaf9")]
    [DataRow("\\U09AFaf9P")]
    public void ShouldNotMatchRegexU8(string input)
        => Assert.IsFalse(RDFShims.EightBytesUnicodeRegex.Value.IsMatch(input));

    [TestMethod]
    [DataRow("\\u09Af")]
    public void ShouldMatchRegexU4(string input)
        => Assert.IsTrue(RDFShims.FourBytesUnicodeRegex.Value.IsMatch(input));

    [TestMethod]
    [DataRow("Expected an RDF value here [LINE:1,COL:25]", "Expected an RDF value here")]
    [DataRow("Unexpected character found[LINE:1,COL:6]: expected '<', found 'f'", "Unexpected character found: expected '<', found 'f'")]
    public void ShouldRemoveTurtleCoordinatesByRegex(string input, string expected)
        => Assert.AreEqual(expected, RDFShims.TurtleCoordinatesRegex.Value.Replace(input, string.Empty));

    [TestMethod]
    [DataRow("Expected an RDF value here [LINE:x,COL:25]")]
    [DataRow("Expected an RDF value here")]
    public void ShouldNotRemoveAnythingWithoutTurtleCoordinatesByRegex(string input)
        => Assert.AreEqual(input, RDFShims.TurtleCoordinatesRegex.Value.Replace(input, string.Empty));

    [TestMethod]
    [DataRow("\\U09Af")]
    [DataRow("\\u09A")]
    [DataRow("\\u09AP")]
    public void ShouldNotMatchRegexU4(string input)
        => Assert.IsFalse(RDFShims.FourBytesUnicodeRegex.Value.IsMatch(input));

    [TestMethod]
    [DataRow("09AFaf09")]
    public void ShouldMatchHexBinary(string input)
        => Assert.IsTrue(RDFShims.HexBinaryRegex.Value.IsMatch(input));

    [TestMethod]
    [DataRow("0")]
    [DataRow("09A")]
    [DataRow("000P")]
    public void ShouldNotMatchHexBinary(string input)
        => Assert.IsFalse(RDFShims.HexBinaryRegex.Value.IsMatch(input));

    [TestMethod]
    [DataRow("http://xmlns.com/foaf/0.1/")]
    public void ShouldRemapSameUriForDereference(string uriString)
    {
        Uri result = RDFModelUtilities.RemapUriForDereference(new Uri(uriString));
        Assert.IsNotNull(result);
        Assert.IsTrue(result.Equals(new Uri(RDFVocabulary.FOAF.BASE_URI)));
    }

    [TestMethod]
    [DataRow("http://purl.org/dc/elements/1.1/")]
    public void ShouldRemapDifferentUriForDereference(string uriString)
    {
        Uri result = RDFModelUtilities.RemapUriForDereference(new Uri(uriString));
        Assert.IsNotNull(result);
        Assert.IsFalse(result.Equals(new Uri(RDFVocabulary.DC.BASE_URI)));
    }

    [TestMethod]
    public void ShouldNotRemapNullUriForDereference()
    {
        Uri result = RDFModelUtilities.RemapUriForDereference(null);
        Assert.IsNull(result);
    }

    [TestMethod]
    [DataRow("http://example.org/test#")]
    public void ShouldNotRemapUnknownUriForDereference(string uriString)
    {
        Uri result = RDFModelUtilities.RemapUriForDereference(new Uri(uriString));
        Assert.IsNotNull(result);
        Assert.IsTrue(result.Equals(new Uri("http://example.org/test#")));
    }

    [TestMethod]
    [DataRow(@"This is smiling face: \U0001F603\U0001F603; This is tilde: \U0000007E\U0001F603")]
    [DataRow(@"This is smiling face: \U0001F603; This is tilde: \U0000007E")]
    [DataRow(@"This is smiling face: \U0001F603; This is tilde: \u007E")]
    [DataRow(@"This is smiling face: \U0001F603; This is tilde: \u007E\U0001F603")]
    [DataRow(@"This is smiling face: \U0001F603\u007E; This is tilde: \u007E\u007E")]
    public void ShouldTransformASCII_To_UnicodeWithSurrogatesAndUnicode(string input)
    {
        string output = RDFModelUtilities.ASCII_To_Unicode(input);

        Assert.IsNotNull(output);
        Assert.AreEqual(-1, output.IndexOf("\\U", StringComparison.Ordinal));
        Assert.AreEqual(-1, output.IndexOf("\\u", StringComparison.Ordinal));
        Assert.IsGreaterThan(-1, output.IndexOf("😃", StringComparison.Ordinal));
        Assert.IsGreaterThan(-1, output.IndexOf('~', StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow(@"This is delta: \U00000394; This is tilde: \U0000007E")]
    [DataRow(@"This is delta: \U00000394; This is tilde: \u007E")]
    [DataRow(@"This is delta: \u0394; This is tilde: \u007E")]
    [DataRow(@"This is delta: \u0394\u0394; This is tilde: \u007E\u007E\u007E")]
    [DataRow(@"This is delta: \u0394; This is tilde: \U0000007E")]
    public void ShouldTransformASCII_To_UnicodeWithUnicode(string input)
    {
        string output = RDFModelUtilities.ASCII_To_Unicode(input);

        Assert.IsNotNull(output);
        Assert.AreEqual(-1, output.IndexOf("\\U", StringComparison.Ordinal));
        Assert.AreEqual(-1, output.IndexOf("\\u", StringComparison.Ordinal));
        Assert.IsGreaterThan(-1, output.IndexOf('~', StringComparison.Ordinal));
        Assert.IsGreaterThan(-1, output.IndexOf('Δ', StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow(@"This is smiling face: \U0001F603; These are smiling faces: \U0001F603\U0001F603")]
    public void ShouldTransformASCII_To_UnicodeWithSurrogates(string input)
    {
        string output = RDFModelUtilities.ASCII_To_Unicode(input);

        Assert.IsNotNull(output);
        Assert.AreEqual(-1, output.IndexOf("\\U", StringComparison.Ordinal));
        Assert.AreEqual(-1, output.IndexOf("\\u", StringComparison.Ordinal));
        Assert.IsGreaterThan(-1, output.IndexOf("😃", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("This is nothing!")]
    public void ShouldTransformASCII_To_UnicodeWithNoSurrogatesAndNoUnicode(string input)
    {
        string output = RDFModelUtilities.ASCII_To_Unicode(input);

        Assert.IsNotNull(output);
        Assert.AreEqual(-1, output.IndexOf("\\U", StringComparison.Ordinal));
        Assert.AreEqual(-1, output.IndexOf("\\u", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow(null)]
    public void ShouldNotTransformASCII_To_Unicode(string input)
    {
        string output = RDFModelUtilities.ASCII_To_Unicode(input);

        Assert.IsNull(output);
    }

    [TestMethod]
    [DataRow("http://example.org/subject#fragment")]   //no backslash: fast-path returns input as-is
    [DataRow("This is nothing!")]
    [DataRow(@"C:\temp\not-an-escape")]                //backslash but not a "\u"/"\U" escape: regex path no-ops
    public void ShouldReturnInputUntouchedASCII_To_UnicodeWhenNoEscape(string input)
    {
        string output = RDFModelUtilities.ASCII_To_Unicode(input);

        Assert.IsTrue(output.Equals(input, StringComparison.Ordinal));
        //A pure no-backslash term must hit the fast-path and yield the very same instance
        //(no regex pass, no allocation); a non-escape backslash term may go through the regex
        if (input.IndexOf('\\') == -1)
            Assert.AreSame(input, output);
    }

    [TestMethod]
    [DataRow(@"\U9\u8")]
    public void ShouldNotTransformBadFormedASCII_To_Unicode(string input)
    {
        string output = RDFModelUtilities.ASCII_To_Unicode(input);

        Assert.IsNotNull(output);
        Assert.IsTrue(output.Equals(input, StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("This is a smiling face: 😃; This is Euro: €")]
    [DataRow("This is a smiling face: 😃😃; This is Euro: €😃")]
    [DataRow("This is a smiling face: 😃€; This is Euro: €😃€")]
    public void ShouldTransformUnicode_To_ASCIIWithSurrogatesAndUnicode(string input)
    {
        string output = RDFModelUtilities.Unicode_To_ASCII(input);

        Assert.IsNotNull(output);
        Assert.IsGreaterThan(-1, output.IndexOf("\\U0001F603", StringComparison.Ordinal));
        Assert.IsGreaterThan(-1, output.IndexOf("\\u20AC", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("This is a smiling face: 😃;")]
    public void ShouldTransformUnicode_To_ASCIIWithSurrogates(string input)
    {
        string output = RDFModelUtilities.Unicode_To_ASCII(input);

        Assert.IsNotNull(output);
        Assert.IsGreaterThan(-1, output.IndexOf("\\U0001F603", StringComparison.Ordinal));
        Assert.AreEqual(-1, output.IndexOf("\\u", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("This is Euro: €;")]
    [DataRow("This is Euro: €€€;")]
    public void ShouldTransformUnicode_To_ASCIIWithUnicode(string input)
    {
        string output = RDFModelUtilities.Unicode_To_ASCII(input);

        Assert.IsNotNull(output);
        Assert.AreEqual(-1, output.IndexOf("\\U", StringComparison.Ordinal));
        Assert.IsGreaterThan(-1, output.IndexOf("\\u20AC", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("This is nothing!")]
    public void ShouldTransformUnicode_To_ASCIIWithNoSurrogatesAndNoUnicode(string input)
    {
        string output = RDFModelUtilities.Unicode_To_ASCII(input);

        Assert.IsNotNull(output);
        Assert.AreEqual(-1, output.IndexOf("\\U", StringComparison.Ordinal));
        Assert.AreEqual(-1, output.IndexOf("\\u", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow(null)]
    public void ShouldNotTransformUnicode_To_ASCII(string input)
    {
        string output = RDFModelUtilities.Unicode_To_ASCII(input);

        Assert.IsNull(output);
    }

    [TestMethod]
    [DataRow("http://example.org/subject#fragment")]
    [DataRow("This is nothing!")]
    [DataRow("~!@#$%^&*()_+-=[]{}|;':,./<>?")]   //all-ASCII punctuation: fast-path returns input as-is
    public void ShouldReturnInputUntouchedUnicode_To_ASCIIWhenPureAscii(string input)
    {
        string output = RDFModelUtilities.Unicode_To_ASCII(input);

        //A pure-ASCII term must hit the fast-path and yield the very same instance
        //(no StringBuilder, no allocation), proving no per-char rebuild took place
        Assert.AreSame(input, output);
    }

    [TestMethod]
    [DataRow("This string contains XML-escapable control chars: \0")]
    public void ShouldEscapeControlCharsForXML(string input)
    {
        string result = RDFModelUtilities.EscapeControlCharsForXML(input);

        Assert.IsNotNull(result);
        Assert.IsFalse(result.Any(char.IsControl));
    }

    [TestMethod]
    [DataRow("This string contains XML-allowed control chars: \n")]
    public void ShouldNotEscapeAllowedControlCharsForXML(string input)
    {
        string result = RDFModelUtilities.EscapeControlCharsForXML(input);

        Assert.IsNotNull(result);
        Assert.IsTrue(result.Any(char.IsControl));
    }

    [TestMethod]
    [DataRow("This string does not contain XML-escapeable control chars")]
    public void ShouldNotEscapeZeroControlCharsForXML(string input)
    {
        string result = RDFModelUtilities.EscapeControlCharsForXML(input);

        Assert.IsNotNull(result);
        Assert.IsFalse(result.Any(char.IsControl));
        Assert.IsTrue(result.Equals(input, StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow(null)]
    public void ShouldNotEscapeNullControlCharsForXML(string input)
    {
        string result = RDFModelUtilities.EscapeControlCharsForXML(input);

        Assert.IsNull(result);
    }

    [TestMethod]
    [DataRow("This is a string containing hello")]
    public void ShouldTrimEndString(string input)
    {
        string result = input.TrimEnd("hello");

        Assert.IsNotNull(result);
        Assert.AreEqual(-1, result.IndexOf("hello", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("This is a string containing hellooo")]
    public void ShouldTrimEndStringFromTwiceOccurrences(string input)
    {
        string result = input.TrimEnd("o");

        Assert.IsNotNull(result);
        Assert.AreEqual(-1, result.IndexOf("hellooo", StringComparison.Ordinal));
        Assert.IsGreaterThan(-1, result.IndexOf("helloo", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("This is a string hello containing hello")]
    public void ShouldTrimEndStringFromIntermediateOccurrences(string input)
    {
        string result = input.TrimEnd("hello");

        Assert.IsNotNull(result);
        Assert.IsGreaterThan(-1, result.IndexOf("hello", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("This is a string containing hello")]
    public void ShouldTrimEndStringFromEmptyValue(string input)
    {
        string result = input.TrimEnd(string.Empty);

        Assert.IsNotNull(result);
        Assert.IsGreaterThan(-1, result.IndexOf("hello", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("This is a string containing hello")]
    public void ShouldTrimEndStringFromNullValue(string input)
    {
        string result = input.TrimEnd(null);

        Assert.IsNotNull(result);
        Assert.IsGreaterThan(-1, result.IndexOf("hello", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("")]
    public void ShouldTrimEndEmptyStringFromValue(string input)
    {
        string result = input.TrimEnd("hello");

        Assert.IsNotNull(result);
        Assert.AreEqual(-1, result.IndexOf("hello", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow(null)]
    public void ShouldTrimEndNullStringFromValue(string input)
    {
        string result = input.TrimEnd("hello");

        Assert.IsNull(result);
    }

    [TestMethod]
    [DataRow("http://example.org/test#test1")]
    public void ShouldGetShortUriAsFragment(string input)
    {
        string shortUri = new Uri(input).GetShortUri();

        Assert.IsNotNull(shortUri);
        Assert.IsTrue(shortUri.Equals("test1", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("http://example.org/test#test1/test2#test3")]
    public void ShouldGetShortUriAsEffectiveFragment(string input)
    {
        string shortUri = new Uri(input).GetShortUri();

        Assert.IsNotNull(shortUri);
        Assert.IsTrue(shortUri.Equals("test1/test2#test3", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("http://example.org/test")]
    public void ShouldGetShortUriAsLastSegment(string input)
    {
        string shortUri = new Uri(input).GetShortUri();

        Assert.IsNotNull(shortUri);
        Assert.IsTrue(shortUri.Equals("test", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("http://example.org")]
    public void ShouldGetShortUriAsUniqueSegment(string input)
    {
        string shortUri = new Uri(input).GetShortUri();

        Assert.IsNotNull(shortUri);
        Assert.IsTrue(shortUri.Equals("http://example.org", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ShouldNotGetShortUriFromNullInput()
    {
        string shortUri = RDFModelUtilities.GetShortUri(null);

        Assert.IsNull(shortUri);
    }

    [TestMethod]
    public void ShouldDeserializeSPOCollectionFromGraph()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item1/")),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll3/")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item3/")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.REST,RDFVocabulary.RDF.NIL)
        ]);
        RDFCollection coll1 = RDFModelUtilities.DeserializeCollectionFromGraph(graph, new RDFResource("bnode://coll1/"), RDFModelEnums.RDFTripleFlavors.SPO);

        Assert.IsNotNull(coll1);
        Assert.AreEqual(3, coll1.ItemsCount);
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFResource("http://item1/"))));
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFResource("http://item2/"))));
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFResource("http://item3/"))));
    }

    [TestMethod]
    public void ShouldDeserializeSPOCollectionFromGraphWithMultipleLists()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item1/")),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.REST,RDFVocabulary.RDF.NIL),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item3/")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.REST,RDFVocabulary.RDF.NIL)
        ]);
        RDFCollection coll1 = RDFModelUtilities.DeserializeCollectionFromGraph(graph, new RDFResource("bnode://coll1/"), RDFModelEnums.RDFTripleFlavors.SPO);

        Assert.IsNotNull(coll1);
        Assert.AreEqual(2, coll1.ItemsCount);
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFResource("http://item1/"))));
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFResource("http://item2/"))));
    }

    [TestMethod]
    public void ShouldDeserializeSPOCollectionFromGraphWithoutHangingOnCycles()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item1/")),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll3/")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item3/")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll1/"))
        ]);
        RDFCollection coll1 = RDFModelUtilities.DeserializeCollectionFromGraph(graph, new RDFResource("bnode://coll1/"), RDFModelEnums.RDFTripleFlavors.SPO);

        Assert.IsNotNull(coll1);
        Assert.AreEqual(3, coll1.ItemsCount);
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFResource("http://item1/"))));
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFResource("http://item2/"))));
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFResource("http://item3/"))));
    }

    [TestMethod]
    public void ShouldDeserializeSPOCollectionFromGraphWithoutHangingOnMissingRest()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item1/")),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll3/")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item3/"))
        ]);
        RDFCollection coll1 = RDFModelUtilities.DeserializeCollectionFromGraph(graph, new RDFResource("bnode://coll1/"), RDFModelEnums.RDFTripleFlavors.SPO);

        Assert.IsNotNull(coll1);
        Assert.AreEqual(3, coll1.ItemsCount);
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFResource("http://item1/"))));
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFResource("http://item2/"))));
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFResource("http://item3/"))));
    }

    [TestMethod]
    public void ShouldDeserializeSPOCollectionFromGraphExitingOnMissingFirst()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item1/")),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll3/")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.REST,RDFVocabulary.RDF.NIL)
        ]);
        RDFCollection coll1 = RDFModelUtilities.DeserializeCollectionFromGraph(graph, new RDFResource("bnode://coll1/"), RDFModelEnums.RDFTripleFlavors.SPO);

        Assert.IsNotNull(coll1);
        Assert.AreEqual(2, coll1.ItemsCount);
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFResource("http://item1/"))));
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFResource("http://item2/"))));
    }

    [TestMethod]
    public void ShouldDeserializeEmptySPOCollectionFromGraph()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.FIRST,RDFVocabulary.RDF.NIL),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.REST,RDFVocabulary.RDF.NIL)
        ]);
        RDFCollection coll1 = RDFModelUtilities.DeserializeCollectionFromGraph(graph, new RDFResource("bnode://coll1/"), RDFModelEnums.RDFTripleFlavors.SPO);

        Assert.IsNotNull(coll1);
        Assert.AreEqual(0, coll1.ItemsCount);
    }

    [TestMethod]
    public void ShouldDeserializeSPLCollectionFromGraph()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.FIRST,new RDFPlainLiteral("item1")),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.FIRST,new RDFPlainLiteral("item2")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll3/")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.FIRST,new RDFPlainLiteral("item3")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.REST,RDFVocabulary.RDF.NIL)
        ]);
        RDFCollection coll1 = RDFModelUtilities.DeserializeCollectionFromGraph(graph, new RDFResource("bnode://coll1/"), RDFModelEnums.RDFTripleFlavors.SPL);

        Assert.IsNotNull(coll1);
        Assert.AreEqual(3, coll1.ItemsCount);
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFPlainLiteral("item1"))));
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFPlainLiteral("item2"))));
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFPlainLiteral("item3"))));
    }

    [TestMethod]
    public void ShouldDeserializeSPLCollectionFromGraphWithMultipleLists()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.FIRST,new RDFPlainLiteral("item1")),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.FIRST,new RDFPlainLiteral("item2")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.REST,RDFVocabulary.RDF.NIL),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.FIRST,new RDFPlainLiteral("item3")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.REST,RDFVocabulary.RDF.NIL)
        ]);
        RDFCollection coll1 = RDFModelUtilities.DeserializeCollectionFromGraph(graph, new RDFResource("bnode://coll1/"), RDFModelEnums.RDFTripleFlavors.SPL);

        Assert.IsNotNull(coll1);
        Assert.AreEqual(2, coll1.ItemsCount);
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFPlainLiteral("item1"))));
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFPlainLiteral("item2"))));
    }

    [TestMethod]
    public void ShouldDeserializeSPLCollectionFromGraphWithoutHangingOnCycles()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.FIRST,new RDFPlainLiteral("item1")),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.FIRST,new RDFPlainLiteral("item2")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll3/")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.FIRST,new RDFPlainLiteral("item3")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll1/"))
        ]);
        RDFCollection coll1 = RDFModelUtilities.DeserializeCollectionFromGraph(graph, new RDFResource("bnode://coll1/"), RDFModelEnums.RDFTripleFlavors.SPL);

        Assert.IsNotNull(coll1);
        Assert.AreEqual(3, coll1.ItemsCount);
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFPlainLiteral("item1"))));
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFPlainLiteral("item2"))));
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFPlainLiteral("item3"))));
    }

    [TestMethod]
    public void ShouldDeserializeSPLCollectionFromGraphWithoutHangingOnMissingRest()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.FIRST,new RDFPlainLiteral("item1")),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.FIRST,new RDFPlainLiteral("item2")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll3/")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.FIRST,new RDFPlainLiteral("item3"))
        ]);
        RDFCollection coll1 = RDFModelUtilities.DeserializeCollectionFromGraph(graph, new RDFResource("bnode://coll1/"), RDFModelEnums.RDFTripleFlavors.SPL);

        Assert.IsNotNull(coll1);
        Assert.AreEqual(3, coll1.ItemsCount);
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFPlainLiteral("item1"))));
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFPlainLiteral("item2"))));
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFPlainLiteral("item3"))));
    }

    [TestMethod]
    public void ShouldDeserializeSPLCollectionFromGraphExitingOnMissingFirst()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.FIRST,new RDFPlainLiteral("item1")),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.FIRST,new RDFPlainLiteral("item2")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll3/")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.REST,RDFVocabulary.RDF.NIL)
        ]);
        RDFCollection coll1 = RDFModelUtilities.DeserializeCollectionFromGraph(graph, new RDFResource("bnode://coll1/"), RDFModelEnums.RDFTripleFlavors.SPL);

        Assert.IsNotNull(coll1);
        Assert.AreEqual(2, coll1.ItemsCount);
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFPlainLiteral("item1"))));
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFPlainLiteral("item2"))));
    }

    [TestMethod]
    public void ShouldDeserializeEmptySPLCollectionFromGraph()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.FIRST,RDFVocabulary.RDF.NIL),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.REST,RDFVocabulary.RDF.NIL)
        ]);
        RDFCollection coll1 = RDFModelUtilities.DeserializeCollectionFromGraph(graph, new RDFResource("bnode://coll1/"), RDFModelEnums.RDFTripleFlavors.SPL);

        Assert.IsNotNull(coll1);
        Assert.AreEqual(0, coll1.ItemsCount);
    }

    [TestMethod]
    public void ShouldDeserializeSPOMixedCollectionFromGraph()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item1/")),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll3/")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.FIRST,new RDFPlainLiteral("item3")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.REST,RDFVocabulary.RDF.NIL)
        ]);
        RDFCollection coll1 = RDFModelUtilities.DeserializeCollectionFromGraph(graph, new RDFResource("bnode://coll1/"), RDFModelEnums.RDFTripleFlavors.SPO);

        Assert.IsNotNull(coll1);
        Assert.AreEqual(3, coll1.ItemsCount);
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFResource("http://item1/"))));
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFResource("http://item2/"))));
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFPlainLiteral("item3"))));
    }

    [TestMethod]
    public void ShouldDeserializeSPLMixedCollectionFromGraph()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.FIRST,new RDFPlainLiteral("item1")),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.FIRST,new RDFPlainLiteral("item2")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll3/")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item3/")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.REST,RDFVocabulary.RDF.NIL)
        ]);
        RDFCollection coll1 = RDFModelUtilities.DeserializeCollectionFromGraph(graph, new RDFResource("bnode://coll1/"), RDFModelEnums.RDFTripleFlavors.SPL);

        Assert.IsNotNull(coll1);
        Assert.AreEqual(3, coll1.ItemsCount);
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFPlainLiteral("item1"))));
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFPlainLiteral("item2"))));
        Assert.IsTrue(coll1.Items.Any(x => x.Equals(new RDFResource("http://item3/"))));
    }

    [TestMethod]
    public void ShouldDetectSPOCollectionFlavorFromGraph()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item1/")),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll3/")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item3/")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.REST,RDFVocabulary.RDF.NIL)
        ]);
        RDFModelEnums.RDFTripleFlavors tripleFlavor = RDFModelUtilities.DetectCollectionFlavorFromGraph(graph, new RDFResource("bnode://coll1/"));

        Assert.IsTrue(tripleFlavor.Equals(RDFModelEnums.RDFTripleFlavors.SPO));
    }

    [TestMethod]
    public void ShouldDetectSPLCollectionFlavorFromGraph()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.FIRST,new RDFPlainLiteral("item1")),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.FIRST,new RDFPlainLiteral("item2")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll3/")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.FIRST,new RDFPlainLiteral("item3")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.REST,RDFVocabulary.RDF.NIL)
        ]);
        RDFModelEnums.RDFTripleFlavors tripleFlavor = RDFModelUtilities.DetectCollectionFlavorFromGraph(graph, new RDFResource("bnode://coll1/"));

        Assert.IsTrue(tripleFlavor.Equals(RDFModelEnums.RDFTripleFlavors.SPL));
    }

    [TestMethod]
    public void ShouldNotDetectCollectionFlavorFromGraphAndDefaultToSPO()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item1/")),
            new RDFTriple(new RDFResource("bnode://coll1/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item2/")),
            new RDFTriple(new RDFResource("bnode://coll2/"),RDFVocabulary.RDF.REST,new RDFResource("bnode://coll3/")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.TYPE,RDFVocabulary.RDF.LIST),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.FIRST,new RDFResource("http://item3/")),
            new RDFTriple(new RDFResource("bnode://coll3/"),RDFVocabulary.RDF.REST,RDFVocabulary.RDF.NIL)
        ]);
        RDFModelEnums.RDFTripleFlavors tripleFlavor = RDFModelUtilities.DetectCollectionFlavorFromGraph(graph, new RDFResource("bnode://coll6/"));

        Assert.IsTrue(tripleFlavor.Equals(RDFModelEnums.RDFTripleFlavors.SPO));
    }

    [TestMethod]
    public void ShouldGetGraphNamespaces()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("http://subj1/"),new RDFResource("http://pred1/"),new RDFResource("http://obj1/")),
            new RDFTriple(RDFVocabulary.RDF.BAG,new RDFResource("http://pred1/"),new RDFResource("http://obj1/")),
            new RDFTriple(new RDFResource("http://subj1/"),RDFVocabulary.GEO.LAT,new RDFResource("http://obj1/")),
            new RDFTriple(new RDFResource("http://subj1/"),new RDFResource("http://pred1/"),new RDFTypedLiteral("5", RDFModelEnums.RDFDatatypes.XSD_INTEGER)),
            new RDFTriple(RDFVocabulary.RDF.BAG,RDFVocabulary.GEO.LAT,RDFVocabulary.XSD.INT)
        ]);
        List<RDFNamespace> graphNS = RDFModelUtilities.GetGraphNamespaces(graph);

        Assert.IsNotNull(graphNS);
        Assert.HasCount(3, graphNS);
        Assert.IsTrue(graphNS.Any(ns => ns.Equals(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.RDF.PREFIX))));
        Assert.IsTrue(graphNS.Any(ns => ns.Equals(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.GEO.PREFIX))));
        Assert.IsTrue(graphNS.Any(ns => ns.Equals(RDFNamespaceRegister.GetByPrefix(RDFVocabulary.XSD.PREFIX))));
    }

    [TestMethod]
    public void ShouldNotGetGraphNamespaces()
    {
        RDFGraph graph = new RDFGraph(
        [
            new RDFTriple(new RDFResource("http://subj1/"),new RDFResource("http://pred1/"),new RDFResource("http://obj1/"))
        ]);
        List<RDFNamespace> graphNS = RDFModelUtilities.GetGraphNamespaces(graph);

        Assert.IsNotNull(graphNS);
        Assert.IsEmpty(graphNS);
    }

    [TestMethod]
    [DataRow("http://www.w3.org/2000/01/rdf-schema#Literal", RDFModelEnums.RDFDatatypes.RDFS_LITERAL)]
    [DataRow("http://www.w3.org/1999/02/22-rdf-syntax-ns#XMLLiteral", RDFModelEnums.RDFDatatypes.RDF_XMLLITERAL)]
    [DataRow("http://www.w3.org/1999/02/22-rdf-syntax-ns#HTML", RDFModelEnums.RDFDatatypes.RDF_HTML)]
    [DataRow("http://www.w3.org/1999/02/22-rdf-syntax-ns#JSON", RDFModelEnums.RDFDatatypes.RDF_JSON)]
    [DataRow("http://www.w3.org/2001/XMLSchema#string", RDFModelEnums.RDFDatatypes.XSD_STRING)]
    [DataRow("http://www.w3.org/2001/XMLSchema#boolean", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN)]
    [DataRow("http://www.w3.org/2001/XMLSchema#decimal", RDFModelEnums.RDFDatatypes.XSD_DECIMAL)]
    [DataRow("http://www.w3.org/2001/XMLSchema#float", RDFModelEnums.RDFDatatypes.XSD_FLOAT)]
    [DataRow("http://www.w3.org/2001/XMLSchema#double", RDFModelEnums.RDFDatatypes.XSD_DOUBLE)]
    [DataRow("http://www.w3.org/2001/XMLSchema#positiveInteger", RDFModelEnums.RDFDatatypes.XSD_POSITIVEINTEGER)]
    [DataRow("http://www.w3.org/2001/XMLSchema#negativeInteger", RDFModelEnums.RDFDatatypes.XSD_NEGATIVEINTEGER)]
    [DataRow("http://www.w3.org/2001/XMLSchema#nonPositiveInteger", RDFModelEnums.RDFDatatypes.XSD_NONPOSITIVEINTEGER)]
    [DataRow("http://www.w3.org/2001/XMLSchema#nonNegativeInteger", RDFModelEnums.RDFDatatypes.XSD_NONNEGATIVEINTEGER)]
    [DataRow("http://www.w3.org/2001/XMLSchema#integer", RDFModelEnums.RDFDatatypes.XSD_INTEGER)]
    [DataRow("http://www.w3.org/2001/XMLSchema#long", RDFModelEnums.RDFDatatypes.XSD_LONG)]
    [DataRow("http://www.w3.org/2001/XMLSchema#int", RDFModelEnums.RDFDatatypes.XSD_INT)]
    [DataRow("http://www.w3.org/2001/XMLSchema#short", RDFModelEnums.RDFDatatypes.XSD_SHORT)]
    [DataRow("http://www.w3.org/2001/XMLSchema#byte", RDFModelEnums.RDFDatatypes.XSD_BYTE)]
    [DataRow("http://www.w3.org/2001/XMLSchema#unsignedLong", RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDLONG)]
    [DataRow("http://www.w3.org/2001/XMLSchema#unsignedInt", RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDINT)]
    [DataRow("http://www.w3.org/2001/XMLSchema#unsignedShort", RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDSHORT)]
    [DataRow("http://www.w3.org/2001/XMLSchema#unsignedByte", RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDBYTE)]
    [DataRow("http://www.w3.org/2001/XMLSchema#duration", RDFModelEnums.RDFDatatypes.XSD_DURATION)]
    [DataRow("http://www.w3.org/2001/XMLSchema#dateTime", RDFModelEnums.RDFDatatypes.XSD_DATETIME)]
    [DataRow("http://www.w3.org/2001/XMLSchema#dateTimeStamp", RDFModelEnums.RDFDatatypes.XSD_DATETIMESTAMP)]
    [DataRow("http://www.w3.org/2001/XMLSchema#date", RDFModelEnums.RDFDatatypes.XSD_DATE)]
    [DataRow("http://www.w3.org/2001/XMLSchema#time", RDFModelEnums.RDFDatatypes.XSD_TIME)]
    [DataRow("http://www.w3.org/2001/XMLSchema#gYear", RDFModelEnums.RDFDatatypes.XSD_GYEAR)]
    [DataRow("http://www.w3.org/2001/XMLSchema#gMonth", RDFModelEnums.RDFDatatypes.XSD_GMONTH)]
    [DataRow("http://www.w3.org/2001/XMLSchema#gDay", RDFModelEnums.RDFDatatypes.XSD_GDAY)]
    [DataRow("http://www.w3.org/2001/XMLSchema#gYearMonth", RDFModelEnums.RDFDatatypes.XSD_GYEARMONTH)]
    [DataRow("http://www.w3.org/2001/XMLSchema#gMonthDay", RDFModelEnums.RDFDatatypes.XSD_GMONTHDAY)]
    [DataRow("http://www.w3.org/2001/XMLSchema#hexBinary", RDFModelEnums.RDFDatatypes.XSD_HEXBINARY)]
    [DataRow("http://www.w3.org/2001/XMLSchema#base64Binary", RDFModelEnums.RDFDatatypes.XSD_BASE64BINARY)]
    [DataRow("http://www.w3.org/2001/XMLSchema#anyURI", RDFModelEnums.RDFDatatypes.XSD_ANYURI)]
    [DataRow("http://www.w3.org/2001/XMLSchema#QName", RDFModelEnums.RDFDatatypes.XSD_QNAME)]
    [DataRow("http://www.w3.org/2001/XMLSchema#NOTATION", RDFModelEnums.RDFDatatypes.XSD_NOTATION)]
    [DataRow("http://www.w3.org/2001/XMLSchema#language", RDFModelEnums.RDFDatatypes.XSD_LANGUAGE)]
    [DataRow("http://www.w3.org/2001/XMLSchema#normalizedString", RDFModelEnums.RDFDatatypes.XSD_NORMALIZEDSTRING)]
    [DataRow("http://www.w3.org/2001/XMLSchema#token", RDFModelEnums.RDFDatatypes.XSD_TOKEN)]
    [DataRow("http://www.w3.org/2001/XMLSchema#NMTOKEN", RDFModelEnums.RDFDatatypes.XSD_NMTOKEN)]
    [DataRow("http://www.w3.org/2001/XMLSchema#Name", RDFModelEnums.RDFDatatypes.XSD_NAME)]
    [DataRow("http://www.w3.org/2001/XMLSchema#NCName", RDFModelEnums.RDFDatatypes.XSD_NCNAME)]
    [DataRow("http://www.w3.org/2001/XMLSchema#ID", RDFModelEnums.RDFDatatypes.XSD_ID)]
    [DataRow("http://www.w3.org/2002/07/owl#real", RDFModelEnums.RDFDatatypes.OWL_REAL)]
    [DataRow("http://www.w3.org/2002/07/owl#rational", RDFModelEnums.RDFDatatypes.OWL_RATIONAL)]
    [DataRow("http://www.opengis.net/ont/geosparql#gmlLiteral", RDFModelEnums.RDFDatatypes.GEOSPARQL_GML)]
    [DataRow("http://www.opengis.net/ont/geosparql#wktLiteral", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT)]
    [DataRow("http://www.w3.org/2006/time#generalDay", RDFModelEnums.RDFDatatypes.TIME_GENERALDAY)]
    [DataRow("http://www.w3.org/2006/time#generalMonth", RDFModelEnums.RDFDatatypes.TIME_GENERALMONTH)]
    [DataRow("http://www.w3.org/2006/time#generalYear", RDFModelEnums.RDFDatatypes.TIME_GENERALYEAR)]
    public void ShouldGetDatatypeFromEnum(string expected, RDFModelEnums.RDFDatatypes input)
        => Assert.AreEqual(expected, input.GetDatatypeFromEnum());

    [TestMethod]
    [DataRow("http://www.w3.org/2000/01/rdf-schema#Literal", RDFModelEnums.RDFDatatypes.RDFS_LITERAL)]
    [DataRow("http://www.w3.org/1999/02/22-rdf-syntax-ns#XMLLiteral", RDFModelEnums.RDFDatatypes.RDF_XMLLITERAL)]
    [DataRow("http://www.w3.org/1999/02/22-rdf-syntax-ns#HTML", RDFModelEnums.RDFDatatypes.RDF_HTML)]
    [DataRow("http://www.w3.org/1999/02/22-rdf-syntax-ns#JSON", RDFModelEnums.RDFDatatypes.RDF_JSON)]
    [DataRow("http://www.w3.org/2001/XMLSchema#string", RDFModelEnums.RDFDatatypes.XSD_STRING)]
    [DataRow("http://www.w3.org/2001/XMLSchema#boolean", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN)]
    [DataRow("http://www.w3.org/2001/XMLSchema#decimal", RDFModelEnums.RDFDatatypes.XSD_DECIMAL)]
    [DataRow("http://www.w3.org/2001/XMLSchema#float", RDFModelEnums.RDFDatatypes.XSD_FLOAT)]
    [DataRow("http://www.w3.org/2001/XMLSchema#double", RDFModelEnums.RDFDatatypes.XSD_DOUBLE)]
    [DataRow("http://www.w3.org/2001/XMLSchema#positiveInteger", RDFModelEnums.RDFDatatypes.XSD_POSITIVEINTEGER)]
    [DataRow("http://www.w3.org/2001/XMLSchema#negativeInteger", RDFModelEnums.RDFDatatypes.XSD_NEGATIVEINTEGER)]
    [DataRow("http://www.w3.org/2001/XMLSchema#nonPositiveInteger", RDFModelEnums.RDFDatatypes.XSD_NONPOSITIVEINTEGER)]
    [DataRow("http://www.w3.org/2001/XMLSchema#nonNegativeInteger", RDFModelEnums.RDFDatatypes.XSD_NONNEGATIVEINTEGER)]
    [DataRow("http://www.w3.org/2001/XMLSchema#integer", RDFModelEnums.RDFDatatypes.XSD_INTEGER)]
    [DataRow("http://www.w3.org/2001/XMLSchema#long", RDFModelEnums.RDFDatatypes.XSD_LONG)]
    [DataRow("http://www.w3.org/2001/XMLSchema#int", RDFModelEnums.RDFDatatypes.XSD_INT)]
    [DataRow("http://www.w3.org/2001/XMLSchema#short", RDFModelEnums.RDFDatatypes.XSD_SHORT)]
    [DataRow("http://www.w3.org/2001/XMLSchema#byte", RDFModelEnums.RDFDatatypes.XSD_BYTE)]
    [DataRow("http://www.w3.org/2001/XMLSchema#unsignedLong", RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDLONG)]
    [DataRow("http://www.w3.org/2001/XMLSchema#unsignedInt", RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDINT)]
    [DataRow("http://www.w3.org/2001/XMLSchema#unsignedShort", RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDSHORT)]
    [DataRow("http://www.w3.org/2001/XMLSchema#unsignedByte", RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDBYTE)]
    [DataRow("http://www.w3.org/2001/XMLSchema#duration", RDFModelEnums.RDFDatatypes.XSD_DURATION)]
    [DataRow("http://www.w3.org/2001/XMLSchema#dateTime", RDFModelEnums.RDFDatatypes.XSD_DATETIME)]
    [DataRow("http://www.w3.org/2001/XMLSchema#dateTimeStamp", RDFModelEnums.RDFDatatypes.XSD_DATETIMESTAMP)]
    [DataRow("http://www.w3.org/2001/XMLSchema#date", RDFModelEnums.RDFDatatypes.XSD_DATE)]
    [DataRow("http://www.w3.org/2001/XMLSchema#time", RDFModelEnums.RDFDatatypes.XSD_TIME)]
    [DataRow("http://www.w3.org/2001/XMLSchema#gYear", RDFModelEnums.RDFDatatypes.XSD_GYEAR)]
    [DataRow("http://www.w3.org/2001/XMLSchema#gMonth", RDFModelEnums.RDFDatatypes.XSD_GMONTH)]
    [DataRow("http://www.w3.org/2001/XMLSchema#gDay", RDFModelEnums.RDFDatatypes.XSD_GDAY)]
    [DataRow("http://www.w3.org/2001/XMLSchema#gYearMonth", RDFModelEnums.RDFDatatypes.XSD_GYEARMONTH)]
    [DataRow("http://www.w3.org/2001/XMLSchema#gMonthDay", RDFModelEnums.RDFDatatypes.XSD_GMONTHDAY)]
    [DataRow("http://www.w3.org/2001/XMLSchema#hexBinary", RDFModelEnums.RDFDatatypes.XSD_HEXBINARY)]
    [DataRow("http://www.w3.org/2001/XMLSchema#base64Binary", RDFModelEnums.RDFDatatypes.XSD_BASE64BINARY)]
    [DataRow("http://www.w3.org/2001/XMLSchema#anyURI", RDFModelEnums.RDFDatatypes.XSD_ANYURI)]
    [DataRow("http://www.w3.org/2001/XMLSchema#QName", RDFModelEnums.RDFDatatypes.XSD_QNAME)]
    [DataRow("http://www.w3.org/2001/XMLSchema#NOTATION", RDFModelEnums.RDFDatatypes.XSD_NOTATION)]
    [DataRow("http://www.w3.org/2001/XMLSchema#language", RDFModelEnums.RDFDatatypes.XSD_LANGUAGE)]
    [DataRow("http://www.w3.org/2001/XMLSchema#normalizedString", RDFModelEnums.RDFDatatypes.XSD_NORMALIZEDSTRING)]
    [DataRow("http://www.w3.org/2001/XMLSchema#token", RDFModelEnums.RDFDatatypes.XSD_TOKEN)]
    [DataRow("http://www.w3.org/2001/XMLSchema#NMTOKEN", RDFModelEnums.RDFDatatypes.XSD_NMTOKEN)]
    [DataRow("http://www.w3.org/2001/XMLSchema#Name", RDFModelEnums.RDFDatatypes.XSD_NAME)]
    [DataRow("http://www.w3.org/2001/XMLSchema#NCName", RDFModelEnums.RDFDatatypes.XSD_NCNAME)]
    [DataRow("http://www.w3.org/2001/XMLSchema#ID", RDFModelEnums.RDFDatatypes.XSD_ID)]
    [DataRow("http://www.w3.org/2002/07/owl#real", RDFModelEnums.RDFDatatypes.OWL_REAL)]
    [DataRow("http://www.w3.org/2002/07/owl#rational", RDFModelEnums.RDFDatatypes.OWL_RATIONAL)]
    [DataRow("http://www.opengis.net/ont/geosparql#gmlLiteral", RDFModelEnums.RDFDatatypes.GEOSPARQL_GML)]
    [DataRow("http://www.opengis.net/ont/geosparql#wktLiteral", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT)]
    [DataRow("http://www.w3.org/2006/time#generalDay", RDFModelEnums.RDFDatatypes.TIME_GENERALDAY)]
    [DataRow("http://www.w3.org/2006/time#generalMonth", RDFModelEnums.RDFDatatypes.TIME_GENERALMONTH)]
    [DataRow("http://www.w3.org/2006/time#generalYear", RDFModelEnums.RDFDatatypes.TIME_GENERALYEAR)]
    [DataRow("http://example.org", RDFModelEnums.RDFDatatypes.RDFS_LITERAL)] //fallback to rdfs:Literal
    [DataRow(null, RDFModelEnums.RDFDatatypes.RDFS_LITERAL)] //fallback to rdfs:Literal
    public void ShouldGetEnumFromDatatype(string input, RDFModelEnums.RDFDatatypes expected)
        => Assert.AreEqual(expected, input.GetEnumFromDatatype());

    [TestMethod]
    [DataRow("2021-05-17T12:34:56Z", RDFModelEnums.RDFDatatypes.XSD_DATETIME, "yyyy-MM-ddTHH:mm:ss", "2021-05-17T12:34:56")]
    [DataRow("2021-05-17T12:34:56Z", RDFModelEnums.RDFDatatypes.XSD_DATETIMESTAMP, "yyyy-MM-ddTHH:mm:ss", "2021-05-17T12:34:56")]
    [DataRow("2021-05-17Z", RDFModelEnums.RDFDatatypes.XSD_DATE, "yyyy-MM-dd", "2021-05-17")]
    [DataRow("12:34:56Z", RDFModelEnums.RDFDatatypes.XSD_TIME, "HH:mm:ss", "12:34:56")]
    [DataRow("--05-17Z", RDFModelEnums.RDFDatatypes.XSD_GMONTHDAY, "MM-dd", "05-17")]
    [DataRow("2021-05Z", RDFModelEnums.RDFDatatypes.XSD_GYEARMONTH, "yyyy-MM", "2021-05")]
    [DataRow("2021Z", RDFModelEnums.RDFDatatypes.XSD_GYEAR, "yyyy", "2021")]
    [DataRow("--05Z", RDFModelEnums.RDFDatatypes.XSD_GMONTH, "MM", "05")]
    [DataRow("---17Z", RDFModelEnums.RDFDatatypes.XSD_GDAY, "dd", "17")]
    public void ShouldGetDateTimeValueOfEveryDatatypeWithFormatTable(string value, RDFModelEnums.RDFDatatypes datatype, string componentsFormat, string expectedComponents)
    {
        //The literal stores the normalized form of its value (for instance "2021Z" for the xsd:gYear 2021)
        RDFTypedLiteral typedLiteral = new RDFTypedLiteral(value, datatype);

        //The stored form must be read back, which a general-purpose date parser cannot do for the gregorian fragments
        Assert.IsTrue(RDFModelUtilities.TryGetDateTimeValue(typedLiteral, out DateTime dateTimeValue));
        //The lexical forms are explicitly UTC (Z), so the components they carry are read from the UTC instant and do not depend on the machine time zone
        Assert.AreEqual(expectedComponents, dateTimeValue.ToString(componentsFormat, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ShouldGetDateTimeValuesOfGregorianYearsInChronologicalOrder()
    {
        //Two xsd:gYear literals of different years, which must be told apart by instant
        RDFTypedLiteral earlierYear = new RDFTypedLiteral("2019", RDFModelEnums.RDFDatatypes.XSD_GYEAR);
        RDFTypedLiteral laterYear = new RDFTypedLiteral("2021", RDFModelEnums.RDFDatatypes.XSD_GYEAR);

        Assert.IsTrue(RDFModelUtilities.TryGetDateTimeValue(earlierYear, out DateTime earlierValue));
        Assert.IsTrue(RDFModelUtilities.TryGetDateTimeValue(laterYear, out DateTime laterValue));
        //The earlier year gives the earlier instant
        Assert.IsLessThan(0, earlierValue.CompareTo(laterValue));
    }

    [TestMethod]
    [DataRow("2021", RDFModelEnums.RDFDatatypes.TIME_GENERALYEAR)]
    [DataRow("--05", RDFModelEnums.RDFDatatypes.TIME_GENERALMONTH)]
    [DataRow("---17", RDFModelEnums.RDFDatatypes.TIME_GENERALDAY)]
    [DataRow("hello", RDFModelEnums.RDFDatatypes.XSD_STRING)]
    [DataRow("25", RDFModelEnums.RDFDatatypes.XSD_INTEGER)]
    public void ShouldNotGetDateTimeValueOfDatatypeWithoutFormatTable(string value, RDFModelEnums.RDFDatatypes datatype)
    {
        //time:general* literals are valid dates but have no format table, while the other datatypes are not dates at all
        RDFTypedLiteral typedLiteral = new RDFTypedLiteral(value, datatype);

        Assert.IsFalse(RDFModelUtilities.TryGetDateTimeValue(typedLiteral, out DateTime dateTimeValue));
        //The out value must not be used by callers when no value is given
        Assert.AreEqual(default, dateTimeValue);
    }

    [TestMethod]
    [DataRow("true", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN, true)]
    [DataRow("false", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN, false)]
    [DataRow("0", RDFModelEnums.RDFDatatypes.XSD_BOOLEAN, false)]
    [DataRow("hello", RDFModelEnums.RDFDatatypes.XSD_STRING, true)]
    [DataRow("", RDFModelEnums.RDFDatatypes.XSD_STRING, false)]
    [DataRow("2.5E3", RDFModelEnums.RDFDatatypes.XSD_DOUBLE, true)]
    [DataRow("-0", RDFModelEnums.RDFDatatypes.XSD_DOUBLE, false)]
    [DataRow("0.0E0", RDFModelEnums.RDFDatatypes.XSD_DOUBLE, false)]
    [DataRow("NaN", RDFModelEnums.RDFDatatypes.XSD_DOUBLE, false)]
    [DataRow("-INF", RDFModelEnums.RDFDatatypes.XSD_DOUBLE, true)]
    [DataRow("0", RDFModelEnums.RDFDatatypes.XSD_FLOAT, false)]
    [DataRow("INF", RDFModelEnums.RDFDatatypes.XSD_FLOAT, true)]
    [DataRow("0.000", RDFModelEnums.RDFDatatypes.XSD_DECIMAL, false)]
    [DataRow("-0.001", RDFModelEnums.RDFDatatypes.XSD_DECIMAL, true)]
    [DataRow("0", RDFModelEnums.RDFDatatypes.XSD_INTEGER, false)]
    [DataRow("100", RDFModelEnums.RDFDatatypes.XSD_INTEGER, true)]
    [DataRow("-7", RDFModelEnums.RDFDatatypes.XSD_NEGATIVEINTEGER, true)]
    [DataRow("0", RDFModelEnums.RDFDatatypes.XSD_UNSIGNEDBYTE, false)]
    [DataRow("0.0", RDFModelEnums.RDFDatatypes.OWL_REAL, false)]
    [DataRow("0", RDFModelEnums.RDFDatatypes.OWL_RATIONAL, false)]
    [DataRow("0/5", RDFModelEnums.RDFDatatypes.OWL_RATIONAL, false)]
    [DataRow("-0", RDFModelEnums.RDFDatatypes.OWL_RATIONAL, false)]
    [DataRow("+00/05", RDFModelEnums.RDFDatatypes.OWL_RATIONAL, false)]
    [DataRow("+5", RDFModelEnums.RDFDatatypes.OWL_RATIONAL, true)]
    [DataRow("-3/4", RDFModelEnums.RDFDatatypes.OWL_RATIONAL, true)]
    [DataRow("10/3", RDFModelEnums.RDFDatatypes.OWL_RATIONAL, true)]
    public void ShouldGetEffectiveBooleanValueOfTypedLiteral(string value, RDFModelEnums.RDFDatatypes datatype, bool expectedValue)
    {
        //SPARQL 17.2.2: booleans are their own value, strings are true unless empty, numbers are true unless zero or NaN
        RDFTypedLiteral typedLiteral = new RDFTypedLiteral(value, datatype);

        Assert.AreEqual(expectedValue, RDFModelUtilities.GetEffectiveBooleanValue(typedLiteral));
    }

    [TestMethod]
    [DataRow("hello", null, true)]
    [DataRow("", null, false)]
    [DataRow("hallo", "de", true)]
    [DataRow("", "de", false)]
    public void ShouldGetEffectiveBooleanValueOfPlainLiteral(string value, string language, bool expectedValue)
    {
        //SPARQL 17.2.2: plain literals, with or without language, are true unless empty
        RDFPlainLiteral plainLiteral = new RDFPlainLiteral(value, language);

        Assert.AreEqual(expectedValue, RDFModelUtilities.GetEffectiveBooleanValue(plainLiteral));
    }

    [TestMethod]
    public void ShouldNotGetEffectiveBooleanValueOfTermsOutsideStringsBooleansAndNumbers()
    {
        //SPARQL 17.2.2: every other term, unbound values included, is a type error
        Assert.IsNull(RDFModelUtilities.GetEffectiveBooleanValue(new RDFResource("http://example.org/test")));
        Assert.IsNull(RDFModelUtilities.GetEffectiveBooleanValue(new RDFResource()));
        Assert.IsNull(RDFModelUtilities.GetEffectiveBooleanValue(new RDFTypedLiteral("2021-05-06Z", RDFModelEnums.RDFDatatypes.XSD_DATE)));
        Assert.IsNull(RDFModelUtilities.GetEffectiveBooleanValue(new RDFTypedLiteral("http://example.org/test", RDFModelEnums.RDFDatatypes.XSD_ANYURI)));
        Assert.IsNull(RDFModelUtilities.GetEffectiveBooleanValue(null));
    }

    #endregion
}