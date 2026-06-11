namespace Pharma.AiAssistant.Application.Features.Chat.DTOs;

public class ConversationsResponse
{
    public required string ConversationId { get; init; }

    public required string ConversationName { get; init; }

    public required DateTime CreatedAt { get; init; }
}