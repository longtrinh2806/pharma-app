namespace Pharma.AiAssistant.Domain.Ai.MultiAgent.Tasks;

public class AgentTask
{
    public required string AgentTaskId { get; set; }

    public required string Title { get; set; }

    public required string Prompt { get; set; }

    public required string Assignee { get; set; }

    public IReadOnlyList<string> DependsOn { get; set; } = [];

    public AgentTaskStatus Status { get; internal set; }

    public string? Result { get; internal set; }
}