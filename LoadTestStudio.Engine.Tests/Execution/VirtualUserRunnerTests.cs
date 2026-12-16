
using LoadTestStudio.Core.Execution;
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Core.Results;
using LoadTestStudio.Engine.Execution;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Engine.Tests.Execution;

[TestClass]
public class VirtualUserRunnerTests
{
    private static VirtualUserContext CreateContext()
    {
        return new VirtualUserContext(1, Guid.NewGuid());
    }

    private static async Task<List<SampleResult>> CollectAsync(
        IAsyncEnumerable<SampleResult> results)
    {
        var collectedResults = new List<SampleResult>();

        await foreach (var result in results)
        {
            collectedResults.Add(result);
        }

        return collectedResults;
    }

    [TestMethod]
    public async Task RunAsync_ShouldExecuteSingleSampler()
    {
        var runner = new VirtualUserRunner();
        var context = CreateContext();
        var sampler = new FakeSampler("Login");

        var results = await CollectAsync(
            runner.RunAsync(context, [sampler], 1));

        Assert.HasCount(1, results);
        Assert.AreEqual("Login", results[0].SamplerName);
        Assert.IsTrue(results[0].IsSuccess);
    }

    [TestMethod]
    public async Task RunAsync_ShouldExecuteMultipleIterations()
    {
        var runner = new VirtualUserRunner();
        var context = CreateContext();
        var sampler = new FakeSampler("Login");

        var results = await CollectAsync(
            runner.RunAsync(context, [sampler], 3));

        Assert.HasCount(3, results);
        Assert.AreEqual(1L, results[0].Iteration);
        Assert.AreEqual(2L, results[1].Iteration);
        Assert.AreEqual(3L, results[2].Iteration);
        Assert.AreEqual(3L, context.Iteration);
    }

    [TestMethod]
    public async Task RunAsync_ShouldPreserveSamplerOrder()
    {
        var runner = new VirtualUserRunner();
        var context = CreateContext();

        ISampler[] samplers =
        [
            new FakeSampler("Login"),
            new FakeSampler("Get Employees")
        ];

        var results = await CollectAsync(
            runner.RunAsync(context, samplers, 2));

        var actualOrder = results
            .Select(result => result.SamplerName)
            .ToArray();

        string[] expectedOrder =
        [
            "Login",
            "Get Employees",
            "Login",
            "Get Employees"
        ];

        CollectionAssert.AreEqual(
            expectedOrder,
            actualOrder);
    }

    [TestMethod]
    public async Task RunAsync_ShouldPreserveUserIdentity()
    {
        var runner = new VirtualUserRunner();
        var groupId = Guid.NewGuid();
        var context = new VirtualUserContext(5, groupId);

        var results = await CollectAsync(
            runner.RunAsync(
                context,
                [new FakeSampler("Login")],
                2));

        foreach (var result in results)
        {
            Assert.AreEqual(5, result.VirtualUserId);
            Assert.AreEqual(groupId, result.ThreadGroupId);
        }
    }

    [TestMethod]
    public async Task RunAsync_ShouldPreserveVariablesBetweenSamplers()
    {
        var runner = new VirtualUserRunner();
        var context = CreateContext();

        var login = new FakeSampler(
            "Login",
            user => user.SetVariable("Token", "ABC123"));

        var getEmployees = new FakeSampler(
            "Get Employees",
            user => Assert.AreEqual(
                "ABC123",
                user.GetVariable("Token")));

        var results = await CollectAsync(
            runner.RunAsync(
                context,
                [login, getEmployees],
                1));

        Assert.HasCount(2, results);
        Assert.AreEqual("ABC123", context.GetVariable("Token"));
    }

    [TestMethod]
    public async Task RunAsync_ShouldPreserveVariablesBetweenIterations()
    {
        var runner = new VirtualUserRunner();
        var context = CreateContext();

        var sampler = new FakeSampler(
            "Counter",
            user =>
            {
                var previousValue =
                    user.GetVariable("Counter") ?? "0";

                var nextValue = int.Parse(previousValue) + 1;

                user.SetVariable(
                    "Counter",
                    nextValue.ToString());
            });

        await CollectAsync(
            runner.RunAsync(context, [sampler], 3));

        Assert.AreEqual("3", context.GetVariable("Counter"));
    }

