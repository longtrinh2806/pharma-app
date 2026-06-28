import { useEffect } from 'react';
import { Navigate, Outlet } from 'react-router-dom';
import AppLayout from '@/shared/components/layout/AppLayout';
import { userService } from '@/features/user/services/userService';
import { useAuth } from '@/shared/hooks/useAuth';

export default function ProtectedLayout() {
    const { isAuthenticated, userProfile, setUserProfile } = useAuth();

    useEffect(() => {
        if (!userProfile) {
            userService.getProfile()
                .then(res => { if (res.isSuccess) setUserProfile(res.value); })
                .catch(() => {});
        }
    }, [userProfile, setUserProfile]);

    if (!isAuthenticated) return <Navigate to="/login" replace />;

    return (
        <AppLayout>
            <Outlet />
        </AppLayout>
    );
}
