import { useState, useEffect, useCallback } from 'react';
import { api, API_ENDPOINTS } from '@/shared/api';
import { useTranslation } from '@/shared/hooks';
import { formatDate } from '@/shared/utils/date';
import type { AuditLogEntry, DeviceInfo, LoginHistoryResponse } from '@/features/user/types';

const PAGE_SIZE = 10;
const TABLE_GRID_TEMPLATE = 'grid-cols-[minmax(0,2fr)_minmax(0,2fr)_120px_minmax(0,1fr)]';

const DesktopIcon = () => (
    <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="1.8" d="M9.75 17L9 20l-1 1h8l-1-1-.75-3M3 13h18M5 17h14a2 2 0 002-2V5a2 2 0 00-2-2H5a2 2 0 00-2 2v10a2 2 0 002 2z" />
    </svg>
);

const MobileIcon = () => (
    <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="1.8" d="M12 18h.01M8 21h8a2 2 0 002-2V5a2 2 0 00-2-2H8a2 2 0 00-2 2v14a2 2 0 002 2z" />
    </svg>
);

function DeviceCell({ deviceInfo, unknownLabel }: { deviceInfo?: DeviceInfo; unknownLabel: string }) {
    const label = deviceInfo
        ? `${deviceInfo.browser ?? 'Unknown'} (${deviceInfo.os ?? 'Unknown'})`
        : unknownLabel;

    return (
        <div className="flex min-w-0 items-center gap-3">
            <span className="text-slate-400">
                {deviceInfo?.isMobile ? <MobileIcon /> : <DesktopIcon />}
            </span>
            <span className="min-w-0 break-words text-sm font-medium text-slate-800">{label}</span>
        </div>
    );
}

function LocationCell({ location, ipAddress }: { location?: string; ipAddress?: string }) {
    return (
        <div className="flex min-w-0 flex-col gap-0.5">
            <span className="text-sm text-slate-700 truncate">{location ?? ipAddress ?? '—'}</span>
            {location && ipAddress && (
                <span className="font-mono text-xs text-slate-400 truncate">{ipAddress}</span>
            )}
        </div>
    );
}

function StatusBadge({ isSuccess, successLabel, failedLabel }: { isSuccess: boolean; successLabel: string; failedLabel: string }) {
    return isSuccess ? (
        <span className="inline-flex items-center justify-center gap-1.5 whitespace-nowrap rounded-full bg-green-50 px-2.5 py-1 text-xs font-semibold text-green-700">
            <span className="inline-block h-1.5 w-1.5 rounded-full bg-green-500" />
            {successLabel}
        </span>
    ) : (
        <span className="inline-flex items-center justify-center gap-1.5 whitespace-nowrap rounded-full bg-red-50 px-2.5 py-1 text-xs font-semibold text-red-600">
            <span className="inline-block h-1.5 w-1.5 rounded-full bg-red-500" />
            {failedLabel}
        </span>
    );
}

export function LoginHistoryView() {
    const { t } = useTranslation();
    const [auditLogEntries, setAuditLogEntries] = useState<AuditLogEntry[]>([]);
    const [pagination, setPagination] = useState({ currentPage: 1, totalPages: 1, totalCount: 0 });
    const [isLoading, setIsLoading] = useState(true);
    const [error, setError] = useState<string | null>(null);

    const fetchLoginHistory = useCallback(async (pageNumber: number) => {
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
            setError(t().loginHistory.loadFailed);
        } finally {
            setIsLoading(false);
        }
    }, [t]);

    useEffect(() => {
        fetchLoginHistory(1);
    }, [fetchLoginHistory]);

    const { currentPage, totalPages, totalCount } = pagination;
    const firstItemNumber = totalCount === 0 ? 0 : (currentPage - 1) * PAGE_SIZE + 1;
    const lastItemNumber = Math.min(currentPage * PAGE_SIZE, totalCount);
    const tr = t().loginHistory;
    const tableColumns = [tr.device, tr.location, tr.status, tr.date];

    return (
        <div>
            <div className="mb-6 flex items-center justify-between">
                <p className="text-xs text-slate-400">{tr.recentActivity}</p>
                {!isLoading && !error && (
                    <span className="text-xs text-slate-400">
                        {tr.showing(firstItemNumber, lastItemNumber, totalCount)}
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
                        {auditLogEntries.map(entry => (
                            <div key={entry.auditLogId} className="py-4">
                                <div className="flex items-center justify-between gap-3">
                                    <DeviceCell deviceInfo={entry.deviceInfo} unknownLabel={tr.unknownDevice} />
                                    <StatusBadge isSuccess={entry.isSuccess} successLabel={tr.success} failedLabel={tr.failed} />
                                </div>
                                <div className="mt-2 pl-8 flex flex-col gap-0.5">
                                    <span className="text-xs text-slate-700 truncate">
                                        {entry.location ?? entry.ipAddress ?? '—'}
                                    </span>
                                    {entry.location && entry.ipAddress && (
                                        <span className="font-mono text-xs text-slate-400 truncate">{entry.ipAddress}</span>
                                    )}
                                    <span className="text-xs text-slate-400">{formatDate(entry.createdAt)}</span>
                                </div>
                            </div>
                        ))}
                    </div>

                    {/* Desktop: table */}
                    <div className="hidden sm:block">
                        <div className={`grid ${TABLE_GRID_TEMPLATE} gap-4 border-b border-slate-100 px-4 pb-2`}>
                            {tableColumns.map(col => (
                                <span key={col} className="text-xs font-semibold uppercase tracking-wide text-slate-400">
                                    {col}
                                </span>
                            ))}
                        </div>
                        <div className="divide-y divide-slate-50">
                            {auditLogEntries.map(entry => (
                                <div key={entry.auditLogId} className={`grid ${TABLE_GRID_TEMPLATE} items-center gap-4 rounded-lg px-4 py-4 transition-colors hover:bg-slate-50/60`}>
                                    <DeviceCell deviceInfo={entry.deviceInfo} unknownLabel={tr.unknownDevice} />
                                    <LocationCell location={entry.location} ipAddress={entry.ipAddress} />
                                    <StatusBadge isSuccess={entry.isSuccess} successLabel={tr.success} failedLabel={tr.failed} />
                                    <span className="text-sm leading-relaxed text-slate-400">{formatDate(entry.createdAt)}</span>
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
                                {tr.previous}
                            </button>
                            <span className="text-xs text-slate-400">
                                {tr.page(currentPage, totalPages)}
                            </span>
                            <button
                                onClick={() => fetchLoginHistory(currentPage + 1)}
                                disabled={currentPage === totalPages}
                                className="rounded-lg border border-slate-200 px-3 py-1.5 text-xs font-semibold text-slate-600 transition-colors hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-40"
                            >
                                {tr.next}
                            </button>
                        </div>
                    )}
                </>
            )}
        </div>
    );
}
