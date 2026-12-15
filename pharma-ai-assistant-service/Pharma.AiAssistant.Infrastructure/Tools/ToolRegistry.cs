namespace Pharma.AiAssistant.Infrastructure.Tools;

public sealed class ToolRegistry
{
    private readonly Dictionary<string, IToolDefinition> _tools = new();

    public void Register(IToolDefinition tool) => _tools[tool.Name] = tool;

    public IReadOnlyList<IToolDefinition> GetAll() => _tools.Values.ToList();

    public IToolDefinition? GetByName(string name) => _tools.GetValueOrDefault(name);
}
