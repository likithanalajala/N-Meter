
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
public class VirtualUserIntegrationTests
{
    private static ServiceProvider CreateProvider(
        RecordingListener listener,
        Func<IntegrationElement, IServiceProvider, ISampler>?
            factory = null)
    {
        var services = new ServiceCollection();

        services.AddSingleton<IResultListener>(listener);

        services.AddLoadTestEngine(registry =>
        {
            registry.Register<IntegrationElement, ISampler>(
                factory ?? ((element, _) =>
                    new IntegrationSampler(element)));
        });

        return services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateScopes = true,
                ValidateOnBuild = true
            });
    }

    private static IntegrationElement CreateElement(
        string name = "Integration Sampler")
    {
        return new IntegrationElement
        {
            Name = name
        };
    }

    private static VirtualUserExecutionRequest CreateRequest(
        int userId,
        Guid groupId,
        int loops,
        params IntegrationElement[] elements)
    {
        return new VirtualUserExecutionRequest(
            groupId,
            userId,
            loops,
            elements);
    }

    [TestMethod]
    public async Task Engine_ShouldExecuteCompleteMultiUserScenario()
    {
        var listener = new RecordingListener();

        await using var provider = CreateProvider(listener);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        var groupId = Guid.NewGuid();

        var login = CreateElement("Login");
        var employees = CreateElement("Get Employees");

        var requests = Enumerable.Range(1, 50)
            .Select(userId =>
                CreateRequest(
                    userId,
                    groupId,
                    5,
                    login,
                    employees))
            .ToArray();

        await runner.RunAsync(requests)
            .WaitAsync(TimeSpan.FromSeconds(15));

        Assert.HasCount(500, listener.Results);

        Assert.AreEqual(
            50,
            listener.Results
                .Select(result => result.VirtualUserId)
                .Distinct()
                .Count());

        Assert.IsTrue(
            listener.Results.All(result =>
                result.ThreadGroupId == groupId &&
                result.IsSuccess));

        foreach (var group in listener.Results
            .GroupBy(result => result.VirtualUserId))
        {
            Assert.HasCount(10, group.ToArray());

            for (var iteration = 1;
                 iteration <= 5;
                 iteration++)
            {
                var samples = group
                    .Where(result =>
                        result.Iteration == iteration)
                    .ToArray();

                Assert.HasCount(2, samples);

                Assert.AreEqual(
                    "Login",
                    samples[0].SamplerName);

                Assert.AreEqual(
                    "Get Employees",
                    samples[1].SamplerName);
            }
        }
    }

    [TestMethod]
    public async Task Engine_ShouldRejectSharedSamplerAcrossExecutions()
    {
        var listener = new RecordingListener();

        var element = CreateElement();

        var sharedSampler =
            new IntegrationSampler(element);

        await using var provider = CreateProvider(
            listener,
            (_, _) => sharedSampler);

        var service = provider
            .GetRequiredService<VirtualUserExecutionService>();

        var groupId = Guid.NewGuid();

        await service.ExecuteAsync(
            CreateRequest(1, groupId, 1, element));

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => service.ExecuteAsync(
                CreateRequest(2, groupId, 1, element)));

        Assert.AreEqual(1, sharedSampler.ExecutionCount);
        Assert.AreEqual(1, sharedSampler.DisposalCount);
    }

    [TestMethod]
    public async Task Engine_ShouldRejectSharedSamplerWithinUser()
    {
        var listener = new RecordingListener();

        var first = CreateElement("First");
        var second = CreateElement("Second");

        var sharedSampler =
            new IntegrationSampler(first);

        await using var provider = CreateProvider(
            listener,
            (_, _) => sharedSampler);

        var service = provider
            .GetRequiredService<VirtualUserExecutionService>();

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => service.ExecuteAsync(
                CreateRequest(
                    1,
                    Guid.NewGuid(),
                    1,
                    first,
                    second)));

        Assert.AreEqual(0, sharedSampler.ExecutionCount);
        Assert.AreEqual(1, sharedSampler.DisposalCount);
    }

    [TestMethod]
    public async Task Engine_ShouldProtectConfigurationAfterRequestCreation()
    {
        var listener = new RecordingListener();

        await using var provider = CreateProvider(listener);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        var element = CreateElement("Original");

        var request = CreateRequest(
            1,
            Guid.NewGuid(),
            3,
            element);

        element.Name = "Modified";
        element.Enabled = false;

        await runner.RunAsync([request]);

        Assert.HasCount(3, listener.Results);

        Assert.IsTrue(
            listener.Results.All(result =>
                result.SamplerName == "Original"));
    }

    [TestMethod]
    public async Task Engine_ShouldAllowIndependentRepeatedRuns()
    {
        var listener = new RecordingListener();

        await using var provider = CreateProvider(listener);

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        var request = CreateRequest(
            1,
            Guid.NewGuid(),
            2,
            CreateElement());

        await runner.RunAsync([request]);

        await runner.RunAsync([request]);

        Assert.HasCount(4, listener.Results);

        CollectionAssert.AreEqual(
            new long[] { 1, 2, 1, 2 },
            listener.Results
                .Select(result => result.Iteration)
                .ToArray());
    }

    [TestMethod]
    public async Task Engine_ShouldRejectUnregisteredSampler()
    {
        var listener = new RecordingListener();

        var services = new ServiceCollection();

        services.AddSingleton<IResultListener>(listener);

        services.AddLoadTestEngine();

        await using var provider =
            services.BuildServiceProvider(
                new ServiceProviderOptions
                {
                    ValidateScopes = true,
                    ValidateOnBuild = true
                });

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        var request = CreateRequest(
            1,
            Guid.NewGuid(),
            1,
            CreateElement());

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => runner.RunAsync([request]));

        Assert.HasCount(0, listener.Results);
    }

    [TestMethod]
    public void OwnershipTracker_ShouldBeSingleton()
    {
        var listener = new RecordingListener();

        using var provider = CreateProvider(listener);

        using var firstScope = provider.CreateScope();
        using var secondScope = provider.CreateScope();

        Assert.AreSame(
            firstScope.ServiceProvider
                .GetRequiredService<SamplerOwnershipTracker>(),

            secondScope.ServiceProvider
                .GetRequiredService<SamplerOwnershipTracker>());
    }

    [TestMethod]
    public async Task Engine_ShouldIsolateGlobalVariables()
    {
        var listener = new RecordingListener();

        var observations =
            new ConcurrentBag<string?>();

        await using var provider = CreateProvider(
            listener,
            (element, _) => new IntegrationSampler(
                element,
                context =>
                {
                    observations.Add(
                        context.GetVariable("Token"));

                    context.SetVariable(
                        "Token",
                        context.VirtualUserId.ToString());
                }));

        var runner = provider
            .GetRequiredService<ConcurrentVirtualUserRunner>();

        var variables = new Dictionary<string, string>
        {
            ["Token"] = "Original"
        };

        var groupId = Guid.NewGuid();
        var element = CreateElement();

        var requests = Enumerable.Range(1, 10)
            .Select(userId =>
                new VirtualUserExecutionRequest(
                    groupId,
                    userId,
                    1,
                    [element],
                    variables))
            .ToArray();

        await runner.RunAsync(requests);

        Assert.HasCount(10, observations);

        Assert.IsTrue(
            observations.All(value =>
                value == "Original"));

        Assert.AreEqual(
            "Original",
            variables["Token"]);
    }

    private sealed class IntegrationElement :
        TestElement,
        ISamplerConfigurationSnapshot
    {
        public TestElement CreateSnapshot()
        {
            return new IntegrationElement
            {
                Id = Id,
                Name = Name,
                Enabled = Enabled
            };
        }
    }

    private sealed class IntegrationSampler :
        ISampler,
        IDisposable
    {
        private readonly IntegrationElement _element;

        private readonly Action<VirtualUserContext>?
            _onExecute;

        public int ExecutionCount { get; private set; }

        public int DisposalCount { get; private set; }

        public IntegrationSampler(
            IntegrationElement element,
            Action<VirtualUserContext>? onExecute = null)
        {
            _element = element;
            _onExecute = onExecute;
        }

        public async Task<SamplerExecutionResult> ExecuteAsync(
            VirtualUserContext context,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ExecutionCount++;

            _onExecute?.Invoke(context);

            await Task.Yield();

            cancellationToken.ThrowIfCancellationRequested();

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

        public void Dispose()
        {
            DisposalCount++;
        }
    }

    private sealed class RecordingListener : IResultListener
    {
        public ConcurrentQueue<SampleResult> Results
        { get; } = new();

        public Task OnSampleCompletedAsync(
            SampleResult result,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            Results.Enqueue(result);

            return Task.CompletedTask;
        }
    }
}