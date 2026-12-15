import { useMutation } from '@tanstack/react-query';
import { useNavigate } from 'react-router-dom';
import { toast } from 'sonner';
import { authService } from '@/features/auth/services/authService';
import { useTranslation } from '@/shared/hooks';
import type { ValidateOtpRequest } from '@/features/auth/types';

export function useValidateOtpMutation() {
    const navigate = useNavigate();
    const { t } = useTranslation();
    return useMutation({
        mutationFn: (data: ValidateOtpRequest) => authService.validateOtp(data),
        onSuccess: () => {
            toast.success(t().validateOtp.success);
            navigate('/login', { replace: true });
        },
    });
}
