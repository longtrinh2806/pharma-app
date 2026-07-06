import { createContext, useContext } from 'react';
import { useConversationList } from '@/features/conversation/hooks/useConversationList';

type ConversationListContextValue = ReturnType<typeof useConversationList>;

const ConversationListContext = createContext<ConversationListContextValue | null>(null);

export function ConversationListProvider({ children }: { children: React.ReactNode }) {
    const value = useConversationList();
    return (
        <ConversationListContext.Provider value={value}>
            {children}
        </ConversationListContext.Provider>
    );
}

export function useConversationListContext() {
    const ctx = useContext(ConversationListContext);
    if (!ctx) throw new Error('useConversationListContext must be used within ConversationListProvider');
    return ctx;
}
