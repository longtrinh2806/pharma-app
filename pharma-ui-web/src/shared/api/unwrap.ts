import type { ApiResponse } from '@/features/user/services/userService';

export function unwrap<T>(response: ApiResponse<T>): T {
    if (!response.isSuccess) throw new Error(Object.values(response.errors ?? {}).flat().join(', ') || 'Request failed');
    return response.value;
}
