
using LoadTestStudio.Core.Models;

namespace LoadTestStudio.Core.Components;

public interface IComponentResolver
{
    TContract Resolve<TContract>(TestElement element)
        where TContract : class;
}
