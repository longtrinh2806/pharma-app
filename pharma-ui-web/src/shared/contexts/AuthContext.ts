import {createContext} from 'react';
import type {UserInfo} from '@/shared/services/authStorage.service';
import type {UserProfile} from '@/features/user/services/userService';

export interface AuthContextType {
    isAuthenticated: boolean;
    user: UserInfo | null;
    userProfile: UserProfile | null;
    setUserProfile: (profile: UserProfile | null) => void;
    login: (accessToken: string, user: UserInfo) => void;
    logout: () => void;
}

export const AuthContext = createContext<AuthContextType | undefined>(undefined);
