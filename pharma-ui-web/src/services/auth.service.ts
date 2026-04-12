import { storage } from '../utils/storage';

const AUTH_KEYS = {
  ACCESS_TOKEN: 'accessToken',
  REFRESH_TOKEN: 'refreshToken',
  USER_INFO: 'userInfo',
} as const;

export interface UserInfo {
  email: string;
  role: string;
}

class AuthService {
  private static instance: AuthService;

  private constructor() {}

  public static getInstance(): AuthService {
    if (!AuthService.instance) {
      AuthService.instance = new AuthService();
    }
    return AuthService.instance;
  }

  getAccessToken(): string | null {
    return storage.get<string>(AUTH_KEYS.ACCESS_TOKEN);
  }

  getRefreshToken(): string | null {
    return storage.get<string>(AUTH_KEYS.REFRESH_TOKEN);
  }

  getUserInfo(): UserInfo | null {
    return storage.get<UserInfo>(AUTH_KEYS.USER_INFO);
  }

  setAuthData(accessToken: string, refreshToken: string, userInfo: UserInfo): void {
    storage.set(AUTH_KEYS.ACCESS_TOKEN, accessToken);
    storage.set(AUTH_KEYS.REFRESH_TOKEN, refreshToken);
    storage.set(AUTH_KEYS.USER_INFO, userInfo);
  }

  updateAccessToken(accessToken: string): void {
    storage.set(AUTH_KEYS.ACCESS_TOKEN, accessToken);
  }

  updateRefreshToken(refreshToken: string): void {
    storage.set(AUTH_KEYS.REFRESH_TOKEN, refreshToken);
  }

  clearAuthData(): void {
    storage.remove(AUTH_KEYS.ACCESS_TOKEN);
    storage.remove(AUTH_KEYS.REFRESH_TOKEN);
    storage.remove(AUTH_KEYS.USER_INFO);
  }

  isAuthenticated(): boolean {
    return !!this.getAccessToken();
  }
}

export const authService = AuthService.getInstance();
