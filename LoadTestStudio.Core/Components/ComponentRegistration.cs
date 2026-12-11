
using LoadTestStudio.Core.Models;

namespace LoadTestStudio.Core.Components;

public sealed class ComponentRegistration
{
    public Type ElementType { get; }

    public Type ContractType { get; }

    public Func<TestElement, IServiceProvider, object>
        Factory
    { get; }

    public ComponentRegistration(
        Type elementType,
        Type contractType,
        Func<TestElement, IServiceProvider, object> factory)
    {
        ArgumentNullException.ThrowIfNull(elementType);
        ArgumentNullException.ThrowIfNull(contractType);
        ArgumentNullException.ThrowIfNull(factory);

        if (!typeof(TestElement).IsAssignableFrom(elementType)
            || elementType.IsAbstract)
        {
            throw new ArgumentException(
                "Element type must be a concrete TestElement.",
                nameof(elementType));
        }

        if (!contractType.IsInterface)
        {
            throw new ArgumentException(
                "Contract type must be an interface.",
                nameof(contractType));
        }

        ElementType = elementType;
        ContractType = contractType;
        Factory = factory;
    }
}
