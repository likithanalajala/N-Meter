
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
public class ConcurrentVirtualUserRunnerTests
{
    private static readonly TimeSpan TestTimeout =
        TimeSpan.FromSeconds(10);

    private static ServiceProvider CreateProvider(
        RecordingListener listener,
        ExecutionProbe probe,
        Func<TestSamplerElement, IServiceProvider, ISampler>?
            factory = null)
    {
        var services = new ServiceCollection();

        services.AddSingleton<IResultListener>(listener);
        services.AddSingleton(probe);

        services.AddScoped<ScopedDependency>(
            _ => new ScopedDependency(probe));

        services.AddLoadTestEngine(registry =>
        {
            registry.Register<TestSamplerElement, ISampler>(
                factory ?? ((element, provider) =>
                    new TestSampler(
                        element,
                        provider.GetRequiredService<ExecutionProbe>(),
                        provider.GetRequiredService<ScopedDependency>())));
        });

        return services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateScopes = true,
                ValidateOnBuild = true
            });
    }

    private static TestSamplerElement CreateElement(
        string name = "Test Sampler")
    {
        return new TestSamplerElement
        {
            Name = name
        };
    }

    private static VirtualUserExecutionRequest[] CreateRequests(
        int userCount,
        int loopCount = 1,
        IReadOnlyList<TestElement>? elements = null)
    {
        var groupId = Guid.NewGuid();

        elements ??= new TestElement[]
        {
            CreateElement()
        };

        return Enumerable.Range(1, userCount)
            .Select(userId =>
                new VirtualUserExecutionRequest(
                    groupId,
                    userId,
                    loopCount,
                    elements))
            .ToArray();
    }

    [TestMethod]
    public async Task RunAsync_ShouldExecuteAllUsers()
    {
        var listener = new RecordingListener();
        var probe = new ExecutionProbe();

        await using var provider =
            CreateProvider(listener, probe);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        await runner.RunAsync(
            CreateRequests(10, 3));

        Assert.HasCount(30, listener.Results);

        Assert.AreEqual(
            10,
            listener.Results
                .Select(result => result.VirtualUserId)
                .Distinct()
                .Count());
    }

    [TestMethod]
    public async Task RunAsync_ShouldExecuteUsersConcurrently()
    {
        var listener = new RecordingListener();

        var probe = new ExecutionProbe
        {
            BlockExecution = true
        };

        await using var provider =
            CreateProvider(listener, probe);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        var execution = runner.RunAsync(
            CreateRequests(2));

        try
        {
            await probe.TwoUsersEntered.Task
                .WaitAsync(TestTimeout);

            Assert.IsFalse(execution.IsCompleted);
            Assert.IsTrue(probe.ActiveExecutions >= 2);
        }
        finally
        {
            probe.Release.TrySetResult(true);

            await execution.WaitAsync(TestTimeout);
        }

        Assert.HasCount(2, listener.Results);
    }

    [TestMethod]
    public async Task RunAsync_ShouldIsolateUserVariables()
    {
        var listener = new RecordingListener();
        var probe = new ExecutionProbe();

        await using var provider =
            CreateProvider(listener, probe);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        await runner.RunAsync(
            CreateRequests(10, 3));

        Assert.HasCount(30, probe.Observations);

        foreach (var observation in probe.Observations)
        {
            Assert.AreEqual(
                observation.UserId.ToString(),
                observation.VariableValue);
        }
    }

    [TestMethod]
    public async Task RunAsync_ShouldCreateIndependentContexts()
    {
        var listener = new RecordingListener();
        var probe = new ExecutionProbe();

        await using var provider =
            CreateProvider(listener, probe);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        await runner.RunAsync(
            CreateRequests(5, 3));

        var contexts = probe.Observations
            .Select(item => item.Context)
            .Distinct()
            .ToArray();

        Assert.HasCount(5, contexts);

        foreach (var context in contexts)
        {
            Assert.AreEqual(3L, context.Iteration);
        }
    }

    [TestMethod]
    public async Task RunAsync_ShouldCreateIndependentSamplerInstances()
    {
        var listener = new RecordingListener();
        var probe = new ExecutionProbe();

        await using var provider =
            CreateProvider(listener, probe);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        await runner.RunAsync(
            CreateRequests(5, 3));

        Assert.AreEqual(
            5,
            probe.Observations
                .Select(item => item.SamplerInstanceId)
                .Distinct()
                .Count());

        foreach (var group in probe.Observations
            .GroupBy(item => item.UserId))
        {
            Assert.AreEqual(
                1,
                group.Select(item => item.SamplerInstanceId)
                    .Distinct()
                    .Count());
        }
    }

    [TestMethod]
    public async Task RunAsync_ShouldCreateIndependentDependencyScopes()
    {
        var listener = new RecordingListener();
        var probe = new ExecutionProbe();

        await using var provider =
            CreateProvider(listener, probe);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        await runner.RunAsync(
            CreateRequests(
                5,
                2,
                [CreateElement("First"),
                 CreateElement("Second")]));

        Assert.AreEqual(
            5,
            probe.Observations
                .Select(item => item.DependencyId)
                .Distinct()
                .Count());

        foreach (var group in probe.Observations
            .GroupBy(item => item.UserId))
        {
            Assert.AreEqual(
                1,
                group.Select(item => item.DependencyId)
                    .Distinct()
                    .Count());
        }
    }

    [TestMethod]
    public async Task RunAsync_ShouldPreserveSamplerOrderPerUser()
    {
        var listener = new RecordingListener();
        var probe = new ExecutionProbe();

        await using var provider =
            CreateProvider(listener, probe);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        await runner.RunAsync(
            CreateRequests(
                5,
                2,
                [CreateElement("Login"),
                 CreateElement("Get Employees")]));

        string[] expected =
        [
            "Login",
            "Get Employees",
            "Login",
            "Get Employees"
        ];

        foreach (var group in listener.Results
            .GroupBy(result => result.VirtualUserId))
        {
            CollectionAssert.AreEqual(
                expected,
                group.Select(result => result.SamplerName)
                    .ToArray());
        }
    }

    [TestMethod]
    public async Task RunAsync_ShouldDisposeSamplers()
    {
        var listener = new RecordingListener();
        var probe = new ExecutionProbe();

        await using var provider =
            CreateProvider(listener, probe);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        await runner.RunAsync(
            CreateRequests(5));

        Assert.AreEqual(5, probe.DisposedSamplers);
    }

    [TestMethod]
    public async Task RunAsync_ShouldDisposeScopedDependencies()
    {
        var listener = new RecordingListener();
        var probe = new ExecutionProbe();

        await using var provider =
            CreateProvider(listener, probe);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        await runner.RunAsync(
            CreateRequests(5));

        Assert.AreEqual(5, probe.DisposedDependencies);
    }

    [TestMethod]
    public async Task RunAsync_ShouldSerializeSharedListenerCalls()
    {
        var listener = new RecordingListener();
        var probe = new ExecutionProbe();

        await using var provider =
            CreateProvider(listener, probe);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        await runner.RunAsync(
            CreateRequests(20, 3));

        Assert.HasCount(60, listener.Results);
        Assert.AreEqual(0, listener.ConcurrentCalls);
    }

    [TestMethod]
    public async Task RunAsync_ShouldSkipDisabledSamplers()
    {
        var listener = new RecordingListener();
        var probe = new ExecutionProbe();

        var disabled = CreateElement("Disabled");
        disabled.Enabled = false;

        await using var provider =
            CreateProvider(listener, probe);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        await runner.RunAsync(
            CreateRequests(
                3,
                2,
                [disabled, CreateElement("Enabled")]));

        Assert.HasCount(6, listener.Results);

        Assert.IsTrue(
            listener.Results.All(result =>
                result.SamplerName == "Enabled"));
    }

    [TestMethod]
    public async Task RunAsync_ShouldRejectDuplicateUserIdentities()
    {
        var listener = new RecordingListener();
        var probe = new ExecutionProbe();

        await using var provider =
            CreateProvider(listener, probe);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        var request = CreateRequests(1)[0];

        await Assert.ThrowsExactlyAsync<ArgumentException>(
            () => runner.RunAsync([request, request]));

        Assert.HasCount(0, listener.Results);
        Assert.HasCount(0, probe.Observations);
    }

    [TestMethod]
    public async Task RunAsync_ShouldAllowSameUserIdInDifferentGroups()
    {
        var listener = new RecordingListener();
        var probe = new ExecutionProbe();

        await using var provider =
            CreateProvider(listener, probe);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        var first = CreateRequests(1)[0];
        var second = CreateRequests(1)[0];

        await runner.RunAsync([first, second]);

        Assert.HasCount(2, listener.Results);

        Assert.AreEqual(
            2,
            listener.Results
                .Select(result => result.ThreadGroupId)
                .Distinct()
                .Count());
    }

    [TestMethod]
    public async Task RunAsync_ShouldRejectNullRequests()
    {
        var listener = new RecordingListener();
        var probe = new ExecutionProbe();

        await using var provider =
            CreateProvider(listener, probe);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        await Assert.ThrowsExactlyAsync<ArgumentNullException>(
            () => runner.RunAsync(null!));
    }

    [TestMethod]
    public async Task RunAsync_ShouldRejectNullRequest()
    {
        var listener = new RecordingListener();
        var probe = new ExecutionProbe();

        await using var provider =
            CreateProvider(listener, probe);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        await Assert.ThrowsExactlyAsync<ArgumentException>(
            () => runner.RunAsync([null!]));
    }

    [TestMethod]
    public async Task RunAsync_ShouldAllowEmptyRequests()
    {
        var listener = new RecordingListener();
        var probe = new ExecutionProbe();

        await using var provider =
            CreateProvider(listener, probe);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        await runner.RunAsync([]);

        Assert.HasCount(0, listener.Results);
    }

    [TestMethod]
    public async Task RunAsync_ShouldRespectPreCancellation()
    {
        var listener = new RecordingListener();
        var probe = new ExecutionProbe();

        await using var provider =
            CreateProvider(listener, probe);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        using var source = new CancellationTokenSource();

        source.Cancel();

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(
            () => runner.RunAsync(
                CreateRequests(5),
                source.Token));

        Assert.HasCount(0, listener.Results);
        Assert.HasCount(0, probe.Observations);
    }

    [TestMethod]
    public async Task RunAsync_ShouldDisposeResourcesAfterSamplerFailure()
    {
        var listener = new RecordingListener();

        var probe = new ExecutionProbe
        {
            ThrowOnExecution = true
        };

        await using var provider =
            CreateProvider(listener, probe);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => runner.RunAsync(CreateRequests(1)));

        Assert.AreEqual(1, probe.DisposedSamplers);
        Assert.AreEqual(1, probe.DisposedDependencies);
    }

    [TestMethod]
    public async Task RunAsync_ShouldDisposePreviouslyCreatedSamplers()
    {
        var listener = new RecordingListener();
        var probe = new ExecutionProbe();

        await using var provider = CreateProvider(
            listener,
            probe,
            (element, services) =>
            {
                if (element.Name == "Fail")
                {
                    throw new InvalidOperationException(
                        "Factory failed.");
                }

                return new TestSampler(
                    element,
                    services.GetRequiredService<ExecutionProbe>(),
                    services.GetRequiredService<ScopedDependency>());
            });

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => runner.RunAsync(
                CreateRequests(
                    1,
                    1,
                    [CreateElement("First"),
                     CreateElement("Fail")])));

        Assert.AreEqual(1, probe.DisposedSamplers);
        Assert.AreEqual(1, probe.DisposedDependencies);
        Assert.HasCount(0, listener.Results);
    }


    private sealed class TestSamplerElement :
        TestElement,
        ISamplerConfigurationSnapshot
    {
        public TestElement CreateSnapshot()
        {
            return new TestSamplerElement
            {
                Id = Id,
                Name = Name,
                Enabled = Enabled
            };
        }
    }

    private sealed record Observation(
        int UserId,
        string? VariableValue,
        Guid SamplerInstanceId,
        Guid DependencyId,
        VirtualUserContext Context);

    private sealed class ExecutionProbe
    {
        public ConcurrentBag<Observation> Observations
        { get; } = new();

        public TaskCompletionSource<bool> TwoUsersEntered
        { get; } = new(
                TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource<bool> Release
        { get; } = new(
                TaskCreationOptions.RunContinuationsAsynchronously);

        public bool BlockExecution { get; init; }

        public bool ThrowOnExecution { get; init; }

        public int ActiveExecutions;
        public int DisposedSamplers;
        public int DisposedDependencies;
    }

    private sealed class ScopedDependency : IDisposable
    {
        private readonly ExecutionProbe _probe;

        public Guid Id { get; } = Guid.NewGuid();

        public ScopedDependency(ExecutionProbe probe)
        {
            _probe = probe;
        }

        public void Dispose()
        {
            Interlocked.Increment(
                ref _probe.DisposedDependencies);
        }
    }

    private sealed class TestSampler :
        ISampler,
        IAsyncDisposable
    {
        private readonly TestSamplerElement _element;
        private readonly ExecutionProbe _probe;
        private readonly ScopedDependency _dependency;

        private readonly Guid _instanceId = Guid.NewGuid();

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

            var active = Interlocked.Increment(
                ref _probe.ActiveExecutions);

            try
            {
                if (active >= 2)
                {
                    _probe.TwoUsersEntered.TrySetResult(true);
                }

                if (context.Iteration == 1)
                {
                    context.SetVariable(
                        "Owner",
                        context.VirtualUserId.ToString());
                }

                await Task.Yield();

                if (_probe.BlockExecution)
                {
                    await _probe.Release.Task.WaitAsync(
                        cancellationToken);
                }

                if (_probe.ThrowOnExecution)
                {
                    throw new InvalidOperationException(
                        "Sampler failed.");
                }

                _probe.Observations.Add(
                    new Observation(
                        context.VirtualUserId,
                        context.GetVariable("Owner"),
                        _instanceId,
                        _dependency.Id,
                        context));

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
            finally
            {
                Interlocked.Decrement(
                    ref _probe.ActiveExecutions);
            }
        }

        public ValueTask DisposeAsync()
        {
            Interlocked.Increment(
                ref _probe.DisposedSamplers);

            return ValueTask.CompletedTask;
        }
    }

    private sealed class RecordingListener : IResultListener
    {
        private int _activeCalls;

        public int ConcurrentCalls;

        public ConcurrentQueue<SampleResult> Results
        { get; } = new();

        public async Task OnSampleCompletedAsync(
            SampleResult result,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var active = Interlocked.Increment(
                ref _activeCalls);

            try
            {
                if (active > 1)
                {
                    Interlocked.Increment(
                        ref ConcurrentCalls);
                }

                await Task.Yield();

                Results.Enqueue(result);
            }
            finally
            {
                Interlocked.Decrement(
                    ref _activeCalls);
            }
        }
    }
}
