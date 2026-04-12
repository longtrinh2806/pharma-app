import {Alert, Button, Card, Input} from "@/components/ui";
import {Link, useLocation, useNavigate} from "react-router-dom";
import {useTranslation} from "@/hooks";
import {useState, useEffect} from "react";
import {getApiErrorMessage} from "@/api";
import {authService} from "@/services";

export default function ValidateEmailOtp() {
    const {t} = useTranslation();
    const translations = t();
    const location = useLocation();
    const navigate = useNavigate();

    // Grab the email passed from Register.tsx
    const emailFromState = location.state?.email || '';

    const [otp, setOtp] = useState('');
    const [error, setError] = useState<string | null>(null);
    const [isLoading, setIsLoading] = useState(false);

    useEffect(() => {
        if (!emailFromState) {
            navigate('/register', {replace: true});
        }
    }, [emailFromState, navigate]);

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        setError(null);

        if (!otp) {
            setError(translations.errors.required);
            return;
        }

        setIsLoading(true);

        try {
            const response = await authService.validateOtp({
                email: emailFromState,
                otp: otp,
            });

            if (!response.isSuccess) {
                setError(translations.validateOtp.validationFailed);
                return;
            }

            // If the validation API provides user auth data, you can log them in here!
            navigate('/login', {replace: true});
        } catch (err) {
            setError(getApiErrorMessage(err));
        } finally {
            setIsLoading(false);
        }
    };

    return (
        <div className="min-h-screen bg-slate-50 flex items-center justify-center p-4">
            <Card>
                <div className="text-center mb-8">
                    <h1 className="text-3xl font-bold text-slate-800 mb-2">
                        {translations.validateOtp.title}
                    </h1>
                    <p className="text-slate-500">
                        {translations.validateOtp.subtitle} {emailFromState}
                    </p>
                </div>

                {error && (
                    <Alert variant="error" className="mb-6">
                        {error}
                    </Alert>
                )}

                <form onSubmit={handleSubmit}>
                    <Input
                        label={translations.validateOtp.codeLabel}
                        type="text"
                        name="otpCode"
                        placeholder={translations.validateOtp.codePlaceholder}
                        value={otp}
                        onChange={(e) => {
                            setOtp(e.target.value);
                            setError(null);
                        }}
                        autoComplete="one-time-code"
                        maxLength={6} // Adjust max length depending on your backend setup
                    />

                    <Button
                        type="submit"
                        fullWidth
                        isLoading={isLoading}
                    >
                        {isLoading
                            ? translations.validateOtp.verifying
                            : translations.validateOtp.verifyButton}
                    </Button>
                </form>

                <div className="mt-6 text-center text-sm">
                    <Link
                        to="/login"
                        className="text-blue-500 hover:text-blue-600 font-medium"
                    >
                        {translations.validateOtp.backToLogin}
                    </Link>
                </div>
            </Card>
        </div>
    );
}