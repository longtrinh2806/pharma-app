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
    toolCalls?: ToolCall[] | null;
}

/** A tool call as stored with an assistant message. */
export interface ToolCall {
    toolUseId: string;
    toolName: string;
    query: string | null;
    sources: Source[];
}

export interface ConversationDetail {
    conversationId: string;
    messages: ChatMessageResponse[];
}

export interface Source {
    documentId: string;
    drugName: string;
    fileName: string;
    score: number;
    chunkText: string;
}

export type ReasoningStep =
    | { kind: 'thinking'; text: string }
    | { kind: 'tool'; toolUseId: string; toolName: string; status: 'running' | 'done'; query?: string; sources?: Source[] }
    | { kind: 'done' };

export interface ChatMessage {
    role: 'user' | 'assistant';
    content: string;
    steps?: ReasoningStep[];
}
