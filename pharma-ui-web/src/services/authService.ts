import {api, API_ENDPOINTS} from '@/api';
import type {
    LoginRequest,
    RegisterRequest,
    AuthResponse,
    RefreshTokenRequest,
    ValidateOtpRequest,
} from '@/types/auth.ts';

export const authService = {
    login: async (data: LoginRequest): Promise<AuthResponse> => {
        const response = await api.post<AuthResponse>(API_ENDPOINTS.AUTH.LOGIN, data);
        return response.data;
    },

    register: async (data: RegisterRequest): Promise<AuthResponse> => {
        const response = await api.post<AuthResponse>(API_ENDPOINTS.AUTH.REGISTER, data);
        return response.data;
    },

    validateOtp: async (data: ValidateOtpRequest): Promise<AuthResponse> => {
        const response = await api.post<AuthResponse>(API_ENDPOINTS.AUTH.VALIDATE_OTP, data);
        return response.data;
    },

    resendOtp: async (data: { email: string }): Promise<void> => {
        await api.post(API_ENDPOINTS.AUTH.RESEND_OTP, data);
    },

    refreshToken: (data: RefreshTokenRequest) =>
        api.post<AuthResponse>(API_ENDPOINTS.AUTH.REFRESH, data),
};
