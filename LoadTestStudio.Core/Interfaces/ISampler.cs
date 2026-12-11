
using LoadTestStudio.Core.Execution;
using LoadTestStudio.Core.Results;

namespace LoadTestStudio.Core.Interfaces;

public interface ISampler
{
    Task<SamplerExecutionResult> ExecuteAsync(
        VirtualUserContext context,
        CancellationToken cancellationToken = default);
}
