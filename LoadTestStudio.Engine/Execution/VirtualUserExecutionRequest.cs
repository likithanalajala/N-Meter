
using System.Collections.ObjectModel;
using LoadTestStudio.Core.Models;

namespace LoadTestStudio.Engine.Execution;

public sealed class VirtualUserExecutionRequest
{
    public Guid ThreadGroupId { get; }

    public int VirtualUserId { get; }

    public int LoopCount { get; }

    public IReadOnlyList<TestElement> SamplerElements { get; }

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

        SamplerElements = Array.AsReadOnly(enabledElements);

        GlobalVariables =
            new ReadOnlyDictionary<string, string>(variables);
    }
}
