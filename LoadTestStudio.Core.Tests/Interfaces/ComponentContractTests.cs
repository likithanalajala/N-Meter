
using System.Text;
using LoadTestStudio.Core.Execution;
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Core.Results;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LoadTestStudio.Core.Tests.Interfaces;

[TestClass]
public class ComponentContractTests
{
    private static VirtualUserContext CreateContext()
    {
        var context = new VirtualUserContext(
            1, Guid.NewGuid());

        context.AdvanceIteration();

        return context;
    }

    private sealed class FakeSampler : ISampler
    {
        public Task<SamplerExecutionResult> ExecuteAsync(
            VirtualUserContext context,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var result = new SampleResult(
                Guid.NewGuid(),
                "Fake Sampler",
                context.ThreadGroupId,
                context.VirtualUserId,
                context.Iteration,
                DateTimeOffset.UtcNow,
                TimeSpan.FromMilliseconds(100),
                SampleOutcome.Success,
                "200");

            var response = new SampleResponse(
                Encoding.UTF8.GetBytes("sample-token"),
                "text/plain");

            return Task.FromResult(
                new SamplerExecutionResult(
                    result, response));
        }
    }

    private sealed class FakeTimer : Core.Interfaces.ITimer
    {
        public Task DelayAsync(
            VirtualUserContext context,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            context.SetVariable("TimerExecuted", "true");

            return Task.CompletedTask;
        }
    }

    private sealed class FakePreProcessor : IPreProcessor
    {
        public Task ProcessAsync(
            VirtualUserContext context,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            context.SetVariable("Username", "test-user");

            return Task.CompletedTask;
        }
    }

    private sealed class FakePostProcessor : IPostProcessor
    {
        public Task ProcessAsync(
            VirtualUserContext context,
            SamplerExecutionResult executionResult,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (executionResult.Response is not null)
            {
                string token = Encoding.UTF8.GetString(
                    executionResult.Response.Body.Span);

                context.SetVariable("Token", token);
            }

            return Task.CompletedTask;
        }
    }

    private sealed class FakeAssertion : IAssertion
    {
        public Task<AssertionResult> EvaluateAsync(
            VirtualUserContext context,
            SamplerExecutionResult executionResult,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var result =
                executionResult.Result.ResponseCode == "200"
                    ? AssertionResult.Passed()
                    : AssertionResult.Failed(
                        "Unexpected response code.");

            return Task.FromResult(result);
        }
    }

    private sealed class FakeListener : IResultListener
    {
        public SampleResult? ReceivedResult
        {
            get;
            private set;
        }

        public Task OnSampleCompletedAsync(
            SampleResult result,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ReceivedResult = result;

            return Task.CompletedTask;
        }
    }

    [TestMethod]
    public async Task Sampler_ShouldReturnExecutionResult()
    {
        var context = CreateContext();

        ISampler sampler = new FakeSampler();

        var executionResult =
            await sampler.ExecuteAsync(context);

        Assert.IsTrue(executionResult.Result.IsSuccess);

        Assert.AreEqual(
            context.VirtualUserId,
            executionResult.Result.VirtualUserId);

        Assert.IsNotNull(executionResult.Response);
    }

    [TestMethod]
    public async Task Timer_ShouldSupportExecutionContext()
    {
        var context = CreateContext();

        Core.Interfaces.ITimer timer = new FakeTimer();

        await timer.DelayAsync(context);

        Assert.AreEqual(
            "true",
            context.GetVariable("TimerExecuted"));
    }

    [TestMethod]
    public async Task PreProcessor_ShouldUpdateVariables()
    {
        var context = CreateContext();

        IPreProcessor processor = new FakePreProcessor();

        await processor.ProcessAsync(context);

        Assert.AreEqual(
            "test-user",
            context.GetVariable("Username"));
    }

    [TestMethod]
    public async Task PostProcessor_ShouldAccessResponse()
    {
        var context = CreateContext();

        ISampler sampler = new FakeSampler();

        var executionResult =
            await sampler.ExecuteAsync(context);

        IPostProcessor processor = new FakePostProcessor();

        await processor.ProcessAsync(
            context, executionResult);

        Assert.AreEqual(
            "sample-token",
            context.GetVariable("Token"));
    }

    [TestMethod]
    public async Task Assertion_ShouldEvaluateSample()
    {
        var context = CreateContext();

        ISampler sampler = new FakeSampler();

        var executionResult =
            await sampler.ExecuteAsync(context);

        IAssertion assertion = new FakeAssertion();

        var result = await assertion.EvaluateAsync(
            context, executionResult);

        Assert.IsTrue(result.IsSuccess);
    }

    [TestMethod]
    public async Task Listener_ShouldReceiveSampleResult()
    {
        var context = CreateContext();

        ISampler sampler = new FakeSampler();

        var executionResult =
            await sampler.ExecuteAsync(context);

        var listener = new FakeListener();

        IResultListener contract = listener;

        await contract.OnSampleCompletedAsync(
            executionResult.Result);

        Assert.AreSame(
            executionResult.Result,
            listener.ReceivedResult);
    }

    [TestMethod]
    public async Task Sampler_ShouldSupportCancellation()
    {
        var context = CreateContext();

        ISampler sampler = new FakeSampler();

        using var cancellationSource =
            new CancellationTokenSource();

        cancellationSource.Cancel();

        await Assert.ThrowsExactlyAsync<
            OperationCanceledException>(
                async () =>
                {
                    await sampler.ExecuteAsync(
                        context,
                        cancellationSource.Token);
                });
    }

    [TestMethod]
    public async Task Components_ShouldWorkTogether()
    {
        var context = CreateContext();

        IPreProcessor preProcessor =
            new FakePreProcessor();

        Core.Interfaces.ITimer timer = new FakeTimer();

        ISampler sampler = new FakeSampler();

        IPostProcessor postProcessor =
            new FakePostProcessor();

        IAssertion assertion = new FakeAssertion();

        var listener = new FakeListener();

        await preProcessor.ProcessAsync(context);

        await timer.DelayAsync(context);

        var executionResult =
            await sampler.ExecuteAsync(context);

        await postProcessor.ProcessAsync(
            context, executionResult);

        var assertionResult =
            await assertion.EvaluateAsync(
                context, executionResult);

        Assert.IsTrue(assertionResult.IsSuccess);

        await listener.OnSampleCompletedAsync(
            executionResult.Result);

        Assert.AreEqual(
            "test-user",
            context.GetVariable("Username"));

        Assert.AreEqual(
            "true",
            context.GetVariable("TimerExecuted"));

        Assert.AreEqual(
            "sample-token",
            context.GetVariable("Token"));

        Assert.AreSame(
            executionResult.Result,
            listener.ReceivedResult);
    }
}
