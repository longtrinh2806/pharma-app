import axios from 'axios';
import { addAuthInterceptor } from './interceptors/request';
import { handleAuthError } from './interceptors/response';

const aiAssistantApi = axios.create({
    baseURL: import.meta.env.VITE_AI_ASSISTANT_API_URL,
    timeout: 120000,
    withCredentials: true,
    headers: { 'Content-Type': 'application/json' },
});

aiAssistantApi.interceptors.request.use(addAuthInterceptor);
aiAssistantApi.interceptors.response.use(undefined, handleAuthError);

export default aiAssistantApi;