    [TestMethod]
    public void RunAsync_ShouldRejectNullContext()
    {
        var runner = new VirtualUserRunner();

        Assert.ThrowsExactly<ArgumentNullException>(() =>
        {
            runner.RunAsync(
                null!,
                [new FakeSampler("Login")],
                1);
        });
    }

    [TestMethod]
    public void RunAsync_ShouldRejectNullSamplers()
    {
        var runner = new VirtualUserRunner();

        Assert.ThrowsExactly<ArgumentNullException>(() =>
        {
            runner.RunAsync(CreateContext(), null!, 1);
        });
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void RunAsync_ShouldRejectInvalidLoopCount(
        int loopCount)
    {
        var runner = new VirtualUserRunner();

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
        {
            runner.RunAsync(
                CreateContext(),
                [new FakeSampler("Login")],
                loopCount);
        });
    }

    [TestMethod]
    public void RunAsync_ShouldRejectEmptySamplerCollection()
    {
        var runner = new VirtualUserRunner();

        Assert.ThrowsExactly<ArgumentException>(() =>
        {
            runner.RunAsync(
                CreateContext(),
                Array.Empty<ISampler>(),
                1);
        });
    }

    [TestMethod]
    public void RunAsync_ShouldRejectNullSampler()
    {
        var runner = new VirtualUserRunner();

        ISampler[] samplers = [null!];

        Assert.ThrowsExactly<ArgumentException>(() =>
        {
            runner.RunAsync(
                CreateContext(),
                samplers,
                1);
        });
    }

    [TestMethod]
    public async Task RunAsync_ShouldRespectCancellationBeforeExecution()
    {
        var runner = new VirtualUserRunner();
        var context = CreateContext();
        var sampler = new FakeSampler("Login");

        using var cancellationSource =
            new CancellationTokenSource();

        cancellationSource.Cancel();

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(
            async () =>
            {
                await CollectAsync(
                    runner.RunAsync(
                        context,
                        [sampler],
                        1,
                        cancellationSource.Token));
            });

        Assert.AreEqual(0L, context.Iteration);
        Assert.AreEqual(0, sampler.ExecutionCount);
    }

    [TestMethod]
    public async Task RunAsync_ShouldStopBeforeNextSamplerWhenCancelled()
    {
        var runner = new VirtualUserRunner();
        var context = CreateContext();

        using var cancellationSource =
            new CancellationTokenSource();

        var firstSampler = new FakeSampler(
            "First",
            _ => cancellationSource.Cancel());

        var secondSampler = new FakeSampler("Second");

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(
            async () =>
            {
                await CollectAsync(
                    runner.RunAsync(
                        context,
                        [firstSampler, secondSampler],
                        1,
                        cancellationSource.Token));
            });

        Assert.AreEqual(1, firstSampler.ExecutionCount);
        Assert.AreEqual(0, secondSampler.ExecutionCount);
    }

    [TestMethod]
    public async Task RunAsync_ShouldStreamResultsIndividually()
    {
        var runner = new VirtualUserRunner();
        var context = CreateContext();

        var firstSampler = new FakeSampler("First");
        var secondSampler = new FakeSampler("Second");

        var stream = runner.RunAsync(
            context,
            [firstSampler, secondSampler],
            1);

        Assert.AreEqual(0, firstSampler.ExecutionCount);

        await using var enumerator =
            stream.GetAsyncEnumerator();

        Assert.IsTrue(await enumerator.MoveNextAsync());
        Assert.AreEqual("First", enumerator.Current.SamplerName);
        Assert.AreEqual(1, firstSampler.ExecutionCount);
        Assert.AreEqual(0, secondSampler.ExecutionCount);

        Assert.IsTrue(await enumerator.MoveNextAsync());
        Assert.AreEqual("Second", enumerator.Current.SamplerName);

        Assert.IsFalse(await enumerator.MoveNextAsync());
    }

    [TestMethod]
    public async Task RunAsync_ShouldUseSamplerSnapshot()
    {
        var runner = new VirtualUserRunner();
        var context = CreateContext();

        var samplers = new List<ISampler>
        {
            new FakeSampler("Original")
        };

        var stream = runner.RunAsync(
            context,
            samplers,
            1);

        samplers.Clear();
        samplers.Add(new FakeSampler("Replacement"));

        var results = await CollectAsync(stream);

        Assert.HasCount(1, results);
        Assert.AreEqual("Original", results[0].SamplerName);
    }

