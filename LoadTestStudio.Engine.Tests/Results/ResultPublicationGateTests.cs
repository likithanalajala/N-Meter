
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Core.Results;
using LoadTestStudio.Engine.Results;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Engine.Tests.Results;

[TestClass]
public class ResultPublicationGateTests
{
    private static SampleResult CreateResult()
    {
        return new SampleResult(
            samplerId: Guid.NewGuid(),
            samplerName: "Test Sampler",
            threadGroupId: Guid.NewGuid(),
            virtualUserId: 1,
            iteration: 1,
            startedAt: DateTimeOffset.UtcNow,
            elapsedTime: TimeSpan.Zero,
            outcome: SampleOutcome.Success);
    }

    [TestMethod]
    public async Task PublishAsync_ShouldReleaseGateAfterFailure()
    {
        using var gate = new ResultPublicationGate();

        var failingPublisher = new SampleResultPublisher(
            [new FailingListener()],
            gate);

        var listener = new CountingListener();

        var nextPublisher = new SampleResultPublisher(
            [listener],
            gate);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => failingPublisher.PublishAsync(CreateResult()));

        await nextPublisher.PublishAsync(CreateResult())
            .WaitAsync(TimeSpan.FromSeconds(5));

        Assert.AreEqual(1, listener.Count);
    }

    [TestMethod]
    public async Task PublishAsync_ShouldSupportCancellationWhileWaiting()
    {
        using var gate = new ResultPublicationGate();

        var blockingListener = new BlockingListener();

        var firstPublisher = new SampleResultPublisher(
            [blockingListener],
            gate);

        var countingListener = new CountingListener();

        var secondPublisher = new SampleResultPublisher(
            [countingListener],
            gate);

        var firstExecution =
            firstPublisher.PublishAsync(CreateResult());

        try
        {
            await blockingListener.Entered.Task.WaitAsync(
                TimeSpan.FromSeconds(5));

            using var source = new CancellationTokenSource();

            var secondExecution = secondPublisher.PublishAsync(
                CreateResult(),
                source.Token);

            Assert.IsFalse(secondExecution.IsCompleted);

            source.Cancel();

            await Assert.ThrowsAsync<OperationCanceledException>(
                () => secondExecution.WaitAsync(
                    TimeSpan.FromSeconds(5)));

            Assert.AreEqual(0, countingListener.Count);
        }
        finally
        {
            blockingListener.Release.TrySetResult(true);

            await firstExecution.WaitAsync(
                TimeSpan.FromSeconds(5));
        }

        await secondPublisher.PublishAsync(CreateResult())
            .WaitAsync(TimeSpan.FromSeconds(5));

        Assert.AreEqual(1, countingListener.Count);
    }

    private sealed class FailingListener : IResultListener
    {
        public Task OnSampleCompletedAsync(
            SampleResult result,
            CancellationToken cancellationToken = default)
        {
            throw new InvalidOperationException(
                "Listener failed.");
        }
    }

    private sealed class CountingListener : IResultListener
    {
        public int Count { get; private set; }

        public Task OnSampleCompletedAsync(
            SampleResult result,
            CancellationToken cancellationToken = default)
        {
            Count++;

            return Task.CompletedTask;
        }
    }

    private sealed class BlockingListener : IResultListener
    {
        public TaskCompletionSource<bool> Entered
        { get; } = new(
                TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource<bool> Release
        { get; } = new(
                TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task OnSampleCompletedAsync(
            SampleResult result,
            CancellationToken cancellationToken = default)
        {
            Entered.TrySetResult(true);

            await Release.Task.WaitAsync(
                cancellationToken);
        }
    }
}
