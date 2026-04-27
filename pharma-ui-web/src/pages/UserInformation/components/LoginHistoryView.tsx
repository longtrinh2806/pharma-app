import { useState, useEffect } from 'react';
import { api, API_ENDPOINTS } from '@/api';
import { formatDate } from '@/utils/date';
import type { AuditLogEntry, DeviceInfo, LoginHistoryResponse } from '../types';

const PAGE_SIZE = 10;

const TABLE_COLUMNS = ['Device', 'IP Address', 'Status', 'Date'];
const TABLE_GRID_TEMPLATE = 'grid-cols-[minmax(0,2fr)_minmax(0,1.35fr)_120px_minmax(0,1fr)]';

const DesktopIcon = () => (
    <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
        <path
            strokeLinecap="round"
            strokeLinejoin="round"
            strokeWidth="1.8"
            d="M9.75 17L9 20l-1 1h8l-1-1-.75-3M3 13h18M5 17h14a2 2 0 002-2V5a2 2 0 00-2-2H5a2 2 0 00-2 2v10a2 2 0 002 2z"
        />
    </svg>
);

const MobileIcon = () => (
    <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
        <path
            strokeLinecap="round"
            strokeLinejoin="round"
            strokeWidth="1.8"
            d="M12 18h.01M8 21h8a2 2 0 002-2V5a2 2 0 00-2-2H8a2 2 0 00-2 2v14a2 2 0 002 2z"
        />
    </svg>
);

function DeviceCell({ deviceInfo }: { deviceInfo?: DeviceInfo }) {
    const label = deviceInfo
        ? `${deviceInfo.browser ?? 'Unknown'} (${deviceInfo.os ?? 'Unknown'})`
        : 'Unknown device';

    return (
        <div className="flex min-w-0 items-center gap-3">
            <span className="text-slate-400">
                {deviceInfo?.isMobile ? <MobileIcon /> : <DesktopIcon />}
            </span>
            <span className="min-w-0 break-words text-sm font-medium text-slate-800">{label}</span>
        </div>
    );
}

function StatusBadge({ isSuccess }: { isSuccess: boolean }) {
    return isSuccess ? (
        <span className="inline-flex items-center justify-center gap-1.5 whitespace-nowrap rounded-full bg-green-50 px-2.5 py-1 text-xs font-semibold text-green-700">
            <span className="inline-block h-1.5 w-1.5 rounded-full bg-green-500" />
            Success
        </span>
    ) : (
        <span className="inline-flex items-center justify-center gap-1.5 whitespace-nowrap rounded-full bg-red-50 px-2.5 py-1 text-xs font-semibold text-red-600">
            <span className="inline-block h-1.5 w-1.5 rounded-full bg-red-500" />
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
            <div className="mb-6 flex items-center justify-between">
                <p className="text-xs text-slate-400">Recent authentication activity on your account</p>
                {!isLoading && !error && (
                    <span className="text-xs text-slate-400">
                        Showing {firstItemNumber}-{lastItemNumber} of {totalCount}
                    </span>
                )}
            </div>

            {isLoading && (
                <div className="flex justify-center py-12">
                    <div className="h-8 w-8 animate-spin rounded-full border-4 border-blue-500/20 border-t-blue-500" />
                </div>
            )}

            {error && <p className="py-12 text-center text-sm text-red-500">{error}</p>}

            {!isLoading && !error && (
                <>
                    {/* Mobile: card list */}
                    <div className="flex flex-col divide-y divide-slate-100 sm:hidden">
                        {auditLogEntries.map(auditLogEntry => (
                            <div key={auditLogEntry.auditLogId} className="py-4">
                                <div className="flex items-center justify-between gap-3">
                                    <DeviceCell deviceInfo={auditLogEntry.deviceInfo} />
                                    <StatusBadge isSuccess={auditLogEntry.isSuccess} />
                                </div>
                                <div className="mt-2 flex items-center justify-between pl-8">
                                    <span className="font-mono text-xs text-slate-400">
                                        {auditLogEntry.ipAddress ?? '—'}
                                    </span>
                                    <span className="text-xs text-slate-400">
                                        {formatDate(auditLogEntry.createdAt)}
                                    </span>
                                </div>
                            </div>
                        ))}
                    </div>

                    {/* Desktop: table */}
                    <div className="hidden sm:block">
                        <div className={`grid ${TABLE_GRID_TEMPLATE} gap-4 border-b border-slate-100 px-4 pb-2`}>
                            {TABLE_COLUMNS.map(columnHeader => (
                                <span key={columnHeader} className="text-xs font-semibold uppercase tracking-wide text-slate-400">
                                    {columnHeader}
                                </span>
                            ))}
                        </div>
                        <div className="divide-y divide-slate-50">
                            {auditLogEntries.map(auditLogEntry => (
                                <div
                                    key={auditLogEntry.auditLogId}
                                    className={`grid ${TABLE_GRID_TEMPLATE} items-center gap-4 rounded-lg px-4 py-4 transition-colors hover:bg-slate-50/60`}
                                >
                                    <DeviceCell deviceInfo={auditLogEntry.deviceInfo} />
                                    <span className="min-w-0 break-all font-mono text-sm leading-relaxed text-slate-500">
                                        {auditLogEntry.ipAddress ?? '—'}
                                    </span>
                                    <StatusBadge isSuccess={auditLogEntry.isSuccess} />
                                    <span className="text-sm leading-relaxed text-slate-400">
                                        {formatDate(auditLogEntry.createdAt)}
                                    </span>
                                </div>
                            ))}
                        </div>
                    </div>

                    {totalPages > 1 && (
                        <div className="mt-6 flex items-center justify-center gap-2">
                            <button
                                onClick={() => fetchLoginHistory(currentPage - 1)}
                                disabled={currentPage === 1}
                                className="rounded-lg border border-slate-200 px-3 py-1.5 text-xs font-semibold text-slate-600 transition-colors hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-40"
                            >
                                Previous
                            </button>
                            <span className="text-xs text-slate-400">
                                Page {currentPage} of {totalPages}
                            </span>
                            <button
                                onClick={() => fetchLoginHistory(currentPage + 1)}
                                disabled={currentPage === totalPages}
                                className="rounded-lg border border-slate-200 px-3 py-1.5 text-xs font-semibold text-slate-600 transition-colors hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-40"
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
