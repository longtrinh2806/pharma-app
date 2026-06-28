import type { Dispatch, SetStateAction } from 'react';
import type { UserProfile } from '@/features/user/services/userService';

export interface ProfileOutletContext {
    profile: UserProfile | null;
    displayName: string;
    isEditing: boolean;
    isSaving: boolean;
    editData: { firstName: string; lastName: string };
    setEditData: Dispatch<SetStateAction<{ firstName: string; lastName: string }>>;
    handleEdit: () => void;
    handleCancel: () => void;
    handleSave: () => Promise<void>;
}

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
    location?: string;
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
