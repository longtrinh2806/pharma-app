using Pharma.SharedKernel.Domain;

namespace Pharma.AiAssistant.Domain.Entities;

public class Message : AuditableEntity
{
    public Guid MessageId { get; set; }

    public Guid ConversationId { get; set; }

    public string Role { get; set; }

    public string Content { get; set; }

    public int? InputTokens { get; set; }

    public int? OutputTokens { get; set; }

    public string Model { get; set; }
}