
namespace LoadTestStudio.Engine.Execution;

public sealed class ConcurrentVirtualUserRunner
{
    private readonly VirtualUserExecutionService _executionService;

    public ConcurrentVirtualUserRunner(
        VirtualUserExecutionService executionService)
    {
        ArgumentNullException.ThrowIfNull(executionService);

        _executionService = executionService;
    }

    public async Task RunAsync(
        IReadOnlyList<VirtualUserExecutionRequest> requests,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requests);

        cancellationToken.ThrowIfCancellationRequested();

        var snapshot = requests.ToArray();

        var identities = new HashSet<(Guid, int)>();

        foreach (var request in snapshot)
        {
            if (request is null)
            {
                throw new ArgumentException(
                    "Requests cannot contain null elements.",
                    nameof(requests));
            }

            var identity = (
                request.ThreadGroupId,
                request.VirtualUserId);

            if (!identities.Add(identity))
            {
                throw new ArgumentException(
                    "Duplicate virtual user identity detected.",
                    nameof(requests));
            }
        }

        var tasks = new Task[snapshot.Length];

        for (var index = 0;
             index < snapshot.Length;
             index++)
        {
            tasks[index] = ExecuteUserAsync(
                snapshot[index],
                cancellationToken);
        }

        await Task.WhenAll(tasks).ConfigureAwait(false);
    }

    private async Task ExecuteUserAsync(
        VirtualUserExecutionRequest request,
        CancellationToken cancellationToken)
    {
        await Task.Yield();

        await _executionService.ExecuteAsync(
            request,
            cancellationToken).ConfigureAwait(false);
    }
}
