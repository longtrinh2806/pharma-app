import { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { Button, Input, Card, Alert, LanguageSwitcher } from '@/components/ui';
import { getApiErrorMessage, isApiError } from '@/api';
import { authService as apiAuthService } from '@/services';
import { useAuth, useTranslation } from '@/hooks';
import toast from 'react-hot-toast';
import type { LoginFormData, LoginFormErrors } from './types';

export default function LoginPage() {
    const navigate = useNavigate();
    const { login } = useAuth();
    const { t } = useTranslation();

    const [formData, setFormData] = useState<LoginFormData>({
        email: '',
        password: '',
    });
    const [formErrors, setFormErrors] = useState<LoginFormErrors>({});
    const [serverError, setServerError] = useState<string | null>(null);
    const [remainingAttempts, setRemainingAttempts] = useState<number | null>(null);
    const [isAccountLocked, setIsAccountLocked] = useState(false);
    const [isLoading, setIsLoading] = useState(false);

    const translations = t();

    const validateForm = (): boolean => {
        const newErrors: LoginFormErrors = {};
        let isValid = true;

        if (!formData.email) {
            newErrors.email = translations.errors.required;
            isValid = false;
        } else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(formData.email)) {
            newErrors.email = translations.errors.invalidEmail;
            isValid = false;
        }

        if (!formData.password) {
            newErrors.password = translations.errors.required;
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

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        setServerError(null);

        if (!validateForm()) return;

        setIsLoading(true);

        try {
            const response = await apiAuthService.login(formData);

            if (!response.isSuccess || !response.value) {
                setServerError(translations.errors.loginFailed);
                return;
            }

            const { accessToken, userRole } = response.value;
            login(accessToken, { email: formData.email, role: userRole });
            toast.success(translations.login.success || 'Logged in successfully!');
            navigate('/home');
        } catch (error) {
            if (isApiError(error) && error.response?.data) {
                const errorResponseData = error.response.data;
                const rawRemainingAttempts = errorResponseData.errors?.remainingAttempts;
                if (rawRemainingAttempts !== undefined) {
                    const remainingAttemptsCount = Number(rawRemainingAttempts);
                    setRemainingAttempts(remainingAttemptsCount);
                    if (remainingAttemptsCount === 0) setIsAccountLocked(true);
                    setServerError(errorResponseData.errors?.message ?? translations.errors.loginFailed);
                } else {
                    setServerError(getApiErrorMessage(error));
                }
            } else {
                setServerError(getApiErrorMessage(error));
            }
        } finally {
            setIsLoading(false);
        }
    };

    return (
        <div className="min-h-screen bg-slate-50 flex items-center justify-center p-4">
            <div className="absolute top-4 right-4">
                <LanguageSwitcher />
            </div>
            <Card>
                <div className="text-center mb-8">
                    <h1 className="text-3xl font-bold text-slate-800 mb-2">
                        {translations.login.title}
                    </h1>
                    <p className="text-slate-500">
                        {translations.login.subtitle}
                    </p>
                </div>

                {isAccountLocked && (
                    <Alert variant="error" className="mb-6">
                        {translations.errors.accountLocked}
                    </Alert>
                )}

                {!isAccountLocked && serverError && (
                    <Alert variant="error" className="mb-6">
                        {serverError}
                        {remainingAttempts !== null && remainingAttempts > 0 && (
                            <p className="mt-1 font-medium">
                                {translations.errors.remainingAttempts(remainingAttempts)}
                            </p>
                        )}
                    </Alert>
                )}

                <form onSubmit={handleSubmit} aria-disabled={isAccountLocked}>
                    <Input
                        label={translations.login.emailLabel}
                        type="email"
                        name="email"
                        placeholder={translations.login.emailPlaceholder}
                        value={formData.email}
                        onChange={handleChange}
                        error={formErrors.email}
                        autoComplete="email"
                    />

                    <Input
                        label={translations.login.passwordLabel}
                        type="password"
                        name="password"
                        placeholder={translations.login.passwordPlaceholder}
                        value={formData.password}
                        onChange={handleChange}
                        error={formErrors.password}
                        autoComplete="current-password"
                    />

                    <div className="text-right mb-6">
                        <button
                            type="button"
                            className="text-sm text-blue-500 hover:text-blue-600 font-medium"
                        >
                            {translations.login.forgotPassword}
                        </button>
                    </div>

                    <Button
                        type="submit"
                        fullWidth
                        isLoading={isLoading}
                        disabled={isAccountLocked}
                    >
                        {isLoading ? translations.login.loading : translations.login.loginButton}
                    </Button>
                </form>

                <div className="mt-6 text-center">
                    <p className="text-slate-500">
                        {translations.login.noAccount}{' '}
                        <Link
                            to="/register"
                            className="text-blue-500 hover:text-blue-600 font-medium"
                        >
                            {translations.login.registerLink}
                        </Link>
                    </p>
                </div>
            </Card>
        </div>
    );
}
