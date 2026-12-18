
using LoadTestStudio.Core.Components;
using LoadTestStudio.Engine.Components;
using LoadTestStudio.Engine.Execution;
using LoadTestStudio.Engine.Results;
using Microsoft.Extensions.DependencyInjection;

namespace LoadTestStudio.Engine.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLoadTestEngine(
        this IServiceCollection services,
        Action<ComponentRegistry>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        if (services.Any(descriptor =>
            descriptor.ServiceType == typeof(IComponentRegistry) ||
            descriptor.ServiceType == typeof(IComponentResolver)))
        {
            throw new InvalidOperationException(
                "LoadTestEngine services are already registered.");
        }

        var registry = new ComponentRegistry();

        configure?.Invoke(registry);

        registry.Seal();

        services.AddSingleton<IComponentRegistry>(registry);

        services.AddScoped<
            IComponentResolver,
            ComponentResolver>();

        services.AddSingleton<VirtualUserRunner>();

        services.AddSingleton<ResultPublicationGate>();

        services.AddSingleton<SamplerOwnershipTracker>();

        services.AddScoped<SampleResultPublisher>();

        services.AddScoped<VirtualUserExecutor>();

        services.AddSingleton<VirtualUserExecutionService>();

        services.AddSingleton<ConcurrentVirtualUserRunner>();

        services.AddSingleton<ThreadGroupScheduler>();

        return services;
    }
}