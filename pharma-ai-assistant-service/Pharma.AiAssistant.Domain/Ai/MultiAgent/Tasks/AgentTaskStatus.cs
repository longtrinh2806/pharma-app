namespace Pharma.AiAssistant.Domain.Ai.MultiAgent.Tasks;

public enum AgentTaskStatus
{
    Pending,
    Blocked,
    InProgress,
    Completed,
    Failed,
    Skipped
}