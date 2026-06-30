using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Pharma.AiAssistant.Application.Models;

namespace Pharma.AiAssistant.Infrastructure.Tools;

public sealed class ListDrugClassesTool(
    HttpClient httpClient,
    ILogger<ListDrugClassesTool> logger,
    IHttpContextAccessor httpContextAccessor
) : IToolDefinition
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public string Name => "list_drug_classes";

    public string Description => "List all available drug classes in the knowledge base. Call this first when you don't know which drug class to search in.";

    public JsonObject InputSchema => new()
    {
        ["type"] = "object",
        ["properties"] = new JsonObject()
    };

    public async Task<ToolExecutionResult> ExecuteAsync(string toolUseId, JsonObject input, CancellationToken cancellationToken)
    {
        var token = httpContextAccessor.HttpContext?.Request.Headers.Authorization.ToString();

        if (!string.IsNullOrEmpty(token))
        {
            httpClient.DefaultRequestHeaders.Authorization = AuthenticationHeaderValue.Parse(token);
        }

        var drugClassesResponse = await httpClient.GetAsync("api/document/documentclass", cancellationToken);

        if (!drugClassesResponse.IsSuccessStatusCode)
        {
            return new ToolExecutionResult(toolUseId, $"Failed to retrieve drug classes: {drugClassesResponse.ReasonPhrase}", IsError: true);
        }
        
        var json = await drugClassesResponse.Content.ReadAsStringAsync(cancellationToken);
        
        logger.LogError("Drug classes response: {Response}", json);

        var envelope = JsonSerializer.Deserialize<DrugClassListResponse>(json, JsonOptions);
        var drugClasses = envelope?.Value;

        if (drugClasses is null || drugClasses.Count == 0)
        {
            return new ToolExecutionResult(toolUseId, "No drug classes found.", IsError: true);
        }
        
        var output = string.Join("\n", drugClasses.Select(c => $"- {c.DrugClassId}: {c.Name}"));

        return new ToolExecutionResult(toolUseId, output, IsError: false);
    }
}

internal sealed record DrugClassListResponse(List<DrugClassDto> Value);

internal sealed record DrugClassDto(Guid DrugClassId, string Name, string Description);
