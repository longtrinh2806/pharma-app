import axios from 'axios';
import { API_CONFIG } from './config';
import { addAuthInterceptor } from './interceptors/request';
import { handleAuthError } from './interceptors/response';

const documentApi = axios.create({
  ...API_CONFIG,
  baseURL: import.meta.env.VITE_DOCUMENT_API_URL,
  headers: {},
});

documentApi.interceptors.request.use(addAuthInterceptor);
documentApi.interceptors.response.use(undefined, handleAuthError);

export default documentApi;
