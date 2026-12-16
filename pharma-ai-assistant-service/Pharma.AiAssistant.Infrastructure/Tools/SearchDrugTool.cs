using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Pharma.AiAssistant.Application.Models;
using Pharma.AiAssistant.Application.Services;
using Pharma.AiAssistant.Domain.Ai;
using Pharma.AiAssistant.Domain.Ai.Runtime;
using Pharma.SharedKernel.Application.Interfaces;

namespace Pharma.AiAssistant.Infrastructure.Tools;

public sealed class SearchDrugTool(
    ILogger<SearchDrugTool> logger,
    IEmbeddingService embeddingService,
    IVectorSearchService vectorSearchService
) : IToolDefinition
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

    public async Task<ToolExecutionResult> ExecuteAsync(string toolUseId, JsonObject input, CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogInformation("Executing tool: {ToolName} (ID: {ToolUseId})", Name, toolUseId);

            var query = input["query"]?.GetValue<string>();
            var drugClass = input["drug_class"]?.GetValue<string>();

            if (string.IsNullOrWhiteSpace(query))
            {
                return new ToolExecutionResult(toolUseId, "Query parameter is required.", IsError: true);
            }

            var vector = await embeddingService.GenerateEmbeddingAsync(query, cancellationToken);

            var results = await vectorSearchService.SearchAsync(
                vector: vector,
                collection: drugClass,
                topK: 5,
                cancellationToken: cancellationToken
            );

            if (results.Count == 0)
            {
                return new ToolExecutionResult(toolUseId, "No relevant drug information found.", IsError: false);
            }

            var context = string.Join("\n\n", results.Select(r =>
                $"[{r.DrugName} — {r.FileName}] (score: {r.Score:F2})\n{r.ChunkText}"));

            var sources = results.Select(r => new Source(r.DrugName, r.FileName, r.Score, r.ChunkText, r.DocumentId)).ToList();

            logger.LogInformation("Tool execution completed: {ToolName} (ID: {ToolUseId})", Name, toolUseId);

            return new ToolExecutionResult(toolUseId, context, IsError: false, Sources: sources);
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error occurred while executing tool: {ToolName} (ID: {ToolUseId})", Name, toolUseId);

            return new ToolExecutionResult(toolUseId, "An error occurred while searching for drug information.", IsError: true);
        }
    }
}
