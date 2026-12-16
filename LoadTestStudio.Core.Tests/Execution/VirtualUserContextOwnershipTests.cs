
using LoadTestStudio.Core.Execution;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Core.Tests.Execution;

[TestClass]
public class VirtualUserContextOwnershipTests
{
    [TestMethod]
    public void TryBeginExecution_ShouldAllowFirstExecution()
    {
        var context = new VirtualUserContext(
            1, Guid.NewGuid());

        Assert.IsTrue(context.TryBeginExecution());
    }

    [TestMethod]
    public void TryBeginExecution_ShouldRejectSecondExecution()
    {
        var context = new VirtualUserContext(
            1, Guid.NewGuid());

        Assert.IsTrue(context.TryBeginExecution());
        Assert.IsFalse(context.TryBeginExecution());
    }

    [TestMethod]
    public void TryBeginExecution_ShouldAllowOnlyOneConcurrentOwner()
    {
        var context = new VirtualUserContext(
            1, Guid.NewGuid());

        var successfulAttempts = 0;

        Parallel.For(0, 100, _ =>
        {
            if (context.TryBeginExecution())
            {
                Interlocked.Increment(
                    ref successfulAttempts);
            }
        });

        Assert.AreEqual(1, successfulAttempts);
    }

    [TestMethod]
    public void TryBeginExecution_ShouldBeIndependentAcrossContexts()
    {
        var groupId = Guid.NewGuid();

        var first = new VirtualUserContext(1, groupId);
        var second = new VirtualUserContext(2, groupId);

        Assert.IsTrue(first.TryBeginExecution());
        Assert.IsTrue(second.TryBeginExecution());

        Assert.IsFalse(first.TryBeginExecution());
        Assert.IsFalse(second.TryBeginExecution());
    }
}
