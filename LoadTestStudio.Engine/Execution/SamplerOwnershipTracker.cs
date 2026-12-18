
using System.Runtime.CompilerServices;
using LoadTestStudio.Core.Interfaces;

namespace LoadTestStudio.Engine.Execution;

public sealed class SamplerOwnershipTracker
{
    private readonly ConditionalWeakTable<ISampler, OwnershipMarker>
        _claimedSamplers = new();

    private readonly object _syncRoot = new();

    public void Claim(ISampler sampler)
    {
        ArgumentNullException.ThrowIfNull(sampler);

        lock (_syncRoot)
        {
            if (_claimedSamplers.TryGetValue(sampler, out _))
            {
                throw new InvalidOperationException(
                    "Sampler factories must return a fresh instance " +
                    "for each runtime sampler.");
            }

            _claimedSamplers.Add(
                sampler,
                new OwnershipMarker());
        }
    }

    private sealed class OwnershipMarker
    {
    }
}