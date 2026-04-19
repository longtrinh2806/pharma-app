import { useState, useEffect, useRef } from 'react';
import { useNavigate } from 'react-router-dom';
import { Card, Button, Badge } from '../components/ui';
import { healthService, userService, type UserProfile } from '@/services';
import { useAuth, useTranslation } from '@/hooks';

interface HealthStatus {
    status: 'healthy' | 'unhealthy' | null;
    message: string;
    timestamp?: string;
    version?: string;
}

export default function Home() {
    const navigate = useNavigate();
    const { user, logout } = useAuth();
    const { t } = useTranslation();
    const profileT = t().profile;

    const [healthStatus, setHealthStatus] = useState<HealthStatus>({
        status: null,
        message: 'Click the button to check API health',
    });
    const [isCheckingHealth, setIsCheckingHealth] = useState(false);
    const [userProfile, setUserProfile] = useState<UserProfile | null>(null);
    const [showProfileDropdown, setShowProfileDropdown] = useState(false);
    const dropdownRef = useRef<HTMLDivElement>(null);

    useEffect(() => {
        const handleClickOutside = (event: MouseEvent) => {
            if (dropdownRef.current && !dropdownRef.current.contains(event.target as Node)) {
                setShowProfileDropdown(false);
            }
        };

        if (showProfileDropdown) {
            document.addEventListener('mousedown', handleClickOutside);
        }

        return () => {
            document.removeEventListener('mousedown', handleClickOutside);
        };
    }, [showProfileDropdown]);

    useEffect(() => {
        const fetchProfile = async () => {
            try {
                const response = await userService.getProfile();
                if (response.isSuccess) {
                    setUserProfile(response.value);
                }
            } catch (error) {
                console.error('Failed to fetch user profile:', error);
            }
        };

        fetchProfile();
    }, []);

    const handleCheckHealth = async () => {
        setIsCheckingHealth(true);
        setHealthStatus(prev => ({ ...prev, message: 'Checking...' }));

        try {
            const response = await healthService.check();
            const message = typeof response.data === 'object' ? JSON.stringify(response.data, null, 2) : String(response.data);

            setHealthStatus({
                status: 'healthy',
                message,
                timestamp: new Date().toISOString(),
            });
        } catch (error) {
            setHealthStatus({
                status: 'unhealthy',
                message: `Failed to connect to API: ${error}`,
            });
        } finally {
            setIsCheckingHealth(false);
        }
    };

    const handleLogout = () => {
        logout();
        navigate('/login');
    };

    const getHealthVariant = (status: string | null): 'success' | 'error' | 'secondary' => {
        if (!status) return 'secondary';
        return status === 'healthy' ? 'success' : 'error';
    };

    const getInitial = () => {
        if (userProfile?.firstName) return userProfile.firstName[0].toUpperCase();
        if (userProfile?.lastName) return userProfile.lastName[0].toUpperCase();
        if (userProfile?.email) return userProfile.email[0].toUpperCase();
        if (user?.email) return user.email[0].toUpperCase();
        return '?';
    };

    const displayName = userProfile?.firstName
        ? `${userProfile.firstName} ${userProfile.lastName || ''}`.trim()
        : userProfile?.email || user?.email || 'User';

    if (!user) return null;

    return (
        <div className="min-h-screen bg-slate-50 flex flex-col">
            {/* Top Navigation Bar */}
            <header className="bg-white border-b border-slate-200 relative z-10">
                <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 h-16 flex items-center justify-end gap-6">
                    <div
                        ref={dropdownRef}
                        className="relative h-full flex items-center"
                    >
                        <div 
                            onClick={() => setShowProfileDropdown(!showProfileDropdown)}
                            className="flex items-center gap-3 cursor-pointer group p-1 rounded-lg hover:bg-slate-50 transition-colors"
                        >
                            <div className="w-10 h-10 rounded-full bg-blue-500 flex items-center justify-center font-bold text-lg text-white shadow-sm">
                                {getInitial()}
                            </div>
                            <span className="font-medium text-slate-700">{displayName}</span>
                        </div>

                        {/* Dropdown menu */}
                        {showProfileDropdown && (
                            <div className="absolute top-full left-0 w-56 bg-white rounded-lg shadow-xl py-2 z-50 animate-in fade-in slide-in-from-top-2 duration-200 border border-slate-100">
                                <button
                                    onClick={() => {
                                        setShowProfileDropdown(false);
                                        navigate('/profile');
                                    }}
                                    className="w-full text-left px-4 py-3 text-sm text-slate-700 hover:bg-slate-50 flex items-center gap-3 transition-colors border-l-4 border-transparent hover:border-blue-500"
                                >
                                    <div className="w-8 h-8 rounded-full bg-slate-100 flex items-center justify-center text-slate-500">
                                        <svg xmlns="http://www.w3.org/2000/svg" className="h-5 w-5" viewBox="0 0 20 20" fill="currentColor">
                                            <path fillRule="evenodd" d="M10 9a3 3 0 100-6 3 3 0 000 6zm-7 9a7 7 0 1114 0H3z" clipRule="evenodd" />
                                        </svg>
                                    </div>
                                    <span className="font-medium">{profileT.personalInfo}</span>
                                </button>
                            </div>
                        )}
                    </div>

                    <Button
                        variant="secondary"
                        onClick={handleLogout}
                        className="h-10 px-4 py-0 flex items-center text-sm"
                    >
                        Logout
                    </Button>
                </div>
            </header>

            <main className="flex-1 p-8">
                <div className="max-w-4xl mx-auto">
                    {/* Header */}
                    <div className="flex justify-between items-center mb-8">
                        <div>
                            <h1 className="text-3xl font-bold text-slate-800">Dashboard</h1>
                            <p className="text-slate-500 mt-1">Welcome back!</p>
                        </div>
                    </div>

                    {/* Health Check Card */}
                    <Card className="mb-6">
                        <h3 className="text-lg font-semibold text-slate-800 mb-4">
                            API Health Check
                        </h3>
                        <div className="flex items-center gap-4 mb-4">
                            <Button
                                onClick={handleCheckHealth}
                                isLoading={isCheckingHealth}
                                disabled={isCheckingHealth}
                            >
                                Check Health
                            </Button>
                            {healthStatus.status && (
                                <Badge variant={getHealthVariant(healthStatus.status)}>
                                    {healthStatus.status === 'healthy' ? 'Healthy' : 'Unhealthy'}
                                </Badge>
                            )}
                        </div>
                        <div className="bg-slate-50 rounded-lg p-4 w-full">
                            <pre className="text-slate-700 whitespace-pre-wrap">{healthStatus.message}</pre>
                            {healthStatus.timestamp && (
                                <p className="text-slate-500 text-sm mt-2">
                                    Last checked: {new Date(healthStatus.timestamp).toLocaleString()}
                                </p>
                            )}
                        </div>
                    </Card>
                </div>
            </main>
        </div>
    );
}
