
using LoadTestStudio.Core.Results;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Core.Tests.Results;

[TestClass]
public class AssertionResultTests
{
    [TestMethod]
    public void Passed_ShouldReturnSuccessfulResult()
    {
        var result = AssertionResult.Passed();

        Assert.IsTrue(result.IsSuccess);
        Assert.IsNull(result.FailureMessage);
    }

    [TestMethod]
    public void Failed_ShouldPreserveFailureMessage()
    {
        var result = AssertionResult.Failed(
            "Unexpected response code.");

        Assert.IsFalse(result.IsSuccess);

        Assert.AreEqual(
            "Unexpected response code.",
            result.FailureMessage);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(" ")]
    public void Failed_ShouldRejectInvalidMessage(
        string message)
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => AssertionResult.Failed(message));
    }

    [TestMethod]
    public void Failed_ShouldRejectNullMessage()
    {
        Assert.ThrowsExactly<ArgumentNullException>(
            () => AssertionResult.Failed(null!));
    }
}
