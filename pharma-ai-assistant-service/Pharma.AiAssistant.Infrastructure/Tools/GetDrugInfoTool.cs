using System.Text.Json.Nodes;
using Pharma.AiAssistant.Application.Models;

namespace Pharma.AiAssistant.Infrastructure.Tools;

public sealed class GetDrugInfoTool : IToolDefinition
{
    public string Name => "get_drug_info";

    public string Description => "Get detailed information about a drug including dosage, side effects, and contraindications.";

    public JsonObject InputSchema => new()
    {
        ["type"] = "object",
        ["properties"] = new JsonObject
        {
            ["drug_name"] = new JsonObject
            {
                ["type"] = "string",
                ["description"] = "The exact name of the drug"
            },
            ["info_type"] = new JsonObject
            {
                ["type"] = "string",
                ["description"] = "Type of information: dosage, side_effects, contraindications, interactions",
                ["enum"] = new JsonArray { "dosage", "side_effects", "contraindications", "interactions" }
            }
        },
        ["required"] = new JsonArray { "drug_name" }
    };

    public Task<ToolExecutionResult> ExecuteAsync(string toolUseId, JsonObject input, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("Vector search — implement in Phase 4");
}
