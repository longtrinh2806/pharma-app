import { useState, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { Button } from '@/components/ui';
import { useTranslation } from '@/hooks';
import { documentService, type DrugDocument } from '@/services';
import AppLayout from '@/components/layout/AppLayout';

type DocumentStatus = DrugDocument['status'];

const STATUS_STYLES: Record<DocumentStatus, string> = {
    Pending: 'bg-yellow-100 text-yellow-700',
    Processing: 'bg-blue-100 text-blue-700',
    Completed: 'bg-green-100 text-green-700',
    Failed: 'bg-red-100 text-red-700',
};

export default function DocumentManagePage() {
    const navigate = useNavigate();
    const { t } = useTranslation();
    const tr = t();

    const [groups, setGroups] = useState<[string, DrugDocument[]][]>([]);
    const [isLoading, setIsLoading] = useState(true);
    const [error, setError] = useState<string | null>(null);
    const [expandedKeys, setExpandedKeys] = useState<Set<string>>(new Set());

    useEffect(() => {
        documentService.getDrugDocuments()
            .then(res => {
                if (res.isSuccess) {
                    const entries = Object.entries(res.value);
                    setGroups(entries);
                    setExpandedKeys(new Set(entries.map(([key]) => key)));
                } else {
                    setError(tr.documents.loadFailed);
                }
            })
            .catch(() => setError(tr.documents.loadFailed))
            .finally(() => setIsLoading(false));
    // eslint-disable-next-line react-hooks/exhaustive-deps
    }, []);

    const toggle = (key: string) => {
        setExpandedKeys(prev => {
            const next = new Set(prev);
            if (next.has(key)) { next.delete(key); } else { next.add(key); }
            return next;
        });
    };

    const statusLabel = (status: DocumentStatus) => {
        const map: Record<DocumentStatus, string> = {
            Pending: tr.documents.statusPending,
            Processing: tr.documents.statusProcessing,
            Completed: tr.documents.statusCompleted,
            Failed: tr.documents.statusFailed,
        };
        return map[status];
    };

    return (
        <AppLayout>
            <div className="py-6 px-4 sm:py-8 sm:px-8 max-w-5xl mx-auto w-full">
                <div className="mb-6 flex items-start justify-between gap-4 flex-wrap">
                    <div>
                        <h1 className="text-2xl font-bold text-slate-800">{tr.documents.title}</h1>
                        <p className="text-slate-500 mt-1 text-sm">{tr.documents.subtitle}</p>
                    </div>
                    <Button onClick={() => navigate('/documents/upload')}>
                        <span className="flex items-center gap-2">
                            <svg className="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M7 16a4 4 0 01-.88-7.903A5 5 0 1115.9 6L16 6a5 5 0 011 9.9M15 13l-3-3m0 0l-3 3m3-3v12" />
                            </svg>
                            {tr.documents.uploadButton}
                        </span>
                    </Button>
                </div>

                {isLoading && (
                    <div className="flex items-center justify-center py-16 text-slate-400 text-sm">
                        {tr.documents.loading}
                    </div>
                )}

                {error && !isLoading && (
                    <div className="flex items-start gap-3 rounded-lg border border-red-200 bg-red-50 px-4 py-3">
                        <svg className="w-4 h-4 text-red-500 mt-0.5 shrink-0" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M12 8v4m0 4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
                        </svg>
                        <p className="text-sm text-red-700">{error}</p>
                    </div>
                )}

                {!isLoading && !error && (
                    <div className="flex flex-col gap-3">
                        {groups.length === 0 ? (
                            <p className="text-center text-slate-400 text-sm py-16">{tr.documents.noDocuments}</p>
                        ) : (
                            groups.map(([classKey, docs]) => {
                                const isExpanded = expandedKeys.has(classKey);
                                return (
                                    <div key={classKey} className="bg-white rounded-xl border border-slate-200 overflow-hidden">
                                        <button
                                            type="button"
                                            onClick={() => toggle(classKey)}
                                            className="w-full flex items-center justify-between px-5 py-4 hover:bg-slate-50 transition-colors"
                                        >
                                            <div className="flex items-center gap-3">
                                                <svg
                                                    className={`w-4 h-4 text-slate-400 transition-transform ${isExpanded ? 'rotate-90' : ''}`}
                                                    fill="none" stroke="currentColor" viewBox="0 0 24 24"
                                                >
                                                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M9 5l7 7-7 7" />
                                                </svg>
                                                <span className="font-semibold text-slate-800">{classKey}</span>
                                            </div>
                                            <span className="text-xs text-slate-400 font-medium">
                                                {tr.documents.documentCount(docs.length)}
                                            </span>
                                        </button>

                                        {isExpanded && (
                                            <div className="border-t border-slate-100">
                                                <div className="overflow-x-auto">
                                                    <table className="w-full text-sm">
                                                        <thead>
                                                            <tr className="bg-slate-50 text-slate-500 text-xs uppercase tracking-wide">
                                                                <th className="text-left px-5 py-2.5 font-medium">{tr.documents.fileName}</th>
                                                                <th className="text-left px-5 py-2.5 font-medium">{tr.documents.drugName}</th>
                                                                <th className="text-left px-5 py-2.5 font-medium">{tr.documents.status}</th>
                                                                <th className="text-left px-5 py-2.5 font-medium">{tr.documents.uploadedAt}</th>
                                                            </tr>
                                                        </thead>
                                                        <tbody className="divide-y divide-slate-100">
                                                            {docs.map(doc => (
                                                                <tr key={doc.documentId} className="hover:bg-slate-50 transition-colors">
                                                                    <td className="px-5 py-3 text-slate-700 font-medium max-w-xs truncate">
                                                                        {doc.fileName}
                                                                    </td>
                                                                    <td className="px-5 py-3 text-slate-500">
                                                                        {doc.drugName ?? <span className="text-slate-300">—</span>}
                                                                    </td>
                                                                    <td className="px-5 py-3">
                                                                        <span className={`inline-flex items-center px-2 py-0.5 rounded-full text-xs font-medium ${STATUS_STYLES[doc.status]}`}>
                                                                            {statusLabel(doc.status)}
                                                                        </span>
                                                                    </td>
                                                                    <td className="px-5 py-3 text-slate-400 text-xs">
                                                                        {new Date(doc.createdAt).toLocaleDateString()}
                                                                    </td>
                                                                </tr>
                                                            ))}
                                                        </tbody>
                                                    </table>
                                                </div>
                                            </div>
                                        )}
                                    </div>
                                );
                            })
                        )}
                    </div>
                )}
            </div>
        </AppLayout>
    );
}
