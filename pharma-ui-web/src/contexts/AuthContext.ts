import { createContext } from 'react';
import type { UserInfo } from '../services/auth.service';

export interface AuthContextType {
  isAuthenticated: boolean;
  user: UserInfo | null;
  login: (accessToken: string, refreshToken: string, user: UserInfo) => void;
  logout: () => void;
}

export const AuthContext = createContext<AuthContextType | undefined>(undefined);

