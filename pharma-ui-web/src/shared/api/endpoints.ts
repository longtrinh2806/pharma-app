export const API_ENDPOINTS = {
  AUTH: {
    LOGIN: `/authentication/login`,
    LOGIN_GOOGLE: `/authentication/login/google`,
    GOOGLE_COMPLETE_SIGNUP: `/authentication/google/complete-signup`,
    VERIFY_TWO_FACTOR: `/authentication/login/two-factor`,
    REGISTER: `/authentication/register`,
    REFRESH: `/authentication/refresh-token`,
    LOGOUT: `/authentication/logout`,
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
  DOCUMENT: {
    DRUG_CLASSES: `/documentclass`,
    UPLOAD: `/drugdocument/upload`,
    DRUG_DOCUMENTS: `/drugdocument`,
    FILE: (id: string) => `/drugdocument/${id}/file`,
  },
  CONVERSATION: {
    LIST: `/conversation`,
    CREATE: `/conversation`,
    DETAIL: (id: string) => `/conversation/${id}`,
    SEND_MESSAGE: (id: string) => `/conversation/${id}/messages`,
    STREAM_MESSAGE: (id: string) => `/conversation/${id}/messages/stream`,
  },
};
