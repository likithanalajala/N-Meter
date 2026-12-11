
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Engine.Components;
using LoadTestStudio.Engine.Tests.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ITimer = LoadTestStudio.Core.Interfaces.ITimer;

namespace LoadTestStudio.Engine.Tests.Components;

[TestClass]
public class ComponentResolverTests
{
    private static ComponentRegistry CreateRegistry()
    {
        var registry = new ComponentRegistry();

        registry.Register<FakeSamplerElement, ISampler>(
            (element, services) => new FakeSampler(
                element,
                services.GetRequiredService<FakeDependency>()));

        registry.Seal();

        return registry;
    }

    private static ServiceProvider CreateServiceProvider()
    {
        var services = new ServiceCollection();

        services.AddSingleton<FakeDependency>();

        return services.BuildServiceProvider();
    }

    [TestMethod]
    public void Resolve_ShouldReturnRegisteredComponent()
    {
        using var services = CreateServiceProvider();

        var resolver = new ComponentResolver(
            CreateRegistry(),
            services);

        var element = new FakeSamplerElement
        {
            Name = "Test Sampler"
        };

        ISampler component =
            resolver.Resolve<ISampler>(element);

        Assert.IsInstanceOfType<FakeSampler>(component);
    }

    [TestMethod]
    public void Resolve_ShouldPassConfigurationToFactory()
    {
        using var services = CreateServiceProvider();

        var resolver = new ComponentResolver(
            CreateRegistry(),
            services);

        var element = new FakeSamplerElement
        {
            Name = "Login Sampler",
            ResponseCode = "201"
        };

        var component = (FakeSampler)
            resolver.Resolve<ISampler>(element);

        Assert.AreSame(
            element,
            component.Configuration);

        Assert.AreEqual(
            "201",
            component.Configuration.ResponseCode);
    }

    [TestMethod]
    public void Resolve_ShouldSupplyRegisteredDependency()
    {
        using var services = CreateServiceProvider();

        var resolver = new ComponentResolver(
            CreateRegistry(),
            services);

        var component = (FakeSampler)
            resolver.Resolve<ISampler>(
                new FakeSamplerElement());

        var dependency =
            services.GetRequiredService<FakeDependency>();

        Assert.AreSame(
            dependency,
            component.Dependency);
    }

    [TestMethod]
    public void Resolve_ShouldInvokeFactoryForEachResolution()
    {
        using var services = CreateServiceProvider();

        var resolver = new ComponentResolver(
            CreateRegistry(),
            services);

        var element = new FakeSamplerElement();

        var first = resolver.Resolve<ISampler>(element);
        var second = resolver.Resolve<ISampler>(element);

        Assert.AreNotSame(first, second);
    }

    [TestMethod]
    public void Resolve_ShouldRejectUnregisteredElement()
    {
        using var services = CreateServiceProvider();

        var registry = new ComponentRegistry();

        registry.Seal();

        var resolver = new ComponentResolver(
            registry,
            services);

        Assert.ThrowsExactly<InvalidOperationException>(
            () => resolver.Resolve<ISampler>(
                new FakeSamplerElement()));
    }

    [TestMethod]
    public void Resolve_ShouldRejectUnregisteredContract()
    {
        using var services = CreateServiceProvider();

        var resolver = new ComponentResolver(
            CreateRegistry(),
            services);

        Assert.ThrowsExactly<InvalidOperationException>(
            () => resolver.Resolve<ITimer>(
                new FakeSamplerElement()));
    }

    [TestMethod]
    public void Resolve_ShouldRejectNullElement()
    {
        using var services = CreateServiceProvider();

        var resolver = new ComponentResolver(
            CreateRegistry(),
            services);

        Assert.ThrowsExactly<ArgumentNullException>(
            () => resolver.Resolve<ISampler>(null!));
    }

    [TestMethod]
    public void Resolve_ShouldRejectNullFactoryResult()
    {
        using var services = CreateServiceProvider();

        var registry = new ComponentRegistry();

        registry.Register<FakeSamplerElement, ISampler>(
            (_, _) => null!);

        registry.Seal();

        var resolver = new ComponentResolver(
            registry,
            services);

        Assert.ThrowsExactly<InvalidOperationException>(
            () => resolver.Resolve<ISampler>(
                new FakeSamplerElement()));
    }

    [TestMethod]
    public void Resolve_ShouldFailWhenDependencyIsMissing()
    {
        using var services =
            new ServiceCollection().BuildServiceProvider();

        var resolver = new ComponentResolver(
            CreateRegistry(),
            services);

        Assert.ThrowsExactly<InvalidOperationException>(
            () => resolver.Resolve<ISampler>(
                new FakeSamplerElement()));
    }

    [TestMethod]
    public void Constructor_ShouldRejectNullRegistry()
    {
        using var services = CreateServiceProvider();

        Assert.ThrowsExactly<ArgumentNullException>(
            () => new ComponentResolver(
                null!,
                services));
    }

    [TestMethod]
    public void Constructor_ShouldRejectNullServiceProvider()
    {
        Assert.ThrowsExactly<ArgumentNullException>(
            () => new ComponentResolver(
                CreateRegistry(),
                null!));
    }
}
