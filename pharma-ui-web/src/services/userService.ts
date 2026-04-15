import api from '@/api/axios';
import { API_ENDPOINTS } from '@/api/endpoints';

export interface UserProfile {
  userId: string;
  email: string;
  firstName: string | null;
  lastName: string | null;
  isTwoFactorEnabled: boolean;
}

export interface ApiResponse<T> {
  value: T;
  isSuccess: boolean;
  statusCode: number;
  errors: Record<string, string[]>;
}

class UserService {
  private static instance: UserService;

  private constructor() {}

  public static getInstance(): UserService {
    if (!UserService.instance) {
      UserService.instance = new UserService();
    }
    return UserService.instance;
  }

  async getProfile(): Promise<ApiResponse<UserProfile>> {
    const response = await api.get<ApiResponse<UserProfile>>(API_ENDPOINTS.USER.PROFILE);
    return response.data;
  }
}

export const userService = UserService.getInstance();
