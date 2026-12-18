
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Core.Models;
using LoadTestStudio.Engine.Execution;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Engine.Tests.Execution;

[TestClass]
public class VirtualUserExecutionRequestTests
{
    private static TestElement CreateElement(
        bool enabled = true)
    {
        return new TestSamplerElement
        {
            Name = "Test Sampler",
            Enabled = enabled
        };
    }

    [TestMethod]
    public void Constructor_ShouldPreserveConfiguration()
    {
        var groupId = Guid.NewGuid();
        var element = CreateElement();

        var request = new VirtualUserExecutionRequest(
            groupId, 5, 3, [element]);

        Assert.AreEqual(groupId, request.ThreadGroupId);
        Assert.AreEqual(5, request.VirtualUserId);
        Assert.AreEqual(3, request.LoopCount);
        Assert.AreNotSame(element, request.SamplerElements[0]);
        Assert.AreEqual(element.Id, request.SamplerElements[0].Id);
        Assert.AreEqual(element.Name, request.SamplerElements[0].Name);
    }

    [TestMethod]
    public void Constructor_ShouldRejectEmptyGroupId()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            new VirtualUserExecutionRequest(
                Guid.Empty, 1, 1, [CreateElement()]));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void Constructor_ShouldRejectInvalidUserId(int userId)
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            new VirtualUserExecutionRequest(
                Guid.NewGuid(), userId, 1, [CreateElement()]));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void Constructor_ShouldRejectInvalidLoopCount(int loops)
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            new VirtualUserExecutionRequest(
                Guid.NewGuid(), 1, loops, [CreateElement()]));
    }

    [TestMethod]
    public void Constructor_ShouldRejectNullElements()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() =>
            new VirtualUserExecutionRequest(
                Guid.NewGuid(), 1, 1, null!));
    }

    [TestMethod]
    public void Constructor_ShouldRejectNullElement()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            new VirtualUserExecutionRequest(
                Guid.NewGuid(), 1, 1, [null!]));
    }

    [TestMethod]
    public void Constructor_ShouldRejectEmptyCollection()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            new VirtualUserExecutionRequest(
                Guid.NewGuid(), 1, 1, []));
    }

    [TestMethod]
    public void Constructor_ShouldExcludeDisabledElements()
    {
        var enabled = CreateElement();
        var disabled = CreateElement(false);

        var request = new VirtualUserExecutionRequest(
            Guid.NewGuid(),
            1,
            1,
            [disabled, enabled]);

        Assert.HasCount(1, request.SamplerElements);
        Assert.AreNotSame(enabled, request.SamplerElements[0]);
        Assert.AreEqual(enabled.Id, request.SamplerElements[0].Id);
    }

    [TestMethod]
    public void Constructor_ShouldRejectAllDisabledElements()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            new VirtualUserExecutionRequest(
                Guid.NewGuid(),
                1,
                1,
                [CreateElement(false)]));
    }

    [TestMethod]
    public void Constructor_ShouldCopySamplerCollection()
    {
        var original = CreateElement();

        var elements = new List<TestElement>
        {
            original
        };

        var request = new VirtualUserExecutionRequest(
            Guid.NewGuid(), 1, 1, elements);

        elements.Clear();

        Assert.HasCount(1, request.SamplerElements);
        Assert.AreNotSame(original, request.SamplerElements[0]);
        Assert.AreEqual(original.Id, request.SamplerElements[0].Id);
    }

    [TestMethod]
    public void Constructor_ShouldCopyGlobalVariables()
    {
        var variables = new Dictionary<string, string>
        {
            ["Token"] = "Original"
        };

        var request = new VirtualUserExecutionRequest(
            Guid.NewGuid(),
            1,
            1,
            [CreateElement()],
            variables);

        variables["Token"] = "Modified";

        Assert.AreEqual(
            "Original",
            request.GlobalVariables["token"]);
    }

    [TestMethod]
    public void Constructor_ShouldRejectDuplicateVariables()
    {
        var variables = new Dictionary<string, string>
        {
            ["Token"] = "First",
            ["token"] = "Second"
        };

        Assert.ThrowsExactly<ArgumentException>(() =>
            new VirtualUserExecutionRequest(
                Guid.NewGuid(),
                1,
                1,
                [CreateElement()],
                variables));
    }

    [TestMethod]
    public void Constructor_ShouldRejectInvalidVariableName()
    {
        var variables = new Dictionary<string, string>
        {
            [" "] = "Value"
        };

        Assert.ThrowsExactly<ArgumentException>(() =>
            new VirtualUserExecutionRequest(
                Guid.NewGuid(),
                1,
                1,
                [CreateElement()],
                variables));
    }

    [TestMethod]
    public void Constructor_ShouldRejectNullVariableValue()
    {
        var variables = new Dictionary<string, string>
        {
            ["Token"] = null!
        };

        Assert.ThrowsExactly<ArgumentNullException>(() =>
            new VirtualUserExecutionRequest(
                Guid.NewGuid(),
                1,
                1,
                [CreateElement()],
                variables));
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
}
