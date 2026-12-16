import {aiAssistantApi} from '@/shared/api';
import {API_ENDPOINTS} from '@/shared/api/endpoints';
import {authStorageService} from '@/shared/services/authStorage.service';
import {refreshAccessToken} from '@/shared/api/interceptors/response';
import {AUTH_ROUTES} from '@/shared/constants';
import type {ConversationPage, ConversationDetail, Source, ToolCall} from '@/features/conversation/types';

class ConversationService {
    private static instance: ConversationService;

    static getInstance() {
        if (!ConversationService.instance) ConversationService.instance = new ConversationService();
        return ConversationService.instance;
    }

    async getConversations(pageNumber: number, pageSize = 20): Promise<ConversationPage> {
        const res = await aiAssistantApi.get(API_ENDPOINTS.CONVERSATION.LIST, {params: {pageNumber, pageSize}});
        const data = res.data;
        return {
            items: data?.data ?? [],
            totalPages: data?.totalPages ?? 0,
            hasNextPage: (data?.currentPageNumber ?? 0) < (data?.totalPages ?? 0),
        };
    }

    async createConversation(): Promise<string> {
        const res = await aiAssistantApi.post(API_ENDPOINTS.CONVERSATION.CREATE);
        return res.data as string;
    }

    async getConversationDetail(conversationId: string): Promise<ConversationDetail> {
        const res = await aiAssistantApi.get(API_ENDPOINTS.CONVERSATION.DETAIL(conversationId), {
            params: {pageNumber: 1, pageSize: 50},
        });
        const value = res.data;
        const raw: {
            messageId: string;
            sender: string;
            text: string;
            createdAt: string;
            toolCalls: ToolCall[] | null;
        }[] = value.messages?.data ?? [];
        return {
            conversationId: value.conversationId,
            messages: raw.reverse().map(m => ({
                messageId: m.messageId,
                role: m.sender as 'user' | 'assistant',
                content: m.text,
                createdAt: m.createdAt,
                toolCalls: m.toolCalls,
            })),
        };
    }

    async sendMessage(conversationId: string, message: string): Promise<string> {
        const res = await aiAssistantApi.post(
            API_ENDPOINTS.CONVERSATION.SEND_MESSAGE(conversationId),
            {message}
        );
        return res.data as string;
    }

    async streamMessage(
        conversationId: string,
        message: string,
        callbacks: {
            onText: (text: string) => void;
            onThinking?: (thinking: string) => void;
            onToolUse?: (toolUseId: string, toolName: string, input?: Record<string, unknown>) => void;
            onSources?: (toolUseId: string, sources: Source[]) => void;
            onDone?: () => void;
        },
        signal?: AbortSignal,
    ): Promise<void> {
        const baseUrl = import.meta.env.VITE_AI_ASSISTANT_API_URL as string;
        const url = `${baseUrl}${API_ENDPOINTS.CONVERSATION.STREAM_MESSAGE(conversationId)}`;

        const doFetch = (token: string | null) => fetch(url, {
            method: 'POST',
            credentials: 'include',
            headers: {
                'Content-Type': 'application/json',
                'Accept': 'text/event-stream',
                ...(token ? {Authorization: `Bearer ${token}`} : {}),
            },
            body: JSON.stringify({message}),
            signal,
        });

        let response = await doFetch(authStorageService.getAccessToken());

        if (response.status === 401) {
            try {
                const accessToken = await refreshAccessToken();
                response = await doFetch(accessToken);
            } catch {
                authStorageService.clearAuthData();
                window.location.href = AUTH_ROUTES.LOGIN;
                throw new Error('Session expired');
            }
        }

        if (!response.ok || !response.body) throw new Error('Stream request failed');

        const reader = response.body.getReader();
        const decoder = new TextDecoder();
        let buffer = '';
        let isDone = false;

        const processLine = (line: string): boolean => {
            if (!line.startsWith('data: ')) return false;
            const raw = line.slice(6).trim();
            if (raw === '[DONE]') return true;

            try {
                const evt = JSON.parse(raw) as {
                    type: string;
                    text?: string;
                    thinking?: string;
                    block?: { id: string; name: string; input?: Record<string, unknown> };
                    toolUseId?: string;
                    sources?: Source[];
                };
                if (evt.type === 'text' && evt.text) callbacks.onText(evt.text);
                if (evt.type === 'thinking' && evt.thinking) callbacks.onThinking?.(evt.thinking);
                if (evt.type === 'tool_use' && evt.block) callbacks.onToolUse?.(evt.block.id, evt.block.name, evt.block.input);
                if (evt.type === 'sources' && evt.toolUseId && evt.sources) callbacks.onSources?.(evt.toolUseId, evt.sources);
                if (evt.type === 'done') callbacks.onDone?.();
            } catch (err) {
                console.warn('Malformed SSE chunk — skipped:', raw, err);
            }
            return false;
        };

        while (!isDone) {
            const {done, value} = await reader.read();

            buffer += decoder.decode(value ?? new Uint8Array(), {stream: !done});
            const lines = buffer.split('\n');
            buffer = lines.pop() ?? '';

            for (const line of lines) {
                if (processLine(line)) return;
            }

            if (done) {
                if (processLine(buffer)) return;
                isDone = true;
            }
        }
    }
}

export const conversationService = ConversationService.getInstance();
