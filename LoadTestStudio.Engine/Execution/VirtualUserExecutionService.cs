
using LoadTestStudio.Core.Components;
using LoadTestStudio.Core.Execution;
using LoadTestStudio.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace LoadTestStudio.Engine.Execution;

public sealed class VirtualUserExecutionService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public VirtualUserExecutionService(
        IServiceScopeFactory scopeFactory)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);

        _scopeFactory = scopeFactory;
    }

    public async Task ExecuteAsync(
        VirtualUserExecutionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        cancellationToken.ThrowIfCancellationRequested();

        await using var scope =
            _scopeFactory.CreateAsyncScope();

        var resolver = scope.ServiceProvider
            .GetRequiredService<IComponentResolver>();

        var executor = scope.ServiceProvider
            .GetRequiredService<VirtualUserExecutor>();

        var context = new VirtualUserContext(
            request.VirtualUserId,
            request.ThreadGroupId,
            request.GlobalVariables);

        var samplers = new List<ISampler>(
            request.SamplerElements.Count);

        try
        {
            foreach (var element in request.SamplerElements)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var sampler = resolver.Resolve<ISampler>(element);

                if (samplers.Any(existing =>
                    ReferenceEquals(existing, sampler)))
                {
                    throw new InvalidOperationException(
                        "Sampler factories must create independent instances.");
                }

                samplers.Add(sampler);
            }

            await executor.ExecuteAsync(
                context,
                samplers,
                request.LoopCount,
                cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            await DisposeSamplersAsync(
                samplers).ConfigureAwait(false);
        }
    }

    private static async Task DisposeSamplersAsync(
        IReadOnlyList<ISampler> samplers)
    {
        List<Exception>? failures = null;

        for (var index = samplers.Count - 1;
             index >= 0;
             index--)
        {
            try
            {
                switch (samplers[index])
                {
                    case IAsyncDisposable asyncDisposable:
                        await asyncDisposable.DisposeAsync()
                            .ConfigureAwait(false);
                        break;

                    case IDisposable disposable:
                        disposable.Dispose();
                        break;
                }
            }
            catch (Exception exception)
            {
                failures ??= new List<Exception>();
                failures.Add(exception);
            }
        }

        if (failures is not null)
        {
            throw new AggregateException(
                "One or more samplers failed during disposal.",
                failures);
        }
    }
}
