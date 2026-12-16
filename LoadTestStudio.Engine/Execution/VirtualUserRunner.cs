
using System.Runtime.CompilerServices;
using LoadTestStudio.Core.Execution;
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Core.Results;

namespace LoadTestStudio.Engine.Execution;

public sealed class VirtualUserRunner
{
    public IAsyncEnumerable<SampleResult> RunAsync(
        VirtualUserContext context,
        IReadOnlyList<ISampler> samplers,
        int loopCount,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(samplers);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(loopCount);

        if (context.Iteration != 0)
        {
            throw new ArgumentException(
                "A fresh virtual user context is required.",
                nameof(context));
        }

        var samplerSnapshot = samplers.ToArray();

        if (samplerSnapshot.Length == 0)
        {
            throw new ArgumentException(
                "At least one sampler is required.",
                nameof(samplers));
        }

        if (samplerSnapshot.Any(sampler => sampler is null))
        {
            throw new ArgumentException(
                "The sampler collection cannot contain null elements.",
                nameof(samplers));
        }

        return ExecuteCoreAsync(
            context,
            samplerSnapshot,
            loopCount,
            cancellationToken);
    }

    private static async IAsyncEnumerable<SampleResult> ExecuteCoreAsync(
        VirtualUserContext context,
        IReadOnlyList<ISampler> samplers,
        int loopCount,
        [EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!context.TryBeginExecution() ||
            context.Iteration != 0)
        {
            throw new InvalidOperationException(
                "The virtual user context has already been used.");
        }

        for (var iteration = 0;
             iteration < loopCount;
             iteration++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            context.AdvanceIteration();

            foreach (var sampler in samplers)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var executionResult = await sampler.ExecuteAsync(
                    context,
                    cancellationToken).ConfigureAwait(false);

                if (executionResult is null)
                {
                    throw new InvalidOperationException(
                        "The sampler returned a null execution result.");
                }

                var result = executionResult.Result;

                if (result.VirtualUserId != context.VirtualUserId ||
                    result.ThreadGroupId != context.ThreadGroupId ||
                    result.Iteration != context.Iteration)
                {
                    throw new InvalidOperationException(
                        "The sampler result does not match the current virtual user context.");
                }

                yield return result;
            }
        }
    }
}
