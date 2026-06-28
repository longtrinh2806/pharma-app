using System.Text.Json.Nodes;

namespace Pharma.AiAssistant.Application.Features.Tools.DTOs;

public record ExecuteToolRequest(string ToolName, JsonObject Input);
