export interface LoginRequest {
    email: string;
    password: string;
}

export interface RegisterRequest {
    email: string;
    password: string;
    confirmPassword: string;
}

export interface User {
    id: string;
    email: string;
    role: string;
}

export interface AuthResponse {
    value?: {
        requiresTwoFactor?: boolean;
        accessToken?: string;
        twoFactorToken?: string;
        userRole?: string;
    };
    isSuccess: boolean;
    statusCode: number;
    errors: Record<string, unknown>;
}

export interface VerifyTwoFactorRequest {
    twoFactorToken: string;
    code: string;
}

export interface ValidateOtpRequest {
    email: string;
    otp: string;
}

export interface ApiError {
    message: string;
    code?: string;
    details?: Record<string, string>;
}
