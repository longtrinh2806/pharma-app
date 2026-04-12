import { type InternalAxiosRequestConfig } from 'axios';
import { authService } from '@/services/auth.service.ts';

export const addAuthInterceptor = (config: InternalAxiosRequestConfig) => {
  const token = authService.getAccessToken();
  if (token && config.headers) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
};
