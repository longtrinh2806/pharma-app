import { useState, useCallback } from 'react';
import type { ReactNode } from 'react';
import { authService, type UserInfo } from '../services/auth.service';
import { AuthContext } from './AuthContext';

function loadInitialState(): { isAuthenticated: boolean; user: UserInfo | null } {
  const user = authService.getUserInfo();
  const isAuthenticated = authService.isAuthenticated();

  return {
    isAuthenticated,
    user,
  };
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [authState, setAuthState] = useState(loadInitialState);

  const login = useCallback(
    (accessToken: string, refreshToken: string, user: UserInfo) => {
      authService.setAuthData(accessToken, refreshToken, user);
      setAuthState({ isAuthenticated: true, user });
    },
    [],
  );

  const logout = useCallback(() => {
    authService.clearAuthData();
    setAuthState({ isAuthenticated: false, user: null });
  }, []);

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

