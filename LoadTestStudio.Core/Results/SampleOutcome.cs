
namespace LoadTestStudio.Core.Results;

public enum SampleOutcome
{
    Success = 0,
    ProtocolFailure = 1,
    TransportFailure = 2,
    Timeout = 3,
    AssertionFailure = 4,
    Cancelled = 5
}