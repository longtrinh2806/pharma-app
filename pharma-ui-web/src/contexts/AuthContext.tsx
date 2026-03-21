import { createContext, useContext, useState, useCallback } from 'react';
import type { ReactNode } from 'react';
import { AUTH_STORAGE_KEYS } from '../constants';

interface UserInfo {
  email: string;
  role: string;
}

interface AuthContextType {
  isAuthenticated: boolean;
  user: UserInfo | null;
  login: (accessToken: string, refreshToken: string, user: UserInfo) => void;
  logout: () => void;
}

const AuthContext = createContext<AuthContextType | undefined>(undefined);

function loadInitialState(): { isAuthenticated: boolean; user: UserInfo | null } {
  const accessToken = localStorage.getItem(AUTH_STORAGE_KEYS.ACCESS_TOKEN);
  const refreshToken = localStorage.getItem(AUTH_STORAGE_KEYS.REFRESH_TOKEN);
  const email = localStorage.getItem('userEmail');
  const role = localStorage.getItem('userRole');

  if (accessToken && refreshToken && email && role) {
    return {
      isAuthenticated: true,
      user: { email, role },
    };
  }

  return { isAuthenticated: false, user: null };
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [authState, setAuthState] = useState(loadInitialState);

  const login = useCallback(
    (accessToken: string, refreshToken: string, user: UserInfo) => {
      localStorage.setItem(AUTH_STORAGE_KEYS.ACCESS_TOKEN, accessToken);
      localStorage.setItem(AUTH_STORAGE_KEYS.REFRESH_TOKEN, refreshToken);
      localStorage.setItem('userEmail', user.email);
      localStorage.setItem('userRole', user.role);
      setAuthState({ isAuthenticated: true, user });
    },
    [],
  );

  const logout = useCallback(() => {
    localStorage.removeItem(AUTH_STORAGE_KEYS.ACCESS_TOKEN);
    localStorage.removeItem(AUTH_STORAGE_KEYS.REFRESH_TOKEN);
    localStorage.removeItem('userEmail');
    localStorage.removeItem('userRole');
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

export function useAuth(): AuthContextType {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used within an AuthProvider');
  }
  return context;
}
