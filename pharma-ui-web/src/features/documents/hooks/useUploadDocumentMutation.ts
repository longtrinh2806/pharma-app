import { useMutation, useQueryClient } from '@tanstack/react-query';
import { unwrap } from '@/shared/api';
import { documentService } from '@/features/documents/services/documentService';
import { documentKeys } from '@/features/documents/queryKeys';

export function useUploadDocumentMutation() {
    const queryClient = useQueryClient();
    return useMutation({
        mutationFn: ({ file, drugClassId, drugName }: { file: File; drugClassId?: string; drugName?: string }) =>
            documentService.uploadDocument(file, drugClassId, drugName).then(unwrap),
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: documentKeys.all });
        },
    });
}
