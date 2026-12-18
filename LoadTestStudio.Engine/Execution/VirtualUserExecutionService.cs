
using System.Runtime.ExceptionServices;
using LoadTestStudio.Core.Components;
using LoadTestStudio.Core.Execution;
using LoadTestStudio.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace LoadTestStudio.Engine.Execution;

public sealed class VirtualUserExecutionService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly SamplerOwnershipTracker _ownershipTracker;

    public VirtualUserExecutionService(
        IServiceScopeFactory scopeFactory,
        SamplerOwnershipTracker ownershipTracker)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        ArgumentNullException.ThrowIfNull(ownershipTracker);

        _scopeFactory = scopeFactory;
        _ownershipTracker = ownershipTracker;
    }

    public async Task ExecuteAsync(
        VirtualUserExecutionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        cancellationToken.ThrowIfCancellationRequested();

        var scope = _scopeFactory.CreateAsyncScope();

        var samplers = new List<ISampler>();
        var failures = new List<Exception>();

        try
        {
            var resolver = scope.ServiceProvider
                .GetRequiredService<IComponentResolver>();

            var executor = scope.ServiceProvider
                .GetRequiredService<VirtualUserExecutor>();

            var context = new VirtualUserContext(
                request.VirtualUserId,
                request.ThreadGroupId,
                request.GlobalVariables);

            var samplerElements = request.SamplerElements;

            foreach (var element in samplerElements)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var sampler =
                    resolver.Resolve<ISampler>(element);

                _ownershipTracker.Claim(sampler);

                samplers.Add(sampler);
            }

            await executor.ExecuteAsync(
                context,
                samplers,
                request.LoopCount,
                cancellationToken).ConfigureAwait(false);

            cancellationToken.ThrowIfCancellationRequested();
        }
        catch (Exception exception)
        {
            failures.Add(exception);
        }
        finally
        {
            await DisposeSamplersAsync(
                samplers,
                failures).ConfigureAwait(false);

            try
            {
                await scope.DisposeAsync()
                    .ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                failures.Add(exception);
            }
        }

        if (failures.Count == 1)
        {
            ExceptionDispatchInfo
                .Capture(failures[0])
                .Throw();
        }

        if (failures.Count > 1)
        {
            throw new AggregateException(
                "Virtual user execution or cleanup failed.",
                failures);
        }

        cancellationToken.ThrowIfCancellationRequested();
    }

    private static async Task DisposeSamplersAsync(
        IReadOnlyList<ISampler> samplers,
        List<Exception> failures)
    {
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
                failures.Add(exception);
            }
        }
    }
}