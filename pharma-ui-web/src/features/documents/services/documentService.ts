import { documentApi } from '@/shared/api';
import { API_ENDPOINTS } from '@/shared/api/endpoints';

export interface DrugClass {
  drugClassId: string;
  name: string;
  description: string;
}

export interface DrugDocument {
  documentId: string;
  drugClassId: string | null;
  drugClassName: string | null;
  fileName: string;
  drugName: string | null;
  status: 'Pending' | 'Processing' | 'Completed' | 'Failed';
  createdAt: string;
}

class DocumentService {
  private static instance: DocumentService;

  private constructor() {}

  public static getInstance(): DocumentService {
    if (!DocumentService.instance) {
      DocumentService.instance = new DocumentService();
    }
    return DocumentService.instance;
  }

  async getDrugClasses(): Promise<DrugClass[]> {
    const response = await documentApi.get<DrugClass[]>(API_ENDPOINTS.DOCUMENT.DRUG_CLASSES);
    return response.data;
  }

  async getDrugDocuments(params?: { drugName?: string; drugClassId?: string }): Promise<Record<string, DrugDocument[]>> {
    const response = await documentApi.get<Record<string, DrugDocument[]>>(
      API_ENDPOINTS.DOCUMENT.DRUG_DOCUMENTS,
      { params },
    );
    return response.data;
  }

  async getDocumentFile(documentId: string): Promise<Blob> {
    const response = await documentApi.get<Blob>(API_ENDPOINTS.DOCUMENT.FILE(documentId), { responseType: 'blob' });
    return response.data;
  }

  async uploadDocument(file: File, drugClassId?: string, drugName?: string): Promise<{ documentId: string }> {
    const formData = new FormData();
    formData.append('file', file);
    if (drugName) formData.append('drugName', drugName);
    if (drugClassId) formData.append('drugClassId', drugClassId);

    const response = await documentApi.post<{ documentId: string }>(
      API_ENDPOINTS.DOCUMENT.UPLOAD,
      formData,
    );
    return response.data;
  }
}

export const documentService = DocumentService.getInstance();
