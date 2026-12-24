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
using System.Collections.Generic;
using RDFSharp.Model;
using RDFSharp.Query;
using RDFSharp.Store;

namespace RDFSharp.Test.Query;

[TestClass]
public class RDFPatternMemberTest
{
    #region Tests
    [TestMethod]
    public void ShouldNotBeEqualToAnotherKindOfTermWithTheSameText()
    {
        //The 2 terms of each couple are written with the same text, so they also share their identifier
        (RDFPatternMember, RDFPatternMember)[] couples =
        [
            (new RDFResource("http://ex.org/"), new RDFPlainLiteral("http://ex.org/")),
            (new RDFPlainLiteral("info@ACME"), new RDFPlainLiteral("info", "acme")),
            (new RDFPlainLiteral($"5^^{RDFVocabulary.XSD.INTEGER}"), new RDFTypedLiteral("5", RDFModelEnums.RDFDatatypes.XSD_INTEGER)),
            (new RDFVariable("?X"), new RDFPlainLiteral("?X"))
        ];

        foreach ((RDFPatternMember left, RDFPatternMember right) in couples)
        {
            Assert.AreEqual(left.PatternMemberID, right.PatternMemberID);
            Assert.IsFalse(left.Equals(right));
            Assert.IsFalse(left.Equals((object)right));
            Assert.AreNotEqual(left.TermKey, right.TermKey);
            Assert.HasCount(2, new HashSet<RDFPatternMember> { left, right });
        }
    }

    [TestMethod]
    public void ShouldBeEqualToTheSameTerm()
    {
        (RDFPatternMember, RDFPatternMember)[] couples =
        [
            (new RDFResource("http://ex.org/"), new RDFResource("http://ex.org/")),
            (new RDFPlainLiteral("info", "acme"), new RDFPlainLiteral("info", "ACME")),
            (new RDFTypedLiteral("5", RDFModelEnums.RDFDatatypes.XSD_INTEGER), new RDFTypedLiteral("5", RDFModelEnums.RDFDatatypes.XSD_INTEGER)),
            //The name of a graph and a shape are the same term as the resource with their IRI
            (new RDFContext("http://ex.org/"), new RDFResource("http://ex.org/")),
            (new RDFNodeShape(new RDFResource("http://ex.org/")), new RDFResource("http://ex.org/"))
        ];

        foreach ((RDFPatternMember left, RDFPatternMember right) in couples)
        {
            Assert.IsTrue(left.Equals(right));
            Assert.IsTrue(left.Equals((object)right));
            Assert.AreEqual(left.GetHashCode(), right.GetHashCode());
            Assert.AreEqual(left.TermKey, right.TermKey);
        }
    }

    [TestMethod]
    public void ShouldNotBeEqualToNullOrToAnotherObject()
    {
        RDFPatternMember resource = new RDFResource("ex:a");

        Assert.IsFalse(resource.Equals(null));
        Assert.IsFalse(resource.Equals((object)null));
        Assert.IsFalse(resource.Equals((object)"ex:a"));
    }
    #endregion
}