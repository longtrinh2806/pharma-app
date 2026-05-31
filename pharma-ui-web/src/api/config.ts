export const API_CONFIG = {
  baseURL: import.meta.env.VITE_IDENTITY_API_URL,
  timeout: 10000,
  withCredentials: true,
  headers: {
    'Content-Type': 'application/json',
  },
} as const;
