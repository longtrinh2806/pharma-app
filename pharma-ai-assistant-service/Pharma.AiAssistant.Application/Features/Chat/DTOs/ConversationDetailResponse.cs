using Pharma.SharedKernel.Application.Models;

namespace Pharma.AiAssistant.Application.Features.Chat.DTOs;

public sealed record ConversationDetailResponse(
    Guid ConversationId,
    Pagination<ChatMessageResponse> Messages,
    DateTime CreatedAt
);
