
using System.IO;
using LoadTestStudio.Core.Models;
using LoadTestStudio.Core.Validation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Core.Tests.Validation;

[TestClass]
public class TestPlanValidatorTests
{
    private static TestPlan CreateValidPlan()
    {
        var plan = new TestPlan
        {
            Name = "Valid Test Plan"
        };

        plan.Children.Add(new ThreadGroup
        {
            Name = "Main Thread Group",
            VirtualUsers = 10,
            RampUpSeconds = 5,
            LoopCount = 3
        });

        return plan;
    }

    [TestMethod]
    public void Validate_ShouldAcceptValidPlan()
    {
        var plan = CreateValidPlan();

        TestPlanValidator.Validate(plan);
    }

    [TestMethod]
    public void Validate_ShouldAcceptEmptyPlan()
    {
        var plan = new TestPlan
        {
            Name = "New Test Plan"
        };

        TestPlanValidator.Validate(plan);
    }

    [TestMethod]
    public void Validate_ShouldRejectNullPlan()
    {
        Assert.ThrowsExactly<ArgumentNullException>(
            () => TestPlanValidator.Validate(null!));
    }

    [TestMethod]
    public void Validate_ShouldRejectUnsupportedSchema()
    {
        var plan = CreateValidPlan();

        plan.SchemaVersion = 999;

        Assert.ThrowsExactly<InvalidDataException>(
            () => TestPlanValidator.Validate(plan));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(" ")]
    public void Validate_ShouldRejectInvalidPlanName(
        string name)
    {
        var plan = CreateValidPlan();

        plan.Name = name;

        Assert.ThrowsExactly<InvalidDataException>(
            () => TestPlanValidator.Validate(plan));
    }

    [TestMethod]
    public void Validate_ShouldRejectEmptyPlanId()
    {
        var plan = CreateValidPlan();

        plan.Id = Guid.Empty;

        Assert.ThrowsExactly<InvalidDataException>(
            () => TestPlanValidator.Validate(plan));
    }

    [TestMethod]
    public void Validate_ShouldRejectEmptyChildId()
    {
        var plan = CreateValidPlan();

        plan.Children[0].Id = Guid.Empty;

        Assert.ThrowsExactly<InvalidDataException>(
            () => TestPlanValidator.Validate(plan));
    }

    [TestMethod]
    public void Validate_ShouldRejectEmptyChildName()
    {
        var plan = CreateValidPlan();

        plan.Children[0].Name = "";

        Assert.ThrowsExactly<InvalidDataException>(
            () => TestPlanValidator.Validate(plan));
    }

    [TestMethod]
    public void Validate_ShouldRejectDuplicateSiblingIds()
    {
        var plan = CreateValidPlan();

        plan.Children.Add(new ThreadGroup
        {
            Id = plan.Children[0].Id,
            Name = "Duplicate Group"
        });

        var exception =
            Assert.ThrowsExactly<InvalidDataException>(
                () => TestPlanValidator.Validate(plan));

        StringAssert.Contains(
            exception.Message,
            "Duplicate test element ID");
    }

    [TestMethod]
    public void Validate_ShouldRejectRootAndChildDuplicateIds()
    {
        var plan = CreateValidPlan();

        plan.Children[0].Id = plan.Id;

        var exception =
            Assert.ThrowsExactly<InvalidDataException>(
                () => TestPlanValidator.Validate(plan));

        StringAssert.Contains(
            exception.Message,
            "Duplicate test element ID");
    }

    [TestMethod]
    public void Validate_ShouldRejectDuplicateIdsAcrossBranches()
    {
        var plan = CreateValidPlan();

        var firstGroup =
            (ThreadGroup)plan.Children[0];

        var secondGroup = new ThreadGroup
        {
            Name = "Second Group"
        };

        var duplicateId = Guid.NewGuid();

        firstGroup.Children.Add(new ThreadGroup
        {
            Id = duplicateId,
            Name = "First Nested Group"
        });

        secondGroup.Children.Add(new ThreadGroup
        {
            Id = duplicateId,
            Name = "Second Nested Group"
        });

        plan.Children.Add(secondGroup);

        var exception =
            Assert.ThrowsExactly<InvalidDataException>(
                () => TestPlanValidator.Validate(plan));

        StringAssert.Contains(
            exception.Message,
            "Duplicate test element ID");
    }

    [TestMethod]
    public void Validate_ShouldRejectSelfReference()
    {
        var plan = CreateValidPlan();

        plan.Children.Add(plan);

        var exception =
            Assert.ThrowsExactly<InvalidDataException>(
                () => TestPlanValidator.Validate(plan));

        StringAssert.Contains(
            exception.Message,
            "Circular reference");
    }

    [TestMethod]
    public void Validate_ShouldRejectIndirectCircularReference()
    {
        var plan = CreateValidPlan();

        plan.Children[0].Children.Add(plan);

        var exception =
            Assert.ThrowsExactly<InvalidDataException>(
                () => TestPlanValidator.Validate(plan));

        StringAssert.Contains(
            exception.Message,
            "Circular reference");
    }

