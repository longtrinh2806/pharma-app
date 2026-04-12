import {type InternalAxiosRequestConfig} from 'axios';
import {authStorageService} from '@/services/authStorage.service';

export const addAuthInterceptor = (config: InternalAxiosRequestConfig) => {
    const token = authStorageService.getAccessToken();
    if (token && config.headers) {
        config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
};