    [TestMethod]
    public async Task RunAsync_ShouldRejectPreviouslyUsedContext()
    {
        var runner = new VirtualUserRunner();
        var context = CreateContext();
        var sampler = new FakeSampler("Login");

        await CollectAsync(
            runner.RunAsync(context, [sampler], 1));

        Assert.ThrowsExactly<ArgumentException>(() =>
        {
            runner.RunAsync(context, [sampler], 1);
        });
    }

    [TestMethod]
    public async Task RunAsync_ShouldRejectRepeatedEnumeration()
    {
        var runner = new VirtualUserRunner();
        var context = CreateContext();

        var stream = runner.RunAsync(
            context,
            [new FakeSampler("Login")],
            1);

        await CollectAsync(stream);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            async () =>
            {
                await CollectAsync(stream);
            });
    }

    [TestMethod]
    public async Task RunAsync_ShouldRejectMismatchedResultIdentity()
    {
        var runner = new VirtualUserRunner();
        var context = CreateContext();

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            async () =>
            {
                await CollectAsync(
                    runner.RunAsync(
                        context,
                        [new InvalidIdentitySampler()],
                        1));
            });
    }

    [TestMethod]
    public async Task RunAsync_ShouldRejectNullExecutionResult()
    {
        var runner = new VirtualUserRunner();

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            async () =>
            {
                await CollectAsync(
                    runner.RunAsync(
                        CreateContext(),
                        [new NullResultSampler()],
                        1));
            });
    }

    [TestMethod]
    public async Task RunAsync_ShouldContinueAfterUnsuccessfulSample()
    {
        var runner = new VirtualUserRunner();
        var context = CreateContext();

        ISampler[] samplers =
        [
            new FakeSampler(
                "Failed Request",
                outcome: SampleOutcome.ProtocolFailure),

            new FakeSampler("Next Request")
        ];

        var results = await CollectAsync(
            runner.RunAsync(context, samplers, 1));

        Assert.HasCount(2, results);
        Assert.IsFalse(results[0].IsSuccess);
        Assert.IsTrue(results[1].IsSuccess);
    }

    private sealed class FakeSampler : ISampler
    {
        private readonly Guid _id = Guid.NewGuid();
        private readonly string _name;
        private readonly Action<VirtualUserContext>? _onExecute;
        private readonly SampleOutcome _outcome;

        public int ExecutionCount { get; private set; }

        public FakeSampler(
            string name,
            Action<VirtualUserContext>? onExecute = null,
            SampleOutcome outcome = SampleOutcome.Success)
        {
            _name = name;
            _onExecute = onExecute;
            _outcome = outcome;
        }

        public Task<SamplerExecutionResult> ExecuteAsync(
            VirtualUserContext context,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ExecutionCount++;

            _onExecute?.Invoke(context);

            var result = new SampleResult(
                samplerId: _id,
                samplerName: _name,
                threadGroupId: context.ThreadGroupId,
                virtualUserId: context.VirtualUserId,
                iteration: context.Iteration,
                startedAt: DateTimeOffset.UtcNow,
                elapsedTime: TimeSpan.FromMilliseconds(10),
                outcome: _outcome,
                responseCode: _outcome == SampleOutcome.Success
                    ? "200"
                    : "500");

            return Task.FromResult(
                new SamplerExecutionResult(result));
        }
    }

    private sealed class InvalidIdentitySampler : ISampler
    {
        public Task<SamplerExecutionResult> ExecuteAsync(
            VirtualUserContext context,
            CancellationToken cancellationToken = default)
        {
            var result = new SampleResult(
                samplerId: Guid.NewGuid(),
                samplerName: "Invalid Identity",
                threadGroupId: context.ThreadGroupId,
                virtualUserId: context.VirtualUserId + 1,
                iteration: context.Iteration,
                startedAt: DateTimeOffset.UtcNow,
                elapsedTime: TimeSpan.Zero,
                outcome: SampleOutcome.Success);

            return Task.FromResult(
                new SamplerExecutionResult(result));
        }
    }

    private sealed class NullResultSampler : ISampler
    {
        public Task<SamplerExecutionResult> ExecuteAsync(
            VirtualUserContext context,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<SamplerExecutionResult>(null!);
        }
    }
}