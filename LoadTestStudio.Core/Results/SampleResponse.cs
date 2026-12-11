
using System.Collections.ObjectModel;

namespace LoadTestStudio.Core.Results;

public sealed class SampleResponse
{
    public ReadOnlyMemory<byte> Body { get; }

    public string? ContentType { get; }

    public IReadOnlyDictionary<string, IReadOnlyList<string>>
        Headers
    { get; }

    public SampleResponse(
        ReadOnlyMemory<byte> body = default,
        string? contentType = null,
        IReadOnlyDictionary<string, IReadOnlyList<string>>?
            headers = null)
    {
        Body = body.ToArray();
        ContentType = contentType;

        var copiedHeaders =
            new Dictionary<string, IReadOnlyList<string>>(
                StringComparer.OrdinalIgnoreCase);

        if (headers is not null)
        {
            foreach (var header in headers)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(
                    header.Key);

                ArgumentNullException.ThrowIfNull(
                    header.Value);

                copiedHeaders.Add(
                    header.Key,
                    Array.AsReadOnly(header.Value.ToArray()));
            }
        }

        Headers =
            new ReadOnlyDictionary<string, IReadOnlyList<string>>(
                copiedHeaders);
    }
}
