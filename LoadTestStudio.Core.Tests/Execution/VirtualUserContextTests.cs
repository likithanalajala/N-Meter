
using LoadTestStudio.Core.Execution;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Core.Tests.Execution;

[TestClass]
public class VirtualUserContextTests
{
    [TestMethod]
    public void Constructor_ShouldInitializeContext()
    {
        Guid groupId = Guid.NewGuid();

        var context = new VirtualUserContext(1, groupId);

        Assert.AreEqual(1, context.VirtualUserId);
        Assert.AreEqual(groupId, context.ThreadGroupId);
        Assert.AreEqual(0L, context.Iteration);
    }

    [TestMethod]
    public void Constructor_ShouldRejectInvalidUserId()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => new VirtualUserContext(0, Guid.NewGuid()));
    }

    [TestMethod]
    public void Constructor_ShouldRejectEmptyThreadGroupId()
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => new VirtualUserContext(1, Guid.Empty));
    }

    [TestMethod]
    public void Constructor_ShouldCopyGlobalVariables()
    {
        var variables = new Dictionary<string, string>
        {
            ["BaseUrl"] = "https://example.com"
        };

        var context = new VirtualUserContext(
            1, Guid.NewGuid(), variables);

        variables["BaseUrl"] = "https://changed.example.com";

        Assert.AreEqual(
            "https://example.com",
            context.GetVariable("BaseUrl"));
    }

    [TestMethod]
    public void SetVariable_ShouldStoreValue()
    {
        var context = new VirtualUserContext(
            1, Guid.NewGuid());

        context.SetVariable("Token", "abc123");

        Assert.AreEqual(
            "abc123", context.GetVariable("Token"));
    }

    [TestMethod]
    public void SetVariable_ShouldUpdateExistingValue()
    {
        var context = new VirtualUserContext(
            1, Guid.NewGuid());

        context.SetVariable("Token", "old");
        context.SetVariable("Token", "new");

        Assert.AreEqual(
            "new", context.GetVariable("Token"));
    }

    [TestMethod]
    public void GetVariable_ShouldIgnoreCase()
    {
        var context = new VirtualUserContext(
            1, Guid.NewGuid());

        context.SetVariable("Token", "abc123");

        Assert.AreEqual(
            "abc123", context.GetVariable("token"));
    }

    [TestMethod]
    public void GetVariable_ShouldReturnNullForMissingVariable()
    {
        var context = new VirtualUserContext(
            1, Guid.NewGuid());

        Assert.IsNull(context.GetVariable("Missing"));
    }

    [TestMethod]
    public void RemoveVariable_ShouldRemoveExistingVariable()
    {
        var context = new VirtualUserContext(
            1, Guid.NewGuid());

        context.SetVariable("Token", "abc123");

        Assert.IsTrue(context.RemoveVariable("Token"));
        Assert.IsNull(context.GetVariable("Token"));
    }

    [TestMethod]
    public void RemoveVariable_ShouldReturnFalseWhenMissing()
    {
        var context = new VirtualUserContext(
            1, Guid.NewGuid());

        Assert.IsFalse(context.RemoveVariable("Missing"));
    }

    [TestMethod]
    public void AdvanceIteration_ShouldIncrementIteration()
    {
        var context = new VirtualUserContext(
            1, Guid.NewGuid());

        context.AdvanceIteration();
        context.AdvanceIteration();

        Assert.AreEqual(2L, context.Iteration);
    }

    [TestMethod]
    public void VirtualUsers_ShouldHaveIndependentVariables()
    {
        Guid groupId = Guid.NewGuid();

        var variables = new Dictionary<string, string>
        {
            ["Token"] = "initial"
        };

        var user1 = new VirtualUserContext(
            1, groupId, variables);

        var user2 = new VirtualUserContext(
            2, groupId, variables);

        user1.SetVariable("Token", "user1-token");
        user2.SetVariable("Token", "user2-token");

        Assert.AreEqual(
            "user1-token", user1.GetVariable("Token"));

        Assert.AreEqual(
            "user2-token", user2.GetVariable("Token"));

        Assert.AreEqual("initial", variables["Token"]);
    }

    [TestMethod]
    public void SetVariable_ShouldRejectEmptyName()
    {
        var context = new VirtualUserContext(
            1, Guid.NewGuid());

        Assert.ThrowsExactly<ArgumentException>(
            () => context.SetVariable("", "value"));
    }

    [TestMethod]
    public void SetVariable_ShouldRejectNullValue()
    {
        var context = new VirtualUserContext(
            1, Guid.NewGuid());

        Assert.ThrowsExactly<ArgumentNullException>(
            () => context.SetVariable("Token", null!));
    }
}
