
using System.Text.Json.Serialization;

namespace LoadTestStudio.Core.Models;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(ThreadGroup), "threadGroup")]
public abstract class TestElement
{
    [JsonRequired]
    public Guid Id { get; set; } = Guid.NewGuid();

    [JsonRequired]
    public string Name { get; set; } = string.Empty;

    [JsonRequired]
    public bool Enabled { get; set; } = true;

    [JsonRequired]
    public List<TestElement> Children { get; set; } = new();
}
