export interface ConversationSummary {
    conversationId: string;
    title: string | null;
    updatedAt: string;
}

export interface ConversationPage {
    items: ConversationSummary[];
    totalPages: number;
    hasNextPage: boolean;
}

export interface ChatMessageResponse {
    messageId: string;
    role: 'user' | 'assistant';
    content: string;
    createdAt: string;
}

export interface ConversationDetail {
    conversationId: string;
    messages: ChatMessageResponse[];
}

export interface ChatMessage {
    role: 'user' | 'assistant';
    content: string;
    thinking?: string;
}
