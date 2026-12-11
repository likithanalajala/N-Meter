
using LoadTestStudio.Core.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Core.Tests.Models;

[TestClass]
public class TestPlanModelTests
{
    [TestMethod]
    public void Variables_ShouldIgnoreCase()
    {
        var plan = new TestPlan();

        plan.Variables["BaseUrl"] =
            "https://example.com";

        Assert.AreEqual(
            "https://example.com",
            plan.Variables["baseurl"]);
    }

    [TestMethod]
    public void Variables_ShouldPreserveComparerAfterAssignment()
    {
        var plan = new TestPlan
        {
            Variables = new Dictionary<string, string>
            {
                ["BaseUrl"] = "https://example.com"
            }
        };

        Assert.AreEqual(
            "https://example.com",
            plan.Variables["BASEURL"]);
    }

    [TestMethod]
    public void Variables_ShouldCopyAssignedDictionary()
    {
        var source = new Dictionary<string, string>
        {
            ["Token"] = "original"
        };

        var plan = new TestPlan
        {
            Variables = source
        };

        source["Token"] = "changed";

        Assert.AreEqual(
            "original",
            plan.Variables["Token"]);
    }

    [TestMethod]
    public void Variables_ShouldRejectCaseInsensitiveDuplicates()
    {
        var plan = new TestPlan();

        var source = new Dictionary<string, string>
        {
            ["Token"] = "first",
            ["token"] = "second"
        };

        Assert.ThrowsExactly<ArgumentException>(
            () => plan.Variables = source);
    }

    [TestMethod]
    public void Variables_ShouldRejectNullDictionary()
    {
        var plan = new TestPlan();

        Assert.ThrowsExactly<ArgumentNullException>(
            () => plan.Variables = null!);
    }

    [TestMethod]
    public void Variables_ShouldPreserveExistingValuesOnFailedAssignment()
    {
        var plan = new TestPlan();

        plan.Variables["Existing"] = "original";

        var invalidVariables =
            new Dictionary<string, string>
            {
                ["Token"] = "first",
                ["token"] = "second"
            };

        Assert.ThrowsExactly<ArgumentException>(
            () => plan.Variables = invalidVariables);

        Assert.AreEqual(
            "original",
            plan.Variables["Existing"]);

        Assert.AreEqual(1, plan.Variables.Count);
    }
}