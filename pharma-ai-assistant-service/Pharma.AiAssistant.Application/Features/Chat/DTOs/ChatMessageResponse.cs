using Pharma.AiAssistant.Domain.Entities;

namespace Pharma.AiAssistant.Application.Features.Chat.DTOs;

public sealed record ChatMessageResponse(
    Guid MessageId,
    string Sender,
    string Text,
    DateTime CreatedAt,
    IReadOnlyList<ToolCall>? ToolCalls
);