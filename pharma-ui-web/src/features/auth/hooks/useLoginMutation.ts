import { useMutation } from '@tanstack/react-query';
import { authService } from '@/features/auth/services/authService';
import type { LoginRequest } from '@/features/auth/types';

export function useLoginMutation() {
    return useMutation({
        mutationFn: (data: LoginRequest) => authService.login(data),
    });
}
