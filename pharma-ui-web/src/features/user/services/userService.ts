import { api } from '@/shared/api';
import { API_ENDPOINTS } from '@/shared/api/endpoints';

export interface UserProfile {
  userId: string;
  email: string;
  firstName: string | null;
  lastName: string | null;
  isTwoFactorEnabled: boolean;
}

export interface UpdateProfileRequest {
  firstName: string;
  lastName: string;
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

  async updateProfile(data: UpdateProfileRequest): Promise<ApiResponse<UserProfile>> {
    const response = await api.put<ApiResponse<UserProfile>>(API_ENDPOINTS.USER.PROFILE, data);
    return response.data;
  }
}

export const userService = UserService.getInstance();
