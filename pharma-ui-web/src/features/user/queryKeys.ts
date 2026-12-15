export const userKeys = {
    profile: ['user', 'profile'] as const,
    loginHistory: (page: number) => ['user', 'loginHistory', page] as const,
};
