
using System.IO;
using LoadTestStudio.Core.Models;

namespace LoadTestStudio.Core.Validation;

public static class TestPlanValidator
{
    public static void Validate(TestPlan testPlan)
    {
        ArgumentNullException.ThrowIfNull(testPlan);

        if (testPlan.SchemaVersion !=
            TestPlan.CurrentSchemaVersion)
        {
            throw new InvalidDataException(
                $"Unsupported schema version: " +
                $"{testPlan.SchemaVersion}.");
        }

        ValidateVariables(testPlan.Variables);

        var elementIds = new HashSet<Guid>();

        var visitedElements =
            new HashSet<TestElement>(
                ReferenceEqualityComparer.Instance);

        var activeElements =
            new HashSet<TestElement>(
                ReferenceEqualityComparer.Instance);

        ValidateElementGraph(
            testPlan,
            elementIds,
            visitedElements,
            activeElements);

        ValidateHierarchy(testPlan);
    }

    private static void ValidateVariables(
        Dictionary<string, string> variables)
    {
        if (variables is null)
        {
            throw new InvalidDataException(
                "Test Plan variables cannot be null.");
        }

        foreach (var variable in variables)
        {
            if (string.IsNullOrWhiteSpace(variable.Key))
            {
                throw new InvalidDataException(
                    "Variable names cannot be empty.");
            }

            if (variable.Value is null)
            {
                throw new InvalidDataException(
                    $"Variable '{variable.Key}' " +
                    "cannot have a null value.");
            }
        }
    }

    private static void ValidateElementGraph(
        TestElement root,
        HashSet<Guid> elementIds,
        HashSet<TestElement> visitedElements,
        HashSet<TestElement> activeElements)
    {
        var stack =
            new Stack<(TestElement Element, bool Exiting)>();

        stack.Push((root, false));

        while (stack.Count > 0)
        {
            var (element, exiting) = stack.Pop();

            if (exiting)
            {
                activeElements.Remove(element);
                continue;
            }

            if (activeElements.Contains(element))
            {
                throw new InvalidDataException(
                    $"Circular reference detected at " +
                    $"element '{element.Name}'.");
            }

            if (!visitedElements.Add(element))
            {
                throw new InvalidDataException(
                    $"Element '{element.Name}' is " +
                    "referenced more than once.");
            }

            activeElements.Add(element);

            ValidateElement(element, elementIds);

            stack.Push((element, true));

            for (int i = element.Children.Count - 1;
                 i >= 0;
                 i--)
            {
                var child = element.Children[i];

                if (child is null)
                {
                    throw new InvalidDataException(
                        $"Element '{element.Name}' " +
                        "contains a null child.");
                }

                stack.Push((child, false));
            }
        }
    }

    private static void ValidateElement(
        TestElement element,
        HashSet<Guid> elementIds)
    {
        if (element.Id == Guid.Empty)
        {
            throw new InvalidDataException(
                "Test element ID cannot be empty.");
        }

        if (!elementIds.Add(element.Id))
        {
            throw new InvalidDataException(
                $"Duplicate test element ID: {element.Id}.");
        }

        if (string.IsNullOrWhiteSpace(element.Name))
        {
            throw new InvalidDataException(
                "Test element name cannot be empty.");
        }

        if (element.Children is null)
        {
            throw new InvalidDataException(
                $"Children of '{element.Name}' " +
                "cannot be null.");
        }

        if (element is ThreadGroup threadGroup)
        {
            ValidateThreadGroup(threadGroup);
        }
    }

    private static void ValidateThreadGroup(
        ThreadGroup threadGroup)
    {
        if (threadGroup.VirtualUsers < 1)
        {
            throw new InvalidDataException(
                $"Thread Group '{threadGroup.Name}' " +
                "must contain at least one virtual user.");
        }

        if (threadGroup.RampUpSeconds < 0)
        {
            throw new InvalidDataException(
                $"Thread Group '{threadGroup.Name}' " +
                "cannot have a negative ramp-up time.");
        }

        if (threadGroup.LoopCount < 1)
        {
            throw new InvalidDataException(
                $"Thread Group '{threadGroup.Name}' " +
                "must have at least one iteration.");
        }
    }

    private static void ValidateHierarchy(
        TestPlan testPlan)
    {
        var stack = new Stack<TestElement>();

        stack.Push(testPlan);

        while (stack.Count > 0)
        {
            var parent = stack.Pop();

            foreach (var child in parent.Children)
            {
                if (!IsAllowedChild(parent, child))
                {
                    throw new InvalidDataException(
                        $"Element '{child.Name}' " +
                        $"({child.GetType().Name}) " +
                        $"cannot be placed inside " +
                        $"'{parent.Name}' " +
                        $"({parent.GetType().Name}).");
                }

                stack.Push(child);
            }
        }
    }

    private static bool IsAllowedChild(
        TestElement parent,
        TestElement child)
    {
        return parent is TestPlan
            && child is ThreadGroup;
    }
}