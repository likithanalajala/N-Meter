
using LoadTestStudio.Core.Results;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Core.Tests.Results;

[TestClass]
public class SampleResultTests
{
    private static SampleResult CreateResult(
        Guid? samplerId = null,
        string samplerName = "Login API",
        Guid? threadGroupId = null,
        int virtualUserId = 1,
        long iteration = 1,
        TimeSpan? elapsedTime = null,
        SampleOutcome outcome = SampleOutcome.Success,
        string? responseCode = "200",
        long? bytesSent = 100,
        long? bytesReceived = 500,
        string? errorMessage = null)
    {
        return new SampleResult(
            samplerId ?? Guid.NewGuid(),
            samplerName,
            threadGroupId ?? Guid.NewGuid(),
            virtualUserId,
            iteration,
            DateTimeOffset.UtcNow,
            elapsedTime ?? TimeSpan.FromMilliseconds(250),
            outcome,
            responseCode,
            bytesSent,
            bytesReceived,
            errorMessage);
    }

    [TestMethod]
    public void Constructor_ShouldPreserveSampleData()
    {
        Guid samplerId = Guid.NewGuid();
        Guid groupId = Guid.NewGuid();

        var startedAt = new DateTimeOffset(
            2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

        var result = new SampleResult(
            samplerId,
            "Login API",
            groupId,
            2,
            3,
            startedAt,
            TimeSpan.FromMilliseconds(250),
            SampleOutcome.Success,
            "200",
            100,
            500);

        Assert.AreEqual(samplerId, result.SamplerId);
        Assert.AreEqual("Login API", result.SamplerName);
        Assert.AreEqual(groupId, result.ThreadGroupId);
        Assert.AreEqual(2, result.VirtualUserId);
        Assert.AreEqual(3L, result.Iteration);
        Assert.AreEqual(startedAt, result.StartedAt);

        Assert.AreEqual(
            TimeSpan.FromMilliseconds(250),
            result.ElapsedTime);

        Assert.AreEqual(
            SampleOutcome.Success, result.Outcome);

        Assert.AreEqual("200", result.ResponseCode);
        Assert.AreEqual<long?>(100L, result.BytesSent);
        Assert.AreEqual<long?>(500L, result.BytesReceived);
        Assert.IsNull(result.ErrorMessage);
    }

    [TestMethod]
    public void IsSuccess_ShouldReturnTrueForSuccess()
    {
        var result = CreateResult();

        Assert.IsTrue(result.IsSuccess);
    }

    [TestMethod]
    [DataRow(SampleOutcome.ProtocolFailure)]
    [DataRow(SampleOutcome.TransportFailure)]
    [DataRow(SampleOutcome.Timeout)]
    [DataRow(SampleOutcome.AssertionFailure)]
    [DataRow(SampleOutcome.Cancelled)]
    public void IsSuccess_ShouldReturnFalseForOtherOutcomes(
        SampleOutcome outcome)
    {
        var result = CreateResult(outcome: outcome);

        Assert.IsFalse(result.IsSuccess);
    }

    [TestMethod]
    public void ElapsedMilliseconds_ShouldPreservePrecision()
    {
        var result = CreateResult(
            elapsedTime: TimeSpan.FromTicks(12500));

        Assert.AreEqual(
            1.25, result.ElapsedMilliseconds, 0.000001);
    }

    [TestMethod]
    public void Constructor_ShouldAllowZeroElapsedTime()
    {
        var result = CreateResult(
            elapsedTime: TimeSpan.Zero);

        Assert.AreEqual(TimeSpan.Zero, result.ElapsedTime);
    }

    [TestMethod]
    public void Constructor_ShouldRejectEmptySamplerId()
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => CreateResult(samplerId: Guid.Empty));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(" ")]
    public void Constructor_ShouldRejectInvalidSamplerName(
        string name)
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => CreateResult(samplerName: name));
    }

    [TestMethod]
    public void Constructor_ShouldRejectEmptyThreadGroupId()
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => CreateResult(threadGroupId: Guid.Empty));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void Constructor_ShouldRejectInvalidUserId(
        int userId)
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => CreateResult(virtualUserId: userId));
    }

    [TestMethod]
    [DataRow(0L)]
    [DataRow(-1L)]
    public void Constructor_ShouldRejectInvalidIteration(
        long iteration)
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => CreateResult(iteration: iteration));
    }

    [TestMethod]
    public void Constructor_ShouldRejectNegativeElapsedTime()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => CreateResult(
                elapsedTime: TimeSpan.FromMilliseconds(-1)));
    }

    [TestMethod]
    public void Constructor_ShouldRejectNegativeBytesSent()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => CreateResult(bytesSent: -1));
    }

    [TestMethod]
    public void Constructor_ShouldRejectNegativeBytesReceived()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => CreateResult(bytesReceived: -1));
    }

    [TestMethod]
    public void Constructor_ShouldRejectUndefinedOutcome()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => CreateResult(
                outcome: (SampleOutcome)999));
    }

    [TestMethod]
    public void Constructor_ShouldPreserveFailureDetails()
    {
        var result = CreateResult(
            outcome: SampleOutcome.ProtocolFailure,
            responseCode: "500",
            errorMessage: "Internal server error");

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("500", result.ResponseCode);

        Assert.AreEqual(
            "Internal server error", result.ErrorMessage);
    }

    [TestMethod]
    public void Constructor_ShouldAllowMissingResponseData()
    {
        var result = CreateResult(
            outcome: SampleOutcome.TransportFailure,
            responseCode: null,
            bytesSent: null,
            bytesReceived: null,
            errorMessage: "Connection refused");

        Assert.IsNull(result.ResponseCode);
        Assert.IsNull(result.BytesSent);
        Assert.IsNull(result.BytesReceived);
    }

    [TestMethod]
    public void Constructor_ShouldAllowZeroByteCounts()
    {
        var result = CreateResult(
            bytesSent: 0,
            bytesReceived: 0);

        Assert.AreEqual<long?>(0L, result.BytesSent);
        Assert.AreEqual<long?>(0L, result.BytesReceived);
    }

    [TestMethod]
    public void Constructor_ShouldRejectErrorOnSuccess()
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => CreateResult(
                errorMessage: "Unexpected error"));
    }
}