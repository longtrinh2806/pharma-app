import { useInfiniteQuery } from '@tanstack/react-query';
import { conversationService } from '@/features/conversation/services/conversationService';
import { conversationKeys } from '@/features/conversation/queryKeys';

export function useConversationsInfiniteQuery() {
    return useInfiniteQuery({
        queryKey: conversationKeys.list,
        queryFn: ({ pageParam }) => conversationService.getConversations(pageParam),
        initialPageParam: 1,
        getNextPageParam: (lastPage, allPages) =>
            lastPage.hasNextPage ? allPages.length + 1 : undefined,
    });
}
