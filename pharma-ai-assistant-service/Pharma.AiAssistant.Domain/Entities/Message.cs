using Pharma.SharedKernel.Domain;

namespace Pharma.AiAssistant.Domain.Entities;

public class Message : AuditableEntity
{
    public Guid MessageId { get; set; }

    public Guid ConversationId { get; set; }

    public string Role { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public int? InputTokens { get; set; }

    public int? OutputTokens { get; set; }

    public string? Model { get; set; }

    public List<ToolCall>? ToolCalls { get; set; }
}