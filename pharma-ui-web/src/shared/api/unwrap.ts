import type { ApiResponse } from '@/features/user/services/userService';

export function unwrap<T>(response: ApiResponse<T>): T {
    return response.value;
}
