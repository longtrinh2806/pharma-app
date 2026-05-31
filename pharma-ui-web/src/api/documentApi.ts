import axios from 'axios';
import { addAuthInterceptor } from './interceptors/request';
import { handleAuthError } from './interceptors/response';

const documentApi = axios.create({
  baseURL: import.meta.env.VITE_DOCUMENT_API_URL,
  timeout: 10000,
  withCredentials: true,
  headers: { 'Content-Type': 'application/json' },
});

documentApi.interceptors.request.use(addAuthInterceptor);
documentApi.interceptors.response.use(undefined, handleAuthError);

export default documentApi;
