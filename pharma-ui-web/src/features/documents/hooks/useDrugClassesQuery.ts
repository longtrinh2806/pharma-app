import { useQuery } from '@tanstack/react-query';
import { unwrap } from '@/shared/api';
import { documentService } from '@/features/documents/services/documentService';
import { documentKeys } from '@/features/documents/queryKeys';

export function useDrugClassesQuery() {
    return useQuery({
        queryKey: documentKeys.drugClasses,
        queryFn: async () => unwrap(await documentService.getDrugClasses()),
    });
}
