
using LoadTestStudio.Core.Components;
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Core.Models;
using LoadTestStudio.Engine.Tests.TestDoubles;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Engine.Tests.Components;

[TestClass]
public class ComponentRegistrationTests
{
    [TestMethod]
    public void Constructor_ShouldPreserveRegistrationData()
    {
        Func<TestElement, IServiceProvider, object> factory =
            (element, _) => new FakeSampler(
                (FakeSamplerElement)element,
                new FakeDependency());

        var registration = new ComponentRegistration(
            typeof(FakeSamplerElement),
            typeof(ISampler),
            factory);

        Assert.AreEqual(
            typeof(FakeSamplerElement),
            registration.ElementType);

        Assert.AreEqual(
            typeof(ISampler),
            registration.ContractType);

        Assert.AreSame(factory, registration.Factory);
    }

    [TestMethod]
    public void Constructor_ShouldRejectNullElementType()
    {
        Assert.ThrowsExactly<ArgumentNullException>(
            () => new ComponentRegistration(
                null!,
                typeof(ISampler),
                (_, _) => new object()));
    }

    [TestMethod]
    public void Constructor_ShouldRejectNullContractType()
    {
        Assert.ThrowsExactly<ArgumentNullException>(
            () => new ComponentRegistration(
                typeof(FakeSamplerElement),
                null!,
                (_, _) => new object()));
    }

    [TestMethod]
    public void Constructor_ShouldRejectNullFactory()
    {
        Assert.ThrowsExactly<ArgumentNullException>(
            () => new ComponentRegistration(
                typeof(FakeSamplerElement),
                typeof(ISampler),
                null!));
    }

    [TestMethod]
    public void Constructor_ShouldRejectUnrelatedElementType()
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => new ComponentRegistration(
                typeof(string),
                typeof(ISampler),
                (_, _) => new object()));
    }

    [TestMethod]
    public void Constructor_ShouldRejectAbstractElementType()
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => new ComponentRegistration(
                typeof(TestElement),
                typeof(ISampler),
                (_, _) => new object()));
    }

    [TestMethod]
    public void Constructor_ShouldRejectNonInterfaceContract()
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => new ComponentRegistration(
                typeof(FakeSamplerElement),
                typeof(FakeSampler),
                (_, _) => new object()));
    }
}
