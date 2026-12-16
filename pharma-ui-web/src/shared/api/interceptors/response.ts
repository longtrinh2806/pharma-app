import axios, {type AxiosError, type AxiosInstance, type AxiosResponse, type InternalAxiosRequestConfig} from 'axios';
import {API_ENDPOINTS} from '@/shared/api/endpoints';
import {API_CONFIG} from '@/shared/api/config';
import {authStorageService} from '@/shared/services/authStorage.service';
import {AUTH_ROUTES} from '@/shared/constants';

interface RetryableConfig extends InternalAxiosRequestConfig {
    _retry?: boolean;
}

let refreshPromise: Promise<string> | null = null;

export const refreshAccessToken = async (): Promise<string> => {
    if (!refreshPromise) {
        refreshPromise = (async () => {
            const response = await axios.post(
                `${API_CONFIG.baseURL}${API_ENDPOINTS.AUTH.REFRESH}`,
                {},
                { withCredentials: true }
            );

            const {accessToken} = response.data.value;
            const user = authStorageService.getUserInfo();

            if (user) {
                authStorageService.setAuthData(accessToken, user);
            } else {
                authStorageService.updateAccessToken(accessToken);
            }

            return accessToken;
        })().finally(() => {
            refreshPromise = null;
        });
    }

    return refreshPromise;
};

export const unwrapResponseData = (response: AxiosResponse) => {
    // File downloads are not wrapped in an OperationResult.
    if (response.config.responseType !== 'blob') response.data = response.data?.value;
    return response;
};

export const handleAuthError = async (error: AxiosError, client: AxiosInstance): Promise<never> => {
    const originalRequest = error.config as RetryableConfig;

    if (error.response?.status === 401 && !originalRequest._retry) {
        originalRequest._retry = true;

        try {
            const accessToken = await refreshAccessToken();

            if (originalRequest.headers) {
                originalRequest.headers.Authorization = `Bearer ${accessToken}`;
            }
            return client(originalRequest);
        } catch {
            authStorageService.clearAuthData();
            window.location.href = AUTH_ROUTES.LOGIN;
            throw new Error('Session expired');
        }
    }

    throw error;
};
