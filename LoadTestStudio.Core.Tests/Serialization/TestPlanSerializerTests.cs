
using System.Text.Json;
using LoadTestStudio.Core.Models;
using LoadTestStudio.Core.Serialization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Core.Tests.Serialization;

[TestClass]
public class TestPlanSerializerTests
{
    private static string CreateTempFile()
    {
        return Path.Combine(
            Path.GetTempPath(),
            $"LoadTestStudio_{Guid.NewGuid()}.json");
    }

    [TestMethod]
    public async Task SaveAndLoad_ShouldPreserveTestPlan()
    {
        string path = CreateTempFile();

        try
        {
            var plan = new TestPlan
            {
                Name = "API Load Test",
                Variables =
                {
                    ["BaseUrl"] = "https://example.com"
                },
                Children =
                {
                    new ThreadGroup
                    {
                        Name = "Users",
                        VirtualUsers = 10,
                        RampUpSeconds = 10,
                        LoopCount = 5
                    }
                }
            };

            Guid originalId = plan.Id;
            Guid groupId = plan.Children[0].Id;

            await TestPlanSerializer.SaveAsync(plan, path);

            TestPlan loaded =
                await TestPlanSerializer.LoadAsync(path);

            Assert.AreEqual(originalId, loaded.Id);
            Assert.AreEqual(plan.Name, loaded.Name);
            Assert.AreEqual(
                TestPlan.CurrentSchemaVersion,
                loaded.SchemaVersion);

            Assert.AreEqual(
                "https://example.com",
                loaded.Variables["BaseUrl"]);

            Assert.AreEqual(1, loaded.Children.Count);

            Assert.IsInstanceOfType<ThreadGroup>(
                loaded.Children[0]);

            var group = (ThreadGroup)loaded.Children[0];

            Assert.AreEqual(groupId, group.Id);
            Assert.AreEqual(10, group.VirtualUsers);
            Assert.AreEqual(10, group.RampUpSeconds);
            Assert.AreEqual(5, group.LoopCount);
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [TestMethod]
    public async Task Load_ShouldRejectMalformedJson()
    {
        string path = CreateTempFile();

        try
        {
            await File.WriteAllTextAsync(
                path, "{ invalid json }");

            await Assert.ThrowsExactlyAsync<InvalidDataException>(
                () => TestPlanSerializer.LoadAsync(path));
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [TestMethod]
    public async Task Load_ShouldRejectUnsupportedSchemaVersion()
    {
        string path = CreateTempFile();

        try
        {
            await File.WriteAllTextAsync(
                path,
                """
                {
                    "schemaVersion": 999,
                    "name": "Unsupported Plan",
                    "children": [],
                    "variables": {}
                }
                """);

            await Assert.ThrowsExactlyAsync<InvalidDataException>(
                () => TestPlanSerializer.LoadAsync(path));
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [TestMethod]
    public async Task Save_ShouldRejectInvalidThreadGroup()
    {
        string path = CreateTempFile();

        try
        {
            var plan = new TestPlan
            {
                Name = "Invalid Plan",
                Children =
                {
                    new ThreadGroup
                    {
                        Name = "Invalid Users",
                        VirtualUsers = 0,
                        RampUpSeconds = 10,
                        LoopCount = 5
                    }
                }
            };

            await Assert.ThrowsExactlyAsync<InvalidDataException>(
                () => TestPlanSerializer.SaveAsync(plan, path));
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }
}
