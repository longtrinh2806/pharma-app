import { useMutation, useQueryClient } from '@tanstack/react-query';
import { twoFactorService } from '@/features/auth/services/twoFactorService';
import { userKeys } from '@/features/user/queryKeys';

export function useTwoFactorVerifyMutation() {
    const queryClient = useQueryClient();
    return useMutation({
        mutationFn: (totp: string) => twoFactorService.verifySetup(totp),
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: userKeys.profile });
        },
    });
}
