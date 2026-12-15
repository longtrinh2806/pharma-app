import { useMutation } from '@tanstack/react-query';
import { twoFactorService } from '@/features/auth/services/twoFactorService';

export function useTwoFactorInitializeMutation() {
    return useMutation({
        mutationFn: () => twoFactorService.initializeSetup(),
    });
}
