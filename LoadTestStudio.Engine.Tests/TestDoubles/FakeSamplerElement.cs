
using LoadTestStudio.Core.Models;

namespace LoadTestStudio.Engine.Tests.TestDoubles;

internal sealed class FakeSamplerElement : TestElement
{
    public string ResponseCode { get; set; } = "200";
}
