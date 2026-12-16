import {useContext} from 'react';
import {PdfPreviewContext} from '@/features/documents/pdfPreviewContext';
import {useTranslation} from '@/shared/hooks';
import type {Source} from '@/features/conversation/types';

interface SourceChipsProps {
    sources: Source[];
}

// PDF extraction repeats page headers back to back. Drops a run of 6+ words that immediately repeats the
// previous one (a standalone "-" is ignored when comparing). Shorter repeats are kept: dosing tables have them.
function cleanChunkText(text: string): string {
    const kept: string[] = [];
    const words: string[] = [];
    const ends: number[] = [];

    for (const token of text.split(/\s+/).filter(Boolean)) {
        kept.push(token);
        if (token === '-') continue;
        words.push(token);
        ends.push(kept.length);

        for (let n = 6; n * 2 <= words.length; n++) {
            const start = words.length - n;
            if (words.slice(start).every((word, i) => word === words[start - n + i])) {
                kept.length = ends[start - 1];
                words.length = start;
                ends.length = start;
                break;
            }
        }
    }

    return kept.join(' ');
}

export function SourceChips({sources}: SourceChipsProps) {
    const {t} = useTranslation();
    const tr = t().chat;
    const openPreview = useContext(PdfPreviewContext);

    if (sources.length === 0) return null;

    const byDocument = new Map<string, Source[]>();
    for (const source of sources) {
        byDocument.set(source.documentId, [...(byDocument.get(source.documentId) ?? []), source]);
    }

    return (
        <div className="not-prose mt-1 flex flex-col items-start gap-1">
            {[...byDocument].map(([documentId, chunks]) => (
                <div key={documentId} className="flex items-start gap-2 max-w-full">
                    <details className="group/file min-w-0">
                        <summary
                            className="cursor-pointer select-none list-none flex items-center gap-1.5 rounded-full border border-bg-400 bg-bg-100 px-2.5 py-1 w-fit max-w-full hover:border-text-400 transition-colors">
                            <svg className="w-3 h-3 shrink-0" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
                                <path strokeLinecap="round" strokeLinejoin="round"
                                      d="M14 3H6a2 2 0 00-2 2v14a2 2 0 002 2h12a2 2 0 002-2V9l-6-6zM14 3v6h6"/>
                            </svg>
                            <span className="truncate text-text-200">{chunks[0].fileName}</span>
                            <span className="shrink-0">· {tr.sourcePassages(chunks.length)}</span>
                            <svg className="w-2.5 h-2.5 shrink-0 transition-transform group-open/file:rotate-90"
                                 viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5">
                                <path strokeLinecap="round" strokeLinejoin="round" d="M9 18l6-6-6-6"/>
                            </svg>
                        </summary>
                        <ul className="mt-1.5 mb-1 ml-3 flex flex-col gap-2 border-l-2 border-bg-400 pl-3">
                            {chunks.map((chunk, i) => (
                                <li key={i} title={`Score: ${chunk.score.toFixed(2)}`}>
                                    <button type="button" title={tr.viewPassage}
                                            className="block w-full cursor-pointer rounded-md px-1 text-left hover:bg-bg-200 transition-colors"
                                            onClick={() => openPreview({documentId, fileName: chunk.fileName, passage: chunk.chunkText})}>
                                        <span className="font-medium text-text-200">{chunk.drugName}</span>
                                        <span className="line-clamp-3">{cleanChunkText(chunk.chunkText)}</span>
                                    </button>
                                </li>
                            ))}
                        </ul>
                    </details>
                    <button type="button" onClick={() => openPreview({documentId, fileName: chunks[0].fileName})}
                            className="shrink-0 cursor-pointer py-1 underline hover:text-text-200 transition-colors">
                        {tr.viewPdf}
                    </button>
                </div>
            ))}
        </div>
    );
}
