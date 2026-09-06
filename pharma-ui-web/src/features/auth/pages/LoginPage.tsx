import { useState, useCallback } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { toast } from 'sonner';
import { GoogleLogin } from '@react-oauth/google';
import { Button, Input, Card, Alert, LanguageSwitcher } from '@/shared/components/ui';
import { getApiErrorMessage, isApiError } from '@/shared/api';
import { useLoginMutation } from '@/features/auth/hooks/useLoginMutation';
import { useVerifyTwoFactorMutation } from '@/features/auth/hooks/useVerifyTwoFactorMutation';
import { useGoogleLoginMutation } from '@/features/auth/hooks/useGoogleLoginMutation';
import { useCompleteGoogleSignupMutation } from '@/features/auth/hooks/useCompleteGoogleSignupMutation';
import { useAuth, useTranslation } from '@/shared/hooks';
import type { LoginFormData, LoginFormErrors } from '@/features/auth/types';

type Step = 'credentials' | 'twoFactor' | 'googlePasswordSetup';

type GooglePasswordErrors = { password?: string; confirmPassword?: string };

/** Reads the `email` claim from a Google ID token, for display and local auth state only. */
function getEmailFromCredential(credential: string): string {
    try {
        const base64 = credential.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
        return JSON.parse(atob(base64)).email ?? '';
    } catch {
        return '';
    }
}

