namespace Pharma.AiAssistant.Application.Features.Chat.DTOs;

public sealed record ConversationResponse(
    Guid ConversationId,
    IReadOnlyList<ChatMessageResponse> Messages,
    DateTime CreatedAt);

public sealed record ChatMessageResponse(
    Guid MessageId,
    string Sender,
    string Text,
    DateTime CreatedAt);
