export const API_ENDPOINTS = {
  AUTH: {
    LOGIN: `/authentication/login`,
    REGISTER: `/authentication/register`,
    REFRESH: `/authentication/refresh-token`,
    VALIDATE_OTP: `/authentication/validate-email-otp`,
    RESEND_OTP: `/authentication/resend-email-otp`
  },
  HEALTH: {
    CHECK: `/health`,
  },
  USER: {
    PROFILE: `/userprofile`,
  },
  LOGIN_HISTORY: `/loginhistory`,
  TWO_FACTOR: {
    INITIALIZE: `/twofactor/initialize-setup`,
    VERIFY: `/twofactor/verify-setup`,
  },
};