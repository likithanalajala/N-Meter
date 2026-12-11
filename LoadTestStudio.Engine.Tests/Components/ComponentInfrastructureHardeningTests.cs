
using System.Diagnostics.CodeAnalysis;
using LoadTestStudio.Core.Components;
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Core.Models;
using LoadTestStudio.Engine.Components;
using LoadTestStudio.Engine.DependencyInjection;
using LoadTestStudio.Engine.Tests.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Engine.Tests.Components;

[TestClass]
public class ComponentInfrastructureHardeningTests
{
    private sealed class DisposableDependency : IDisposable
    {
        public bool IsDisposed { get; private set; }

        public void Dispose()
        {
            IsDisposed = true;
        }
    }

    private class BaseElement : TestElement
    {
    }

    private sealed class DerivedElement : BaseElement
    {
    }

    private sealed class InvalidFactoryRegistry :
        IComponentRegistry
    {
        public bool TryGetRegistration(
            Type elementType,
            Type contractType,
            [NotNullWhen(true)]
            out ComponentRegistration? registration)
        {
            registration = new ComponentRegistration(
                elementType,
                contractType,
                (_, _) => new object());

            return true;
        }
    }

    [TestMethod]
    public void Register_ShouldNotExecuteFactory()
    {
        var registry = new ComponentRegistry();

        int executionCount = 0;

        registry.Register<FakeSamplerElement, ISampler>(
            (element, _) =>
            {
                executionCount++;

                return new FakeSampler(
                    element,
                    new FakeDependency());
            });

        registry.Seal();

        Assert.AreEqual(0, executionCount);

        using var provider =
            new ServiceCollection().BuildServiceProvider();

        var resolver = new ComponentResolver(
            registry,
            provider);

        resolver.Resolve<ISampler>(
            new FakeSamplerElement());

        Assert.AreEqual(1, executionCount);
    }

    [TestMethod]
    public void DuplicateRegistration_ShouldPreserveOriginalFactory()
    {
        var registry = new ComponentRegistry();

        var originalDependency = new FakeDependency();

        registry.Register<FakeSamplerElement, ISampler>(
            (element, _) => new FakeSampler(
                element,
                originalDependency));

        Assert.ThrowsExactly<InvalidOperationException>(
            () => registry.Register<
                FakeSamplerElement, ISampler>(
                    (element, _) => new FakeSampler(
                        element,
                        new FakeDependency())));

        registry.Seal();

        using var provider =
            new ServiceCollection().BuildServiceProvider();

        var resolver = new ComponentResolver(
            registry,
            provider);

        var sampler = (FakeSampler)
            resolver.Resolve<ISampler>(
                new FakeSamplerElement());

        Assert.AreSame(
            originalDependency,
            sampler.Dependency);
    }

    [TestMethod]
    public void Resolve_ShouldRejectIncorrectFactoryResultType()
    {
        using var provider =
            new ServiceCollection().BuildServiceProvider();

        var resolver = new ComponentResolver(
            new InvalidFactoryRegistry(),
            provider);

        Assert.ThrowsExactly<InvalidOperationException>(
            () => resolver.Resolve<ISampler>(
                new FakeSamplerElement()));
    }

    [TestMethod]
    public void ScopeDisposal_ShouldDisposeManagedDependency()
    {
        var services = new ServiceCollection();

        services.AddScoped<DisposableDependency>(
            _ => new DisposableDependency());

        services.AddLoadTestEngine();

        using var provider =
            services.BuildServiceProvider(
                new ServiceProviderOptions
                {
                    ValidateScopes = true,
                    ValidateOnBuild = true
                });

        DisposableDependency dependency;

        using (var scope = provider.CreateScope())
        {
            dependency = scope.ServiceProvider
                .GetRequiredService<DisposableDependency>();

            Assert.IsFalse(dependency.IsDisposed);
        }

        Assert.IsTrue(dependency.IsDisposed);
    }

    [TestMethod]
    public void Resolve_ShouldRequireExactElementType()
    {
        var registry = new ComponentRegistry();

        registry.Register<BaseElement, ISampler>(
            (_, _) => throw new InvalidOperationException(
                "The factory should not be invoked."));

        registry.Seal();

        using var provider =
            new ServiceCollection().BuildServiceProvider();

        var resolver = new ComponentResolver(
            registry,
            provider);

        var exception =
            Assert.ThrowsExactly<InvalidOperationException>(
                () => resolver.Resolve<ISampler>(
                    new DerivedElement()));

        StringAssert.Contains(
            exception.Message,
            "No component is registered");
    }
}