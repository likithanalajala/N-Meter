
using System.Text.Json.Serialization;

namespace LoadTestStudio.Core.Models;

public sealed class ThreadGroup : TestElement
{
    [JsonRequired]
    public int VirtualUsers { get; set; } = 1;

    [JsonRequired]
    public int RampUpSeconds { get; set; } = 0;

    [JsonRequired]
    public int LoopCount { get; set; } = 1;
}
