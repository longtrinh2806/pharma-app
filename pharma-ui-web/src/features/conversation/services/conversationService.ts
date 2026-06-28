import { aiAssistantApi } from '@/shared/api';
import { API_ENDPOINTS } from '@/shared/api/endpoints';
import { authStorageService } from '@/shared/services/authStorage.service';
import type { ConversationPage, ConversationDetail } from '@/features/conversation/types';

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

    async getConversationDetail(conversationId: string): Promise<ConversationDetail> {
        const res = await aiAssistantApi.get(API_ENDPOINTS.CONVERSATION.DETAIL(conversationId), {
            params: { pageNumber: 1, pageSize: 50 },
        });
        const value = res.data.value;
        const raw: { messageId: string; sender: string; text: string; createdAt: string }[] = value.messages?.data ?? [];
        return {
            conversationId: value.conversationId,
            messages: raw.reverse().map(m => ({
                messageId: m.messageId,
                role: m.sender as 'user' | 'assistant',
                content: m.text,
                createdAt: m.createdAt,
            })),
        };
    }

    async sendMessage(conversationId: string, message: string): Promise<string> {
        const res = await aiAssistantApi.post(
            API_ENDPOINTS.CONVERSATION.SEND_MESSAGE(conversationId),
            { message }
        );
        return res.data.value as string;
    }

    async streamMessage(
        conversationId: string,
        message: string,
        callbacks: {
            onText: (text: string) => void;
            onThinking?: (thinking: string) => void;
            onToolUse?: (toolName: string) => void;
            onDone?: () => void;
        },
    ): Promise<void> {
        const baseUrl = import.meta.env.VITE_AI_ASSISTANT_API_URL as string;
        const token = authStorageService.getAccessToken();
        const url = `${baseUrl}${API_ENDPOINTS.CONVERSATION.STREAM_MESSAGE(conversationId)}`;

        const response = await fetch(url, {
            method: 'POST',
            credentials: 'include',
            headers: {
                'Content-Type': 'application/json',
                'Accept': 'text/event-stream',
                ...(token ? { Authorization: `Bearer ${token}` } : {}),
            },
            body: JSON.stringify({ message }),
        });

        if (!response.ok || !response.body) throw new Error('Stream request failed');

        const reader = response.body.getReader();
        const decoder = new TextDecoder();
        let buffer = '';

        while (true) {
            const { done, value } = await reader.read();

            buffer += decoder.decode(value ?? new Uint8Array(), { stream: !done });
            const lines = buffer.split('\n');
            buffer = lines.pop() ?? '';

            for (const line of lines) {
                if (!line.startsWith('data: ')) continue;
                const raw = line.slice(6).trim();
                if (raw === '[DONE]') return;

                try {
                    const evt = JSON.parse(raw) as { type: string; text?: string; thinking?: string; block?: { name: string } };
                    if (evt.type === 'text' && evt.text)         callbacks.onText(evt.text);
                    if (evt.type === 'thinking' && evt.thinking) callbacks.onThinking?.(evt.thinking);
                    if (evt.type === 'tool_use' && evt.block)    callbacks.onToolUse?.(evt.block.name);
                    if (evt.type === 'done')                     callbacks.onDone?.();
                } catch { /* malformed SSE chunk — skip */ }
            }

            if (done) break;
        }
    }
}

export const conversationService = ConversationService.getInstance();
