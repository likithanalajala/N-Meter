
using LoadTestStudio.Core.Execution;
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Core.Results;
using LoadTestStudio.Engine.Execution;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Engine.Tests.Execution;

[TestClass]
public class SamplerOwnershipTrackerTests
{
    [TestMethod]
    public void Claim_ShouldAcceptNewSampler()
    {
        var tracker = new SamplerOwnershipTracker();

        tracker.Claim(new FakeSampler());
    }

    [TestMethod]
    public void Claim_ShouldRejectNullSampler()
    {
        var tracker = new SamplerOwnershipTracker();

        Assert.ThrowsExactly<ArgumentNullException>(
            () => tracker.Claim(null!));
    }

    [TestMethod]
    public void Claim_ShouldRejectPreviouslyClaimedSampler()
    {
        var tracker = new SamplerOwnershipTracker();

        var sampler = new FakeSampler();

        tracker.Claim(sampler);

        Assert.ThrowsExactly<InvalidOperationException>(
            () => tracker.Claim(sampler));
    }

    [TestMethod]
    public void Claim_ShouldAcceptIndependentSamplers()
    {
        var tracker = new SamplerOwnershipTracker();

        tracker.Claim(new FakeSampler());
        tracker.Claim(new FakeSampler());
        tracker.Claim(new FakeSampler());
    }

    [TestMethod]
    public void Claim_ShouldAllowOnlyOneConcurrentOwner()
    {
        var tracker = new SamplerOwnershipTracker();

        var sampler = new FakeSampler();

        var successfulClaims = 0;
        var rejectedClaims = 0;

        Parallel.For(0, 100, _ =>
        {
            try
            {
                tracker.Claim(sampler);

                Interlocked.Increment(
                    ref successfulClaims);
            }
            catch (InvalidOperationException)
            {
                Interlocked.Increment(
                    ref rejectedClaims);
            }
        });

        Assert.AreEqual(1, successfulClaims);
        Assert.AreEqual(99, rejectedClaims);
    }

    private sealed class FakeSampler : ISampler
    {
        public Task<SamplerExecutionResult> ExecuteAsync(
            VirtualUserContext context,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }
    }
}