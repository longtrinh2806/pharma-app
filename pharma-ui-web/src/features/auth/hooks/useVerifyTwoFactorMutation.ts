import { useMutation } from '@tanstack/react-query';
import { authService } from '@/features/auth/services/authService';
import type { VerifyTwoFactorRequest } from '@/features/auth/types';

export function useVerifyTwoFactorMutation() {
    return useMutation({
        mutationFn: (data: VerifyTwoFactorRequest) => authService.verifyTwoFactor(data),
    });
}
