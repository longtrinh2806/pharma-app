using System.Text.Json.Nodes;

namespace Pharma.AiAssistant.Domain.Ai.Messages;

public abstract record ContentBlock(string Type);

public sealed record TextBlock(string Text) : ContentBlock("text");

public sealed record ToolUseBlock(string Id, string Name, JsonObject Input) : ContentBlock("tool_use");

public sealed record ToolResultBlock(string ToolUseId, string Content, bool? IsError = null) : ContentBlock("tool_result");