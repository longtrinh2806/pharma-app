using Pharma.AiAssistant.Domain.Ai.MultiAgent.Memory;

namespace Pharma.AiAssistant.Domain.Tests.Ai.MultiAgent.Memory;

public class SharedMemoryTests
{
    [Fact]
    public async Task WriteAsync_ThenGetSummary_ReturnsFormattedLine()
    {
        var memory = new SharedMemory();

        await memory.WriteAsync("A", "result", "Warfarin là thuốc chống đông...");

        var summary = await memory.GetSummaryAsync();

        Assert.Equal("A/result: Warfarin là thuốc chống đông...", summary);
    }

    [Fact]
    public async Task WriteAsync_SameNamespaceAndKeyTwice_OverwritesValue()
    {
        var memory = new SharedMemory();

        await memory.WriteAsync("A", "result", "first value");
        await memory.WriteAsync("A", "result", "second value");

        var summary = await memory.GetSummaryAsync();

        Assert.Equal("A/result: second value", summary);
    }

    [Fact]
    public async Task WriteAsync_DifferentKeysUnderSameNamespace_KeepsBoth()
    {
        var memory = new SharedMemory();

        await memory.WriteAsync("A", "result", "Warfarin là...");
        await memory.WriteAsync("A", "confidence", "high");

        var summary = await memory.GetSummaryAsync(["A"]);

        Assert.Contains("A/result: Warfarin là...", summary);
        Assert.Contains("A/confidence: high", summary);
    }

    [Fact]
    public async Task GetSummaryAsync_WithoutFilter_ReturnsEveryNamespace()
    {
        var memory = new SharedMemory();

        await memory.WriteAsync("A", "result", "Warfarin là...");
        await memory.WriteAsync("B", "result", "Amiodarone là...");

        var summary = await memory.GetSummaryAsync();

        Assert.Contains("A/result: Warfarin là...", summary);
        Assert.Contains("B/result: Amiodarone là...", summary);
    }

    [Fact]
    public async Task GetSummaryAsync_WithNamespaceFilter_ReturnsOnlyMatchingNamespaces()
    {
        var memory = new SharedMemory();

        await memory.WriteAsync("A", "result", "Warfarin là...");
        await memory.WriteAsync("B", "result", "Amiodarone là...");
        await memory.WriteAsync("C", "result", "Tương tác...");

        var summary = await memory.GetSummaryAsync(["A", "B"]);

        Assert.Contains("A/result: Warfarin là...", summary);
        Assert.Contains("B/result: Amiodarone là...", summary);
        Assert.DoesNotContain("C/result", summary);
    }

    [Fact]
    public async Task GetSummaryAsync_WhenNoEntriesWritten_ReturnsEmptyString()
    {
        var memory = new SharedMemory();

        var summary = await memory.GetSummaryAsync();

        Assert.Equal(string.Empty, summary);
    }

    [Fact]
    public async Task GetSummaryAsync_WhenFilterMatchesNoNamespace_ReturnsEmptyString()
    {
        var memory = new SharedMemory();

        await memory.WriteAsync("A", "result", "Warfarin là...");

        var summary = await memory.GetSummaryAsync(["does-not-exist"]);

        Assert.Equal(string.Empty, summary);
    }
}
