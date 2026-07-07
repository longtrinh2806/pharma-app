import { useQuery, keepPreviousData } from '@tanstack/react-query';
import { api, API_ENDPOINTS } from '@/shared/api';
import { userKeys } from '@/features/user/queryKeys';
import type { LoginHistoryResponse } from '@/features/user/types';

export const LOGIN_HISTORY_PAGE_SIZE = 10;

export function useLoginHistoryQuery(page: number) {
    return useQuery({
        queryKey: userKeys.loginHistory(page),
        queryFn: async () => {
            const response = await api.get<LoginHistoryResponse>(API_ENDPOINTS.LOGIN_HISTORY, {
                params: { PageNumber: page, PageSize: LOGIN_HISTORY_PAGE_SIZE },
            });
            return response.data.value;
        },
        placeholderData: keepPreviousData,
    });
}
