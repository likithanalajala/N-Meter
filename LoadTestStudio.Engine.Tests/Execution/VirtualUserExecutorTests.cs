
using LoadTestStudio.Core.Execution;
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Core.Results;
using LoadTestStudio.Engine.Execution;
using LoadTestStudio.Engine.Results;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Engine.Tests.Execution;

[TestClass]
public class VirtualUserExecutorTests
{
    private static VirtualUserContext CreateContext()
    {
        return new VirtualUserContext(
            1,
            Guid.NewGuid());
    }

    private static VirtualUserExecutor CreateExecutor(
        params IResultListener[] listeners)
    {
        return new VirtualUserExecutor(
            new VirtualUserRunner(),
            new SampleResultPublisher(listeners));
    }

    [TestMethod]
    public void Constructor_ShouldRejectNullRunner()
    {
        var publisher = new SampleResultPublisher(
            Array.Empty<IResultListener>());

        Assert.ThrowsExactly<ArgumentNullException>(
            () => new VirtualUserExecutor(
                null!,
                publisher));
    }

    [TestMethod]
    public void Constructor_ShouldRejectNullPublisher()
    {
        Assert.ThrowsExactly<ArgumentNullException>(
            () => new VirtualUserExecutor(
                new VirtualUserRunner(),
                null!));
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldPublishEverySample()
    {
        var listener = new RecordingListener();

        var executor = CreateExecutor(listener);

        ISampler[] samplers =
        [
            new FakeSampler("Login"),
            new FakeSampler("Get Employees")
        ];

        await executor.ExecuteAsync(
            CreateContext(),
            samplers,
            3);

        Assert.HasCount(6, listener.Results);
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldPreserveSampleOrder()
    {
        var listener = new RecordingListener();

        var executor = CreateExecutor(listener);

        ISampler[] samplers =
        [
            new FakeSampler("Login"),
            new FakeSampler("Get Employees")
        ];

        await executor.ExecuteAsync(
            CreateContext(),
            samplers,
            2);

        string[] expected =
        [
            "Login",
            "Get Employees",
            "Login",
            "Get Employees"
        ];

        var actual = listener.Results
            .Select(result => result.SamplerName)
            .ToArray();

        CollectionAssert.AreEqual(
            expected,
            actual);
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldPreserveIterationNumbers()
    {
        var listener = new RecordingListener();

        var executor = CreateExecutor(listener);

        await executor.ExecuteAsync(
            CreateContext(),
            [new FakeSampler("Login")],
            3);

        var actual = listener.Results
            .Select(result => result.Iteration)
            .ToArray();

        CollectionAssert.AreEqual(
            new long[] { 1, 2, 3 },
            actual);
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldPublishFailedSamples()
    {
        var listener = new RecordingListener();

        var executor = CreateExecutor(listener);

        ISampler[] samplers =
        [
            new FakeSampler(
                "Failed Request",
                SampleOutcome.ProtocolFailure),

            new FakeSampler("Successful Request")
        ];

        await executor.ExecuteAsync(
            CreateContext(),
            samplers,
            1);

        Assert.HasCount(2, listener.Results);

        Assert.IsFalse(listener.Results[0].IsSuccess);
        Assert.IsTrue(listener.Results[1].IsSuccess);
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldPublishToMultipleListeners()
    {
        var first = new RecordingListener();
        var second = new RecordingListener();

        var executor = CreateExecutor(first, second);

        await executor.ExecuteAsync(
            CreateContext(),
            [new FakeSampler("Login")],
            3);

        Assert.HasCount(3, first.Results);
        Assert.HasCount(3, second.Results);

        for (int i = 0; i < 3; i++)
        {
            Assert.AreSame(
                first.Results[i],
                second.Results[i]);
        }
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldWorkWithoutListeners()
    {
        var executor = CreateExecutor();

        var sampler = new FakeSampler("Login");

        await executor.ExecuteAsync(
            CreateContext(),
            [sampler],
            3);

        Assert.AreEqual(3, sampler.ExecutionCount);
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldRespectCancellation()
    {
        var listener = new RecordingListener();

        var executor = CreateExecutor(listener);

        var sampler = new FakeSampler("Login");

        using var source = new CancellationTokenSource();

        source.Cancel();

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(
            () => executor.ExecuteAsync(
                CreateContext(),
                [sampler],
                3,
                source.Token));

        Assert.AreEqual(0, sampler.ExecutionCount);
        Assert.HasCount(0, listener.Results);
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldStopAfterListenerCancellation()
    {
        using var source = new CancellationTokenSource();

        var listener = new RecordingListener(
            () => source.Cancel());

        var executor = CreateExecutor(listener);

        var sampler = new FakeSampler("Login");

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(
            () => executor.ExecuteAsync(
                CreateContext(),
                [sampler],
                3,
                source.Token));

        Assert.AreEqual(1, sampler.ExecutionCount);
        Assert.HasCount(1, listener.Results);
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldPropagateListenerFailure()
    {
        var listener = new RecordingListener(
            () => throw new InvalidOperationException(
                "Listener failed."));

        var executor = CreateExecutor(listener);

        var sampler = new FakeSampler("Login");

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => executor.ExecuteAsync(
                CreateContext(),
                [sampler],
                3));

        Assert.AreEqual(1, sampler.ExecutionCount);
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldAwaitListenerBeforeNextSampler()
    {
        var entered = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var release = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var listener = new BlockingListener(
            entered,
            release);

        var executor = CreateExecutor(listener);

        var first = new FakeSampler("First");
        var second = new FakeSampler("Second");

        var execution = executor.ExecuteAsync(
            CreateContext(),
            [first, second],
            1);

        try
        {
            await entered.Task.WaitAsync(
                TimeSpan.FromSeconds(5));

            Assert.AreEqual(1, first.ExecutionCount);
            Assert.AreEqual(0, second.ExecutionCount);
            Assert.IsFalse(execution.IsCompleted);
        }
        finally
        {
            release.TrySetResult(true);

            await execution.WaitAsync(
                TimeSpan.FromSeconds(5));
        }

        Assert.AreEqual(1, second.ExecutionCount);
    }

    private sealed class FakeSampler : ISampler
    {
        private readonly Guid _id = Guid.NewGuid();
        private readonly string _name;
        private readonly SampleOutcome _outcome;

        public int ExecutionCount { get; private set; }

        public FakeSampler(
            string name,
            SampleOutcome outcome = SampleOutcome.Success)
        {
            _name = name;
            _outcome = outcome;
        }

        public Task<SamplerExecutionResult> ExecuteAsync(
            VirtualUserContext context,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ExecutionCount++;

            var result = new SampleResult(
                samplerId: _id,
                samplerName: _name,
                threadGroupId: context.ThreadGroupId,
                virtualUserId: context.VirtualUserId,
                iteration: context.Iteration,
                startedAt: DateTimeOffset.UtcNow,
                elapsedTime: TimeSpan.FromMilliseconds(10),
                outcome: _outcome,
                responseCode:
                    _outcome == SampleOutcome.Success
                        ? "200"
                        : "500");

            return Task.FromResult(
                new SamplerExecutionResult(result));
        }
    }

    private sealed class RecordingListener : IResultListener
    {
        private readonly Action? _onCompleted;

        public List<SampleResult> Results { get; } = new();

        public RecordingListener(
            Action? onCompleted = null)
        {
            _onCompleted = onCompleted;
        }

        public Task OnSampleCompletedAsync(
            SampleResult result,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            Results.Add(result);

            _onCompleted?.Invoke();

            return Task.CompletedTask;
        }
    }

    private sealed class BlockingListener : IResultListener
    {
        private readonly TaskCompletionSource<bool> _entered;
        private readonly TaskCompletionSource<bool> _release;

        public BlockingListener(
            TaskCompletionSource<bool> entered,
            TaskCompletionSource<bool> release)
        {
            _entered = entered;
            _release = release;
        }

        public async Task OnSampleCompletedAsync(
            SampleResult result,
            CancellationToken cancellationToken = default)
        {
            _entered.TrySetResult(true);

            await _release.Task.WaitAsync(
                cancellationToken);
        }
    }
}
