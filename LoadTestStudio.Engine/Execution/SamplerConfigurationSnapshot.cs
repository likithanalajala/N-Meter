
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Core.Models;

namespace LoadTestStudio.Engine.Execution;

internal static class SamplerConfigurationSnapshot
{
    public static TestElement Create(TestElement element)
    {
        ArgumentNullException.ThrowIfNull(element);

        if (element is not ISamplerConfigurationSnapshot provider)
        {
            throw new InvalidOperationException(
                $"Sampler configuration '{element.GetType().Name}' " +
                "does not support configuration snapshots.");
        }

        var snapshot = provider.CreateSnapshot();

        if (snapshot is null)
        {
            throw new InvalidOperationException(
                "The configuration snapshot cannot be null.");
        }

        if (ReferenceEquals(element, snapshot))
        {
            throw new InvalidOperationException(
                "The configuration snapshot must be a new instance.");
        }

        if (snapshot.GetType() != element.GetType())
        {
            throw new InvalidOperationException(
                "The configuration snapshot must preserve its element type.");
        }

        if (snapshot.Id != element.Id ||
            snapshot.Name != element.Name ||
            snapshot.Enabled != element.Enabled)
        {
            throw new InvalidOperationException(
                "The configuration snapshot must preserve element identity.");
        }

        if (snapshot.Children is null ||
            snapshot.Children.Count != 0 ||
            ReferenceEquals(element.Children, snapshot.Children))
        {
            throw new InvalidOperationException(
                "Sampler snapshots must contain an independent, " +
                "empty child collection.");
        }

        return snapshot;
    }
}