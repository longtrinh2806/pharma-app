import {createContext} from 'react';

export interface PdfPreviewTarget {
    documentId: string;
    fileName: string;
    /** Cited text to jump to and highlight. */
    passage?: string;
}

export const PdfPreviewContext = createContext<(target: PdfPreviewTarget) => void>(() => {});
