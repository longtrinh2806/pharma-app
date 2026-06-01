import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Button } from '@/components/ui';
import { useTranslation } from '@/hooks';
import AppLayout from '@/components/layout/AppLayout';

type DocumentStatus = 'Pending' | 'Processing' | 'Completed' | 'Failed';

interface MockDocument {
    documentId: string;
    fileName: string;
    drugName: string | null;
    status: DocumentStatus;
    uploadedAt: string;
}

interface DrugClassGroup {
    drugClassId: string;
    name: string;
    documents: MockDocument[];
}

const MOCK_DATA: DrugClassGroup[] = [
    {
        drugClassId: '1',
        name: 'Alpha Blockers',
        documents: [
            { documentId: 'd1', fileName: 'Alpha and beta blocking agents pharmacology.pdf', drugName: null, status: 'Completed', uploadedAt: '2025-05-28' },
            { documentId: 'd2', fileName: 'Prazosin clinical overview.pdf', drugName: 'Prazosin', status: 'Pending', uploadedAt: '2025-05-30' },
        ],
    },
    {
        drugClassId: '2',
        name: 'Beta Blockers',
        documents: [
            { documentId: 'd3', fileName: 'Metoprolol dosing guidelines.pdf', drugName: 'Metoprolol', status: 'Completed', uploadedAt: '2025-05-20' },
            { documentId: 'd4', fileName: 'Atenolol pharmacokinetics.pdf', drugName: 'Atenolol', status: 'Processing', uploadedAt: '2025-05-31' },
            { documentId: 'd5', fileName: 'Beta blocker comparison 2024.pdf', drugName: null, status: 'Failed', uploadedAt: '2025-05-29' },
        ],
    },
    {
        drugClassId: '3',
        name: 'ACE Inhibitors',
        documents: [
            { documentId: 'd6', fileName: 'Enalapril mechanism of action.pdf', drugName: 'Enalapril', status: 'Completed', uploadedAt: '2025-05-15' },
        ],
    },
    {
        drugClassId: '4',
        name: 'Proton Pump Inhibitors',
        documents: [],
    },
];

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

    const [expandedIds, setExpandedIds] = useState<Set<string>>(
        () => new Set(MOCK_DATA.map(g => g.drugClassId))
    );

    const toggle = (id: string) => {
        setExpandedIds(prev => {
            const next = new Set(prev);
            if (next.has(id)) { next.delete(id); } else { next.add(id); }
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

                <div className="flex flex-col gap-3">
                    {MOCK_DATA.map(group => {
                        const isExpanded = expandedIds.has(group.drugClassId);
                        return (
                            <div key={group.drugClassId} className="bg-white rounded-xl border border-slate-200 overflow-hidden">
                                {/* Group header */}
                                <button
                                    type="button"
                                    onClick={() => toggle(group.drugClassId)}
                                    className="w-full flex items-center justify-between px-5 py-4 hover:bg-slate-50 transition-colors"
                                >
                                    <div className="flex items-center gap-3">
                                        <svg
                                            className={`w-4 h-4 text-slate-400 transition-transform ${isExpanded ? 'rotate-90' : ''}`}
                                            fill="none" stroke="currentColor" viewBox="0 0 24 24"
                                        >
                                            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M9 5l7 7-7 7" />
                                        </svg>
                                        <span className="font-semibold text-slate-800">{group.name}</span>
                                    </div>
                                    <span className="text-xs text-slate-400 font-medium">
                                        {tr.documents.documentCount(group.documents.length)}
                                    </span>
                                </button>

                                {/* Document list */}
                                {isExpanded && (
                                    <div className="border-t border-slate-100">
                                        {group.documents.length === 0 ? (
                                            <p className="px-5 py-4 text-sm text-slate-400">{tr.documents.noDocumentsInClass}</p>
                                        ) : (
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
                                                    {group.documents.map(doc => (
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
                                                                {doc.uploadedAt}
                                                            </td>
                                                        </tr>
                                                    ))}
                                                </tbody>
                                            </table>
                                            </div>
                                        )}
                                    </div>
                                )}
                            </div>
                        );
                    })}
                </div>
            </div>
        </AppLayout>
    );
}
