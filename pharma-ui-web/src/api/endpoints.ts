import { API_CONFIG } from './config';

const API_URL = API_CONFIG.baseURL;

export const API_ENDPOINTS = {
  AUTH: {
    LOGIN: `${API_URL}/authentication/login`,
    REGISTER: `${API_URL}/authentication/register`,
    REFRESH: `${API_URL}/authentication/refresh-token`,
    VALIDATE_OTP: `${API_URL}/authentication/validate-email-otp`,
    RESEND_OTP: `${API_URL}/authentication/resend-email-otp`
  },
  HEALTH: {
    CHECK: `${API_URL}/health`,
  },
  USER: {
    PROFILE: `${API_URL}/userprofile`,
  },
};