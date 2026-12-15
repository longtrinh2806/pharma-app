import {createContext} from 'react';
import type {UserInfo} from '@/shared/services/authStorage.service';

export interface AuthContextType {
    isAuthenticated: boolean;
    user: UserInfo | null;
    login: (accessToken: string, user: UserInfo) => void;
    logout: () => void;
}

export const AuthContext = createContext<AuthContextType | undefined>(undefined);