    [TestMethod]
    public void Validate_ShouldRejectSharedElementReference()
    {
        var plan = CreateValidPlan();

        plan.Children.Add(plan.Children[0]);

        var exception =
            Assert.ThrowsExactly<InvalidDataException>(
                () => TestPlanValidator.Validate(plan));

        StringAssert.Contains(
            exception.Message,
            "referenced more than once");
    }

    [TestMethod]
    public void Validate_ShouldRejectNestedTestPlan()
    {
        var plan = CreateValidPlan();

        plan.Children.Add(new TestPlan
        {
            Name = "Nested Test Plan"
        });

        var exception =
            Assert.ThrowsExactly<InvalidDataException>(
                () => TestPlanValidator.Validate(plan));

        StringAssert.Contains(
            exception.Message,
            "cannot be placed inside");
    }

    [TestMethod]
    public void Validate_ShouldRejectNestedThreadGroup()
    {
        var plan = CreateValidPlan();

        plan.Children[0].Children.Add(new ThreadGroup
        {
            Name = "Nested Thread Group"
        });

        Assert.ThrowsExactly<InvalidDataException>(
            () => TestPlanValidator.Validate(plan));
    }

    [TestMethod]
    public void Validate_ShouldRejectNullChild()
    {
        var plan = CreateValidPlan();

        plan.Children.Add(null!);

        Assert.ThrowsExactly<InvalidDataException>(
            () => TestPlanValidator.Validate(plan));
    }

    [TestMethod]
    public void Validate_ShouldRejectNullRootChildren()
    {
        var plan = CreateValidPlan();

        plan.Children = null!;

        Assert.ThrowsExactly<InvalidDataException>(
            () => TestPlanValidator.Validate(plan));
    }

    [TestMethod]
    public void Validate_ShouldRejectNullElementChildren()
    {
        var plan = CreateValidPlan();

        plan.Children[0].Children = null!;

        Assert.ThrowsExactly<InvalidDataException>(
            () => TestPlanValidator.Validate(plan));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void Validate_ShouldRejectInvalidVirtualUsers(
        int virtualUsers)
    {
        var plan = CreateValidPlan();

        ((ThreadGroup)plan.Children[0]).VirtualUsers =
            virtualUsers;

        Assert.ThrowsExactly<InvalidDataException>(
            () => TestPlanValidator.Validate(plan));
    }

    [TestMethod]
    public void Validate_ShouldRejectNegativeRampUp()
    {
        var plan = CreateValidPlan();

        ((ThreadGroup)plan.Children[0]).RampUpSeconds =
            -1;

        Assert.ThrowsExactly<InvalidDataException>(
            () => TestPlanValidator.Validate(plan));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void Validate_ShouldRejectInvalidLoopCount(
        int loopCount)
    {
        var plan = CreateValidPlan();

        ((ThreadGroup)plan.Children[0]).LoopCount =
            loopCount;

        Assert.ThrowsExactly<InvalidDataException>(
            () => TestPlanValidator.Validate(plan));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(" ")]
    public void Validate_ShouldRejectInvalidVariableName(
        string name)
    {
        var plan = CreateValidPlan();

        plan.Variables[name] = "value";

        Assert.ThrowsExactly<InvalidDataException>(
            () => TestPlanValidator.Validate(plan));
    }

    [TestMethod]
    public void Validate_ShouldRejectNullVariableValue()
    {
        var plan = CreateValidPlan();

        plan.Variables["Token"] = null!;

        Assert.ThrowsExactly<InvalidDataException>(
            () => TestPlanValidator.Validate(plan));
    }

    [TestMethod]
    public void Validate_ShouldAcceptDisabledValidElement()
    {
        var plan = CreateValidPlan();

        plan.Children[0].Enabled = false;

        TestPlanValidator.Validate(plan);
    }

    [TestMethod]
    public void Validate_ShouldRejectDisabledInvalidElement()
    {
        var plan = CreateValidPlan();

        var group = (ThreadGroup)plan.Children[0];

        group.Enabled = false;
        group.VirtualUsers = 0;

        Assert.ThrowsExactly<InvalidDataException>(
            () => TestPlanValidator.Validate(plan));
    }

    [TestMethod]
    public void Validate_ShouldHandleDeepInvalidGraph()
    {
        var plan = new TestPlan
        {
            Name = "Deep Test Plan"
        };

        TestElement parent = plan;

        for (int i = 0; i < 10000; i++)
        {
            var child = new ThreadGroup
            {
                Name = $"Group {i}"
            };

            parent.Children.Add(child);

            parent = child;
        }

        var exception =
            Assert.ThrowsExactly<InvalidDataException>(
                () => TestPlanValidator.Validate(plan));

        StringAssert.Contains(
            exception.Message,
            "cannot be placed inside");
    }
}