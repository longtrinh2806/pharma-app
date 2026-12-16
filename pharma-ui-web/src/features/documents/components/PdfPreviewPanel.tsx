import {useCallback, useEffect, useMemo, useRef, useState} from 'react';
import {useQuery} from '@tanstack/react-query';
import {Document, Page, pdfjs} from 'react-pdf';
import type {PDFDocumentProxy} from 'pdfjs-dist';
import 'react-pdf/dist/Page/TextLayer.css';
import 'react-pdf/dist/Page/AnnotationLayer.css';
import {findPassage} from '@/features/documents/findPassage';
import {documentKeys} from '@/features/documents/queryKeys';
import {documentService} from '@/features/documents/services/documentService';
import type {PdfPreviewTarget} from '@/features/documents/pdfPreviewContext';
import {useTranslation} from '@/shared/hooks';

// Must be set in the module that renders <Document>, otherwise react-pdf's default overwrites it.
pdfjs.GlobalWorkerOptions.workerSrc = new URL('pdfjs-dist/build/pdf.worker.min.mjs', import.meta.url).toString();

interface PdfPreviewPanelProps {
    /** A new object on every click, so clicking the same passage again jumps back to it. */
    target: PdfPreviewTarget;
    onClose: () => void;
}

// The highlighted text layer is rendered as HTML and the text comes from an uploaded file.
const escapeHtml = (text: string) => text.replace(/[&<>]/g, c => c === '&' ? '&amp;' : c === '<' ? '&lt;' : '&gt;');

const BUTTON = 'cursor-pointer rounded-md px-2 py-1 hover:bg-bg-200 disabled:opacity-30 disabled:cursor-default transition-colors';

export default function PdfPreviewPanel({target, onClose}: PdfPreviewPanelProps) {
    const {documentId, fileName, passage} = target;
    const {t} = useTranslation();
    const tr = t().chat;
    const [pageCount, setPageCount] = useState(0);
    const [pageTexts, setPageTexts] = useState<string[][] | null>(null);
    const [turned, setTurned] = useState<{ target: PdfPreviewTarget; page: number } | null>(null);
    const [width, setWidth] = useState(0);

    const {data: file, isError} = useQuery({
        queryKey: documentKeys.file(documentId),
        queryFn: () => documentService.getDocumentFile(documentId),
        staleTime: Infinity,
    });

    // Pages are rendered to a canvas, so they need an explicit width that follows the panel.
    const measure = useCallback((el: HTMLDivElement) => {
        const observer = new ResizeObserver(([entry]) => setWidth(Math.floor(entry.contentRect.width)));
        observer.observe(el);
        return () => observer.disconnect();
    }, []);

    const match = useMemo(
        () => passage && pageTexts ? findPassage(pageTexts, passage) : null,
        [passage, pageTexts],
    );
    // The page the user turned to wins until another passage is picked.
    const page = turned?.target === target ? turned.page : match?.page ?? 1;
    const setPage = (next: number) => setTurned({target, page: next});

    const readText = async (pdf: PDFDocumentProxy) => {
        setPageCount(pdf.numPages);
        setPageTexts(await Promise.all(Array.from({length: pdf.numPages}, async (_, i) => {
            const content = await (await pdf.getPage(i + 1)).getTextContent();
            return content.items.map(item => 'str' in item ? item.str : '');
        })));
    };

    const highlighted = match?.items.get(page);
    const renderText = useCallback(
        ({str, itemIndex}: { str: string; itemIndex: number }) =>
            highlighted?.has(itemIndex) ? `<mark>${escapeHtml(str)}</mark>` : escapeHtml(str),
        [highlighted],
    );

    const scrollRef = useRef<HTMLDivElement>(null);
    const scrollToHighlight = useCallback(() => {
        scrollRef.current?.querySelector('mark')?.scrollIntoView({block: 'center'});
    }, []);
    // Covers clicking a passage on the page that is already rendered.
    useEffect(scrollToHighlight, [target, scrollToHighlight]);

    const message = (text: string) => <p className="py-8 text-center">{text}</p>;

    return (
        <aside
            className="fixed inset-0 z-50 flex flex-col bg-bg-100 text-sm text-text-200 lg:static lg:z-auto lg:w-1/2 lg:border-l lg:border-bg-400">
            <header className="flex items-center gap-2 border-b border-bg-400 px-3 py-2">
                <span className="min-w-0 flex-1 truncate font-medium text-text-000" title={fileName}>{fileName}</span>
                {file && (
                    <button type="button" className={BUTTON}
                            onClick={() => window.open(URL.createObjectURL(file), '_blank')}>
                        {tr.openInNewTab}
                    </button>
                )}
                <button type="button" className={BUTTON} onClick={onClose} aria-label={tr.closePreview}
                        title={tr.closePreview}>
                    ✕
                </button>
            </header>

            {passage && pageTexts && !match && <p className="border-b border-bg-400 px-3 py-2">{tr.passageNotFound}</p>}

            <div ref={scrollRef}
                 className="flex-1 overflow-auto p-3 [scrollbar-gutter:stable] [&_mark]:bg-yellow-300/40 [&_mark]:text-transparent">
                <div ref={measure}>
                    {isError && message(tr.openPdfFailed)}
                    {!isError && !file && message(tr.loadingPdf)}
                    {file && (
                        <Document file={file} loading={message(tr.loadingPdf)} error={message(tr.openPdfFailed)}
                                  onLoadSuccess={readText}>
                            {width > 0 && (!passage || pageTexts) && (
                                <Page pageNumber={page} width={width} className="shadow-sm"
                                      customTextRenderer={renderText}
                                      onRenderTextLayerSuccess={scrollToHighlight}/>
                            )}
                        </Document>
                    )}
                </div>
            </div>

            {pageCount > 1 && (
                <footer className="flex items-center justify-center gap-3 border-t border-bg-400 px-3 py-2">
                    <button type="button" className={BUTTON} disabled={page <= 1} aria-label={tr.previousPage}
                            title={tr.previousPage} onClick={() => setPage(page - 1)}>
                        ‹
                    </button>
                    <span>{page} / {pageCount}</span>
                    <button type="button" className={BUTTON} disabled={page >= pageCount} aria-label={tr.nextPage}
                            title={tr.nextPage} onClick={() => setPage(page + 1)}>
                        ›
                    </button>
                </footer>
            )}
        </aside>
    );
}
