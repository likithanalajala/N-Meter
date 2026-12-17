
using LoadTestStudio.Core.Execution;
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Core.Results;
using LoadTestStudio.Engine.Execution;
using LoadTestStudio.Engine.Results;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Engine.Tests.Execution;

[TestClass]
public class ExecutionCancellationTests
{
    [TestMethod]
    public async Task ExecuteAsync_ShouldDetectCancellationDuringFinalListener()
    {
        using var source = new CancellationTokenSource();

        var listener = new CancellingListener(source);

        var executor = new VirtualUserExecutor(
            new VirtualUserRunner(),
            new SampleResultPublisher([listener]));

        var context = new VirtualUserContext(
            1, Guid.NewGuid());

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => executor.ExecuteAsync(
                context,
                [new SuccessfulSampler()],
                1,
                source.Token));

        Assert.AreEqual(1, listener.ResultCount);
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldCancelBlockedListener()
    {
        using var source = new CancellationTokenSource();

        var listener = new BlockingListener();

        var executor = new VirtualUserExecutor(
            new VirtualUserRunner(),
            new SampleResultPublisher([listener]));

        var context = new VirtualUserContext(
            1, Guid.NewGuid());

        var sampler = new SuccessfulSampler();

        var execution = executor.ExecuteAsync(
            context,
            [sampler],
            3,
            source.Token);

        try
        {
            await listener.Entered.Task.WaitAsync(
                TimeSpan.FromSeconds(5));

            source.Cancel();

            await Assert.ThrowsAsync<OperationCanceledException>(
                () => execution.WaitAsync(
                    TimeSpan.FromSeconds(5)));

            Assert.AreEqual(1, sampler.ExecutionCount);
        }
        finally
        {
            source.Cancel();
        }
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldNotPublishIncompleteSample()
    {
        using var source = new CancellationTokenSource();

        var sampler = new BlockingSampler();

        var listener = new CountingListener();

        var executor = new VirtualUserExecutor(
            new VirtualUserRunner(),
            new SampleResultPublisher([listener]));

        var context = new VirtualUserContext(
            1, Guid.NewGuid());

        var execution = executor.ExecuteAsync(
            context,
            [sampler],
            1,
            source.Token);

        try
        {
            await sampler.Entered.Task.WaitAsync(
                TimeSpan.FromSeconds(5));

            source.Cancel();

            await Assert.ThrowsAsync<OperationCanceledException>(
                () => execution.WaitAsync(
                    TimeSpan.FromSeconds(5)));

            Assert.AreEqual(0, listener.ResultCount);
        }
        finally
        {
            source.Cancel();
        }
    }

    private sealed class SuccessfulSampler : ISampler
    {
        private readonly Guid _id = Guid.NewGuid();

        public int ExecutionCount { get; private set; }

        public Task<SamplerExecutionResult> ExecuteAsync(
            VirtualUserContext context,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ExecutionCount++;

            var result = new SampleResult(
                samplerId: _id,
                samplerName: "Successful Sampler",
                threadGroupId: context.ThreadGroupId,
                virtualUserId: context.VirtualUserId,
                iteration: context.Iteration,
                startedAt: DateTimeOffset.UtcNow,
                elapsedTime: TimeSpan.Zero,
                outcome: SampleOutcome.Success);

            return Task.FromResult(
                new SamplerExecutionResult(result));
        }
    }

    private sealed class BlockingSampler : ISampler
    {
        public TaskCompletionSource<bool> Entered
        { get; } = new(
                TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task<SamplerExecutionResult> ExecuteAsync(
            VirtualUserContext context,
            CancellationToken cancellationToken = default)
        {
            Entered.TrySetResult(true);

            await Task.Delay(
                Timeout.InfiniteTimeSpan,
                cancellationToken);

            throw new InvalidOperationException(
                "The blocking sampler should have been cancelled.");
        }
    }

    private sealed class CancellingListener : IResultListener
    {
        private readonly CancellationTokenSource _source;

        public int ResultCount { get; private set; }

        public CancellingListener(
            CancellationTokenSource source)
        {
            _source = source;
        }

        public Task OnSampleCompletedAsync(
            SampleResult result,
            CancellationToken cancellationToken = default)
        {
            ResultCount++;

            _source.Cancel();

            return Task.CompletedTask;
        }
    }

    private sealed class BlockingListener : IResultListener
    {
        public TaskCompletionSource<bool> Entered
        { get; } = new(
                TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task OnSampleCompletedAsync(
            SampleResult result,
            CancellationToken cancellationToken = default)
        {
            Entered.TrySetResult(true);

            await Task.Delay(
                Timeout.InfiniteTimeSpan,
                cancellationToken);
        }
    }

    private sealed class CountingListener : IResultListener
    {
        public int ResultCount { get; private set; }

        public Task OnSampleCompletedAsync(
            SampleResult result,
            CancellationToken cancellationToken = default)
        {
            ResultCount++;

            return Task.CompletedTask;
        }
    }
}
