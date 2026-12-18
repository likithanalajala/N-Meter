
using System.Collections.Concurrent;
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Core.Models;
using LoadTestStudio.Core.Results;
using LoadTestStudio.Engine.DependencyInjection;
using LoadTestStudio.Engine.Execution;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Engine.Tests.Execution;

[TestClass]
public class ThreadGroupSchedulerTests
{
    private static ServiceProvider CreateProvider(
        ConcurrentBag<int> startedUsers,
        ConcurrentBag<long> iterations)
    {
        var services = new ServiceCollection();

        services.AddLoadTestEngine(registry =>
        {
            registry.Register<TestSamplerElement, ISampler>(
                (element, _) =>
                    new TestSampler(element, startedUsers, iterations));
        });

        return services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateScopes = true,
                ValidateOnBuild = true
            });
    }

    private static ThreadGroup CreateGroup(
        int users = 3,
        int rampUp = 0,
        int loops = 1)
    {
        return new ThreadGroup
        {
            Name = "Test Thread Group",
            VirtualUsers = users,
            RampUpSeconds = rampUp,
            LoopCount = loops
        };
    }

    private static TestSamplerElement CreateElement()
    {
        return new TestSamplerElement
        {
            Name = "Test Sampler"
        };
    }

    [TestMethod]
    public async Task RunAsync_ShouldExecuteConfiguredUserCount()
    {
        var started = new ConcurrentBag<int>();
        var iterations = new ConcurrentBag<long>();

        await using var provider = CreateProvider(started, iterations);

        var scheduler = provider.GetRequiredService<ThreadGroupScheduler>();

        await scheduler.RunAsync(CreateGroup(users: 5), [CreateElement()]);

        Assert.HasCount(5, started);
        Assert.AreEqual(5, started.Distinct().Count());
    }

    [TestMethod]
    public async Task RunAsync_ShouldExecuteConfiguredLoopCount()
    {
        var started = new ConcurrentBag<int>();
        var iterations = new ConcurrentBag<long>();

        await using var provider = CreateProvider(started, iterations);

        var scheduler = provider.GetRequiredService<ThreadGroupScheduler>();

        await scheduler.RunAsync(
            CreateGroup(users: 3, loops: 4),
            [CreateElement()]);

        Assert.HasCount(12, iterations);
    }

    [TestMethod]
    public async Task RunAsync_ShouldPreserveUserIdentity()
    {
        var started = new ConcurrentBag<int>();
        var iterations = new ConcurrentBag<long>();

        await using var provider = CreateProvider(started, iterations);

        var scheduler = provider.GetRequiredService<ThreadGroupScheduler>();

        await scheduler.RunAsync(CreateGroup(users: 4), [CreateElement()]);

        CollectionAssert.AreEquivalent(
            new[] { 1, 2, 3, 4 },
            started.ToArray());
    }

    [TestMethod]
    public async Task RunAsync_ShouldPreserveIterationNumbers()
    {
        var started = new ConcurrentBag<int>();
        var iterations = new ConcurrentBag<long>();

        await using var provider = CreateProvider(started, iterations);

        var scheduler = provider.GetRequiredService<ThreadGroupScheduler>();

        await scheduler.RunAsync(
            CreateGroup(users: 2, loops: 3),
            [CreateElement()]);

        CollectionAssert.AreEquivalent(
            new long[] { 1, 2, 3, 1, 2, 3 },
            iterations.ToArray());
    }

    [TestMethod]
    public async Task RunAsync_ShouldAllowZeroRampUp()
    {
        var started = new ConcurrentBag<int>();
        var iterations = new ConcurrentBag<long>();

        await using var provider = CreateProvider(started, iterations);

        var scheduler = provider.GetRequiredService<ThreadGroupScheduler>();

        await scheduler.RunAsync(
            CreateGroup(users: 4, rampUp: 0),
            [CreateElement()]);

        Assert.HasCount(4, started);
    }

    [TestMethod]
    public async Task RunAsync_ShouldAcceptSingleUser()
    {
        var started = new ConcurrentBag<int>();
        var iterations = new ConcurrentBag<long>();

        await using var provider = CreateProvider(started, iterations);

        var scheduler = provider.GetRequiredService<ThreadGroupScheduler>();

        await scheduler.RunAsync(
            CreateGroup(users: 1, rampUp: 10),
            [CreateElement()]);

        Assert.HasCount(1, started);
    }

    [TestMethod]
    public async Task RunAsync_ShouldRejectNullThreadGroup()
    {
        var started = new ConcurrentBag<int>();
        var iterations = new ConcurrentBag<long>();

        await using var provider = CreateProvider(started, iterations);

        var scheduler = provider.GetRequiredService<ThreadGroupScheduler>();

        await Assert.ThrowsExactlyAsync<ArgumentNullException>(
            () => scheduler.RunAsync(null!, [CreateElement()]));
    }

    [TestMethod]
    public async Task RunAsync_ShouldRejectNullSamplerCollection()
    {
        var started = new ConcurrentBag<int>();
        var iterations = new ConcurrentBag<long>();

        await using var provider = CreateProvider(started, iterations);

        var scheduler = provider.GetRequiredService<ThreadGroupScheduler>();

        await Assert.ThrowsExactlyAsync<ArgumentNullException>(
            () => scheduler.RunAsync(CreateGroup(), null!));
    }

    [TestMethod]
    public async Task RunAsync_ShouldRejectInvalidUserCount()
    {
        var started = new ConcurrentBag<int>();
        var iterations = new ConcurrentBag<long>();

        await using var provider = CreateProvider(started, iterations);

        var scheduler = provider.GetRequiredService<ThreadGroupScheduler>();

        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(
            () => scheduler.RunAsync(
                CreateGroup(users: 0),
                [CreateElement()]));
    }

    [TestMethod]
    public async Task RunAsync_ShouldRejectNegativeRampUp()
    {
        var started = new ConcurrentBag<int>();
        var iterations = new ConcurrentBag<long>();

        await using var provider = CreateProvider(started, iterations);

        var scheduler = provider.GetRequiredService<ThreadGroupScheduler>();

        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(
            () => scheduler.RunAsync(
                CreateGroup(rampUp: -1),
                [CreateElement()]));
    }

    [TestMethod]
    public async Task RunAsync_ShouldRejectInvalidLoopCount()
    {
        var started = new ConcurrentBag<int>();
        var iterations = new ConcurrentBag<long>();

        await using var provider = CreateProvider(started, iterations);

        var scheduler = provider.GetRequiredService<ThreadGroupScheduler>();

        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(
            () => scheduler.RunAsync(
                CreateGroup(loops: 0),
                [CreateElement()]));
    }

    [TestMethod]
    public async Task RunAsync_ShouldRespectCancellation()
    {
        var started = new ConcurrentBag<int>();
        var iterations = new ConcurrentBag<long>();

        await using var provider = CreateProvider(started, iterations);

        var scheduler = provider.GetRequiredService<ThreadGroupScheduler>();

        using var source = new CancellationTokenSource();
        source.Cancel();

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(
            () => scheduler.RunAsync(
                CreateGroup(),
                [CreateElement()],
                cancellationToken: source.Token));

        Assert.AreEqual(0, started.Count);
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

    private sealed class TestSampler : ISampler
    {
        private readonly TestSamplerElement _element;
        private readonly ConcurrentBag<int> _startedUsers;
        private readonly ConcurrentBag<long> _iterations;

        public TestSampler(
            TestSamplerElement element,
            ConcurrentBag<int> startedUsers,
            ConcurrentBag<long> iterations)
        {
            _element = element;
            _startedUsers = startedUsers;
            _iterations = iterations;
        }

        public Task<SamplerExecutionResult> ExecuteAsync(
            LoadTestStudio.Core.Execution.VirtualUserContext context,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            _startedUsers.Add(context.VirtualUserId);
            _iterations.Add(context.Iteration);

            var result = new SampleResult(
                _element.Id,
                _element.Name,
                context.ThreadGroupId,
                context.VirtualUserId,
                context.Iteration,
                DateTimeOffset.UtcNow,
                TimeSpan.Zero,
                SampleOutcome.Success,
                "200");

            return Task.FromResult(
                new SamplerExecutionResult(result));
        }
    }
}
