import { useQuery } from '@tanstack/react-query';
import { unwrap } from '@/shared/api';
import { documentService } from '@/features/documents/services/documentService';
import { documentKeys } from '@/features/documents/queryKeys';

export function useDrugDocumentsQuery(filters?: { drugName?: string; drugClassId?: string }) {
    return useQuery({
        queryKey: documentKeys.list(filters),
        queryFn: async () => unwrap(await documentService.getDrugDocuments(filters)),
        refetchInterval: (query) => {
            const groups = query.state.data;
            if (!groups) return false;
            const anyPending = Object.values(groups).flat()
                .some(d => d.status === 'Pending' || d.status === 'Processing');
            return anyPending ? 3000 : false;
        },
    });
}
