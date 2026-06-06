import { useEffect } from 'react';
import { Navigate, Outlet } from 'react-router-dom';
import AppLayout from '@/components/layout/AppLayout';
import { userService } from '@/services';
import { useAuth } from '@/hooks';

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
