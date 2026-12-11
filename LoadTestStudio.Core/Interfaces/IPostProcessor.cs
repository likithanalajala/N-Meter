
using LoadTestStudio.Core.Execution;
using LoadTestStudio.Core.Results;

namespace LoadTestStudio.Core.Interfaces;

public interface IPostProcessor
{
    Task ProcessAsync(
        VirtualUserContext context,
        SamplerExecutionResult executionResult,
        CancellationToken cancellationToken = default);
}
