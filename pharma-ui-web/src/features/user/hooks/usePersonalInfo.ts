import { useState } from 'react';
import { useProfileQuery } from '@/features/user/hooks/useProfileQuery';
import { useUpdateProfileMutation } from '@/features/user/hooks/useUpdateProfileMutation';

export function usePersonalInfo() {
    const { data: profile, isPending: isLoading } = useProfileQuery();
    const updateProfileMutation = useUpdateProfileMutation();
    const [isEditing, setIsEditing] = useState(false);
    const [editData, setEditData] = useState({ firstName: '', lastName: '' });

    const handleEdit = () => {
        setEditData({
            firstName: profile?.firstName || '',
            lastName: profile?.lastName || ''
        });
        setIsEditing(true);
    };

    const handleCancel = () => {
        setIsEditing(false);
    };

    const handleSave = async () => {
        try {
            await updateProfileMutation.mutateAsync(editData);
            setIsEditing(false);
        } catch {
            return;
        }
    };

    const displayName = profile?.firstName
        ? `${profile.firstName} ${profile.lastName || ''}`.trim()
        : profile?.email || 'User';

    return {
        profile: profile ?? null,
        isLoading,
        isEditing,
        isSaving: updateProfileMutation.isPending,
        editData,
        setEditData,
        displayName,
        handleEdit,
        handleCancel,
        handleSave
    };
}
