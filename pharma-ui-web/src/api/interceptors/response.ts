import axios, { type AxiosError, type InternalAxiosRequestConfig } from 'axios';
import { API_ENDPOINTS } from '@/api';
import { authService } from '@/services/auth.service.ts';
import { AUTH_ROUTES } from '@/constants';

interface RetryableConfig extends InternalAxiosRequestConfig {
  _retry?: boolean;
}

export const handleAuthError = async (error: AxiosError): Promise<never> => {
  const originalRequest = error.config as RetryableConfig;

  if (error.response?.status === 401 && !originalRequest._retry) {
    originalRequest._retry = true;

    const refreshToken = authService.getRefreshToken();
    if (!refreshToken) {
      authService.clearAuthData();
      window.location.href = AUTH_ROUTES.LOGIN;
      throw new Error('Session expired');
    }

    try {
      const response = await axios.post(API_ENDPOINTS.AUTH.REFRESH, {
        refreshToken,
      });

      const { accessToken, refreshToken: newRefreshToken } = response.data.value;
      const user = authService.getUserInfo();
      
      if (user) {
        authService.setAuthData(accessToken, newRefreshToken, user);
      } else {
        authService.updateAccessToken(accessToken);
        authService.updateRefreshToken(newRefreshToken);
      }

      if (originalRequest.headers) {
        originalRequest.headers.Authorization = `Bearer ${accessToken}`;
      }
      return axios(originalRequest);
    } catch {
      authService.clearAuthData();
      window.location.href = AUTH_ROUTES.LOGIN;
      throw new Error('Session expired');
    }
  }

  throw error;
};
