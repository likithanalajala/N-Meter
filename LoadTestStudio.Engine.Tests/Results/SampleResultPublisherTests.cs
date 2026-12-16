
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Core.Results;
using LoadTestStudio.Engine.Results;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Engine.Tests.Results;

[TestClass]
public class SampleResultPublisherTests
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
            elapsedTime: TimeSpan.FromMilliseconds(100),
            outcome: SampleOutcome.Success,
            responseCode: "200");
    }

    [TestMethod]
    public void Constructor_ShouldRejectNullListeners()
    {
        Assert.ThrowsExactly<ArgumentNullException>(
            () => new SampleResultPublisher(null!));
    }

    [TestMethod]
    public void Constructor_ShouldRejectNullListener()
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => new SampleResultPublisher(
                new IResultListener[] { null! }));
    }

    [TestMethod]
    public async Task PublishAsync_ShouldAllowNoListeners()
    {
        var publisher = new SampleResultPublisher(
            Array.Empty<IResultListener>());

        await publisher.PublishAsync(CreateResult());
    }

    [TestMethod]
    public async Task PublishAsync_ShouldDeliverResult()
    {
        var listener = new RecordingListener();

        var publisher = new SampleResultPublisher(
            [listener]);

        var result = CreateResult();

        await publisher.PublishAsync(result);

        Assert.HasCount(1, listener.Results);

        Assert.AreSame(
            result,
            listener.Results[0]);
    }

    [TestMethod]
    public async Task PublishAsync_ShouldDeliverToAllListeners()
    {
        var first = new RecordingListener();
        var second = new RecordingListener();

        var publisher = new SampleResultPublisher(
            [first, second]);

        var result = CreateResult();

        await publisher.PublishAsync(result);

        Assert.HasCount(1, first.Results);
        Assert.HasCount(1, second.Results);

        Assert.AreSame(result, first.Results[0]);
        Assert.AreSame(result, second.Results[0]);
    }

    [TestMethod]
    public async Task PublishAsync_ShouldPreserveListenerOrder()
    {
        var order = new List<string>();

        var first = new RecordingListener(
            () => order.Add("First"));

        var second = new RecordingListener(
            () => order.Add("Second"));

        var publisher = new SampleResultPublisher(
            [first, second]);

        await publisher.PublishAsync(CreateResult());

        CollectionAssert.AreEqual(
            new[] { "First", "Second" },
            order.ToArray());
    }

    [TestMethod]
    public async Task PublishAsync_ShouldPreserveResultOrder()
    {
        var listener = new RecordingListener();

        var publisher = new SampleResultPublisher(
            [listener]);

        var first = CreateResult();
        var second = CreateResult();

        await publisher.PublishAsync(first);
        await publisher.PublishAsync(second);

        Assert.HasCount(2, listener.Results);

        Assert.AreSame(first, listener.Results[0]);
        Assert.AreSame(second, listener.Results[1]);
    }

    [TestMethod]
    public async Task PublishAsync_ShouldRejectNullResult()
    {
        var publisher = new SampleResultPublisher(
            Array.Empty<IResultListener>());

        await Assert.ThrowsExactlyAsync<ArgumentNullException>(
            () => publisher.PublishAsync(null!));
    }

    [TestMethod]
    public async Task PublishAsync_ShouldRespectCancellation()
    {
        var listener = new RecordingListener();

        var publisher = new SampleResultPublisher(
            [listener]);

        using var source = new CancellationTokenSource();

        source.Cancel();

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(
            () => publisher.PublishAsync(
                CreateResult(),
                source.Token));

        Assert.HasCount(0, listener.Results);
    }

    [TestMethod]
    public async Task PublishAsync_ShouldStopBeforeNextListenerWhenCancelled()
    {
        using var source = new CancellationTokenSource();

        var first = new RecordingListener(
            () => source.Cancel());

        var second = new RecordingListener();

        var publisher = new SampleResultPublisher(
            [first, second]);

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(
            () => publisher.PublishAsync(
                CreateResult(),
                source.Token));

        Assert.HasCount(1, first.Results);
        Assert.HasCount(0, second.Results);
    }

    [TestMethod]
    public async Task PublishAsync_ShouldPropagateListenerException()
    {
        var next = new RecordingListener();

        var publisher = new SampleResultPublisher(
            [new FailingListener(), next]);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => publisher.PublishAsync(CreateResult()));

        Assert.HasCount(0, next.Results);
    }

    [TestMethod]
    public async Task PublishAsync_ShouldUseListenerSnapshot()
    {
        var original = new RecordingListener();
        var replacement = new RecordingListener();

        var listeners = new List<IResultListener>
        {
            original
        };

        var publisher = new SampleResultPublisher(
            listeners);

        listeners.Clear();
        listeners.Add(replacement);

        await publisher.PublishAsync(CreateResult());

        Assert.HasCount(1, original.Results);
        Assert.HasCount(0, replacement.Results);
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
}
