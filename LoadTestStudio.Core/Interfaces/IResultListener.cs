
using LoadTestStudio.Core.Results;

namespace LoadTestStudio.Core.Interfaces;

public interface IResultListener
{
    Task OnSampleCompletedAsync(
        SampleResult result,
        CancellationToken cancellationToken = default);
}
