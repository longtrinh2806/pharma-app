export type SidebarTab = 'profile' | 'login-history';

export interface DeviceInfo {
    browser?: string;
    browserVersion?: string;
    os?: string;
    osVersion?: string;
    isMobile?: boolean;
}

export interface AuditLogEntry {
    auditLogId: string;
    ipAddress?: string;
    isSuccess: boolean;
    createdAt: string;
    deviceInfo?: DeviceInfo;
}

export interface LoginHistoryResponse {
    value: {
        data: AuditLogEntry[];
        currentPageNumber: number;
        pageSize: number;
        totalPages: number;
        totalCount: number;
    };
    isSuccess: boolean;
}
