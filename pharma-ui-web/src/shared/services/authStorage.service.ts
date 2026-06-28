import {storage} from '@/shared/utils/storage';

const AUTH_KEYS = {
    ACCESS_TOKEN: 'accessToken',
    USER_INFO: 'userInfo',
} as const;

export interface UserInfo {
    email: string;
    role: string;
}

class AuthStorageService {
    private static instance: AuthStorageService;

    private constructor() {
    }

    public static getInstance(): AuthStorageService {
        if (!AuthStorageService.instance) {
            AuthStorageService.instance = new AuthStorageService();
        }
        return AuthStorageService.instance;
    }

    getAccessToken(): string | null {
        return storage.get<string>(AUTH_KEYS.ACCESS_TOKEN);
    }

    getUserInfo(): UserInfo | null {
        return storage.get<UserInfo>(AUTH_KEYS.USER_INFO);
    }

    setAuthData(accessToken: string, userInfo: UserInfo): void {
        storage.set(AUTH_KEYS.ACCESS_TOKEN, accessToken);
        storage.set(AUTH_KEYS.USER_INFO, userInfo);
    }

    updateAccessToken(accessToken: string): void {
        storage.set(AUTH_KEYS.ACCESS_TOKEN, accessToken);
    }

    clearAuthData(): void {
        storage.remove(AUTH_KEYS.ACCESS_TOKEN);
        storage.remove(AUTH_KEYS.USER_INFO);
    }

    isAuthenticated(): boolean {
        return !!this.getAccessToken();
    }

}

export const authStorageService = AuthStorageService.getInstance();
