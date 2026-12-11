
namespace LoadTestStudio.Core.Results;

public sealed class SampleResult
{
    public Guid SamplerId { get; }

    public string SamplerName { get; }

    public Guid ThreadGroupId { get; }

    public int VirtualUserId { get; }

    public long Iteration { get; }

    public DateTimeOffset StartedAt { get; }

    public TimeSpan ElapsedTime { get; }

    public SampleOutcome Outcome { get; }

    public string? ResponseCode { get; }

    public long? BytesSent { get; }

    public long? BytesReceived { get; }

    public string? ErrorMessage { get; }

    public bool IsSuccess =>
        Outcome == SampleOutcome.Success;

    public double ElapsedMilliseconds =>
        ElapsedTime.TotalMilliseconds;

    public SampleResult(
        Guid samplerId,
        string samplerName,
        Guid threadGroupId,
        int virtualUserId,
        long iteration,
        DateTimeOffset startedAt,
        TimeSpan elapsedTime,
        SampleOutcome outcome,
        string? responseCode = null,
        long? bytesSent = null,
        long? bytesReceived = null,
        string? errorMessage = null)
    {
        if (samplerId == Guid.Empty)
        {
            throw new ArgumentException(
                "Sampler ID cannot be empty.",
                nameof(samplerId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(
            samplerName);

        if (threadGroupId == Guid.Empty)
        {
            throw new ArgumentException(
                "Thread group ID cannot be empty.",
                nameof(threadGroupId));
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(
            virtualUserId);

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(
            iteration);

        if (elapsedTime < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(elapsedTime),
                "Elapsed time cannot be negative.");
        }

        if (!Enum.IsDefined(outcome))
        {
            throw new ArgumentOutOfRangeException(
                nameof(outcome));
        }

        if (bytesSent is < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(bytesSent));
        }

        if (bytesReceived is < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(bytesReceived));
        }

        if (outcome == SampleOutcome.Success &&
            errorMessage is not null)
        {
            throw new ArgumentException(
                "A successful sample cannot contain an error message.",
                nameof(errorMessage));
        }

        SamplerId = samplerId;
        SamplerName = samplerName;
        ThreadGroupId = threadGroupId;
        VirtualUserId = virtualUserId;
        Iteration = iteration;
        StartedAt = startedAt;
        ElapsedTime = elapsedTime;
        Outcome = outcome;
        ResponseCode = responseCode;
        BytesSent = bytesSent;
        BytesReceived = bytesReceived;
        ErrorMessage = errorMessage;
    }
}