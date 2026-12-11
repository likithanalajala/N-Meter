
using System.Diagnostics.CodeAnalysis;
using LoadTestStudio.Core.Components;
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Core.Models;
using ITimer = LoadTestStudio.Core.Interfaces.ITimer;

namespace LoadTestStudio.Engine.Components;

public sealed class ComponentRegistry : IComponentRegistry
{
    private static readonly HashSet<Type> SupportedContracts =
    [
        typeof(ISampler),
        typeof(ITimer),
        typeof(IPreProcessor),
        typeof(IPostProcessor),
        typeof(IAssertion),
        typeof(IResultListener)
    ];

    private readonly Dictionary<
        (Type ElementType, Type ContractType),
        ComponentRegistration> _registrations = new();

    private readonly object _syncRoot = new();

    private bool _isSealed;

    public void Register<TElement, TContract>(
        Func<TElement, IServiceProvider, TContract> factory)
        where TElement : TestElement
        where TContract : class
    {
        ArgumentNullException.ThrowIfNull(factory);

        Type elementType = typeof(TElement);
        Type contractType = typeof(TContract);

        if (!SupportedContracts.Contains(contractType))
        {
            throw new ArgumentException(
                $"Unsupported component contract: " +
                $"{contractType.Name}.",
                nameof(TContract));
        }

        var registration = new ComponentRegistration(
            elementType,
            contractType,
            (element, services) =>
                factory((TElement)element, services));

        lock (_syncRoot)
        {
            if (_isSealed)
            {
                throw new InvalidOperationException(
                    "The component registry is sealed.");
            }

            var key = (elementType, contractType);

            if (!_registrations.TryAdd(key, registration))
            {
                throw new InvalidOperationException(
                    $"Component '{elementType.Name}' is already " +
                    $"registered for '{contractType.Name}'.");
            }
        }
    }

    public void Seal()
    {
        lock (_syncRoot)
        {
            _isSealed = true;
        }
    }

    public bool TryGetRegistration(
        Type elementType,
        Type contractType,
        [NotNullWhen(true)]
        out ComponentRegistration? registration)
    {
        ArgumentNullException.ThrowIfNull(elementType);
        ArgumentNullException.ThrowIfNull(contractType);

        lock (_syncRoot)
        {
            return _registrations.TryGetValue(
                (elementType, contractType),
                out registration);
        }
    }
}
