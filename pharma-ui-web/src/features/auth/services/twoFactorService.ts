import { api } from '@/shared/api';
import { API_ENDPOINTS } from '@/shared/api/endpoints';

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

  async initializeSetup(): Promise<InitializeSetupResponse> {
    const response = await api.post<InitializeSetupResponse>(
      API_ENDPOINTS.TWO_FACTOR.INITIALIZE
    );
    return response.data;
  }

  async verifySetup(totp: string): Promise<null> {
    const response = await api.post<null>(API_ENDPOINTS.TWO_FACTOR.VERIFY, { totp });
    return response.data;
  }
}

export const twoFactorService = TwoFactorService.getInstance();
