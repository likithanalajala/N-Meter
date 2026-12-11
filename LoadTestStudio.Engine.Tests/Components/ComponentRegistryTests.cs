
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Engine.Components;
using LoadTestStudio.Engine.Tests.TestDoubles;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ITimer = LoadTestStudio.Core.Interfaces.ITimer;

namespace LoadTestStudio.Engine.Tests.Components;

[TestClass]
public class ComponentRegistryTests
{
    private static ComponentRegistry CreateRegistry()
    {
        var registry = new ComponentRegistry();

        registry.Register<FakeSamplerElement, ISampler>(
            (element, _) => new FakeSampler(
                element,
                new FakeDependency()));

        return registry;
    }

    [TestMethod]
    public void Register_ShouldStoreComponentRegistration()
    {
        var registry = CreateRegistry();

        bool found = registry.TryGetRegistration(
            typeof(FakeSamplerElement),
            typeof(ISampler),
            out var registration);

        Assert.IsTrue(found);
        Assert.IsNotNull(registration);

        Assert.AreEqual(
            typeof(FakeSamplerElement),
            registration.ElementType);

        Assert.AreEqual(
            typeof(ISampler),
            registration.ContractType);
    }

    [TestMethod]
    public void TryGetRegistration_ShouldReturnFalseWhenMissing()
    {
        var registry = new ComponentRegistry();

        bool found = registry.TryGetRegistration(
            typeof(FakeSamplerElement),
            typeof(ISampler),
            out var registration);

        Assert.IsFalse(found);
        Assert.IsNull(registration);
    }

    [TestMethod]
    public void TryGetRegistration_ShouldMatchContractType()
    {
        var registry = CreateRegistry();

        bool found = registry.TryGetRegistration(
            typeof(FakeSamplerElement),
            typeof(ITimer),
            out var registration);

        Assert.IsFalse(found);
        Assert.IsNull(registration);
    }

    [TestMethod]
    public void Register_ShouldRejectDuplicateRegistration()
    {
        var registry = CreateRegistry();

        Assert.ThrowsExactly<InvalidOperationException>(
            () => registry.Register<
                FakeSamplerElement, ISampler>(
                    (element, _) => new FakeSampler(
                        element,
                        new FakeDependency())));
    }

    [TestMethod]
    public void Register_ShouldRejectUnsupportedContract()
    {
        var registry = new ComponentRegistry();

        Assert.ThrowsExactly<ArgumentException>(
            () => registry.Register<
                FakeSamplerElement, string>(
                    (_, _) => "Invalid component"));
    }

    [TestMethod]
    public void Register_ShouldRejectNullFactory()
    {
        var registry = new ComponentRegistry();

        Assert.ThrowsExactly<ArgumentNullException>(
            () => registry.Register<
                FakeSamplerElement, ISampler>(null!));
    }

    [TestMethod]
    public void Seal_ShouldPreventFurtherRegistration()
    {
        var registry = new ComponentRegistry();

        registry.Seal();

        Assert.ThrowsExactly<InvalidOperationException>(
            () => registry.Register<
                FakeSamplerElement, ISampler>(
                    (element, _) => new FakeSampler(
                        element,
                        new FakeDependency())));
    }

    [TestMethod]
    public void Seal_ShouldPreserveExistingRegistrations()
    {
        var registry = CreateRegistry();

        registry.Seal();

        bool found = registry.TryGetRegistration(
            typeof(FakeSamplerElement),
            typeof(ISampler),
            out var registration);

        Assert.IsTrue(found);
        Assert.IsNotNull(registration);
    }

    [TestMethod]
    public void Seal_ShouldAllowRepeatedCalls()
    {
        var registry = CreateRegistry();

        registry.Seal();
        registry.Seal();

        Assert.IsTrue(
            registry.TryGetRegistration(
                typeof(FakeSamplerElement),
                typeof(ISampler),
                out _));
    }

    [TestMethod]
    public void TryGetRegistration_ShouldRejectNullElementType()
    {
        var registry = new ComponentRegistry();

        Assert.ThrowsExactly<ArgumentNullException>(
            () => registry.TryGetRegistration(
                null!,
                typeof(ISampler),
                out _));
    }

    [TestMethod]
    public void TryGetRegistration_ShouldRejectNullContractType()
    {
        var registry = new ComponentRegistry();

        Assert.ThrowsExactly<ArgumentNullException>(
            () => registry.TryGetRegistration(
                typeof(FakeSamplerElement),
                null!,
                out _));
    }

    [TestMethod]
    public async Task Registry_ShouldSupportConcurrentLookups()
    {
        var registry = CreateRegistry();

        registry.Seal();

        var tasks = Enumerable.Range(0, 100)
            .Select(_ => Task.Run(() =>
                registry.TryGetRegistration(
                    typeof(FakeSamplerElement),
                    typeof(ISampler),
                    out var registration)
                && registration is not null));

        bool[] results = await Task.WhenAll(tasks);

        Assert.IsTrue(results.All(found => found));
    }
}
