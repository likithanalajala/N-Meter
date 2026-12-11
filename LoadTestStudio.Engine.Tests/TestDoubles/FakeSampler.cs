
using LoadTestStudio.Core.Execution;
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Core.Results;

namespace LoadTestStudio.Engine.Tests.TestDoubles;

internal sealed class FakeSampler : ISampler
{
    public FakeSamplerElement Configuration { get; }

    public FakeDependency Dependency { get; }

    public FakeSampler(
        FakeSamplerElement configuration,
        FakeDependency dependency)
    {
        Configuration = configuration;
        Dependency = dependency;
    }

    public Task<SamplerExecutionResult> ExecuteAsync(
        VirtualUserContext context,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var result = new SampleResult(
            Configuration.Id,
            Configuration.Name,
            context.ThreadGroupId,
            context.VirtualUserId,
            context.Iteration,
            DateTimeOffset.UtcNow,
            TimeSpan.Zero,
            SampleOutcome.Success,
            Configuration.ResponseCode);

        return Task.FromResult(
            new SamplerExecutionResult(result));
    }
}
