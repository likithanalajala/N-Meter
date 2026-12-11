
namespace LoadTestStudio.Core.Results;

public sealed class SamplerExecutionResult
{
    public SampleResult Result { get; }

    public SampleResponse? Response { get; }

    public SamplerExecutionResult(
        SampleResult result,
        SampleResponse? response = null)
    {
        ArgumentNullException.ThrowIfNull(result);

        Result = result;
        Response = response;
    }
}
