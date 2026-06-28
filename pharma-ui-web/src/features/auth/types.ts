// Merged from src/types/auth.ts and src/pages/Authentication/types.ts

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

export interface LoginFormData {
    email: string;
    password: string;
}

export interface LoginFormErrors {
    email?: string;
    password?: string;
}

export interface RegisterFormData {
    email: string;
    password: string;
    confirmPassword: string;
}

export interface RegisterFormErrors {
    email?: string;
    password?: string;
    confirmPassword?: string;
}
