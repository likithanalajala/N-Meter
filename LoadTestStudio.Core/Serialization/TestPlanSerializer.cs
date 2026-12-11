
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using LoadTestStudio.Core.Models;
using LoadTestStudio.Core.Validation;

namespace LoadTestStudio.Core.Serialization;

public static class TestPlanSerializer
{
    private static readonly JsonSerializerOptions Options =
        new()
        {
            WriteIndented = true,

            PropertyNamingPolicy =
                JsonNamingPolicy.CamelCase,

            PropertyNameCaseInsensitive = true,

            UnmappedMemberHandling =
                JsonUnmappedMemberHandling.Disallow,

            AllowDuplicateProperties = false,

            MaxDepth = 64
        };

    public static async Task SaveAsync(
        TestPlan testPlan,
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(testPlan);

        ArgumentException.ThrowIfNullOrWhiteSpace(
            filePath);

        cancellationToken.ThrowIfCancellationRequested();

        TestPlanValidator.Validate(testPlan);

        cancellationToken.ThrowIfCancellationRequested();

        string fullPath = Path.GetFullPath(filePath);

        string directory =
            Path.GetDirectoryName(fullPath)
            ?? throw new InvalidOperationException(
                "Unable to determine the destination directory.");

        Directory.CreateDirectory(directory);

        string temporaryPath = Path.Combine(
            directory,
            $".loadtest-{Guid.NewGuid():N}.tmp");

        bool temporaryFileCreated = false;

        try
        {
            await using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 4096,
                useAsync: true))
            {
                temporaryFileCreated = true;

                await JsonSerializer.SerializeAsync(
                    stream,
                    testPlan,
                    Options,
                    cancellationToken);

                await stream.FlushAsync(
                    cancellationToken);

                stream.Flush(flushToDisk: true);
            }

            cancellationToken.ThrowIfCancellationRequested();

            File.Move(
                temporaryPath,
                fullPath,
                overwrite: true);

            temporaryFileCreated = false;
        }
        finally
        {
            if (temporaryFileCreated)
            {
                TryDeleteTemporaryFile(temporaryPath);
            }
        }
    }

    public static async Task<TestPlan> LoadAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            filePath);

        cancellationToken.ThrowIfCancellationRequested();

        await using var stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 4096,
            useAsync: true);

        TestPlan? testPlan;

        try
        {
            testPlan =
                await JsonSerializer.DeserializeAsync<TestPlan>(
                    stream,
                    Options,
                    cancellationToken);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(
                "The Test Plan JSON is malformed, incomplete " +
                "or contains unsupported properties or elements.",
                exception);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException(
                "The Test Plan contains invalid configuration values.",
                exception);
        }

        if (testPlan is null)
        {
            throw new InvalidDataException(
                "The Test Plan cannot be null.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        TestPlanValidator.Validate(testPlan);

        cancellationToken.ThrowIfCancellationRequested();

        return testPlan;
    }

    private static void TryDeleteTemporaryFile(
        string temporaryPath)
    {
        try
        {
            File.Delete(temporaryPath);
        }
        catch (IOException)
        {
            // Best-effort cleanup.
            // Preserve the original save exception.
        }
        catch (UnauthorizedAccessException)
        {
            // Cleanup may fail because of file permissions.
            // Preserve the original save exception.
        }
    }
}