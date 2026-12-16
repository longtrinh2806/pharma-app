using System.Text.Json.Serialization;
using Pharma.AiAssistant.Domain.Ai.Messages;

namespace Pharma.AiAssistant.Domain.Ai.Runtime;

/// <summary>
/// Base type for all events emitted during an agent streaming run.
/// Use pattern matching to handle each variant:
/// <code>
/// await foreach (var evt in agent.StreamAsync(...))
/// {
///     switch (evt)
///     {
///         case TextChunk text:      /* stream to user */     break;
///         case ThinkingChunk think: /* show reasoning */     break;
///         case ToolUseEvent tool:   /* log tool call */      break;
///         case ToolResultEvent res: /* log tool result */    break;
///         case SourcesEvent src:    /* citation chips */      break;
///         case DoneEvent done:      /* save to DB */         break;
///     }
/// }
/// </code>
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(TextChunk), "text")]
[JsonDerivedType(typeof(ThinkingChunk), "thinking")]
[JsonDerivedType(typeof(ToolUseEvent), "tool_use")]
[JsonDerivedType(typeof(ToolResultEvent), "tool_result")]
[JsonDerivedType(typeof(SourcesEvent), "sources")]
[JsonDerivedType(typeof(DoneEvent), "done")]
public abstract record StreamEvent;

/// <summary>Normal text delta — stream this directly to the user.</summary>
public sealed record TextChunk(string Text) : StreamEvent;

/// <summary>
/// Model's internal reasoning (extended thinking).
/// Only emitted by models that support it (e.g. deepseek-r1, claude-3-7-sonnet).
/// </summary>
public sealed record ThinkingChunk(string Thinking) : StreamEvent;

/// <summary>LLM requested a tool call — AgentRunner will execute it.</summary>
public sealed record ToolUseEvent(ToolUseBlock Block) : StreamEvent;

/// <summary>Tool finished executing — result fed back to LLM.</summary>
public sealed record ToolResultEvent(ToolResultBlock Block) : StreamEvent;

/// <summary>
/// Structured sources found by a tool call (e.g. search_drug), for citation display.
/// Emitted alongside ToolResultEvent — the LLM only sees the string in ToolResultBlock.Content,
/// this event carries the structured data for the frontend to render as citation chips.
/// </summary>
public sealed record SourcesEvent(string ToolUseId, IReadOnlyList<Source> Sources) : StreamEvent;

public sealed record Source(string DrugName, string FileName, float Score, string ChunkText, string DocumentId);

/// <summary>
/// Run completed. Carries the final aggregated result.
/// Always the last event in a successful stream.
/// </summary>
public sealed record DoneEvent(RunResult Result) : StreamEvent;
