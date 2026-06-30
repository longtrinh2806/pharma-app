using System.Text.Json.Nodes;
using Pharma.AiAssistant.Application.Models;

namespace Pharma.AiAssistant.Infrastructure.Tools;

public sealed class SearchDrugTool : IToolDefinition
{
    public string Name => "search_drug";

    public string Description => "Search pharmaceutical knowledge base for drug information. Use specific queries for best results (e.g. 'Warfarin dosage elderly renal failure').";

    public JsonObject InputSchema => new()
    {
        ["type"] = "object",
        ["properties"] = new JsonObject
        {
            ["query"] = new JsonObject
            {
                ["type"] = "string",
                ["description"] = "Semantic search query — be specific (drug name + topic)"
            },
            ["drug_class"] = new JsonObject
            {
                ["type"] = "string",
                ["description"] = "Optional drug class ID or slug to filter the search. ONLY populate this if the exact drug class was identified from a previous 'list_drug_classes' tool call or explicitly mentioned by the user. Otherwise, omit this parameter."
            }
        },
        ["required"] = new JsonArray { "query" }
    };

    public Task<ToolExecutionResult> ExecuteAsync(string toolUseId, JsonObject input, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("Vector search — implement in Phase 4");
}
