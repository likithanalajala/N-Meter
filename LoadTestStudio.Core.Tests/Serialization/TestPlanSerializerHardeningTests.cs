
using System.IO;
using System.Text.Json.Nodes;
using LoadTestStudio.Core.Models;
using LoadTestStudio.Core.Serialization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Core.Tests.Serialization;

[TestClass]
public class TestPlanSerializerHardeningTests
{
    private string _directory = null!;

    private string PlanPath =>
        Path.Combine(_directory, "plan.json");

    [TestInitialize]
    public void Initialize()
    {
        _directory = Path.Combine(
            Path.GetTempPath(),
            $"LoadTestStudio-{Guid.NewGuid():N}");

        Directory.CreateDirectory(_directory);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(
                _directory,
                recursive: true);
        }
    }

    private static TestPlan CreateValidPlan()
    {
        var plan = new TestPlan
        {
            Name = "Sample Test Plan"
        };

        plan.Variables["BaseUrl"] =
            "https://example.com";

        plan.Children.Add(new ThreadGroup
        {
            Name = "Main Thread Group",
            VirtualUsers = 10,
            RampUpSeconds = 5,
            LoopCount = 3
        });

        return plan;
    }

    private async Task<JsonObject> CreateValidJsonAsync()
    {
        await TestPlanSerializer.SaveAsync(
            CreateValidPlan(),
            PlanPath);

        string json =
            await File.ReadAllTextAsync(PlanPath);

        return JsonNode.Parse(json)!.AsObject();
    }

    private async Task WriteJsonAsync(
        JsonObject json)
    {
        await File.WriteAllTextAsync(
            PlanPath,
            json.ToJsonString());
    }

    private void AssertNoTemporaryFiles()
    {
        string[] files = Directory.GetFiles(
            _directory,
            ".loadtest-*.tmp");

        Assert.AreEqual(0, files.Length);
    }

    [TestMethod]
    public async Task SaveAndLoad_ShouldPreserveElementIds()
    {
        var original = CreateValidPlan();

        await TestPlanSerializer.SaveAsync(
            original,
            PlanPath);

        var loaded =
            await TestPlanSerializer.LoadAsync(PlanPath);

        Assert.AreEqual(
            original.Id,
            loaded.Id);

        Assert.AreEqual(
            original.Children[0].Id,
            loaded.Children[0].Id);
    }

    [TestMethod]
    public async Task SaveAndLoad_ShouldPreserveDisabledElements()
    {
        var original = CreateValidPlan();

        original.Enabled = false;
        original.Children[0].Enabled = false;

        await TestPlanSerializer.SaveAsync(
            original,
            PlanPath);

        var loaded =
            await TestPlanSerializer.LoadAsync(PlanPath);

        Assert.IsFalse(loaded.Enabled);
        Assert.IsFalse(loaded.Children[0].Enabled);
    }

    [TestMethod]
    public async Task SaveAndLoad_ShouldPreserveVariableComparer()
    {
        await TestPlanSerializer.SaveAsync(
            CreateValidPlan(),
            PlanPath);

        var loaded =
            await TestPlanSerializer.LoadAsync(PlanPath);

        Assert.AreEqual(
            "https://example.com",
            loaded.Variables["baseurl"]);

        loaded.Variables["BASEURL"] =
            "https://updated.example.com";

        Assert.AreEqual(
            1,
            loaded.Variables.Count);

        Assert.AreEqual(
            "https://updated.example.com",
            loaded.Variables["BaseUrl"]);
    }

    [TestMethod]
    public async Task Save_ShouldReplaceExistingValidFile()
    {
        var plan = CreateValidPlan();

        await TestPlanSerializer.SaveAsync(
            plan,
            PlanPath);

        plan.Name = "Updated Test Plan";

        await TestPlanSerializer.SaveAsync(
            plan,
            PlanPath);

        var loaded =
            await TestPlanSerializer.LoadAsync(PlanPath);

        Assert.AreEqual(
            "Updated Test Plan",
            loaded.Name);

        AssertNoTemporaryFiles();
    }

    [TestMethod]
    public async Task Save_ShouldPreserveExistingFileWhenValidationFails()
    {
        var plan = CreateValidPlan();

        await TestPlanSerializer.SaveAsync(
            plan,
            PlanPath);

        byte[] original =
            await File.ReadAllBytesAsync(PlanPath);

        plan.Name = "";

        await Assert.ThrowsExactlyAsync<
            InvalidDataException>(
                () => TestPlanSerializer.SaveAsync(
                    plan,
                    PlanPath));

        byte[] current =
            await File.ReadAllBytesAsync(PlanPath);

        CollectionAssert.AreEqual(
            original,
            current);

        AssertNoTemporaryFiles();
    }

    [TestMethod]
    public async Task Save_ShouldPreserveExistingFileWhenCancelled()
    {
        var plan = CreateValidPlan();

        await TestPlanSerializer.SaveAsync(
            plan,
            PlanPath);

        byte[] original =
            await File.ReadAllBytesAsync(PlanPath);

        plan.Name = "Cancelled Update";

        using var cancellationSource =
            new CancellationTokenSource();

        cancellationSource.Cancel();

        await Assert.ThrowsExactlyAsync<
            OperationCanceledException>(
                () => TestPlanSerializer.SaveAsync(
                    plan,
                    PlanPath,
                    cancellationSource.Token));

        byte[] current =
            await File.ReadAllBytesAsync(PlanPath);

        CollectionAssert.AreEqual(
            original,
            current);

        AssertNoTemporaryFiles();
    }

    [TestMethod]
    public async Task Save_ShouldNotCreateFileWhenCancelled()
    {
        using var cancellationSource =
            new CancellationTokenSource();

        cancellationSource.Cancel();

        await Assert.ThrowsExactlyAsync<
            OperationCanceledException>(
                () => TestPlanSerializer.SaveAsync(
                    CreateValidPlan(),
                    PlanPath,
                    cancellationSource.Token));

        Assert.IsFalse(File.Exists(PlanPath));

        AssertNoTemporaryFiles();
    }

    [TestMethod]
    public async Task Load_ShouldSupportCancellation()
    {
        await TestPlanSerializer.SaveAsync(
            CreateValidPlan(),
            PlanPath);

        using var cancellationSource =
            new CancellationTokenSource();

        cancellationSource.Cancel();

        await Assert.ThrowsExactlyAsync<
            OperationCanceledException>(
                () => TestPlanSerializer.LoadAsync(
                    PlanPath,
                    cancellationSource.Token));
    }

    [TestMethod]
    public async Task Save_ShouldCreateMissingDirectory()
    {
        string path = Path.Combine(
            _directory,
            "nested",
            "plan.json");

        await TestPlanSerializer.SaveAsync(
            CreateValidPlan(),
            path);

        Assert.IsTrue(File.Exists(path));
    }

    [TestMethod]
    public async Task Save_ShouldCleanTemporaryFileWhenReplacementFails()
    {
        string destinationDirectory =
            Path.Combine(_directory, "blocked.json");

        Directory.CreateDirectory(destinationDirectory);

        Exception? capturedException = null;

        try
        {
            await TestPlanSerializer.SaveAsync(
                CreateValidPlan(),
                destinationDirectory);
        }
        catch (IOException exception)
        {
            capturedException = exception;
        }
        catch (UnauthorizedAccessException exception)
        {
            capturedException = exception;
        }

        Assert.IsNotNull(capturedException);

        Assert.IsTrue(
            Directory.Exists(destinationDirectory));

        AssertNoTemporaryFiles();
    }
    [TestMethod]
    [DataRow("id")]
    [DataRow("name")]
    [DataRow("enabled")]
    [DataRow("children")]
    [DataRow("variables")]
    [DataRow("schemaVersion")]
    public async Task Load_ShouldRejectMissingRequiredRootProperty(
        string property)
    {
        var json = await CreateValidJsonAsync();

        Assert.IsTrue(json.Remove(property));

        await WriteJsonAsync(json);

        await Assert.ThrowsExactlyAsync<
            InvalidDataException>(
                () => TestPlanSerializer.LoadAsync(
                    PlanPath));
    }

    [TestMethod]
    [DataRow("id")]
    [DataRow("name")]
    [DataRow("enabled")]
    [DataRow("children")]
    [DataRow("virtualUsers")]
    [DataRow("rampUpSeconds")]
    [DataRow("loopCount")]
    public async Task Load_ShouldRejectMissingRequiredThreadGroupProperty(
        string property)
    {
        var json = await CreateValidJsonAsync();

        var group =
            json["children"]![0]!.AsObject();

        Assert.IsTrue(group.Remove(property));

        await WriteJsonAsync(json);

        await Assert.ThrowsExactlyAsync<
            InvalidDataException>(
                () => TestPlanSerializer.LoadAsync(
                    PlanPath));
    }

    [TestMethod]
    public async Task Load_ShouldRejectUnsupportedSchema()
    {
        var json = await CreateValidJsonAsync();

        json["schemaVersion"] = 999;

        await WriteJsonAsync(json);

        var exception =
            await Assert.ThrowsExactlyAsync<
                InvalidDataException>(
                    () => TestPlanSerializer.LoadAsync(
                        PlanPath));

        StringAssert.Contains(
            exception.Message,
            "Unsupported schema version");
    }

    [TestMethod]
    public async Task Load_ShouldRejectUnknownRootProperty()
    {
        var json = await CreateValidJsonAsync();

        json["unknownProperty"] = true;

        await WriteJsonAsync(json);

        await Assert.ThrowsExactlyAsync<
            InvalidDataException>(
                () => TestPlanSerializer.LoadAsync(
                    PlanPath));
    }

    [TestMethod]
    public async Task Load_ShouldRejectUnknownElementType()
    {
        var json = await CreateValidJsonAsync();

        json["children"]![0]!["$type"] =
            "unsupportedSampler";

        await WriteJsonAsync(json);

        await Assert.ThrowsExactlyAsync<
            InvalidDataException>(
                () => TestPlanSerializer.LoadAsync(
                    PlanPath));
    }

    [TestMethod]
    public async Task Load_ShouldRejectNullPlan()
    {
        await File.WriteAllTextAsync(
            PlanPath,
            "null");

        await Assert.ThrowsExactlyAsync<
            InvalidDataException>(
                () => TestPlanSerializer.LoadAsync(
                    PlanPath));
    }

    [TestMethod]
    public async Task Load_ShouldRejectNullVariables()
    {
        var json = await CreateValidJsonAsync();

        json["variables"] = null;

        await WriteJsonAsync(json);

        await Assert.ThrowsExactlyAsync<
            InvalidDataException>(
                () => TestPlanSerializer.LoadAsync(
                    PlanPath));
    }

    [TestMethod]
    public async Task Load_ShouldRejectNullChildren()
    {
        var json = await CreateValidJsonAsync();

        json["children"] = null;

        await WriteJsonAsync(json);

        await Assert.ThrowsExactlyAsync<
            InvalidDataException>(
                () => TestPlanSerializer.LoadAsync(
                    PlanPath));
    }

    [TestMethod]
    public async Task Load_ShouldRejectDuplicateVariableNames()
    {
        var json = await CreateValidJsonAsync();

        json["variables"] = new JsonObject
        {
            ["Token"] = "first",
            ["token"] = "second"
        };

        await WriteJsonAsync(json);

        await Assert.ThrowsExactlyAsync<
            InvalidDataException>(
                () => TestPlanSerializer.LoadAsync(
                    PlanPath));
    }

    [TestMethod]
    public async Task Load_ShouldRejectDuplicateJsonProperties()
    {
        var json = await CreateValidJsonAsync();

        string validJson = json.ToJsonString();

        string invalidJson =
            "{\"name\":\"Duplicate\"," +
            validJson[1..];

        await File.WriteAllTextAsync(
            PlanPath,
            invalidJson);

        await Assert.ThrowsExactlyAsync<
            InvalidDataException>(
                () => TestPlanSerializer.LoadAsync(
                    PlanPath));
    }

    [TestMethod]
    public async Task Load_ShouldRejectInvalidThreadGroupConfiguration()
    {
        var json = await CreateValidJsonAsync();

        json["children"]![0]!["virtualUsers"] = 0;

        await WriteJsonAsync(json);

        await Assert.ThrowsExactlyAsync<
            InvalidDataException>(
                () => TestPlanSerializer.LoadAsync(
                    PlanPath));
    }

    [TestMethod]
    public async Task Load_ShouldRejectDuplicateElementIds()
    {
        var json = await CreateValidJsonAsync();

        json["children"]![0]!["id"] =
            json["id"]!.DeepClone();

        await WriteJsonAsync(json);

        await Assert.ThrowsExactlyAsync<
            InvalidDataException>(
                () => TestPlanSerializer.LoadAsync(
                    PlanPath));
    }

    [TestMethod]
    public async Task Load_ShouldThrowWhenFileDoesNotExist()
    {
        await Assert.ThrowsExactlyAsync<
            FileNotFoundException>(
                () => TestPlanSerializer.LoadAsync(
                    PlanPath));
    }
}