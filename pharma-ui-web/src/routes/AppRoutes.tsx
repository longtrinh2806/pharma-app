import { Routes, Route, Navigate } from 'react-router-dom';
import { Login, Register, ValidateEmailOtp, Home, PersonalInformation } from '../pages';
import NotFoundPage from '../pages/NotFoundPage';
import DocumentUploadPage from '../pages/Documents/DocumentUploadPage';
import DocumentManagePage from '../pages/Documents/DocumentManagePage';
import PersonalInfoPage from '../pages/UserInformation/PersonalInfoPage';
import LoginHistoryPage from '../pages/UserInformation/LoginHistoryPage';
import TwoFactorSetupPage from '../pages/UserInformation/TwoFactorSetupPage';
import ProtectedRoute from '../components/ProtectedRoute';
import ProtectedLayout from '../components/ProtectedLayout';
import { useAuth } from '@/hooks';

export default function AppRoutes() {
    const { isAuthenticated } = useAuth();

    return (
        <Routes>
            {/* Public Routes */}
            <Route
                path="/login"
                element={isAuthenticated ? <Navigate to="/chat" replace /> : <Login />}
            />
            <Route
                path="/register"
                element={isAuthenticated ? <Navigate to="/chat" replace /> : <Register />}
            />
            <Route
                path="/validate-email-otp"
                element={isAuthenticated ? <Navigate to="/chat" replace /> : <ValidateEmailOtp />}
            />

            {/* Protected Routes — AppLayout shared, mounts once */}
            <Route element={<ProtectedLayout />}>
                <Route path="/chat" element={<Home />} />
                <Route path="/chat/:conversationId" element={<Home />} />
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
