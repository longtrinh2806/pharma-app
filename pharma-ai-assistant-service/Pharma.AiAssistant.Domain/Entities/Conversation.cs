using Pharma.SharedKernel.Domain;

namespace Pharma.AiAssistant.Domain.Entities;

public class Conversation : AuditableEntity
{
    public Guid ConversationId { get; set; }

    public Ulid UserId { get; set; }

    public string? Title { get; set; }

    public string? Summary { get; set; }

    public int SummarizedUpToCount { get; set; }
}