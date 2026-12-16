export const documentKeys = {
    all: ['documents'] as const,
    list: (filters?: { drugName?: string; drugClassId?: string }) =>
        ['documents', 'list', filters ?? {}] as const,
    drugClasses: ['documents', 'drugClasses'] as const,
    file: (documentId: string) => ['documents', 'file', documentId] as const,
};
