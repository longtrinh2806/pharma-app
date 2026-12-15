using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Pharma.AiAssistant.Application.Models;
using Pharma.AiAssistant.Application.MultiAgent;
using Pharma.AiAssistant.Application.Services;
using Pharma.AiAssistant.Domain.Ai.Messages;
using Pharma.AiAssistant.Domain.Ai.Runtime;
using Pharma.AiAssistant.Infrastructure.MultiAgent;

namespace Pharma.AiAssistant.Infrastructure.Tests.MultiAgent;

public class AgentPoolTests
{
    private static readonly ChatOptions BaseOptions = new("test-model", 1000);

    private sealed class DelayedFakeAgentRunner(TimeSpan delay) : IAgentRunner
    {
        public readonly ConcurrentBag<(DateTime Start, DateTime End)> Calls = [];

        public async IAsyncEnumerable<StreamEvent> StreamAsync(
            IList<LlmMessage> messages,
            ChatOptions options,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var start = DateTime.UtcNow;
            await Task.Delay(delay, cancellationToken);
            Calls.Add((start, DateTime.UtcNow));

            yield return new DoneEvent(new RunResult("done", [], TokenUsage.Zero, 1));
        }
    }

    private sealed class NoDoneEventAgentRunner : IAgentRunner
    {
        public async IAsyncEnumerable<StreamEvent> StreamAsync(
            IList<LlmMessage> messages,
            ChatOptions options,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            yield return new TextChunk("partial output, never followed by DoneEvent");
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task RunAsync_TwoTasksSameAgentName_RunSequentially()
    {
        var runner = new DelayedFakeAgentRunner(TimeSpan.FromMilliseconds(100));
        var registry = new AgentDefinitionRegistry([new AgentDefinition("drug-retriever", "prompt")]);
        var pool = new AgentPool(runner, registry, BaseOptions, maxConcurrency: 2);

        var task1 = pool.RunAsync("drug-retriever", "find warfarin");
        var task2 = pool.RunAsync("drug-retriever", "find amiodarone");
        await Task.WhenAll(task1, task2);

        var calls = runner.Calls.OrderBy(c => c.Start).ToList();
        Assert.Equal(2, calls.Count);
        Assert.True(
            calls[1].Start >= calls[0].End,
            "Two tasks under the same agent name must not overlap in time.");
    }

    [Fact]
    public async Task RunAsync_TwoTasksDifferentAgentName_RunConcurrently()
    {
        var runner = new DelayedFakeAgentRunner(TimeSpan.FromMilliseconds(150));
        var registry = new AgentDefinitionRegistry(
        [
            new AgentDefinition("drug-retriever", "prompt A"),
            new AgentDefinition("analyst", "prompt B")
        ]);
        var pool = new AgentPool(runner, registry, BaseOptions, maxConcurrency: 2);

        var task1 = pool.RunAsync("drug-retriever", "find warfarin");
        var task2 = pool.RunAsync("analyst", "analyze interaction");
        await Task.WhenAll(task1, task2);

        var calls = runner.Calls.OrderBy(c => c.Start).ToList();
        Assert.Equal(2, calls.Count);
        Assert.True(
            calls[1].Start < calls[0].End,
            "Tasks under different agent names should overlap in time.");
    }

    [Fact]
    public async Task RunAsync_WhenPoolAtMaxConcurrency_EvenDifferentAgentNamesQueue()
    {
        var runner = new DelayedFakeAgentRunner(TimeSpan.FromMilliseconds(150));
        var registry = new AgentDefinitionRegistry(
        [
            new AgentDefinition("drug-retriever", "prompt A"),
            new AgentDefinition("analyst", "prompt B")
        ]);
        var pool = new AgentPool(runner, registry, BaseOptions, maxConcurrency: 1);

        var task1 = pool.RunAsync("drug-retriever", "find warfarin");
        var task2 = pool.RunAsync("analyst", "analyze interaction");
        await Task.WhenAll(task1, task2);

        var calls = runner.Calls.OrderBy(c => c.Start).ToList();
        Assert.True(
            calls[1].Start >= calls[0].End,
            "With maxConcurrency=1, the pool-wide cap must serialize even different agent names.");
    }

    [Fact]
    public async Task RunAsync_ReturnsRunResultFromDoneEvent()
    {
        var runner = new DelayedFakeAgentRunner(TimeSpan.Zero);
        var registry = new AgentDefinitionRegistry([new AgentDefinition("analyst", "prompt")]);
        var pool = new AgentPool(runner, registry, BaseOptions);

        var result = await pool.RunAsync("analyst", "some prompt");

        Assert.Equal("done", result.Output);
    }

    [Fact]
    public async Task RunAsync_WhenAgentNameNotRegistered_Throws()
    {
        var runner = new DelayedFakeAgentRunner(TimeSpan.Zero);
        var registry = new AgentDefinitionRegistry([]);
        var pool = new AgentPool(runner, registry, BaseOptions);

        await Assert.ThrowsAsync<InvalidOperationException>(() => pool.RunAsync("does-not-exist", "prompt"));
    }

    [Fact]
    public async Task RunAsync_WhenStreamEndsWithoutDoneEvent_Throws()
    {
        var runner = new NoDoneEventAgentRunner();
        var registry = new AgentDefinitionRegistry([new AgentDefinition("analyst", "prompt")]);
        var pool = new AgentPool(runner, registry, BaseOptions);

        await Assert.ThrowsAsync<InvalidOperationException>(() => pool.RunAsync("analyst", "prompt"));
    }
}
