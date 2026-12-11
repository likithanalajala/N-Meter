
using LoadTestStudio.Core.Execution;

namespace LoadTestStudio.Core.Interfaces;

public interface IPreProcessor
{
    Task ProcessAsync(
        VirtualUserContext context,
        CancellationToken cancellationToken = default);
}
