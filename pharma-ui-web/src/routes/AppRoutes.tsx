import { Routes, Route, Navigate } from 'react-router-dom';
import { Login, Register, ValidateEmailOtp, Home, PersonalInformation } from '../pages';
import NotFoundPage from '../pages/NotFoundPage';
import DocumentUploadPage from '../pages/Documents/DocumentUploadPage';
import DocumentManagePage from '../pages/Documents/DocumentManagePage';
import PersonalInfoPage from '../pages/UserInformation/PersonalInfoPage';
import LoginHistoryPage from '../pages/UserInformation/LoginHistoryPage';
import TwoFactorSetupPage from '../pages/UserInformation/TwoFactorSetupPage';
import ProtectedRoute from '../components/ProtectedRoute';
import { useAuth } from '@/hooks';

export default function AppRoutes() {
    const { isAuthenticated } = useAuth();

    return (
        <Routes>
            {/* Public Routes */}
            <Route
                path="/login"
                element={isAuthenticated ? <Navigate to="/home" replace /> : <Login />}
            />
            <Route
                path="/register"
                element={isAuthenticated ? <Navigate to="/home" replace /> : <Register />}
            />
            <Route
                path="/validate-email-otp"
                element={isAuthenticated ? <Navigate to="/home" replace /> : <ValidateEmailOtp />}
            />

            {/* Private / Protected Routes */}
            <Route
                path="/home"
                element={
                    <ProtectedRoute>
                        <Home />
                    </ProtectedRoute>
                }
            />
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

            <Route
                path="/documents"
                element={
                    <ProtectedRoute>
                        <DocumentManagePage />
                    </ProtectedRoute>
                }
            />
            <Route
                path="/documents/upload"
                element={
                    <ProtectedRoute>
                        <DocumentUploadPage />
                    </ProtectedRoute>
                }
            />

            <Route path="/" element={<Navigate to={isAuthenticated ? '/home' : '/login'} replace />} />
            <Route path="*" element={<NotFoundPage />} />
        </Routes>
    );
}
