import {api, API_ENDPOINTS} from '@/shared/api';
import type {
    LoginRequest,
    RegisterRequest,
    LoginResult,
    ValidateOtpRequest,
    VerifyTwoFactorRequest,
} from '@/features/auth/types';

export const authService = {
    login: async (data: LoginRequest): Promise<LoginResult> => {
        const response = await api.post<LoginResult>(API_ENDPOINTS.AUTH.LOGIN, data);
        return response.data;
    },

    register: async (data: RegisterRequest): Promise<void> => {
        await api.post(API_ENDPOINTS.AUTH.REGISTER, data);
    },

    validateOtp: async (data: ValidateOtpRequest): Promise<void> => {
        await api.post(API_ENDPOINTS.AUTH.VALIDATE_OTP, data);
    },

    verifyTwoFactor: async (data: VerifyTwoFactorRequest): Promise<LoginResult> => {
        const response = await api.post<LoginResult>(API_ENDPOINTS.AUTH.VERIFY_TWO_FACTOR, data);
        return response.data;
    },

    resendOtp: async (data: { email: string }): Promise<void> => {
        await api.post(API_ENDPOINTS.AUTH.RESEND_OTP, data);
    },

    refreshToken: () =>
        api.post<LoginResult>(API_ENDPOINTS.AUTH.REFRESH, {}),

    logout: () =>
        api.post(API_ENDPOINTS.AUTH.LOGOUT, {}, { withCredentials: true }),
};