export default function LoginPage() {
    const navigate = useNavigate();
    const { login } = useAuth();
    const { t } = useTranslation();

    // Step 1: credentials
    const [step, setStep] = useState<Step>('credentials');
    const [formData, setFormData] = useState<LoginFormData>({ email: '', password: '' });
    const [formErrors, setFormErrors] = useState<LoginFormErrors>({});
    const [serverError, setServerError] = useState<string | null>(null);
    const [remainingAttempts, setRemainingAttempts] = useState<number | null>(null);
    const [isAccountLocked, setIsAccountLocked] = useState(false);

    // Step 2: 2FA
    const [twoFactorToken, setTwoFactorToken] = useState('');
    const [twoFactorCode, setTwoFactorCode] = useState('');
    const [useBackupCode, setUseBackupCode] = useState(false);

    // Step 3: Google password setup (new user)
    const [googleEmail, setGoogleEmail] = useState('');
    const [setupToken, setSetupToken] = useState('');
    const [googlePassword, setGooglePassword] = useState('');
    const [googleConfirmPassword, setGoogleConfirmPassword] = useState('');
    const [googlePasswordErrors, setGooglePasswordErrors] = useState<GooglePasswordErrors>({});

    const loginMutation = useLoginMutation();
    const verifyTwoFactorMutation = useVerifyTwoFactorMutation();
    const googleLoginMutation = useGoogleLoginMutation();
    const completeGoogleSignupMutation = useCompleteGoogleSignupMutation();
    const isLoading = loginMutation.isPending || verifyTwoFactorMutation.isPending || googleLoginMutation.isPending;

    const tr = t();

    // ─── Step 1 handlers ────────────────────────────────────────────────────

    const validateForm = (): boolean => {
        const newErrors: LoginFormErrors = {};
        let isValid = true;

        if (!formData.email) {
            newErrors.email = tr.errors.required;
            isValid = false;
        } else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(formData.email)) {
            newErrors.email = tr.errors.invalidEmail;
            isValid = false;
        }

        if (!formData.password) {
            newErrors.password = tr.errors.required;
            isValid = false;
        }

        setFormErrors(newErrors);
        return isValid;
    };

    const handleChange = (e: React.ChangeEvent<HTMLInputElement>) => {
        const { name, value } = e.target;
        setFormData(prev => ({ ...prev, [name]: value }));
        setFormErrors(prev => ({ ...prev, [name]: undefined }));
        setServerError(null);
        setRemainingAttempts(null);
    };

    const handleLoginSubmit = async (e: React.FormEvent<HTMLFormElement>) => {
        e.preventDefault();
        setServerError(null);
        if (!validateForm()) return;

        try {
            const response = await loginMutation.mutateAsync(formData);

            if (response.requiresTwoFactor && response.twoFactorToken) {
                setTwoFactorToken(response.twoFactorToken);
                setStep('twoFactor');
                return;
            }

            if (response.accessToken) {
                login(response.accessToken, { email: formData.email, role: response.userRole ?? '' });
                toast.success(tr.login.success);
                navigate('/home');
            }
        } catch (error) {
            if (isApiError(error) && error.response?.data) {
                const errorData = error.response.data;
                const rawRemaining = errorData.errors?.remainingAttempts;
                if (rawRemaining !== undefined) {
                    const count = Number(rawRemaining);
                    setRemainingAttempts(count);
                    if (count === 0) setIsAccountLocked(true);
                    setServerError(errorData.errors?.message ?? tr.errors.loginFailed);
                } else {
                    setServerError(getApiErrorMessage(error));
                }
            } else {
                setServerError(getApiErrorMessage(error));
            }
        }
    };

    // ─── Google handlers ────────────────────────────────────────────────────

    const handleGoogleSuccess = async (credential?: string) => {
        if (!credential) {
            setServerError(tr.errors.loginFailed);
            return;
        }
        setServerError(null);

        const email = getEmailFromCredential(credential);
        setGoogleEmail(email);

        try {
            const response = await googleLoginMutation.mutateAsync(credential);

            if (response.requiresPasswordSetup && response.setupToken) {
                setSetupToken(response.setupToken);
                setStep('googlePasswordSetup');
                return;
            }

            if (response.requiresTwoFactor && response.twoFactorToken) {
                setTwoFactorToken(response.twoFactorToken);
                setStep('twoFactor');
                return;
            }

            if (response.accessToken) {
                login(response.accessToken, { email, role: response.userRole ?? '' });
                toast.success(tr.login.success);
                navigate('/home');
            }
        } catch (error) {
            setServerError(getApiErrorMessage(error));
        }
    };

    const validateGooglePassword = (): boolean => {
        const errors: GooglePasswordErrors = {};

        if (!googlePassword) {
            errors.password = tr.errors.required;
        } else if (googlePassword.length < 12) {
            errors.password = tr.errors.passwordTooShort;
        } else if (!/[A-Z]/.test(googlePassword)) {
            errors.password = tr.errors.passwordNoUppercase;
        } else if (!/[!@#$%^&*(),.?":{}|<>]/.test(googlePassword)) {
            errors.password = tr.errors.passwordNoSpecial;
        }

        if (!googleConfirmPassword) {
            errors.confirmPassword = tr.errors.required;
        } else if (googlePassword !== googleConfirmPassword) {
            errors.confirmPassword = tr.errors.passwordMismatch;
        }

        setGooglePasswordErrors(errors);
        return Object.keys(errors).length === 0;
    };

    const handleGooglePasswordSetupSubmit = async (e: React.FormEvent<HTMLFormElement>) => {
        e.preventDefault();
        setServerError(null);
        if (!validateGooglePassword()) return;

        try {
            const response = await completeGoogleSignupMutation.mutateAsync({
                setupToken,
                password: googlePassword,
                confirmPassword: googleConfirmPassword,
            });

            if (response.accessToken) {
                login(response.accessToken, { email: googleEmail, role: response.userRole ?? '' });
                toast.success(tr.login.success);
                navigate('/home');
            }
        } catch (error) {
            setServerError(getApiErrorMessage(error));
            setGooglePassword('');
            setGoogleConfirmPassword('');
        }
    };

    // ─── Step 2 handlers ────────────────────────────────────────────────────

    const submitTwoFactor = useCallback(async (code: string) => {
        setServerError(null);

        try {
            const response = await verifyTwoFactorMutation.mutateAsync({
                twoFactorToken,
                code,
            });

            if (!response.accessToken) {
                setServerError(tr.errors.loginFailed);
                return;
            }

            login(response.accessToken, { email: formData.email || googleEmail, role: response.userRole ?? '' });
            toast.success(tr.login.success);
            navigate('/home');
        } catch {
            setServerError(tr.errors.loginFailed);
        }
    }, [twoFactorToken, formData.email, googleEmail, tr, login, navigate, verifyTwoFactorMutation]);

    const handleTwoFactorSubmit = (e: React.SyntheticEvent<HTMLFormElement>) => {
        e.preventDefault();
        submitTwoFactor(twoFactorCode);
    };

    const handleBackToLogin = () => {
        setStep('credentials');
        setTwoFactorToken('');
        setTwoFactorCode('');
        setUseBackupCode(false);
        setSetupToken('');
        setGoogleEmail('');
        setGooglePassword('');
        setGoogleConfirmPassword('');
        setGooglePasswordErrors({});
        setServerError(null);
    };

    // ─── Render ─────────────────────────────────────────────────────────────

    return (
        <div className="min-h-screen bg-slate-50 flex items-center justify-center p-4">
            <div className="absolute top-4 right-4">
                <LanguageSwitcher />
            </div>

            <Card>
                {step === 'credentials' ? (
                    <>
                        <div className="text-center mb-8">
                            <h1 className="text-3xl font-bold text-slate-800 mb-2">{tr.login.title}</h1>
                            <p className="text-slate-500">{tr.login.subtitle}</p>
                        </div>

                        {isAccountLocked && (
                            <Alert variant="error" className="mb-6">
                                {tr.errors.accountLocked}
                            </Alert>
                        )}

                        {!isAccountLocked && serverError && (
                            <Alert variant="error" className="mb-6">
                                {serverError}
                                {remainingAttempts !== null && remainingAttempts > 0 && (
                                    <p className="mt-1 font-medium">
                                        {tr.errors.remainingAttempts(remainingAttempts)}
                                    </p>
                                )}
                            </Alert>
                        )}

                        <form onSubmit={handleLoginSubmit} aria-disabled={isAccountLocked}>
                            <Input
                                label={tr.login.emailLabel}
                                type="email"
                                name="email"
                                placeholder={tr.login.emailPlaceholder}
                                value={formData.email}
                                onChange={handleChange}
                                error={formErrors.email}
                                autoComplete="email"
                            />
                            <Input
                                label={tr.login.passwordLabel}
                                type="password"
                                name="password"
                                placeholder={tr.login.passwordPlaceholder}
                                value={formData.password}
                                onChange={handleChange}
                                error={formErrors.password}
                                autoComplete="current-password"
                            />
                            <div className="text-right mb-6">
                                <button type="button" className="text-sm text-blue-500 hover:text-blue-600 font-medium">
                                    {tr.login.forgotPassword}
                                </button>
                            </div>
                            <Button type="submit" fullWidth isLoading={isLoading} disabled={isAccountLocked}>
                                {isLoading ? tr.login.loading : tr.login.loginButton}
                            </Button>
                        </form>

                        <div className="my-6 flex items-center gap-3">
                            <span className="h-px flex-1 bg-slate-200" />
                            <span className="text-xs font-medium text-slate-400">{tr.login.orContinueWith}</span>
                            <span className="h-px flex-1 bg-slate-200" />
                        </div>

                        <div className="flex justify-center">
                            <GoogleLogin
                                text="continue_with"
                                shape="rectangular"
                                size="large"
                                onSuccess={cred => handleGoogleSuccess(cred.credential)}
                                onError={() => setServerError(tr.errors.loginFailed)}
                            />
                        </div>

                        <div className="mt-6 text-center">
                            <p className="text-slate-500">
                                {tr.login.noAccount}{' '}
                                <Link to="/register" className="text-blue-500 hover:text-blue-600 font-medium">
                                    {tr.login.registerLink}
                                </Link>
                            </p>
                        </div>
                    </>
                ) : step === 'twoFactor' ? (
                    <>
                        {/* 2FA step */}
                        <div className="text-center mb-8">
                            <div className="w-16 h-16 rounded-full bg-blue-50 flex items-center justify-center mx-auto mb-4">
                                <svg className="w-8 h-8 text-blue-500" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M9 12l2 2 4-4m5.618-4.016A11.955 11.955 0 0112 2.944a11.955 11.955 0 01-8.618 3.04A12.02 12.02 0 003 9c0 5.591 3.824 10.29 9 11.622 5.176-1.332 9-6.03 9-11.622 0-1.042-.133-2.052-.382-3.016z" />
                                </svg>
                            </div>
                            <h1 className="text-2xl font-bold text-slate-800 mb-2">{tr.login.twoFactorTitle}</h1>
                            <p className="text-slate-500 text-sm">
                                {useBackupCode ? tr.login.backupCodeLabel : tr.login.twoFactorSubtitle}
                            </p>
                        </div>

                        {serverError && (
                            <Alert variant="error" className="mb-6">{serverError}</Alert>
                        )}

                        <form onSubmit={handleTwoFactorSubmit}>
                            {useBackupCode ? (
                                <Input
                                    label={tr.login.backupCodeLabel}
                                    type="text"
                                    name="backupCode"
                                    placeholder={tr.login.backupCodePlaceholder}
                                    value={twoFactorCode}
                                    onChange={e => { setTwoFactorCode(e.target.value); setServerError(null); }}
                                    autoComplete="off"
                                />
                            ) : (
                                <div className="mb-6">
                                    <label className="block text-sm font-medium text-slate-700 mb-2">
                                        {tr.login.twoFactorCodeLabel}
                                    </label>
                                    <input
                                        type="text"
                                        inputMode="numeric"
                                        maxLength={6}
                                        value={twoFactorCode}
                                        onChange={e => {
                                            const value = e.target.value.replace(/\D/g, '');
                                            setTwoFactorCode(value);
                                            setServerError(null);
                                            if (value.length === 6) submitTwoFactor(value);
                                        }}
                                        placeholder={tr.login.twoFactorCodePlaceholder}
                                        autoComplete="one-time-code"
                                        className="w-full text-center text-3xl font-mono tracking-[0.6em] py-3 px-4 border-2 border-slate-200 rounded-xl focus:outline-none focus:border-blue-500 transition-colors"
                                    />
                                </div>
                            )}

                            <Button
                                type="submit"
                                fullWidth
                                isLoading={isLoading}
                                disabled={isLoading || twoFactorCode.length === 0}
                            >
                                {isLoading ? tr.login.twoFactorVerifying : tr.login.twoFactorVerifyButton}
                            </Button>
                        </form>

                        <div className="mt-6 flex flex-col items-center gap-3">
                            <button
                                type="button"
                                onClick={() => { setUseBackupCode(prev => !prev); setTwoFactorCode(''); setServerError(null); }}
                                className="text-sm text-blue-500 hover:text-blue-600 font-medium transition-colors"
                            >
                                {useBackupCode ? tr.login.useTotpCode : tr.login.useBackupCode}
                            </button>

                            <button
                                type="button"
                                onClick={handleBackToLogin}
                                className="text-sm text-slate-400 hover:text-slate-600 transition-colors flex items-center gap-1"
                            >
                                <span aria-hidden="true">&larr;</span> {tr.login.backToLogin}
                            </button>
                        </div>
                    </>
                ) : (
                    <>
                        {/* Google password setup step (new user) */}
                        <div className="text-center mb-8">
                            <h1 className="text-2xl font-bold text-slate-800 mb-2">{tr.login.googlePasswordSetupTitle}</h1>
                            <p className="text-slate-500 text-sm">{tr.login.googlePasswordSetupSubtitle(googleEmail)}</p>
                        </div>

                        {serverError && (
                            <Alert variant="error" className="mb-6">{serverError}</Alert>
                        )}

                        <form onSubmit={handleGooglePasswordSetupSubmit}>
                            <Input
                                label={tr.register.passwordLabel}
                                type="password"
                                name="googlePassword"
                                placeholder={tr.register.passwordPlaceholder}
                                value={googlePassword}
                                onChange={e => {
                                    setGooglePassword(e.target.value);
                                    setGooglePasswordErrors(prev => ({ ...prev, password: undefined }));
                                    setServerError(null);
                                }}
                                error={googlePasswordErrors.password}
                                autoComplete="new-password"
                            />
                            <p className="text-xs text-slate-400 mb-4 -mt-2">
                                {tr.register.passwordHint}
                            </p>
                            <Input
                                label={tr.register.confirmPasswordLabel}
                                type="password"
                                name="googleConfirmPassword"
                                placeholder={tr.register.confirmPasswordPlaceholder}
                                value={googleConfirmPassword}
                                onChange={e => {
                                    setGoogleConfirmPassword(e.target.value);
                                    setGooglePasswordErrors(prev => ({ ...prev, confirmPassword: undefined }));
                                    setServerError(null);
                                }}
                                error={googlePasswordErrors.confirmPassword}
                                autoComplete="new-password"
                            />

                            <Button
                                type="submit"
                                fullWidth
                                isLoading={completeGoogleSignupMutation.isPending}
                                disabled={completeGoogleSignupMutation.isPending}
                            >
                                {completeGoogleSignupMutation.isPending
                                    ? tr.login.googleSetupLoading
                                    : tr.login.googleSetupSubmit}
                            </Button>
                        </form>

                        <div className="mt-6 text-center">
                            <button
                                type="button"
                                onClick={handleBackToLogin}
                                className="text-sm text-slate-400 hover:text-slate-600 transition-colors inline-flex items-center gap-1"
                            >
                                <span aria-hidden="true">&larr;</span> {tr.login.backToLogin}
                            </button>
                        </div>
                    </>
                )}
            </Card>
        </div>
    );
}
