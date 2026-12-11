
namespace LoadTestStudio.Core.Results;

public sealed class AssertionResult
{
    public bool IsSuccess { get; }

    public string? FailureMessage { get; }

    private AssertionResult(
        bool isSuccess,
        string? failureMessage)
    {
        IsSuccess = isSuccess;
        FailureMessage = failureMessage;
    }

    public static AssertionResult Passed()
    {
        return new AssertionResult(true, null);
    }

    public static AssertionResult Failed(string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        return new AssertionResult(false, message);
    }
}
