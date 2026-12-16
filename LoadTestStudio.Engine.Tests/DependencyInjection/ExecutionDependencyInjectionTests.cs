
using LoadTestStudio.Core.Execution;
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Core.Results;
using LoadTestStudio.Engine.DependencyInjection;
using LoadTestStudio.Engine.Execution;
using LoadTestStudio.Engine.Results;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Engine.Tests.DependencyInjection;

[TestClass]
public class ExecutionDependencyInjectionTests
{
    private static ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection();

        services.AddLoadTestEngine();

        return services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateScopes = true,
                ValidateOnBuild = true
            });
    }

    [TestMethod]
    public void Engine_ShouldRegisterExecutionServices()
    {
        using var provider = CreateProvider();

        using var scope = provider.CreateScope();

        Assert.IsNotNull(
            scope.ServiceProvider
                .GetRequiredService<VirtualUserRunner>());

        Assert.IsNotNull(
            scope.ServiceProvider
                .GetRequiredService<SampleResultPublisher>());

        Assert.IsNotNull(
            scope.ServiceProvider
                .GetRequiredService<VirtualUserExecutor>());
    }

    [TestMethod]
    public void Runner_ShouldBeSingleton()
    {
        using var provider = CreateProvider();

        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        Assert.AreSame(
            first.ServiceProvider
                .GetRequiredService<VirtualUserRunner>(),

            second.ServiceProvider
                .GetRequiredService<VirtualUserRunner>());
    }

    [TestMethod]
    public void Publisher_ShouldBeScoped()
    {
        using var provider = CreateProvider();

        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        var firstPublisher = first.ServiceProvider
            .GetRequiredService<SampleResultPublisher>();

        var samePublisher = first.ServiceProvider
            .GetRequiredService<SampleResultPublisher>();

        var secondPublisher = second.ServiceProvider
            .GetRequiredService<SampleResultPublisher>();

        Assert.AreSame(
            firstPublisher,
            samePublisher);

        Assert.AreNotSame(
            firstPublisher,
            secondPublisher);
    }

    [TestMethod]
    public void Executor_ShouldBeScoped()
    {
        using var provider = CreateProvider();

        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        var firstExecutor = first.ServiceProvider
            .GetRequiredService<VirtualUserExecutor>();

        var sameExecutor = first.ServiceProvider
            .GetRequiredService<VirtualUserExecutor>();

        var secondExecutor = second.ServiceProvider
            .GetRequiredService<VirtualUserExecutor>();

        Assert.AreSame(
            firstExecutor,
            sameExecutor);

        Assert.AreNotSame(
            firstExecutor,
            secondExecutor);
    }

    [TestMethod]
    public async Task Publisher_ShouldReceiveRegisteredListeners()
    {
        var listener = new RecordingListener();

        var services = new ServiceCollection();

        services.AddSingleton<IResultListener>(listener);

        services.AddLoadTestEngine();

        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateScopes = true,
                ValidateOnBuild = true
            });

        using var scope = provider.CreateScope();

        var executor = scope.ServiceProvider
            .GetRequiredService<VirtualUserExecutor>();

        var context = new VirtualUserContext(
            1,
            Guid.NewGuid());

        await executor.ExecuteAsync(
            context,
            [new FakeSampler()],
            2);

        Assert.AreEqual(2, listener.ResultCount);
    }

    private sealed class RecordingListener : IResultListener
    {
        public int ResultCount { get; private set; }

        public Task OnSampleCompletedAsync(
            SampleResult result,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ResultCount++;

            return Task.CompletedTask;
        }
    }

    private sealed class FakeSampler : ISampler
    {
        private readonly Guid _id = Guid.NewGuid();

        public Task<SamplerExecutionResult> ExecuteAsync(
            VirtualUserContext context,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var result = new SampleResult(
                samplerId: _id,
                samplerName: "DI Test Sampler",
                threadGroupId: context.ThreadGroupId,
                virtualUserId: context.VirtualUserId,
                iteration: context.Iteration,
                startedAt: DateTimeOffset.UtcNow,
                elapsedTime: TimeSpan.Zero,
                outcome: SampleOutcome.Success,
                responseCode: "200");

            return Task.FromResult(
                new SamplerExecutionResult(result));
        }
    }
}
