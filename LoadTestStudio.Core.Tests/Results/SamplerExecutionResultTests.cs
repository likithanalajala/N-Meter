
using LoadTestStudio.Core.Results;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Core.Tests.Results;

[TestClass]
public class SamplerExecutionResultTests
{
    private static SampleResult CreateSampleResult()
    {
        return new SampleResult(
            Guid.NewGuid(),
            "Test Sampler",
            Guid.NewGuid(),
            1,
            1,
            DateTimeOffset.UtcNow,
            TimeSpan.FromMilliseconds(100),
            SampleOutcome.Success,
            "200");
    }

    [TestMethod]
    public void Constructor_ShouldPreserveResultAndResponse()
    {
        var result = CreateSampleResult();

        var response = new SampleResponse(
            new byte[] { 10, 20 });

        var executionResult =
            new SamplerExecutionResult(result, response);

        Assert.AreSame(
            result, executionResult.Result);

        Assert.AreSame(
            response, executionResult.Response);
    }

    [TestMethod]
    public void Constructor_ShouldAllowMissingResponse()
    {
        var result = CreateSampleResult();

        var executionResult =
            new SamplerExecutionResult(result);

        Assert.AreSame(
            result, executionResult.Result);

        Assert.IsNull(executionResult.Response);
    }

    [TestMethod]
    public void Constructor_ShouldRejectNullResult()
    {
        Assert.ThrowsExactly<ArgumentNullException>(
            () => new SamplerExecutionResult(null!));
    }
}
