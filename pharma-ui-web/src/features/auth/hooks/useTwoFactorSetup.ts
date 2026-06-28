import { useState } from 'react';
import toast from 'react-hot-toast';
import { twoFactorService, type InitializeSetupResponse } from '@/features/auth/services/twoFactorService';

type Step = 'idle' | 'setup' | 'done';

export function useTwoFactorSetup() {
    const [step, setStep] = useState<Step>('idle');
    const [setupData, setSetupData] = useState<InitializeSetupResponse | null>(null);
    const [totp, setTotp] = useState('');
    const [isLoading, setIsLoading] = useState(false);

    const initialize = async () => {
        setIsLoading(true);
        try {
            const response = await twoFactorService.initializeSetup();
            if (response.isSuccess) {
                setSetupData(response.value);
                setStep('setup');
            } else {
                toast.error('Failed to initialize 2FA setup');
            }
        } catch {
            toast.error('Failed to initialize 2FA setup');
        } finally {
            setIsLoading(false);
        }
    };

    const verify = async () => {
        setIsLoading(true);
        try {
            const response = await twoFactorService.verifySetup(totp);
            if (response.isSuccess) {
                setStep('done');
                toast.success('Two-factor authentication enabled!');
            } else {
                toast.error('Invalid code. Please try again.');
            }
        } catch {
            toast.error('Verification failed. Please try again.');
        } finally {
            setIsLoading(false);
        }
    };

    return { step, setupData, totp, setTotp, isLoading, initialize, verify };
}
