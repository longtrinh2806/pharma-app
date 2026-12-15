import { useMutation } from '@tanstack/react-query';
import { authService } from '@/features/auth/services/authService';

export function useGoogleLoginMutation() {
    return useMutation({
        mutationFn: (credential: string) => authService.loginWithGoogle({ credential }),
    });
}
