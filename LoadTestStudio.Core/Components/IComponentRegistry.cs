
using System.Diagnostics.CodeAnalysis;

namespace LoadTestStudio.Core.Components;

public interface IComponentRegistry
{
    bool TryGetRegistration(
        Type elementType,
        Type contractType,
        [NotNullWhen(true)]
        out ComponentRegistration? registration);
}
