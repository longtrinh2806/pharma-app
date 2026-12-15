import { useState } from 'react';
import { toast } from 'sonner';
import { useTwoFactorInitializeMutation } from '@/features/auth/hooks/useTwoFactorInitializeMutation';
import { useTwoFactorVerifyMutation } from '@/features/auth/hooks/useTwoFactorVerifyMutation';

type Step = 'idle' | 'setup' | 'done';

export function useTwoFactorSetup() {
    const [step, setStep] = useState<Step>('idle');
    const [totp, setTotp] = useState('');
    const initializeMutation = useTwoFactorInitializeMutation();
    const verifyMutation = useTwoFactorVerifyMutation();

    const initialize = async () => {
        try {
            await initializeMutation.mutateAsync();
            setStep('setup');
        } catch {
            toast.error('Failed to initialize 2FA setup');
        }
    };

    const verify = async () => {
        try {
            await verifyMutation.mutateAsync(totp);
            setStep('done');
            toast.success('Two-factor authentication enabled!');
        } catch {
            toast.error('Verification failed. Please try again.');
        }
    };

    return {
        step,
        setupData: initializeMutation.data ?? null,
        totp,
        setTotp,
        isLoading: initializeMutation.isPending || verifyMutation.isPending,
        initialize,
        verify,
    };
}
