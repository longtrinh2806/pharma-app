import { useMutation, useQueryClient } from '@tanstack/react-query';
import { unwrap } from '@/shared/api';
import { userService, type UpdateProfileRequest } from '@/features/user/services/userService';
import { userKeys } from '@/features/user/queryKeys';

export function useUpdateProfileMutation() {
    const queryClient = useQueryClient();
    return useMutation({
        mutationFn: (data: UpdateProfileRequest) => userService.updateProfile(data).then(unwrap),
        onSuccess: (updated) => {
            queryClient.setQueryData(userKeys.profile, updated);
        },
    });
}
