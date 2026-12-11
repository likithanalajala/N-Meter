
using LoadTestStudio.Core.Execution;
using LoadTestStudio.Core.Results;

namespace LoadTestStudio.Core.Interfaces;

public interface IAssertion
{
    Task<AssertionResult> EvaluateAsync(
        VirtualUserContext context,
        SamplerExecutionResult executionResult,
        CancellationToken cancellationToken = default);
}
