import {useState, useCallback} from 'react';
import type {ReactNode} from 'react';
import {authStorageService, type UserInfo} from '@/shared/services/authStorage.service';
import {authService} from '@/features/auth/services/authService';
import type {UserProfile} from '@/features/user/services/userService';
import {AuthContext} from './AuthContext';

function loadInitialState(): { isAuthenticated: boolean; user: UserInfo | null } {
    const user = authStorageService.getUserInfo();
    const isAuthenticated = authStorageService.isAuthenticated();

    return {
        isAuthenticated,
        user,
    };
}

export function AuthProvider({children}: { children: ReactNode }) {
    const [authState, setAuthState] = useState(loadInitialState);
    const [userProfile, setUserProfile] = useState<UserProfile | null>(null);

    const login = useCallback(
        (accessToken: string, user: UserInfo) => {
            authStorageService.setAuthData(accessToken, user);
            setAuthState({isAuthenticated: true, user});
        },
        [],
    );

    const logout = useCallback(() => {
        authService.logout().catch(() => {});
        authStorageService.clearAuthData();
        setAuthState({isAuthenticated: false, user: null});
        setUserProfile(null);
    }, []);

    return (
        <AuthContext.Provider value={{
            isAuthenticated: authState.isAuthenticated,
            user: authState.user,
            userProfile,
            setUserProfile,
            login,
            logout
        }}>
            {children}
        </AuthContext.Provider>
    );
}
