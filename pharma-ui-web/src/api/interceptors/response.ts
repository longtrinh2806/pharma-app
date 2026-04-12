import axios, {type AxiosError, type InternalAxiosRequestConfig} from 'axios';
import {API_ENDPOINTS} from '@/api';
import {authStorageService} from '@/services/authStorage.service';
import {AUTH_ROUTES} from '@/constants';

interface RetryableConfig extends InternalAxiosRequestConfig {
    _retry?: boolean;
}

export const handleAuthError = async (error: AxiosError): Promise<never> => {
    const originalRequest = error.config as RetryableConfig;

    if (error.response?.status === 401 && !originalRequest._retry) {
        originalRequest._retry = true;

        const refreshToken = authStorageService.getRefreshToken();
        if (!refreshToken) {
            authStorageService.clearAuthData();
            window.location.href = AUTH_ROUTES.LOGIN;
            throw new Error('Session expired');
        }

        try {
            const response = await axios.post(API_ENDPOINTS.AUTH.REFRESH, {
                refreshToken,
            });

            const {accessToken, refreshToken: newRefreshToken} = response.data.value;
            const user = authStorageService.getUserInfo();

            if (user) {
                authStorageService.setAuthData(accessToken, newRefreshToken, user);
            } else {
                authStorageService.updateAccessToken(accessToken);
                authStorageService.updateRefreshToken(newRefreshToken);
            }

            if (originalRequest.headers) {
                originalRequest.headers.Authorization = `Bearer ${accessToken}`;
            }
            return axios(originalRequest);
        } catch {
            authStorageService.clearAuthData();
            window.location.href = AUTH_ROUTES.LOGIN;
            throw new Error('Session expired');
        }
    }

    throw error;
};
