
using LoadTestStudio.Core.Components;
using LoadTestStudio.Engine.Components;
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
                descriptor.ServiceType ==
                    typeof(IComponentRegistry) ||
                descriptor.ServiceType ==
                    typeof(IComponentResolver)))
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

        return services;
    }
}
