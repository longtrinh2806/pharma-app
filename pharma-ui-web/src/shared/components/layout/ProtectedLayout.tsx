import { Navigate, Outlet } from 'react-router-dom';
import AppLayout from '@/shared/components/layout/AppLayout';
import { useAuth } from '@/shared/hooks/useAuth';
import { useProfileQuery } from '@/features/user/hooks/useProfileQuery';

export default function ProtectedLayout() {
    const { isAuthenticated } = useAuth();
    useProfileQuery();

    if (!isAuthenticated) return <Navigate to="/login" replace />;

    return (
        <AppLayout>
            <Outlet />
        </AppLayout>
    );
}
