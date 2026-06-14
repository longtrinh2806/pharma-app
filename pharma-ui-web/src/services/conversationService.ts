import aiAssistantApi from '@/api/aiAssistantApi';
import { API_ENDPOINTS } from '@/api/endpoints';
import type { ConversationPage } from '@/types/conversation';

class ConversationService {
    private static instance: ConversationService;

    static getInstance() {
        if (!ConversationService.instance) ConversationService.instance = new ConversationService();
        return ConversationService.instance;
    }

    async getConversations(pageNumber: number, pageSize = 20): Promise<ConversationPage> {
        const res = await aiAssistantApi.get(API_ENDPOINTS.CONVERSATION.LIST, { params: { pageNumber, pageSize } });
        const data = res.data.value;
        return {
            items: data?.data ?? [],
            totalPages: data?.totalPages ?? 0,
            hasNextPage: (data?.currentPageNumber ?? 0) < (data?.totalPages ?? 0),
        };
    }

    async createConversation(): Promise<string> {
        const res = await aiAssistantApi.post(API_ENDPOINTS.CONVERSATION.CREATE);
        return res.data.value as string;
    }
}

export const conversationService = ConversationService.getInstance();
