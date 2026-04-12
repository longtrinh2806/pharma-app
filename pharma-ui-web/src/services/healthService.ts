import {api, API_ENDPOINTS} from '@/api';

export const healthService = {
    check: () =>
        api.get<string>(API_ENDPOINTS.HEALTH.CHECK),
};
