import { useState, useEffect, useCallback, useRef } from 'react';
import type { ConversationSummary } from '@/features/conversation/types';
import { conversationService } from '@/features/conversation/services/conversationService';

export function useConversationList() {
    const [conversations, setConversations] = useState<ConversationSummary[]>([]);
    const [loading, setLoading] = useState(false);
    const [hasMore, setHasMore] = useState(true);
    const pageRef = useRef(1);
    const loadingRef = useRef(false);

    const load = useCallback(async (reset = false) => {
        if (loadingRef.current) return;
        loadingRef.current = true;
        setLoading(true);
        try {
            const page = reset ? 1 : pageRef.current;
            const result = await conversationService.getConversations(page);
            if (reset) {
                setConversations(result.items);
                pageRef.current = 2;
            } else {
                setConversations(prev => [...prev, ...result.items]);
                pageRef.current = page + 1;
            }
            setHasMore(result.hasNextPage);
        } catch {
            // non-critical sidebar
        } finally {
            loadingRef.current = false;
            setLoading(false);
        }
    }, []);

    useEffect(() => { load(true); }, [load]);

    const loadMore = useCallback(() => {
        if (!loadingRef.current && hasMore) load();
    }, [hasMore, load]);

    const refresh = useCallback(() => {
        pageRef.current = 1;
        load(true);
    }, [load]);

    return { conversations, loading, hasMore, loadMore, refresh };
}
