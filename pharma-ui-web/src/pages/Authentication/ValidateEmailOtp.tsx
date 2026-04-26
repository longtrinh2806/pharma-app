import { Alert, Button, Card, Input } from '@/components/ui';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { useTranslation } from '@/hooks';
import { useState, useEffect } from 'react';
import { getApiErrorMessage } from '@/api';
import { authService } from '@/services';
import toast from 'react-hot-toast';

const OTP_RESEND_COOLDOWN_SECONDS = 120;

export default function ValidateEmailOtp() {
    const { t } = useTranslation();
    const translations = t();
    const location = useLocation();
    const navigate = useNavigate();

    const emailFromState = location.state?.email || '';

    const [otpCode, setOtpCode] = useState('');
    const [error, setError] = useState<string | null>(null);
    const [isLoading, setIsLoading] = useState(false);
    const [resendCooldown, setResendCooldown] = useState(OTP_RESEND_COOLDOWN_SECONDS);
    const [isResending, setIsResending] = useState(false);

    useEffect(() => {
        if (!emailFromState) {
            navigate('/register', { replace: true });
        }
    }, [emailFromState, navigate]);

    useEffect(() => {
        if (resendCooldown > 0) {
            const timer = setTimeout(() => setResendCooldown(previousCount => previousCount - 1), 1000);
            return () => clearTimeout(timer);
        }
    }, [resendCooldown]);

    const handleResendOtp = async () => {
        if (!emailFromState) return;
        setIsResending(true);
        setError(null);
        try {
            await authService.resendOtp({ email: emailFromState });
            setResendCooldown(OTP_RESEND_COOLDOWN_SECONDS);
        } catch (resendError) {
            setError(getApiErrorMessage(resendError));
        } finally {
            setIsResending(false);
        }
    };

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        setError(null);

        if (!otpCode) {
            setError(translations.errors.required);
            return;
        }

        setIsLoading(true);

        try {
            const response = await authService.validateOtp({
                email: emailFromState,
                otp: otpCode,
            });

            if (!response.isSuccess) {
                setError(translations.validateOtp.validationFailed);
                return;
            }

            toast.success(translations.validateOtp.success || 'Account created successfully!');
            navigate('/login', { replace: true });
        } catch (submitError) {
            setError(getApiErrorMessage(submitError));
        } finally {
            setIsLoading(false);
        }
    };

    return (
        <div className="min-h-screen bg-slate-50 flex items-center justify-center p-4">
            <div className="w-full max-w-md">
                <Card className="p-8 shadow-lg border border-slate-100 rounded-2xl">
                    <div className="text-center mb-8">
                        <h1 className="text-2xl font-bold text-slate-900 tracking-tight mb-2">
                            {translations.validateOtp.title}
                        </h1>
                        <p className="text-sm text-slate-500 leading-relaxed">
                            {translations.validateOtp.subtitle} <br />
                            <span className="font-medium text-slate-900">{emailFromState}</span>
                        </p>
                    </div>

                    {error && (
                        <Alert variant="error" className="mb-6">
                            {error}
                        </Alert>
                    )}

                    <form onSubmit={handleSubmit} className="space-y-5">
                        <Input
                            label={translations.validateOtp.codeLabel}
                            type="text"
                            name="otpCode"
                            placeholder={translations.validateOtp.codePlaceholder}
                            value={otpCode}
                            onChange={(e) => {
                                setOtpCode(e.target.value);
                                setError(null);
                            }}
                            autoComplete="one-time-code"
                            maxLength={6}
                            className="text-center text-lg tracking-[0.25em] font-medium"
                        />

                        <Button
                            type="submit"
                            fullWidth
                            isLoading={isLoading}
                            className="py-2.5 text-base font-medium transition-all"
                        >
                            {isLoading
                                ? translations.validateOtp.verifying
                                : translations.validateOtp.verifyButton}
                        </Button>
                    </form>

                    <div className="mt-8 flex flex-col items-center space-y-4">
                        {resendCooldown > 0 ? (
                            <p className="text-sm text-slate-500">
                                Didn't receive the code? Resend in <span className="font-semibold text-blue-600">{resendCooldown}s</span>
                            </p>
                        ) : (
                            <p className="text-sm text-slate-500">
                                Didn't receive the code?{' '}
                                <button
                                    type="button"
                                    onClick={handleResendOtp}
                                    disabled={isResending}
                                    className="font-semibold text-blue-600 hover:text-blue-500 transition-colors focus:outline-none focus:underline disabled:opacity-50"
                                >
                                    {isResending ? 'Resending...' : 'Resend now'}
                                </button>
                            </p>
                        )}

                        <Link
                            to="/login"
                            className="text-sm font-medium text-slate-500 hover:text-slate-900 transition-colors flex items-center gap-1.5"
                        >
                            <span aria-hidden="true">&larr;</span> {translations.validateOtp.backToLogin}
                        </Link>
                    </div>
                </Card>
            </div>
        </div>
    );
}
