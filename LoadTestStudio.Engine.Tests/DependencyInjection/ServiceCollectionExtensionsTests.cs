
using LoadTestStudio.Core.Components;
using LoadTestStudio.Core.Execution;
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Engine.Components;
using LoadTestStudio.Engine.DependencyInjection;
using LoadTestStudio.Engine.Tests.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Engine.Tests.DependencyInjection;

[TestClass]
public class ServiceCollectionExtensionsTests
{
    private static ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection();

        services.AddScoped<FakeDependency>();

        services.AddLoadTestEngine(registry =>
        {
            registry.Register<FakeSamplerElement, ISampler>(
                (element, provider) => new FakeSampler(
                    element,
                    provider.GetRequiredService<FakeDependency>()));
        });

        return services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateScopes = true,
                ValidateOnBuild = true
            });
    }

    [TestMethod]
    public void AddLoadTestEngine_ShouldRegisterRequiredServices()
    {
        using var provider = CreateProvider();
        using var scope = provider.CreateScope();

        var registry = scope.ServiceProvider
            .GetRequiredService<IComponentRegistry>();

        var resolver = scope.ServiceProvider
            .GetRequiredService<IComponentResolver>();

        Assert.IsInstanceOfType<ComponentRegistry>(registry);
        Assert.IsInstanceOfType<ComponentResolver>(resolver);
    }

    [TestMethod]
    public void Registry_ShouldBeSingleton()
    {
        using var provider = CreateProvider();

        using var firstScope = provider.CreateScope();
        using var secondScope = provider.CreateScope();

        var first = firstScope.ServiceProvider
            .GetRequiredService<IComponentRegistry>();

        var second = secondScope.ServiceProvider
            .GetRequiredService<IComponentRegistry>();

        Assert.AreSame(first, second);
    }

    [TestMethod]
    public void Resolver_ShouldBeSharedWithinSameScope()
    {
        using var provider = CreateProvider();
        using var scope = provider.CreateScope();

        var first = scope.ServiceProvider
            .GetRequiredService<IComponentResolver>();

        var second = scope.ServiceProvider
            .GetRequiredService<IComponentResolver>();

        Assert.AreSame(first, second);
    }

    [TestMethod]
    public void Resolver_ShouldBeDifferentAcrossScopes()
    {
        using var provider = CreateProvider();

        using var firstScope = provider.CreateScope();
        using var secondScope = provider.CreateScope();

        var first = firstScope.ServiceProvider
            .GetRequiredService<IComponentResolver>();

        var second = secondScope.ServiceProvider
            .GetRequiredService<IComponentResolver>();

        Assert.AreNotSame(first, second);
    }

    [TestMethod]
    public void Components_ShouldReceiveScopedDependencies()
    {
        using var provider = CreateProvider();
        using var scope = provider.CreateScope();

        var resolver = scope.ServiceProvider
            .GetRequiredService<IComponentResolver>();

        var element = new FakeSamplerElement();

        var first = (FakeSampler)
            resolver.Resolve<ISampler>(element);

        var second = (FakeSampler)
            resolver.Resolve<ISampler>(element);

        Assert.AreNotSame(first, second);

        Assert.AreSame(
            first.Dependency,
            second.Dependency);
    }

    [TestMethod]
    public void DifferentScopes_ShouldIsolateScopedDependencies()
    {
        using var provider = CreateProvider();

        using var firstScope = provider.CreateScope();
        using var secondScope = provider.CreateScope();

        var firstResolver = firstScope.ServiceProvider
            .GetRequiredService<IComponentResolver>();

        var secondResolver = secondScope.ServiceProvider
            .GetRequiredService<IComponentResolver>();

        var element = new FakeSamplerElement();

        var first = (FakeSampler)
            firstResolver.Resolve<ISampler>(element);

        var second = (FakeSampler)
            secondResolver.Resolve<ISampler>(element);

        Assert.AreNotSame(
            first.Dependency,
            second.Dependency);
    }

    [TestMethod]
    public void AddLoadTestEngine_ShouldSealRegistry()
    {
        using var provider = CreateProvider();

        var registry = (ComponentRegistry)provider
            .GetRequiredService<IComponentRegistry>();

        Assert.ThrowsExactly<InvalidOperationException>(
            () => registry.Register<
                FakeSamplerElement, ISampler>(
                    (element, _) => new FakeSampler(
                        element,
                        new FakeDependency())));
    }

    [TestMethod]
    public void AddLoadTestEngine_ShouldRejectDuplicateSetup()
    {
        var services = new ServiceCollection();

        services.AddLoadTestEngine();

        Assert.ThrowsExactly<InvalidOperationException>(
            () => services.AddLoadTestEngine());
    }

    [TestMethod]
    public void AddLoadTestEngine_ShouldAllowEmptyConfiguration()
    {
        var services = new ServiceCollection();

        services.AddLoadTestEngine();

        using var provider =
            services.BuildServiceProvider();

        using var scope = provider.CreateScope();

        var resolver = scope.ServiceProvider
            .GetRequiredService<IComponentResolver>();

        Assert.IsNotNull(resolver);
    }

    [TestMethod]
    public void AddLoadTestEngine_ShouldRejectNullServices()
    {
        IServiceCollection services = null!;

        Assert.ThrowsExactly<ArgumentNullException>(
            () => services.AddLoadTestEngine());
    }

    [TestMethod]
    public void Resolver_ShouldNotBeResolvedFromRootProvider()
    {
        using var provider = CreateProvider();

        Assert.ThrowsExactly<InvalidOperationException>(
            () => provider.GetRequiredService<
                IComponentResolver>());
    }

    [TestMethod]
    public async Task RegisteredSampler_ShouldResolveAndExecute()
    {
        using var provider = CreateProvider();
        using var scope = provider.CreateScope();

        var resolver = scope.ServiceProvider
            .GetRequiredService<IComponentResolver>();

        var element = new FakeSamplerElement
        {
            Name = "Integration Test Sampler",
            ResponseCode = "201"
        };

        var context = new VirtualUserContext(
            1,
            Guid.NewGuid());

        context.AdvanceIteration();

        ISampler sampler =
            resolver.Resolve<ISampler>(element);

        var executionResult =
            await sampler.ExecuteAsync(context);

        Assert.AreEqual(
            element.Id,
            executionResult.Result.SamplerId);

        Assert.AreEqual(
            element.Name,
            executionResult.Result.SamplerName);

        Assert.AreEqual(
            context.ThreadGroupId,
            executionResult.Result.ThreadGroupId);

        Assert.AreEqual(
            context.VirtualUserId,
            executionResult.Result.VirtualUserId);

        Assert.AreEqual(
            context.Iteration,
            executionResult.Result.Iteration);

        Assert.AreEqual(
            "201",
            executionResult.Result.ResponseCode);

        Assert.IsTrue(
            executionResult.Result.IsSuccess);
    }
}
