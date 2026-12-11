
using LoadTestStudio.Core.Components;
using LoadTestStudio.Core.Models;

namespace LoadTestStudio.Engine.Components;

public sealed class ComponentResolver : IComponentResolver
{
    private readonly IComponentRegistry _registry;

    private readonly IServiceProvider _services;

    public ComponentResolver(
        IComponentRegistry registry,
        IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(services);

        _registry = registry;
        _services = services;
    }

    public TContract Resolve<TContract>(TestElement element)
        where TContract : class
    {
        ArgumentNullException.ThrowIfNull(element);

        Type elementType = element.GetType();
        Type contractType = typeof(TContract);

        if (!_registry.TryGetRegistration(
                elementType,
                contractType,
                out var registration))
        {
            throw new InvalidOperationException(
                $"No component is registered for element " +
                $"'{elementType.Name}' and contract " +
                $"'{contractType.Name}'.");
        }

        object? component = registration.Factory(
            element,
            _services);

        if (component is not TContract typedComponent)
        {
            throw new InvalidOperationException(
                $"The factory for '{elementType.Name}' " +
                $"did not return a valid " +
                $"'{contractType.Name}' implementation.");
        }

        return typedComponent;
    }
}
