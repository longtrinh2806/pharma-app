import { useMutation } from '@tanstack/react-query';
import { authService } from '@/features/auth/services/authService';
import type { CompleteGoogleSignupRequest } from '@/features/auth/types';

export function useCompleteGoogleSignupMutation() {
    return useMutation({
        mutationFn: (data: CompleteGoogleSignupRequest) => authService.completeGoogleSignup(data),
    });
}
