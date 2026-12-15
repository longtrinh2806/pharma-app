using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Pharma.AiAssistant.Application.Models;
using Pharma.AiAssistant.Application.Services;

namespace Pharma.AiAssistant.Infrastructure.Tools;

public sealed class ListDrugClassesTool(
    IVectorSearchService vectorSearchService,
    ILogger<ListDrugClassesTool> logger
) : IToolDefinition
{
    public string Name => "list_drug_classes";

    public string Description => "List all available drug classes in the knowledge base. Call this first when you don't know which drug class to search in.";

    public JsonObject InputSchema => new()
    {
        ["type"] = "object",
        ["properties"] = new JsonObject()
    };

    public async Task<ToolExecutionResult> ExecuteAsync(string toolUseId, JsonObject input, CancellationToken cancellationToken)
    {
        try
        {
            logger.LogInformation("Executing tool: {ToolName} (ID: {ToolUseId})", Name, toolUseId);

            var collections = await vectorSearchService.ListCollectionsAsync(cancellationToken);

            if (collections.Count == 0)
            {
                return new ToolExecutionResult(toolUseId, "No drug classes found.", IsError: false);
            }

            var output = string.Join("\n", collections.Select(c => $"- {c.Replace("drug-class-", "")}"));

            logger.LogInformation("Tool execution completed: {ToolName} (ID: {ToolUseId})", Name, toolUseId);

            return new ToolExecutionResult(toolUseId, output, IsError: false);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while executing tool: {ToolName} (ID: {ToolUseId})", Name, toolUseId);

            return new ToolExecutionResult(toolUseId, "An error occurred while fetching drug classes.", IsError: true);
        }
    }
}