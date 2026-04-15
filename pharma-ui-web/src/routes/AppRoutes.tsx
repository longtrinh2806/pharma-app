import {Routes, Route, Navigate} from 'react-router-dom';
import {Login, Register, ValidateEmailOtp, Home, PersonalInformation} from '../pages';
import ProtectedRoute from '../components/ProtectedRoute';
import {useAuth} from '@/hooks';

export default function AppRoutes() {
    const {isAuthenticated} = useAuth();

    return (
        <Routes>
            {/* Public Routes */}
            <Route
                path="/login"
                element={isAuthenticated ? <Navigate to="/home" replace/> : <Login/>}
            />

            <Route
                path="/register"
                element={isAuthenticated ? <Navigate to="/home" replace/> : <Register/>}
            />

            <Route
                path="/validate-email-otp"
                element={isAuthenticated ? <Navigate to="/home" replace/> : <ValidateEmailOtp/>}
            />

            {/* Private / Protected Routes */}
            <Route
                path="/home"
                element={
                    <ProtectedRoute>
                        <Home/>
                    </ProtectedRoute>
                }
            />
            <Route
                path="/profile"
                element={
                    <ProtectedRoute>
                        <PersonalInformation/>
                    </ProtectedRoute>
                }
            />
            <Route path="/" element={<Navigate to={isAuthenticated ? "/home" : "/login"} replace/>}/>
        </Routes>
    );
}
