import { useState, useEffect } from 'react';
import { api, API_ENDPOINTS } from '@/api';
import { formatDate } from '@/utils/date';
import type { AuditLogEntry, DeviceInfo, LoginHistoryResponse } from '../types';

const PAGE_SIZE = 10;

const TABLE_COLUMNS = ['Device', 'IP Address', 'Status', 'Date'];

const DesktopIcon = () => (
    <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="1.8"
            d="M9.75 17L9 20l-1 1h8l-1-1-.75-3M3 13h18M5 17h14a2 2 0 002-2V5a2 2 0 00-2-2H5a2 2 0 00-2 2v10a2 2 0 002 2z" />
    </svg>
);

const MobileIcon = () => (
    <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="1.8"
            d="M12 18h.01M8 21h8a2 2 0 002-2V5a2 2 0 00-2-2H8a2 2 0 00-2 2v14a2 2 0 002 2z" />
    </svg>
);

function DeviceCell({ deviceInfo }: { deviceInfo?: DeviceInfo }) {
    const label = deviceInfo
        ? `${deviceInfo.browser ?? 'Unknown'} (${deviceInfo.os ?? 'Unknown'})`
        : 'Unknown device';

    return (
        <div className="flex items-center gap-3">
            <span className="text-slate-400">
                {deviceInfo?.isMobile ? <MobileIcon /> : <DesktopIcon />}
            </span>
            <span className="text-slate-800 font-medium text-sm">{label}</span>
        </div>
    );
}

function StatusBadge({ isSuccess }: { isSuccess: boolean }) {
    return isSuccess ? (
        <span className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-xs font-semibold bg-green-50 text-green-700">
            <span className="w-1.5 h-1.5 rounded-full bg-green-500 inline-block" />
            Success
        </span>
    ) : (
        <span className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-xs font-semibold bg-red-50 text-red-600">
            <span className="w-1.5 h-1.5 rounded-full bg-red-500 inline-block" />
            Failed
        </span>
    );
}

export function LoginHistoryView() {
    const [auditLogEntries, setAuditLogEntries] = useState<AuditLogEntry[]>([]);
    const [pagination, setPagination] = useState({ currentPage: 1, totalPages: 1, totalCount: 0 });
    const [isLoading, setIsLoading] = useState(true);
    const [error, setError] = useState<string | null>(null);

    const fetchLoginHistory = async (pageNumber: number) => {
        setIsLoading(true);
        setError(null);
        try {
            const response = await api.get<LoginHistoryResponse>(API_ENDPOINTS.LOGIN_HISTORY, {
                params: { PageNumber: pageNumber, PageSize: PAGE_SIZE },
            });
            const { data, currentPageNumber, totalPages, totalCount } = response.data.value;
            setAuditLogEntries(data);
            setPagination({ currentPage: currentPageNumber, totalPages, totalCount });
        } catch {
            setError('Failed to load login history.');
        } finally {
            setIsLoading(false);
        }
    };

    useEffect(() => {
        fetchLoginHistory(1);
    }, []);

    const { currentPage, totalPages, totalCount } = pagination;
    const firstItemNumber = totalCount === 0 ? 0 : (currentPage - 1) * PAGE_SIZE + 1;
    const lastItemNumber = Math.min(currentPage * PAGE_SIZE, totalCount);

    return (
        <div>
            <div className="flex items-center justify-between mb-6">
                <div>
                    <h3 className="text-base font-bold text-slate-800">Login History</h3>
                    <p className="text-xs text-slate-400 mt-0.5">Recent authentication activity on your account</p>
                </div>
                {!isLoading && !error && (
                    <span className="text-xs text-slate-400">
                        Showing {firstItemNumber}–{lastItemNumber} of {totalCount}
                    </span>
                )}
            </div>

            {isLoading && (
                <div className="flex justify-center py-12">
                    <div className="animate-spin rounded-full h-8 w-8 border-4 border-blue-500/20 border-t-blue-500" />
                </div>
            )}

            {error && (
                <p className="text-center text-sm text-red-500 py-12">{error}</p>
            )}

            {!isLoading && !error && (
                <>
                    <div className="grid grid-cols-[2fr_1fr_100px_1fr] gap-4 px-4 pb-2 border-b border-slate-100">
                        {TABLE_COLUMNS.map(columnHeader => (
                            <span key={columnHeader} className="text-xs font-semibold text-slate-400 uppercase tracking-wide">
                                {columnHeader}
                            </span>
                        ))}
                    </div>

                    <div className="divide-y divide-slate-50">
                        {auditLogEntries.map(auditLogEntry => (
                            <div
                                key={auditLogEntry.auditLogId}
                                className="grid grid-cols-[2fr_1fr_100px_1fr] gap-4 items-center px-4 py-4 hover:bg-slate-50/60 transition-colors rounded-lg"
                            >
                                <DeviceCell deviceInfo={auditLogEntry.deviceInfo} />
                                <span className="text-sm text-slate-500 font-mono">{auditLogEntry.ipAddress ?? '—'}</span>
                                <StatusBadge isSuccess={auditLogEntry.isSuccess} />
                                <span className="text-sm text-slate-400">{formatDate(auditLogEntry.createdAt)}</span>
                            </div>
                        ))}
                    </div>

                    {totalPages > 1 && (
                        <div className="flex items-center justify-center gap-2 mt-6">
                            <button
                                onClick={() => fetchLoginHistory(currentPage - 1)}
                                disabled={currentPage === 1}
                                className="px-3 py-1.5 text-xs font-semibold rounded-lg border border-slate-200 text-slate-600 hover:bg-slate-50 disabled:opacity-40 disabled:cursor-not-allowed transition-colors"
                            >
                                Previous
                            </button>
                            <span className="text-xs text-slate-400">
                                Page {currentPage} of {totalPages}
                            </span>
                            <button
                                onClick={() => fetchLoginHistory(currentPage + 1)}
                                disabled={currentPage === totalPages}
                                className="px-3 py-1.5 text-xs font-semibold rounded-lg border border-slate-200 text-slate-600 hover:bg-slate-50 disabled:opacity-40 disabled:cursor-not-allowed transition-colors"
                            >
                                Next
                            </button>
                        </div>
                    )}
                </>
            )}
        </div>
    );
}
