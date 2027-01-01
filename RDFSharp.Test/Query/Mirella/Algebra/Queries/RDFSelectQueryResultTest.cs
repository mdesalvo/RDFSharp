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
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using RDFSharp.Model;
using RDFSharp.Query;

namespace RDFSharp.Test.Query;

[TestClass]
public class RDFSelectQueryResultTest
{
  #region Tests
  [TestMethod]
  public void ShouldCreateSelectQueryResult()
  {
    RDFSelectQueryResult result = new RDFSelectQueryResult();

    Assert.IsNotNull(result);
    Assert.IsNotNull(result.SelectResults);
    Assert.AreEqual(0, result.SelectResultsCount);
  }

  [TestMethod]
  [DataRow("", "<literal />")]
  [DataRow("@EN", "<literal xml:lang=\"EN\" />")]
  [DataRow("^^http://www.w3.org/2001/XMLSchema#string", "<literal datatype=\"http://www.w3.org/2001/XMLSchema#string\" />")]
  public void ShouldSerializeEmptyLiteralWithoutWhitespace(string emptyLiteral, string expectedElement)
  {
    RDFSelectQueryResult selectResult = new RDFSelectQueryResult();
    selectResult.ResultTable.AddColumn("?T");
    selectResult.ResultTable.AddRow([emptyLiteral]);

    MemoryStream stream = new MemoryStream();
    selectResult.ToSparqlXmlResult(stream);
    byte[] streamData = stream.ToArray();

    Assert.Contains(expectedElement, Encoding.UTF8.GetString(streamData));
    Assert.AreEqual(emptyLiteral, RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(streamData)).SelectResults.Rows[0]["?T"].ToString());
  }

  [TestMethod]
  public void ShouldSerializeSelectQueryResultToStream()
  {
    RDFSelectQueryResult selectResult = new RDFSelectQueryResult();
    selectResult.ResultTable.AddColumn("?S");
    selectResult.ResultTable.AddColumn("?T");
    Dictionary<string, string> row0 = new Dictionary<string, string>();
    row0["?S"] = "ex:org";
    row0["?T"] = "hello@EN-US";
    selectResult.ResultTable.AddRow(row0);
    Dictionary<string, string> row1 = new Dictionary<string, string>();
    row1["?S"] = "bnode:12345";
    row1["?T"] = $"hello^^{RDFVocabulary.XSD.STRING}";
    selectResult.ResultTable.AddRow(row1);
    Dictionary<string, string> row2 = new Dictionary<string, string>();
    row2["?S"] = "ex:org";
    row2["?T"] = "hello";
    selectResult.ResultTable.AddRow(row2);

    MemoryStream stream = new MemoryStream();
    selectResult.ToSparqlXmlResult(stream);
    byte[] streamData = stream.ToArray();

    Assert.IsGreaterThan(100, streamData.Length);
    //The SRX blank node carries the bare label, without RDFSharp's internal prefix
    string streamText = System.Text.Encoding.UTF8.GetString(streamData);
    Assert.Contains("<bnode>12345</bnode>", streamText);
    Assert.DoesNotContain("bnode:12345", streamText);

    RDFSelectQueryResult selectResult2 = RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(streamData));

    Assert.IsNotNull(selectResult2);
    Assert.IsNotNull(selectResult2.SelectResults);
    Assert.AreEqual(3, selectResult2.SelectResultsCount);
    Assert.AreEqual(2, selectResult2.SelectResults.Columns.Count);
    Assert.IsTrue(selectResult2.SelectResults.Columns.Contains("?S"));
    Assert.IsTrue(selectResult2.SelectResults.Columns.Contains("?T"));
    Assert.IsTrue(selectResult2.SelectResults.Rows[0]["?S"].ToString().Equals("ex:org"));
    Assert.IsTrue(selectResult2.SelectResults.Rows[0]["?T"].ToString().Equals("hello@EN-US"));
    Assert.IsTrue(selectResult2.SelectResults.Rows[1]["?S"].ToString().Equals("bnode:12345"));
    Assert.IsTrue(selectResult2.SelectResults.Rows[1]["?T"].ToString().Equals($"hello^^{RDFVocabulary.XSD.STRING}"));
    Assert.IsTrue(selectResult2.SelectResults.Rows[2]["?S"].ToString().Equals("ex:org"));
    Assert.IsTrue(selectResult2.SelectResults.Rows[2]["?T"].ToString().Equals("hello"));
  }

  [TestMethod]
  public async Task ShouldSerializeSelectQueryResultToStreamAsync()
  {
    RDFSelectQueryResult selectResult = new RDFSelectQueryResult();
    selectResult.ResultTable.AddColumn("?S");
    selectResult.ResultTable.AddColumn("?T");
    Dictionary<string, string> row = new Dictionary<string, string>();
    row["?S"] = "ex:org";
    row["?T"] = "hello@EN-US";
    selectResult.ResultTable.AddRow(row);

    MemoryStream stream = new MemoryStream();
    await selectResult.ToSparqlXmlResultAsync(stream);
    byte[] streamData = stream.ToArray();

    Assert.IsGreaterThan(100, streamData.Length);

    RDFSelectQueryResult selectResult2 = await RDFSelectQueryResult.FromSparqlXmlResultAsync(new MemoryStream(streamData));

    Assert.IsNotNull(selectResult2);
    Assert.IsNotNull(selectResult2.SelectResults);
    Assert.AreEqual(1, selectResult2.SelectResultsCount);
    Assert.AreEqual(2, selectResult2.SelectResults.Columns.Count);
    Assert.IsTrue(selectResult2.SelectResults.Columns.Contains("?S"));
    Assert.IsTrue(selectResult2.SelectResults.Columns.Contains("?T"));
    Assert.IsTrue(selectResult2.SelectResults.Rows[0]["?S"].ToString().Equals("ex:org"));
    Assert.IsTrue(selectResult2.SelectResults.Rows[0]["?T"].ToString().Equals("hello@EN-US"));
  }

  [TestMethod]
  public void ShouldSerializeSelectQueryResultToFile()
  {
    RDFSelectQueryResult selectResult = new RDFSelectQueryResult();
    selectResult.ResultTable.AddColumn("?S");
    selectResult.ResultTable.AddColumn("?T");
    Dictionary<string, string> row = new Dictionary<string, string>();
    row["?S"] = "ex:org";
    row["?T"] = "hello@EN-US";
    selectResult.ResultTable.AddRow(row);

    selectResult.ToSparqlXmlResult(Path.Combine(Environment.CurrentDirectory, "RDFSelectQueryResultTest_ShouldSerializeSelectQueryResultToFile.srx"));

    Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFSelectQueryResultTest_ShouldSerializeSelectQueryResultToFile.srx")));

    RDFSelectQueryResult selectResult2 = RDFSelectQueryResult.FromSparqlXmlResult(Path.Combine(Environment.CurrentDirectory, "RDFSelectQueryResultTest_ShouldSerializeSelectQueryResultToFile.srx"));

    Assert.IsNotNull(selectResult2);
    Assert.IsNotNull(selectResult2.SelectResults);
    Assert.AreEqual(1, selectResult2.SelectResultsCount);
    Assert.AreEqual(2, selectResult2.SelectResults.Columns.Count);
    Assert.IsTrue(selectResult2.SelectResults.Columns.Contains("?S"));
    Assert.IsTrue(selectResult2.SelectResults.Columns.Contains("?T"));
    Assert.IsTrue(selectResult2.SelectResults.Rows[0]["?S"].ToString().Equals("ex:org"));
    Assert.IsTrue(selectResult2.SelectResults.Rows[0]["?T"].ToString().Equals("hello@EN-US"));
  }

  [TestMethod]
  public async Task ShouldSerializeSelectQueryResultToFileAsync()
  {
    RDFSelectQueryResult selectResult = new RDFSelectQueryResult();
    selectResult.ResultTable.AddColumn("?S");
    selectResult.ResultTable.AddColumn("?T");
    Dictionary<string, string> row = new Dictionary<string, string>();
    row["?S"] = "ex:org";
    row["?T"] = "hello@EN-US";
    selectResult.ResultTable.AddRow(row);

    await selectResult.ToSparqlXmlResultAsync(Path.Combine(Environment.CurrentDirectory, "RDFSelectQueryResultTest_ShouldSerializeSelectQueryResultToFileAsync.srx"));

    Assert.IsTrue(File.Exists(Path.Combine(Environment.CurrentDirectory, "RDFSelectQueryResultTest_ShouldSerializeSelectQueryResultToFileAsync.srx")));

    RDFSelectQueryResult selectResult2 = await RDFSelectQueryResult.FromSparqlXmlResultAsync(Path.Combine(Environment.CurrentDirectory, "RDFSelectQueryResultTest_ShouldSerializeSelectQueryResultToFileAsync.srx"));

    Assert.IsNotNull(selectResult2);
    Assert.IsNotNull(selectResult2.SelectResults);
    Assert.AreEqual(1, selectResult2.SelectResultsCount);
    Assert.AreEqual(2, selectResult2.SelectResults.Columns.Count);
    Assert.IsTrue(selectResult2.SelectResults.Columns.Contains("?S"));
    Assert.IsTrue(selectResult2.SelectResults.Columns.Contains("?T"));
    Assert.IsTrue(selectResult2.SelectResults.Rows[0]["?S"].ToString().Equals("ex:org"));
    Assert.IsTrue(selectResult2.SelectResults.Rows[0]["?T"].ToString().Equals("hello@EN-US"));
  }

  [TestMethod]
  public void ShouldThrowExceptionOnDeserializingSelectQueryResultBecauseMissingHead()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <results>
            <result>
              <binding name="?S">
                <uri>ex:org</uri>
              </binding>
            </result>
          </results>
        </sparql>
        """);

    Assert.ThrowsExactly<RDFQueryException>(() => RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray())));
  }

  [TestMethod]
  public void ShouldThrowExceptionOnDeserializingSelectQueryResultBecauseMissingResults()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <head>
            <variable name="?S"/>
          </head>
        </sparql>
        """);

    Assert.ThrowsExactly<RDFQueryException>(() => RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray())));
  }

  [TestMethod]
  public void ShouldDeserializeSelectQueryResultWithHeadWithoutChildrenDroppingBindingsOnUndeclaredVariables()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <head/>
          <results>
            <result>
              <binding name="?S">
                <uri>ex:org</uri>
              </binding>
            </result>
          </results>
        </sparql>
        """);

    //A binding on a variable that the head does not declare cannot fill any cell, so it yields no row
    RDFSelectQueryResult result = RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray()));

    Assert.AreEqual(0, result.SelectResults.Columns.Count);
    Assert.AreEqual(0, result.SelectResultsCount);
  }

  [TestMethod]
  public void ShouldDeserializeSelectQueryResultWithHeadWithoutChildrenAndOneResultWithoutChildren()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <head/>
          <results>
            <result/>
          </results>
        </sparql>
        """);

    //A query without variables is answered by one solution that binds nothing
    RDFSelectQueryResult result = RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray()));

    Assert.AreEqual(0, result.SelectResults.Columns.Count);
    Assert.AreEqual(1, result.SelectResultsCount);
  }

  [TestMethod]
  public void ShouldDeserializeSelectQueryResultWithHeadWithoutChildrenAndNoResults()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <head/>
          <results/>
        </sparql>
        """);

    //No solution at all means that the variable-less query is not satisfied
    RDFSelectQueryResult result = RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray()));

    Assert.AreEqual(0, result.SelectResults.Columns.Count);
    Assert.AreEqual(0, result.SelectResultsCount);
  }

  [TestMethod]
  public void ShouldDeserializeSelectQueryResultWithOneResultWithoutBindings()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <head>
            <variable name="?S"/>
            <variable name="?P"/>
          </head>
          <results>
            <result/>
          </results>
        </sparql>
        """);

    //A solution that binds no variable keeps its row with every cell unbound
    RDFSelectQueryResult result = RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray()));

    Assert.AreEqual(2, result.SelectResults.Columns.Count);
    Assert.AreEqual(1, result.SelectResultsCount);
    Assert.IsTrue(result.SelectResults.Rows[0].IsNull("?S"));
    Assert.IsTrue(result.SelectResults.Rows[0].IsNull("?P"));
  }

  [TestMethod]
  public void ShouldThrowExceptionOnDeserializingSelectQueryResultBecauseHeadHavingVariableWithoutAttributes()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <head>
            <variable/>
          </head>
          <results>
            <result>
              <binding name="?S">
                <uri>ex:org</uri>
              </binding>
            </result>
          </results>
        </sparql>
        """);

    Assert.ThrowsExactly<RDFQueryException>(() => RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray())));
  }

  [TestMethod]
  public void ShouldThrowExceptionOnDeserializingSelectQueryResultBecauseHeadHavingVariableWithEmptyAttribute()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <head>
            <variable name=""/>
          </head>
          <results>
            <result>
              <binding name="?S">
                <uri>ex:org</uri>
              </binding>
            </result>
          </results>
        </sparql>
        """);

    Assert.ThrowsExactly<RDFQueryException>(() => RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray())));
  }

  [TestMethod]
  public void ShouldThrowExceptionOnDeserializingSelectQueryResultBecauseHeadAfterResults()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <results>
            <result>
              <binding name="?S">
                <uri>ex:org</uri>
              </binding>
            </result>
          </results>
          <head>
            <variable name="?S"/>
          </head>
        </sparql>
        """);

    Assert.ThrowsExactly<RDFQueryException>(() => RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray())));
  }

  [TestMethod]
  public void ShouldThrowExceptionOnDeserializingSelectQueryResultBecauseBindingWithoutAttributes()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <head>
            <variable name="?S"/>
          </head>
          <results>
            <result>
              <binding>
                <uri>ex:org</uri>
              </binding>
            </result>
          </results>
        </sparql>
        """);

    Assert.ThrowsExactly<RDFQueryException>(() => RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray())));
  }

  [TestMethod]
  public void ShouldThrowExceptionOnDeserializingSelectQueryResultBecauseBindingWithEmptyAttribute()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <head>
            <variable name="?S"/>
          </head>
          <results>
            <result>
              <binding name="">
                <uri>ex:org</uri>
              </binding>
            </result>
          </results>
        </sparql>
        """);

    Assert.ThrowsExactly<RDFQueryException>(() => RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray())));
  }

  [TestMethod]
  public void ShouldThrowExceptionOnDeserializingSelectQueryResultBecauseBindingWithoutChildren()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <head>
            <variable name="?S"/>
          </head>
          <results>
            <result>
              <binding name="?S"/>
            </result>
          </results>
        </sparql>
        """);

    Assert.ThrowsExactly<RDFQueryException>(() => RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray())));
  }

  [TestMethod]
  public void ShouldThrowExceptionOnDeserializingSelectQueryResultBecauseUriBindingWithInvalidUri()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <head>
            <variable name="?S"/>
          </head>
          <results>
            <result>
              <binding name="?S">
                <uri>hello</uri>
              </binding>
            </result>
          </results>
        </sparql>
        """);

    Assert.ThrowsExactly<RDFQueryException>(() => RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray())));
  }

  [TestMethod]
  public void ShouldDeserializeSelectQueryResultWithShortBnodeLabel()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <head>
            <variable name="?S"/>
          </head>
          <results>
            <result>
              <binding name="?S">
                <bnode>hello</bnode>
              </binding>
            </result>
          </results>
        </sparql>
        """);

    RDFSelectQueryResult selectResult = RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray()));

    Assert.IsNotNull(selectResult);
    Assert.AreEqual(1, selectResult.SelectResultsCount);
    Assert.IsTrue(selectResult.SelectResults.Rows[0]["?S"].ToString().Equals("bnode:hello"));
  }

  [TestMethod]
  public void ShouldDeserializeSelectQueryResultWithPrefixedBnodeLabel()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <head>
            <variable name="?S"/>
          </head>
          <results>
            <result>
              <binding name="?S">
                <bnode>bnode:12345</bnode>
              </binding>
            </result>
          </results>
        </sparql>
        """);

    RDFSelectQueryResult selectResult = RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray()));

    Assert.IsNotNull(selectResult);
    Assert.AreEqual(1, selectResult.SelectResultsCount);
    Assert.IsTrue(selectResult.SelectResults.Rows[0]["?S"].ToString().Equals("bnode:12345"));
  }

  [TestMethod]
  public void ShouldDeserializeSelectQueryResultWithBnodeLabelLookingLikeUri()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <head>
            <variable name="?S"/>
          </head>
          <results>
            <result>
              <binding name="?S">
                <bnode>nodeID://b10</bnode>
              </binding>
            </result>
          </results>
        </sparql>
        """);

    RDFSelectQueryResult selectResult = RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray()));

    Assert.IsNotNull(selectResult);
    Assert.AreEqual(1, selectResult.SelectResultsCount);
    Assert.IsTrue(selectResult.SelectResults.Rows[0]["?S"].ToString().Equals("bnode:nodeID://b10"));
  }

  [TestMethod]
  public void ShouldThrowExceptionOnDeserializingSelectQueryResultBecauseBnodeBindingWithSpaceInLabel()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <head>
            <variable name="?S"/>
          </head>
          <results>
            <result>
              <binding name="?S">
                <bnode>hello world</bnode>
              </binding>
            </result>
          </results>
        </sparql>
        """);

    Assert.ThrowsExactly<RDFQueryException>(() => RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray())));
  }

  [TestMethod]
  public void ShouldThrowExceptionOnDeserializingSelectQueryResultBecauseBnodeBindingWithForbiddenCharInLabel()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <head>
            <variable name="?S"/>
          </head>
          <results>
            <result>
              <binding name="?S">
                <bnode>&lt;hello</bnode>
              </binding>
            </result>
          </results>
        </sparql>
        """);

    Assert.ThrowsExactly<RDFQueryException>(() => RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray())));
  }

  [TestMethod]
  public void ShouldThrowExceptionOnDeserializingSelectQueryResultBecauseLiteralWithInvalidAttributes()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <head>
            <variable name="?S"/>
          </head>
          <results>
            <result>
              <binding name="?S">
                <literal hello="yes">hello</literal>
              </binding>
            </result>
          </results>
        </sparql>
        """);

    Assert.ThrowsExactly<RDFQueryException>(() => RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray())));
  }

  [TestMethod]
  public void ShouldThrowExceptionOnDeserializingSelectQueryResultBecauseBindingWithInvalidNode()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <head>
            <variable name="?S"/>
          </head>
          <results>
            <result>
              <binding name="?S">
                <hello>ex:org</hello>
              </binding>
            </result>
          </results>
        </sparql>
        """);

    Assert.ThrowsExactly<RDFQueryException>(() => RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray())));
  }

  [TestMethod]
  public void ShouldSerializeSelectQueryResultToStreamWithVariableNamesWithoutQuestionMark()
  {
    RDFSelectQueryResult selectResult = new RDFSelectQueryResult();
    selectResult.ResultTable.AddColumn("?S");
    selectResult.ResultTable.AddColumn("?T");
    Dictionary<string, string> row0 = new Dictionary<string, string>();
    row0["?S"] = "ex:org";
    row0["?T"] = "hello@EN-US";
    selectResult.ResultTable.AddRow(row0);
    Dictionary<string, string> row1 = new Dictionary<string, string>();
    row1["?S"] = "ex:other";
    selectResult.ResultTable.AddRow(row1);

    MemoryStream stream = new MemoryStream();
    selectResult.ToSparqlXmlResult(stream);
    string document = Encoding.UTF8.GetString(stream.ToArray());

    //The SRX schema names variables without "?" and an unbound cell yields no binding
    Assert.AreEqual(RDFTestUtilities.NormalizeEOL(
      """
      <?xml version="1.0" encoding="utf-8"?>
      <sparql xmlns="http://www.w3.org/2005/sparql-results#">
        <head>
          <variable name="S" />
          <variable name="T" />
        </head>
        <results>
          <result>
            <binding name="S">
              <uri>ex:org</uri>
            </binding>
            <binding name="T">
              <literal xml:lang="EN-US">hello</literal>
            </binding>
          </result>
          <result>
            <binding name="S">
              <uri>ex:other</uri>
            </binding>
          </result>
        </results>
      </sparql>
      """), RDFTestUtilities.NormalizeEOL(document));
  }

  [TestMethod]
  public void ShouldDeserializeSelectQueryResultWithVariableNamesWithoutQuestionMark()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <head>
            <variable name="s"/>
            <variable name="t"/>
          </head>
          <results>
            <result>
              <binding name="s">
                <uri>ex:org</uri>
              </binding>
              <binding name="t">
                <literal xml:lang="en">hello</literal>
              </binding>
            </result>
            <result>
              <binding name="s">
                <uri>ex:other</uri>
              </binding>
              <binding name="t">
                <literal datatype="http://www.w3.org/2001/XMLSchema#string">world</literal>
              </binding>
            </result>
          </results>
        </sparql>
        """);

    RDFSelectQueryResult result = RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray()));

    Assert.AreEqual(2, result.SelectResults.Columns.Count);
    Assert.AreEqual("?S", result.SelectResults.Columns[0].ColumnName);
    Assert.AreEqual("?T", result.SelectResults.Columns[1].ColumnName);
    Assert.AreEqual(2, result.SelectResultsCount);
    Assert.AreEqual("ex:org", result.SelectResults.Rows[0]["?S"].ToString());
    Assert.AreEqual("hello@EN", result.SelectResults.Rows[0]["?T"].ToString());
    Assert.AreEqual("ex:other", result.SelectResults.Rows[1]["?S"].ToString());
    Assert.AreEqual($"world^^{RDFVocabulary.XSD.STRING}", result.SelectResults.Rows[1]["?T"].ToString());
  }

  [TestMethod]
  public void ShouldDeserializeSelectQueryResultWithMixedVariableNameForms()
  {
    MemoryStream stream = new MemoryStream();
    using (StreamWriter writer = new StreamWriter(stream))
      writer.WriteLine(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <sparql xmlns="http://www.w3.org/2005/sparql-results#">
          <head>
            <variable name="?s"/>
            <variable name="t"/>
          </head>
          <results>
            <result>
              <binding name="s">
                <uri>ex:org</uri>
              </binding>
              <binding name="?t">
                <uri>ex:other</uri>
              </binding>
            </result>
          </results>
        </sparql>
        """);

    //A name declared with "?" in the head and bound without it (and vice versa) addresses the same column
    RDFSelectQueryResult result = RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray()));

    Assert.AreEqual(2, result.SelectResults.Columns.Count);
    Assert.AreEqual("?S", result.SelectResults.Columns[0].ColumnName);
    Assert.AreEqual("?T", result.SelectResults.Columns[1].ColumnName);
    Assert.AreEqual(1, result.SelectResultsCount);
    Assert.AreEqual("ex:org", result.SelectResults.Rows[0]["?S"].ToString());
    Assert.AreEqual("ex:other", result.SelectResults.Rows[0]["?T"].ToString());
  }

  [TestCleanup]
  public void Cleanup()
  {
    foreach (string file in Directory.EnumerateFiles(Environment.CurrentDirectory, "RDFSelectQueryResultTest_Should*"))
      File.Delete(file);
  }

  [TestMethod]
  [DataRow("</literal></binding><binding name=\"x\"><uri>http://evil/</uri>")]
  [DataRow("ends with quote\"")]
  public void ShouldRoundTripLiteralBreakingOutOfItsXmlElement(string hostileValue)
  {
    RDFSelectQueryResult selectResult = new RDFSelectQueryResult();
    selectResult.ResultTable.AddColumn("?S");
    Dictionary<string, string> row = new Dictionary<string, string>();
    row["?S"] = hostileValue;
    selectResult.ResultTable.AddRow(row);

    MemoryStream stream = new MemoryStream();
    selectResult.ToSparqlXmlResult(stream);
    RDFSelectQueryResult reloadedResult = RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray()));

    Assert.AreEqual(1, reloadedResult.SelectResultsCount);
    Assert.AreEqual(1, reloadedResult.SelectResults.Columns.Count);
    Assert.AreEqual(hostileValue, reloadedResult.SelectResults.Rows[0]["?S"].ToString());
  }

  [TestMethod]
  [DataRow("AT&amp;T")]
  [DataRow("if a &lt; b &amp;&amp; c &gt; d")]
  [DataRow("&copy; &nbsp; &#169; &#x20AC;")]
  [DataRow("&amp;amp;")]
  public void ShouldRoundTripSparqlXmlResultKeepingEntityLikeSequencesInLiterals(string value)
  {
    RDFSelectQueryResult selectResult = new RDFSelectQueryResult();
    selectResult.ResultTable.AddColumn("?P");
    selectResult.ResultTable.AddColumn("?T");
    Dictionary<string, string> row = new Dictionary<string, string>();
    row["?P"] = value;
    row["?T"] = $"{value}^^{RDFVocabulary.XSD.STRING}";
    selectResult.ResultTable.AddRow(row);

    MemoryStream stream = new MemoryStream();
    selectResult.ToSparqlXmlResult(stream);
    RDFSelectQueryResult reloadedResult = RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray()));

    Assert.AreEqual(value, reloadedResult.SelectResults.Rows[0]["?P"].ToString());
    Assert.AreEqual($"{value}^^{RDFVocabulary.XSD.STRING}", reloadedResult.SelectResults.Rows[0]["?T"].ToString());
  }

  /// <summary>
  /// Reads the SRX answer of an endpoint having the given term as its only value
  /// </summary>
  private static RDFPatternMember ReadSparqlXmlTerm(string xmlTerm)
    => RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(Encoding.UTF8.GetBytes(
         $"""<sparql xmlns="http://www.w3.org/2005/sparql-results#"><head><variable name="x"/></head><results><result><binding name="x">{xmlTerm}</binding></result></results></sparql>""")))
       .ResultTable.Rows[0]["?X"];

  [TestMethod]
  public void ShouldReadTheTermsOfSparqlXmlResult()
  {
    Assert.AreEqual(new RDFResource("ex:a"), ReadSparqlXmlTerm("<uri>ex:a</uri>"));
    Assert.AreEqual(new RDFPlainLiteral("ex:a"), ReadSparqlXmlTerm("<literal>ex:a</literal>"));
    Assert.AreEqual(new RDFResource("bnode:b0"), ReadSparqlXmlTerm("<bnode>b0</bnode>"));
    Assert.AreEqual(new RDFPlainLiteral("info@acme"), ReadSparqlXmlTerm("<literal>info@acme</literal>"));
    Assert.AreEqual(new RDFPlainLiteral("info", "acme"), ReadSparqlXmlTerm("<literal xml:lang=\"acme\">info</literal>"));
    Assert.AreEqual(new RDFTypedLiteral("5", RDFModelEnums.RDFDatatypes.XSD_INTEGER), ReadSparqlXmlTerm($"<literal datatype=\"{RDFVocabulary.XSD.INTEGER}\">5</literal>"));
  }

  [TestMethod]
  [DataRow("http://ex.org/dt/unknown", "anything")]
  [DataRow("http://www.w3.org/2001/XMLSchema#integer", "abc")]
  public void ShouldReadTypedLiteralWhichTheLibraryCannotInterpret(string datatypeIri, string value)
  {
    RDFTypedLiteral typedLiteral = (RDFTypedLiteral)ReadSparqlXmlTerm($"<literal datatype=\"{datatypeIri}\">{value}</literal>");

    Assert.AreEqual(value, typedLiteral.Value);
    Assert.AreEqual(datatypeIri, typedLiteral.Datatype.URI.ToString());
    //The literal is no number, even when its datatype is the one of the integers
    Assert.IsFalse(typedLiteral.HasDecimalDatatype());
  }

  [TestMethod]
  public void ShouldReadSolutionWithoutBindings()
  {
    RDFSelectQueryResult selectResult = RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(Encoding.UTF8.GetBytes(
      """<sparql xmlns="http://www.w3.org/2005/sparql-results#"><head><variable name="x"/></head><results><result/></results></sparql>""")));

    Assert.AreEqual(1, selectResult.SelectResultsCount);
    Assert.IsTrue(selectResult.SelectResults.Rows[0].IsNull("?X"));
  }

  [TestMethod]
  public void ShouldRoundTripTermsWithTheSameTextThroughSparqlXmlResult()
  {
    RDFPatternMember[] terms =
    [
      new RDFResource("https://example.com/page"), new RDFPlainLiteral("https://example.com/page"),
      new RDFPlainLiteral("info@ACME"), new RDFPlainLiteral("info", "acme"),
      new RDFPlainLiteral($"5^^{RDFVocabulary.XSD.INTEGER}"), new RDFTypedLiteral("5", RDFModelEnums.RDFDatatypes.XSD_INTEGER),
      new RDFPlainLiteral("bnode:b0"), new RDFResource("bnode:b0"), RDFPlainLiteral.Empty, null
    ];
    RDFSelectQueryResult selectResult = new RDFSelectQueryResult();
    selectResult.ResultTable.AddColumn("?X");
    foreach (RDFPatternMember term in terms)
      selectResult.ResultTable.AddRow([term]);

    MemoryStream stream = new MemoryStream();
    selectResult.ToSparqlXmlResult(stream);
    RDFTable reloadedTable = RDFSelectQueryResult.FromSparqlXmlResult(new MemoryStream(stream.ToArray())).ResultTable;

    Assert.AreEqual(terms.Length, reloadedTable.RowsCount);
    for (int i = 0; i < terms.Length; i++)
      Assert.AreEqual(terms[i], reloadedTable.Rows[i]["?X"]);
  }

  [TestMethod]
  public void ShouldGiveTheTermsOfTheResults()
  {
    RDFGraph graph = new RDFGraph([new RDFTriple(new RDFResource("ex:s"), new RDFResource("ex:p"), new RDFPlainLiteral("hello @marco"))]);

    DataTable selectResults = RDFSelectQuery.FromString("SELECT ?S ?O ?X WHERE { ?S ?P ?O OPTIONAL { ?S <ex:q> ?X } }").ApplyToGraph(graph).SelectResults;
    Assert.AreEqual(new RDFResource("ex:s"), selectResults.Rows[0]["?S"]);
    Assert.AreEqual(new RDFPlainLiteral("hello @marco"), selectResults.Rows[0]["?O"]);
    Assert.AreEqual(DBNull.Value, selectResults.Rows[0]["?X"]);

    DataTable constructResults = RDFConstructQuery.FromString("CONSTRUCT { ?S ?P ?O } WHERE { ?S ?P ?O }").ApplyToGraph(graph).ConstructResults;
    Assert.AreEqual(new RDFPlainLiteral("hello @marco"), constructResults.Rows[0]["?OBJECT"]);

    DataTable describeResults = RDFDescribeQuery.FromString("DESCRIBE <ex:s>").ApplyToGraph(graph).DescribeResults;
    Assert.AreEqual(new RDFPlainLiteral("hello @marco"), describeResults.Rows[0]["?OBJECT"]);
  }

  [TestMethod]
  public void ShouldGiveTheSameTabularResponseAtEveryRequest()
  {
    RDFSelectQueryResult selectResult = new RDFSelectQueryResult();

    DataTable firstResponse = selectResult.SelectResults;
    DataTable secondResponse = selectResult.SelectResults;

    Assert.AreSame(firstResponse, secondResponse);
  }
  #endregion
}