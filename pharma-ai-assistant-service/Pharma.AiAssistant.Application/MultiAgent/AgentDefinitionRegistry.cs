namespace Pharma.AiAssistant.Application.MultiAgent;

/// <summary>
/// Looks up an <see cref="AgentDefinition"/> by name (matches <c>AgentTask.Assignee</c>).
/// Concrete definitions (e.g. "drug-retriever", "analyst") are registered at composition
/// root, not hard-coded here — this class only owns the lookup.
/// </summary>
public sealed class AgentDefinitionRegistry
{
    private readonly Dictionary<string, AgentDefinition> _definitions;

    public AgentDefinitionRegistry(IEnumerable<AgentDefinition> definitions)
    {
        _definitions = definitions.ToDictionary(d => d.Name);
    }

    /// <exception cref="InvalidOperationException">No definition is registered under <paramref name="name"/>.</exception>
    public AgentDefinition Get(string name)
    {
        if (!_definitions.TryGetValue(name, out var definition))
        {
            throw new InvalidOperationException(
                $"AgentDefinitionRegistry: no agent definition registered for \"{name}\".");
        }

        return definition;
    }
}