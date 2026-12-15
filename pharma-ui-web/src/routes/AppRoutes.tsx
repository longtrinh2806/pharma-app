import { Routes, Route, Navigate } from 'react-router-dom';
import { LoginPage, RegisterPage, ValidateEmailOtp } from '@/features/auth';
import { ChatPage } from '@/features/conversation';
import { DocumentManagePage, DocumentUploadPage } from '@/features/documents';
import { PersonalInformation, PersonalInfoPage, LoginHistoryPage, TwoFactorSetupPage } from '@/features/user';
import NotFoundPage from '@/pages/NotFoundPage';
import ProtectedRoute from '@/shared/components/layout/ProtectedRoute';
import ProtectedLayout from '@/shared/components/layout/ProtectedLayout';
import { useAuth } from '@/shared/hooks';

export default function AppRoutes() {
    const { isAuthenticated } = useAuth();

    return (
        <Routes>
            {/* Public Routes */}
            <Route
                path="/login"
                element={isAuthenticated ? <Navigate to="/chat" replace /> : <LoginPage />}
            />
            <Route
                path="/register"
                element={isAuthenticated ? <Navigate to="/chat" replace /> : <RegisterPage />}
            />
            <Route
                path="/validate-email-otp"
                element={isAuthenticated ? <Navigate to="/chat" replace /> : <ValidateEmailOtp />}
            />

            {/* Protected Routes — AppLayout shared, mounts once */}
            <Route element={<ProtectedLayout />}>
                <Route path="/chat" element={<ChatPage />} />
                <Route path="/chat/:conversationId" element={<ChatPage />} />
                <Route path="/documents" element={<DocumentManagePage />} />
                <Route path="/documents/upload" element={<DocumentUploadPage />} />
            </Route>

            {/* Profile — has its own layout */}
            <Route
                path="/profile"
                element={
                    <ProtectedRoute>
                        <PersonalInformation />
                    </ProtectedRoute>
                }
            >
                <Route index element={<PersonalInfoPage />} />
                <Route path="login-history" element={<LoginHistoryPage />} />
                <Route path="two-factor-setup" element={<TwoFactorSetupPage />} />
            </Route>

            <Route path="/home" element={<Navigate to="/chat" replace />} />
            <Route path="/home/:conversationId" element={<Navigate to="/chat" replace />} />
            <Route path="/" element={<Navigate to={isAuthenticated ? '/chat' : '/login'} replace />} />
            <Route path="*" element={<NotFoundPage />} />
        </Routes>
    );
}
