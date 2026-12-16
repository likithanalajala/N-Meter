
namespace LoadTestStudio.Core.Execution;

public sealed class VirtualUserContext
{
    private readonly Dictionary<string, string> _variables;
    private int _executionStarted;

    public int VirtualUserId { get; }

    public Guid ThreadGroupId { get; }

    public long Iteration { get; private set; }

    public VirtualUserContext(
        int virtualUserId,
        Guid threadGroupId,
        IReadOnlyDictionary<string, string>? globalVariables = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(
            virtualUserId);

        if (threadGroupId == Guid.Empty)
        {
            throw new ArgumentException(
                "Thread group ID cannot be empty.",
                nameof(threadGroupId));
        }

        VirtualUserId = virtualUserId;
        ThreadGroupId = threadGroupId;

        _variables = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase);

        if (globalVariables is not null)
        {
            foreach (var variable in globalVariables)
            {
                SetVariable(variable.Key, variable.Value);
            }
        }
    }

    public bool TryBeginExecution()
    {
        return Interlocked.CompareExchange(
            ref _executionStarted, 1, 0) == 0;
    }

    public void AdvanceIteration()
    {
        Iteration = checked(Iteration + 1);
    }

    public void SetVariable(string name, string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(value);

        _variables[name] = value;
    }

    public string? GetVariable(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return _variables.TryGetValue(name, out var value)
            ? value
            : null;
    }

    public bool RemoveVariable(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return _variables.Remove(name);
    }
}
