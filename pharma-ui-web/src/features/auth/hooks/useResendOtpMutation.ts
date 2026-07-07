import { useMutation } from '@tanstack/react-query';
import { authService } from '@/features/auth/services/authService';

export function useResendOtpMutation() {
    return useMutation({
        mutationFn: (data: { email: string }) => authService.resendOtp(data),
    });
}
