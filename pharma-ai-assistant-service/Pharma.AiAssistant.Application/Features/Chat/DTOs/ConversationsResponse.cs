namespace Pharma.AiAssistant.Application.Features.Chat.DTOs;

public class ConversationsResponse
{
    public required Guid ConversationId { get; init; }

    public required string Title { get; init; }

    public required DateTime UpdatedAt { get; init; }
}