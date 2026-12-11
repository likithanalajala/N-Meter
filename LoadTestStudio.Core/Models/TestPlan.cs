
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LoadTestStudio.Core.Models;

public sealed class TestPlan : TestElement
{
    public const int CurrentSchemaVersion = 1;

    private Dictionary<string, string> _variables =
        new(StringComparer.OrdinalIgnoreCase);

    [JsonRequired]
    public int SchemaVersion { get; set; } =
        CurrentSchemaVersion;

    [JsonRequired]
    public Dictionary<string, string> Variables
    {
        get => _variables;

        set
        {
            if (value is null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            var copiedVariables =
                new Dictionary<string, string>(
                    StringComparer.OrdinalIgnoreCase);

            foreach (var variable in value)
            {
                if (!copiedVariables.TryAdd(
                        variable.Key,
                        variable.Value))
                {
                    throw new ArgumentException(
                        $"Duplicate variable name: '{variable.Key}'.",
                        nameof(value));
                }
            }

            _variables = copiedVariables;
        }
    }
}