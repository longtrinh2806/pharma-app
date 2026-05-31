import axios from 'axios';
import { API_CONFIG } from './config';
import { addAuthInterceptor } from './interceptors/request';
import { handleAuthError } from './interceptors/response';

const identityApi = axios.create(API_CONFIG);

identityApi.interceptors.request.use(addAuthInterceptor);
identityApi.interceptors.response.use(undefined, handleAuthError);

export default identityApi;
