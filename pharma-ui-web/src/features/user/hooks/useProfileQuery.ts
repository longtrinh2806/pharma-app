import { useQuery } from '@tanstack/react-query';
import { userService } from '@/features/user/services/userService';
import { userKeys } from '@/features/user/queryKeys';

export function useProfileQuery() {
    return useQuery({
        queryKey: userKeys.profile,
        queryFn: () => userService.getProfile(),
    });
}
