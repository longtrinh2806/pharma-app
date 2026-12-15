import { useQuery } from '@tanstack/react-query';
import { conversationService } from '@/features/conversation/services/conversationService';
import { conversationKeys } from '@/features/conversation/queryKeys';

export function useConversationDetailQuery(id: string | undefined) {
    return useQuery({
        queryKey: conversationKeys.detail(id!),
        queryFn: () => conversationService.getConversationDetail(id!),
        enabled: !!id,
    });
}
