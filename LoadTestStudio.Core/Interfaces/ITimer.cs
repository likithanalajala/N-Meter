
using LoadTestStudio.Core.Execution;

namespace LoadTestStudio.Core.Interfaces;

public interface ITimer
{
    Task DelayAsync(
        VirtualUserContext context,
        CancellationToken cancellationToken = default);
}
