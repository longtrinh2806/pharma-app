import { api } from '@/shared/api';
import { API_ENDPOINTS } from '@/shared/api/endpoints';
import type { ApiResponse } from '@/features/user/services/userService';

export interface InitializeSetupResponse {
  qrCodeImageBase64: string;
  backupCodes: string[];
}

class TwoFactorService {
  private static instance: TwoFactorService;

  private constructor() {}

  public static getInstance(): TwoFactorService {
    if (!TwoFactorService.instance) {
      TwoFactorService.instance = new TwoFactorService();
    }
    return TwoFactorService.instance;
  }

  async initializeSetup(): Promise<ApiResponse<InitializeSetupResponse>> {
    const response = await api.post<ApiResponse<InitializeSetupResponse>>(
      API_ENDPOINTS.TWO_FACTOR.INITIALIZE
    );
    return response.data;
  }

  async verifySetup(totp: string): Promise<ApiResponse<null>> {
    const response = await api.post<ApiResponse<null>>(API_ENDPOINTS.TWO_FACTOR.VERIFY, { totp });
    return response.data;
  }
}

export const twoFactorService = TwoFactorService.getInstance();
