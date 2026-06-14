export interface ConversationSummary {
    conversationId: string;
    title: string | null;
    updatedAt: string;
}

export interface ConversationPage {
    items: ConversationSummary[];
    totalPages: number;
    hasNextPage: boolean; // computed: currentPageNumber < totalPages
}
