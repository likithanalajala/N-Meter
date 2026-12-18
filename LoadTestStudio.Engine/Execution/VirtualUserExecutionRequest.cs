
using System.Collections.ObjectModel;
using LoadTestStudio.Core.Models;

namespace LoadTestStudio.Engine.Execution;

public sealed class VirtualUserExecutionRequest
{
    private readonly TestElement[] _samplerElements;

    public Guid ThreadGroupId { get; }

    public int VirtualUserId { get; }

    public int LoopCount { get; }

    public IReadOnlyList<TestElement> SamplerElements =>
        Array.AsReadOnly(
            _samplerElements
                .Select(SamplerConfigurationSnapshot.Create)
                .ToArray());

    public IReadOnlyDictionary<string, string> GlobalVariables { get; }

    public VirtualUserExecutionRequest(
        Guid threadGroupId,
        int virtualUserId,
        int loopCount,
        IReadOnlyList<TestElement> samplerElements,
        IReadOnlyDictionary<string, string>? globalVariables = null)
    {
        if (threadGroupId == Guid.Empty)
        {
            throw new ArgumentException(
                "Thread group ID cannot be empty.",
                nameof(threadGroupId));
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(
            virtualUserId);

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(
            loopCount);

        ArgumentNullException.ThrowIfNull(samplerElements);

        var elements = samplerElements.ToArray();

        if (elements.Any(element => element is null))
        {
            throw new ArgumentException(
                "Sampler elements cannot contain null values.",
                nameof(samplerElements));
        }

        var enabledElements = elements
            .Where(element => element.Enabled)
            .ToArray();

        if (enabledElements.Length == 0)
        {
            throw new ArgumentException(
                "At least one enabled sampler is required.",
                nameof(samplerElements));
        }

        var elementIds = new HashSet<Guid>();

        foreach (var element in enabledElements)
        {
            if (element.Id == Guid.Empty)
            {
                throw new ArgumentException(
                    "Sampler ID cannot be empty.",
                    nameof(samplerElements));
            }

            if (string.IsNullOrWhiteSpace(element.Name))
            {
                throw new ArgumentException(
                    "Sampler name cannot be empty.",
                    nameof(samplerElements));
            }

            if (!elementIds.Add(element.Id))
            {
                throw new ArgumentException(
                    "Duplicate sampler ID detected.",
                    nameof(samplerElements));
            }

            if (element.Children is null ||
                element.Children.Count != 0)
            {
                throw new ArgumentException(
                    "Nested sampler elements are not supported yet.",
                    nameof(samplerElements));
            }
        }

        _samplerElements = enabledElements
            .Select(SamplerConfigurationSnapshot.Create)
            .ToArray();

        var variables = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase);

        if (globalVariables is not null)
        {
            foreach (var variable in globalVariables)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(
                    variable.Key);

                ArgumentNullException.ThrowIfNull(
                    variable.Value);

                if (!variables.TryAdd(
                    variable.Key,
                    variable.Value))
                {
                    throw new ArgumentException(
                        $"Duplicate variable: '{variable.Key}'.",
                        nameof(globalVariables));
                }
            }
        }

        ThreadGroupId = threadGroupId;
        VirtualUserId = virtualUserId;
        LoopCount = loopCount;

        GlobalVariables =
            new ReadOnlyDictionary<string, string>(variables);
    }
}