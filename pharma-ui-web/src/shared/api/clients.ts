import axios, { type CreateAxiosDefaults } from 'axios';
import { addAuthInterceptor } from './interceptors/request';
import { handleAuthError, unwrapResponseData } from './interceptors/response';
import { API_CONFIG } from './config';

function createClient(config: CreateAxiosDefaults) {
    const client = axios.create(config);
    client.interceptors.request.use(addAuthInterceptor);
    client.interceptors.response.use(unwrapResponseData, (error) => handleAuthError(error, client));
    return client;
}

export const identityApi = createClient(API_CONFIG);

export const aiAssistantApi = createClient({
    baseURL: import.meta.env.VITE_AI_ASSISTANT_API_URL,
    timeout: 120_000,
    withCredentials: true,
    headers: { 'Content-Type': 'application/json' },
});

export const documentApi = createClient({
    ...API_CONFIG,
    baseURL: import.meta.env.VITE_DOCUMENT_API_URL,
    headers: {},
});
