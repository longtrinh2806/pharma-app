import { useMutation } from '@tanstack/react-query';
import { useNavigate } from 'react-router-dom';
import { authService } from '@/features/auth/services/authService';
import type { RegisterRequest } from '@/features/auth/types';

export function useRegisterMutation() {
    const navigate = useNavigate();
    return useMutation({
        mutationFn: (data: RegisterRequest) => authService.register(data),
        onSuccess: (_data, variables) => {
            navigate('/validate-email-otp', { state: { email: variables.email } });
        },
    });
}
