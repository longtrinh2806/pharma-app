export const conversationKeys = {
    all: ['conversations'] as const,
    list: ['conversations', 'list'] as const,
    detail: (id: string) => ['conversations', 'detail', id] as const,
};
