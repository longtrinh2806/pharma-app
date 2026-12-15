import {useState, useCallback} from 'react';
import type {ReactNode} from 'react';
import {useQueryClient} from '@tanstack/react-query';
import {authStorageService, type UserInfo} from '@/shared/services/authStorage.service';
import {authService} from '@/features/auth/services/authService';
import {userKeys} from '@/features/user/queryKeys';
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
    const queryClient = useQueryClient();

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
        queryClient.removeQueries({queryKey: userKeys.profile});
    }, [queryClient]);

    return (
        <AuthContext.Provider value={{
            isAuthenticated: authState.isAuthenticated,
            user: authState.user,
            login,
            logout
        }}>
            {children}
        </AuthContext.Provider>
    );
}
