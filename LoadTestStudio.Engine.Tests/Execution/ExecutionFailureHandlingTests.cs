
using System.Collections.Concurrent;
using LoadTestStudio.Core.Execution;
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Core.Models;
using LoadTestStudio.Core.Results;
using LoadTestStudio.Engine.DependencyInjection;
using LoadTestStudio.Engine.Execution;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Engine.Tests.Execution;

[TestClass]
public class ExecutionFailureHandlingTests
{
    private static readonly TimeSpan TestTimeout =
        TimeSpan.FromSeconds(10);

    private static ServiceProvider CreateProvider(
        ExecutionProbe probe,
        IResultListener? listener = null)
    {
        var services = new ServiceCollection();

        services.AddSingleton(probe);

        services.AddScoped<ScopedDependency>(
            _ => new ScopedDependency(probe));

        if (listener is not null)
        {
            services.AddSingleton<IResultListener>(listener);
        }

        services.AddLoadTestEngine(registry =>
        {
            registry.Register<TestSamplerElement, ISampler>(
                (element, provider) =>
                    new TestSampler(
                        element,
                        provider.GetRequiredService<ExecutionProbe>(),
                        provider.GetRequiredService<ScopedDependency>()));
        });

        return services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateScopes = true,
                ValidateOnBuild = true
            });
    }

    private static VirtualUserExecutionRequest CreateRequest(
        params TestSamplerElement[] elements)
    {
        return new VirtualUserExecutionRequest(
            Guid.NewGuid(),
            1,
            1,
            elements);
    }

    private static TestSamplerElement CreateElement(
        string name = "Test Sampler",
        bool block = false,
        bool fail = false,
        bool failDisposal = false)
    {
        return new TestSamplerElement
        {
            Name = name,
            BlockExecution = block,
            FailExecution = fail,
            FailDisposal = failDisposal
        };
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldCancelInFlightSampler()
    {
        var probe = new ExecutionProbe();

        await using var provider = CreateProvider(probe);

        var service = provider
            .GetRequiredService<VirtualUserExecutionService>();

        using var source = new CancellationTokenSource();

        var execution = service.ExecuteAsync(
            CreateRequest(CreateElement(block: true)),
            source.Token);

        try
        {
            await probe.Entered.Task.WaitAsync(TestTimeout);

            source.Cancel();

            await Assert.ThrowsAsync<OperationCanceledException>(
                () => execution.WaitAsync(TestTimeout));

            Assert.AreEqual(1, probe.CancelledExecutions);
            Assert.AreEqual(1, probe.DisposedSamplers);
            Assert.AreEqual(1, probe.DisposedDependencies);
        }
        finally
        {
            source.Cancel();
        }
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldStopRemainingSamplersAfterFailure()
    {
        var probe = new ExecutionProbe();

        await using var provider = CreateProvider(probe);

        var service = provider
            .GetRequiredService<VirtualUserExecutionService>();

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => service.ExecuteAsync(
                CreateRequest(
                    CreateElement("First", fail: true),
                    CreateElement("Second"))));

        Assert.AreEqual(1, probe.ExecutionCount);
        Assert.AreEqual(2, probe.DisposedSamplers);
        Assert.AreEqual(1, probe.DisposedDependencies);
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldPreserveOriginalException()
    {
        var probe = new ExecutionProbe();

        await using var provider = CreateProvider(probe);

        var service = provider
            .GetRequiredService<VirtualUserExecutionService>();

        var exception =
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(
                () => service.ExecuteAsync(
                    CreateRequest(
                        CreateElement(fail: true))));

        Assert.AreEqual(
            "Sampler execution failed.",
            exception.Message);
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldReportDisposalFailure()
    {
        var probe = new ExecutionProbe();

        await using var provider = CreateProvider(probe);

        var service = provider
            .GetRequiredService<VirtualUserExecutionService>();

        var exception =
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(
                () => service.ExecuteAsync(
                    CreateRequest(
                        CreateElement(failDisposal: true))));

        Assert.AreEqual(
            "Sampler disposal failed.",
            exception.Message);

        Assert.AreEqual(1, probe.DisposedDependencies);
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldPreserveExecutionAndDisposalFailures()
    {
        var probe = new ExecutionProbe();

        await using var provider = CreateProvider(probe);

        var service = provider
            .GetRequiredService<VirtualUserExecutionService>();

        var exception =
            await Assert.ThrowsExactlyAsync<AggregateException>(
                () => service.ExecuteAsync(
                    CreateRequest(
                        CreateElement(
                            fail: true,
                            failDisposal: true))));

        Assert.HasCount(2, exception.InnerExceptions);

        Assert.AreEqual(
            "Sampler execution failed.",
            exception.InnerExceptions[0].Message);

        Assert.AreEqual(
            "Sampler disposal failed.",
            exception.InnerExceptions[1].Message);

        Assert.AreEqual(1, probe.DisposedDependencies);
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldDisposeAllSamplersAfterDisposalFailure()
    {
        var probe = new ExecutionProbe();

        await using var provider = CreateProvider(probe);

        var service = provider
            .GetRequiredService<VirtualUserExecutionService>();

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => service.ExecuteAsync(
                CreateRequest(
                    CreateElement("First"),
                    CreateElement(
                        "Second",
                        failDisposal: true),
                    CreateElement("Third"))));

        Assert.AreEqual(3, probe.DisposedSamplers);
        Assert.AreEqual(1, probe.DisposedDependencies);
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldDisposeSamplersInReverseOrder()
    {
        var probe = new ExecutionProbe();

        await using var provider = CreateProvider(probe);

        var service = provider
            .GetRequiredService<VirtualUserExecutionService>();

        await service.ExecuteAsync(
            CreateRequest(
                CreateElement("First"),
                CreateElement("Second"),
                CreateElement("Third")));

        CollectionAssert.AreEqual(
            new[] { "Third", "Second", "First" },
            probe.DisposalOrder.ToArray());
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldPreserveScopeDisposalFailure()
    {
        var probe = new ExecutionProbe
        {
            FailDependencyDisposal = true
        };

        await using var provider = CreateProvider(probe);

        var service = provider
            .GetRequiredService<VirtualUserExecutionService>();

        var exception =
            await Assert.ThrowsExactlyAsync<AggregateException>(
                () => service.ExecuteAsync(
                    CreateRequest(
                        CreateElement(fail: true))));

        Assert.HasCount(2, exception.InnerExceptions);

        Assert.AreEqual(
            "Sampler execution failed.",
            exception.InnerExceptions[0].Message);

        Assert.AreEqual(
            "Dependency disposal failed.",
            exception.InnerExceptions[1].Message);
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldDisposeResourcesAfterListenerFailure()
    {
        var probe = new ExecutionProbe();

        await using var provider = CreateProvider(
            probe,
            new FailingListener());

        var service = provider
            .GetRequiredService<VirtualUserExecutionService>();

        var exception =
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(
                () => service.ExecuteAsync(
                    CreateRequest(CreateElement())));

        Assert.AreEqual(
            "Listener failed.",
            exception.Message);

        Assert.AreEqual(1, probe.DisposedSamplers);
        Assert.AreEqual(1, probe.DisposedDependencies);
    }

    [TestMethod]
    public async Task RunAsync_ShouldCancelAllActiveUsers()
    {
        var probe = new ExecutionProbe();

        await using var provider = CreateProvider(probe);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        using var source = new CancellationTokenSource();

        var execution = runner.RunAsync(
            [
                CreateRequest(CreateElement(block: true)),
                CreateRequest(CreateElement(block: true))
            ],
            source.Token);

        try
        {
            await probe.TwoUsersEntered.Task
                .WaitAsync(TestTimeout);

            source.Cancel();

            await Assert.ThrowsAsync<OperationCanceledException>(
                () => execution.WaitAsync(TestTimeout));

            Assert.AreEqual(2, probe.CancelledExecutions);
            Assert.AreEqual(2, probe.DisposedSamplers);
            Assert.AreEqual(2, probe.DisposedDependencies);
        }
        finally
        {
            source.Cancel();
        }
    }

    [TestMethod]
    public async Task RunAsync_ShouldCancelOtherUsersAfterFailure()
    {
        var probe = new ExecutionProbe
        {
            WaitForBlockedUserBeforeFailure = true
        };

        await using var provider = CreateProvider(probe);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        using var source =
            new CancellationTokenSource(TestTimeout);

        var exception =
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(
                () => runner.RunAsync(
                    [
                        CreateRequest(
                            CreateElement(block: true)),

                        CreateRequest(
                            CreateElement(fail: true))
                    ],
                    source.Token).WaitAsync(TestTimeout));

        Assert.AreEqual(
            "Sampler execution failed.",
            exception.Message);

        Assert.AreEqual(1, probe.CancelledExecutions);
        Assert.AreEqual(2, probe.DisposedSamplers);
        Assert.AreEqual(2, probe.DisposedDependencies);
    }

    [TestMethod]
    public async Task ExecuteAsync_ShouldPreserveCancellationAndCleanupFailure()
    {
        var probe = new ExecutionProbe();

        await using var provider = CreateProvider(probe);

        var service = provider
            .GetRequiredService<VirtualUserExecutionService>();

        using var source = new CancellationTokenSource();

        var execution = service.ExecuteAsync(
            CreateRequest(
                CreateElement(
                    block: true,
                    failDisposal: true)),
            source.Token);

        try
        {
            await probe.Entered.Task.WaitAsync(TestTimeout);

            source.Cancel();

            var exception =
                await Assert.ThrowsExactlyAsync<AggregateException>(
                    () => execution.WaitAsync(TestTimeout));

            Assert.HasCount(2, exception.InnerExceptions);

            Assert.IsTrue(
                exception.InnerExceptions[0]
                    is OperationCanceledException);

            Assert.AreEqual(
                "Sampler disposal failed.",
                exception.InnerExceptions[1].Message);

            Assert.AreEqual(1, probe.DisposedDependencies);
        }
        finally
        {
            source.Cancel();
        }
    }


    private sealed class TestSamplerElement :
        TestElement,
        ISamplerConfigurationSnapshot
    {
        public bool BlockExecution { get; init; }

        public bool FailExecution { get; init; }

        public bool FailDisposal { get; init; }

        public TestElement CreateSnapshot()
        {
            return new TestSamplerElement
            {
                Id = Id,
                Name = Name,
                Enabled = Enabled,
                BlockExecution = BlockExecution,
                FailExecution = FailExecution,
                FailDisposal = FailDisposal
            };
        }
    }
    private sealed class ExecutionProbe
    {
        public int ExecutionCount;

        public int CancelledExecutions;

        public int DisposedSamplers;

        public int DisposedDependencies;

        public bool FailDependencyDisposal { get; init; }

        public bool WaitForBlockedUserBeforeFailure { get; init; }

        public ConcurrentQueue<string> DisposalOrder
        { get; } = new();

        public TaskCompletionSource<bool> Entered
        { get; } = new(
                TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource<bool> TwoUsersEntered
        { get; } = new(
                TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource<bool> BlockedUserEntered
        { get; } = new(
                TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private sealed class ScopedDependency : IDisposable
    {
        private readonly ExecutionProbe _probe;

        public ScopedDependency(ExecutionProbe probe)
        {
            _probe = probe;
        }

        public void Dispose()
        {
            Interlocked.Increment(
                ref _probe.DisposedDependencies);

            if (_probe.FailDependencyDisposal)
            {
                throw new InvalidOperationException(
                    "Dependency disposal failed.");
            }
        }
    }

    private sealed class TestSampler :
        ISampler,
        IAsyncDisposable
    {
        private readonly TestSamplerElement _element;

        private readonly ExecutionProbe _probe;

        private readonly ScopedDependency _dependency;

        public TestSampler(
            TestSamplerElement element,
            ExecutionProbe probe,
            ScopedDependency dependency)
        {
            _element = element;
            _probe = probe;
            _dependency = dependency;
        }

        public async Task<SamplerExecutionResult> ExecuteAsync(
            VirtualUserContext context,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var count = Interlocked.Increment(
                ref _probe.ExecutionCount);

            _probe.Entered.TrySetResult(true);

            if (count >= 2)
            {
                _probe.TwoUsersEntered.TrySetResult(true);
            }

            try
            {
                if (_element.BlockExecution)
                {
                    _probe.BlockedUserEntered.TrySetResult(true);

                    await Task.Delay(
                        Timeout.InfiniteTimeSpan,
                        cancellationToken);
                }

                if (_element.FailExecution)
                {
                    if (_probe.WaitForBlockedUserBeforeFailure)
                    {
                        await _probe.BlockedUserEntered.Task
                            .WaitAsync(cancellationToken);
                    }

                    throw new InvalidOperationException(
                        "Sampler execution failed.");
                }

                var result = new SampleResult(
                    samplerId: _element.Id,
                    samplerName: _element.Name,
                    threadGroupId: context.ThreadGroupId,
                    virtualUserId: context.VirtualUserId,
                    iteration: context.Iteration,
                    startedAt: DateTimeOffset.UtcNow,
                    elapsedTime: TimeSpan.Zero,
                    outcome: SampleOutcome.Success,
                    responseCode: "200");

                return new SamplerExecutionResult(result);
            }
            catch (OperationCanceledException)
            {
                Interlocked.Increment(
                    ref _probe.CancelledExecutions);

                throw;
            }
        }

        public ValueTask DisposeAsync()
        {
            Interlocked.Increment(
                ref _probe.DisposedSamplers);

            _probe.DisposalOrder.Enqueue(
                _element.Name);

            if (_element.FailDisposal)
            {
                throw new InvalidOperationException(
                    "Sampler disposal failed.");
            }

            return ValueTask.CompletedTask;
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
