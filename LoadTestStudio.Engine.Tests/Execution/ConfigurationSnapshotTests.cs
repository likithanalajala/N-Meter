
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Core.Models;
using LoadTestStudio.Engine.Execution;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Engine.Tests.Execution;

[TestClass]
public class ConfigurationSnapshotTests
{
    private static SnapshotElement CreateElement()
    {
        return new SnapshotElement
        {
            Name = "Test Sampler",
            Endpoint = "https://example.com",
            Headers = new Dictionary<string, string>
            {
                ["Authorization"] = "Original"
            }
        };
    }

    private static VirtualUserExecutionRequest CreateRequest(
        params TestElement[] elements)
    {
        return new VirtualUserExecutionRequest(
            Guid.NewGuid(),
            1,
            1,
            elements);
    }

    [TestMethod]
    public void Request_ShouldPreserveOriginalConfiguration()
    {
        var element = CreateElement();

        var request = CreateRequest(element);

        element.Name = "Modified";
        element.Endpoint = "https://modified.example.com";
        element.Enabled = false;

        var snapshot =
            (SnapshotElement)request.SamplerElements[0];

        Assert.AreEqual("Test Sampler", snapshot.Name);

        Assert.AreEqual(
            "https://example.com",
            snapshot.Endpoint);

        Assert.IsTrue(snapshot.Enabled);
    }

    [TestMethod]
    public void Request_ShouldProtectNestedConfiguration()
    {
        var element = CreateElement();

        var request = CreateRequest(element);

        element.Headers["Authorization"] = "Modified";

        var snapshot =
            (SnapshotElement)request.SamplerElements[0];

        Assert.AreEqual(
            "Original",
            snapshot.Headers["Authorization"]);
    }

    [TestMethod]
    public void Request_ShouldReturnIndependentSnapshots()
    {
        var request = CreateRequest(CreateElement());

        var first =
            (SnapshotElement)request.SamplerElements[0];

        var second =
            (SnapshotElement)request.SamplerElements[0];

        Assert.AreNotSame(first, second);

        Assert.AreNotSame(
            first.Headers,
            second.Headers);

        Assert.AreEqual(first.Id, second.Id);
    }

    [TestMethod]
    public void Request_ShouldProtectStoredSnapshotFromMutation()
    {
        var request = CreateRequest(CreateElement());

        var first =
            (SnapshotElement)request.SamplerElements[0];

        first.Name = "Modified";
        first.Headers["Authorization"] = "Modified";

        var second =
            (SnapshotElement)request.SamplerElements[0];

        Assert.AreEqual("Test Sampler", second.Name);

        Assert.AreEqual(
            "Original",
            second.Headers["Authorization"]);
    }

    [TestMethod]
    public void Request_ShouldRejectUnsupportedSnapshotType()
    {
        var element = new UnsupportedElement
        {
            Name = "Unsupported"
        };

        Assert.ThrowsExactly<InvalidOperationException>(
            () => CreateRequest(element));
    }

    [TestMethod]
    public void Request_ShouldRejectSnapshotReturningOriginalInstance()
    {
        var element = new InvalidSnapshotElement
        {
            Name = "Invalid",
            Mode = "Original"
        };

        Assert.ThrowsExactly<InvalidOperationException>(
            () => CreateRequest(element));
    }

    [TestMethod]
    public void Request_ShouldRejectNullSnapshot()
    {
        var element = new InvalidSnapshotElement
        {
            Name = "Invalid",
            Mode = "Null"
        };

        Assert.ThrowsExactly<InvalidOperationException>(
            () => CreateRequest(element));
    }

    [TestMethod]
    public void Request_ShouldRejectDifferentSnapshotType()
    {
        var element = new InvalidSnapshotElement
        {
            Name = "Invalid",
            Mode = "DifferentType"
        };

        Assert.ThrowsExactly<InvalidOperationException>(
            () => CreateRequest(element));
    }

    [TestMethod]
    public void Request_ShouldRejectModifiedSnapshotIdentity()
    {
        var element = new InvalidSnapshotElement
        {
            Name = "Invalid",
            Mode = "Identity"
        };

        Assert.ThrowsExactly<InvalidOperationException>(
            () => CreateRequest(element));
    }

    [TestMethod]
    public void Request_ShouldRejectSharedChildCollection()
    {
        var element = new InvalidSnapshotElement
        {
            Name = "Invalid",
            Mode = "SharedChildren"
        };

        Assert.ThrowsExactly<InvalidOperationException>(
            () => CreateRequest(element));
    }

    [TestMethod]
    public void Request_ShouldRejectDuplicateSamplerIds()
    {
        var first = CreateElement();
        var second = CreateElement();

        second.Id = first.Id;

        Assert.ThrowsExactly<ArgumentException>(
            () => CreateRequest(first, second));
    }

    [TestMethod]
    public void Request_ShouldRejectEmptySamplerId()
    {
        var element = CreateElement();

        element.Id = Guid.Empty;

        Assert.ThrowsExactly<ArgumentException>(
            () => CreateRequest(element));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(" ")]
    public void Request_ShouldRejectInvalidSamplerName(
        string name)
    {
        var element = CreateElement();

        element.Name = name;

        Assert.ThrowsExactly<ArgumentException>(
            () => CreateRequest(element));
    }

    [TestMethod]
    public void Request_ShouldRejectNestedSamplerElements()
    {
        var element = CreateElement();

        element.Children.Add(CreateElement());

        Assert.ThrowsExactly<ArgumentException>(
            () => CreateRequest(element));
    }

    private sealed class SnapshotElement :
        TestElement,
        ISamplerConfigurationSnapshot
    {
        public string Endpoint { get; set; } = string.Empty;

        public Dictionary<string, string> Headers
        { get; set; } = new();

        public TestElement CreateSnapshot()
        {
            return new SnapshotElement
            {
                Id = Id,
                Name = Name,
                Enabled = Enabled,
                Endpoint = Endpoint,

                Headers = new Dictionary<string, string>(
                    Headers,
                    Headers.Comparer)
            };
        }
    }

    private sealed class UnsupportedElement : TestElement
    {
    }

    private sealed class InvalidSnapshotElement :
        TestElement,
        ISamplerConfigurationSnapshot
    {
        public string Mode { get; init; } = string.Empty;

        public TestElement CreateSnapshot()
        {
            return Mode switch
            {
                "Original" => this,

                "Null" => null!,

                "DifferentType" => new UnsupportedElement
                {
                    Id = Id,
                    Name = Name,
                    Enabled = Enabled
                },

                "Identity" => new InvalidSnapshotElement
                {
                    Id = Guid.NewGuid(),
                    Name = Name,
                    Enabled = Enabled
                },

                "SharedChildren" => new InvalidSnapshotElement
                {
                    Id = Id,
                    Name = Name,
                    Enabled = Enabled,
                    Children = Children
                },

                _ => throw new InvalidOperationException()
            };
        }
    }
}