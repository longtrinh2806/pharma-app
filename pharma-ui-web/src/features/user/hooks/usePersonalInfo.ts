import { useState, useEffect } from 'react';
import { userService, type UserProfile } from '@/features/user/services/userService';

export function usePersonalInfo() {
    const [profile, setProfile] = useState<UserProfile | null>(null);
    const [isLoading, setIsLoading] = useState(true);
    const [isEditing, setIsEditing] = useState(false);
    const [isSaving, setIsSaving] = useState(false);
    const [editData, setEditData] = useState({ firstName: '', lastName: '' });

    const fetchProfile = async () => {
        try {
            const response = await userService.getProfile();
            if (response.isSuccess) {
                setProfile(response.value);
            }
        } catch (error) {
            console.error('Failed to fetch profile:', error);
        } finally {
            setIsLoading(false);
        }
    };

    useEffect(() => {
        fetchProfile();
    }, []);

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
        if (!profile) return;
        setIsSaving(true);
        try {
            const response = await userService.updateProfile(editData);
            if (response.isSuccess) {
                await fetchProfile();
                setIsEditing(false);
            }
        } catch (error) {
            console.error('Failed to update profile:', error);
        } finally {
            setIsSaving(false);
        }
    };

    const displayName = profile?.firstName
        ? `${profile.firstName} ${profile.lastName || ''}`.trim()
        : profile?.email || 'User';

    return {
        profile,
        isLoading,
        isEditing,
        isSaving,
        editData,
        setEditData,
        displayName,
        handleEdit,
        handleCancel,
        handleSave
    };
}
