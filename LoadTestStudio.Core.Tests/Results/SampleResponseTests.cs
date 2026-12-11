
using LoadTestStudio.Core.Results;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Core.Tests.Results;

[TestClass]
public class SampleResponseTests
{
    [TestMethod]
    public void Constructor_ShouldPreserveResponseData()
    {
        byte[] body = [10, 20, 30];

        var headers =
            new Dictionary<string, IReadOnlyList<string>>
            {
                ["Content-Type"] = ["application/json"]
            };

        var response = new SampleResponse(
            body,
            "application/json",
            headers);

        CollectionAssert.AreEqual(
            body, response.Body.ToArray());

        Assert.AreEqual(
            "application/json", response.ContentType);

        Assert.AreEqual(
            "application/json",
            response.Headers["Content-Type"][0]);
    }

    [TestMethod]
    public void Constructor_ShouldAllowEmptyResponse()
    {
        var response = new SampleResponse();

        Assert.IsTrue(response.Body.IsEmpty);
        Assert.IsNull(response.ContentType);
        Assert.AreEqual(0, response.Headers.Count);
    }

    [TestMethod]
    public void Constructor_ShouldCopyResponseBody()
    {
        byte[] body = [10, 20, 30];

        var response = new SampleResponse(body);

        body[0] = 99;

        Assert.AreEqual(
            (byte)10, response.Body.Span[0]);
    }

    [TestMethod]
    public void Constructor_ShouldCopyHeaders()
    {
        var values = new List<string> { "original" };

        var headers =
            new Dictionary<string, IReadOnlyList<string>>
            {
                ["Test-Header"] = values
            };

        var response = new SampleResponse(
            headers: headers);

        values[0] = "changed";
        headers.Clear();

        Assert.AreEqual(
            "original",
            response.Headers["Test-Header"][0]);
    }

    [TestMethod]
    public void Headers_ShouldSupportCaseInsensitiveLookup()
    {
        var headers =
            new Dictionary<string, IReadOnlyList<string>>
            {
                ["Content-Type"] = ["application/json"]
            };

        var response = new SampleResponse(
            headers: headers);

        Assert.IsTrue(
            response.Headers.ContainsKey("content-type"));
    }

    [TestMethod]
    public void Headers_ShouldPreserveMultipleValues()
    {
        var headers =
            new Dictionary<string, IReadOnlyList<string>>
            {
                ["Set-Cookie"] = ["a=1", "b=2"]
            };

        var response = new SampleResponse(
            headers: headers);

        Assert.AreEqual(
            2, response.Headers["Set-Cookie"].Count);

        Assert.AreEqual(
            "b=2", response.Headers["Set-Cookie"][1]);
    }

    [TestMethod]
    public void Constructor_ShouldRejectEmptyHeaderName()
    {
        var headers =
            new Dictionary<string, IReadOnlyList<string>>
            {
                [""] = ["value"]
            };

        Assert.ThrowsExactly<ArgumentException>(
            () => new SampleResponse(headers: headers));
    }
}
