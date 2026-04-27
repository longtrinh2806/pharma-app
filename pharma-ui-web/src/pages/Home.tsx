import { useState, useEffect, useRef } from 'react';
import { useNavigate } from 'react-router-dom';
import { Card, Button, Badge, LanguageSwitcher } from '../components/ui';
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

    const [healthStatus, setHealthStatus] = useState<HealthStatus>({
        status: null,
        message: '',
    });
    const [isCheckingHealth, setIsCheckingHealth] = useState(false);
    const [userProfile, setUserProfile] = useState<UserProfile | null>(null);
    const [showProfileDropdown, setShowProfileDropdown] = useState(false);
    const dropdownRef = useRef<HTMLDivElement>(null);

    useEffect(() => {
        setHealthStatus(prev => ({ ...prev, message: t().home.clickToCheck }));
    }, [t]);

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
        setHealthStatus(prev => ({ ...prev, message: t().home.checking }));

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

    const tr = t();

    return (
        <div className="min-h-screen bg-slate-50 flex flex-col">
            <header className="bg-white border-b border-slate-200 relative z-10">
                <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 h-16 flex items-center justify-end gap-4">
                    <LanguageSwitcher />

                    <div ref={dropdownRef} className="relative h-full flex items-center">
                        <div
                            onClick={() => setShowProfileDropdown(!showProfileDropdown)}
                            className="flex items-center gap-3 cursor-pointer group p-1 rounded-lg hover:bg-slate-50 transition-colors"
                        >
                            <div className="w-10 h-10 rounded-full bg-blue-500 flex items-center justify-center font-bold text-lg text-white shadow-sm">
                                {getInitial()}
                            </div>
                            <span className="font-medium text-slate-700">{displayName}</span>
                        </div>

                        {showProfileDropdown && (
                            <div className="absolute top-full left-0 w-56 bg-white rounded-xl shadow-xl py-1.5 z-50 animate-in fade-in slide-in-from-top-2 duration-200 border border-slate-100">
                                {/* User info header */}
                                <div className="px-4 py-2.5 border-b border-slate-100 mb-1">
                                    <p className="text-sm font-semibold text-slate-800 truncate">{displayName}</p>
                                    <p className="text-xs text-slate-400 truncate">{userProfile?.email ?? user.email}</p>
                                </div>

                                {[
                                    {
                                        label: tr.sidebar.personalInfo,
                                        path: '/profile/personal-info',
                                        icon: <path fillRule="evenodd" d="M10 9a3 3 0 100-6 3 3 0 000 6zm-7 9a7 7 0 1114 0H3z" clipRule="evenodd" />,
                                    },
                                    {
                                        label: tr.sidebar.loginHistory,
                                        path: '/profile/login-history',
                                        icon: <path fillRule="evenodd" d="M10 18a8 8 0 100-16 8 8 0 000 16zm1-12a1 1 0 10-2 0v4a1 1 0 00.293.707l2.828 2.829a1 1 0 101.415-1.415L11 9.586V6z" clipRule="evenodd" />,
                                    },
                                    {
                                        label: tr.sidebar.twoFactorAuth,
                                        path: '/profile/two-factor',
                                        icon: <path fillRule="evenodd" d="M2.166 4.999A11.954 11.954 0 0010 1.944 11.954 11.954 0 0017.834 5c.11.65.166 1.32.166 2.001 0 5.225-3.34 9.67-8 11.317C5.34 16.67 2 12.225 2 7c0-.682.057-1.35.166-2.001zm11.541 3.708a1 1 0 00-1.414-1.414L9 10.586 7.707 9.293a1 1 0 00-1.414 1.414l2 2a1 1 0 001.414 0l4-4z" clipRule="evenodd" />,
                                    },
                                ].map(({ label, path, icon }) => (
                                    <button
                                        key={path}
                                        onClick={() => { setShowProfileDropdown(false); navigate(path); }}
                                        className="w-full text-left px-4 py-2.5 text-sm text-slate-700 hover:bg-slate-50 flex items-center gap-3 transition-colors"
                                    >
                                        <svg xmlns="http://www.w3.org/2000/svg" className="h-4 w-4 text-slate-400" viewBox="0 0 20 20" fill="currentColor">
                                            {icon}
                                        </svg>
                                        {label}
                                    </button>
                                ))}

                                {/* Logout */}
                                <div className="border-t border-slate-100 mt-1 pt-1">
                                    <button
                                        onClick={() => { setShowProfileDropdown(false); handleLogout(); }}
                                        className="w-full text-left px-4 py-2.5 text-sm text-red-500 hover:bg-red-50 flex items-center gap-3 transition-colors"
                                    >
                                        <svg xmlns="http://www.w3.org/2000/svg" className="h-4 w-4" viewBox="0 0 20 20" fill="currentColor">
                                            <path fillRule="evenodd" d="M3 3a1 1 0 00-1 1v12a1 1 0 102 0V4a1 1 0 00-1-1zm10.293 9.293a1 1 0 001.414 1.414l3-3a1 1 0 000-1.414l-3-3a1 1 0 10-1.414 1.414L14.586 9H7a1 1 0 100 2h7.586l-1.293 1.293z" clipRule="evenodd" />
                                        </svg>
                                        {tr.home.logout}
                                    </button>
                                </div>
                            </div>
                        )}
                    </div>

                </div>
            </header>

            <main className="flex-1 p-8">
                <div className="max-w-4xl mx-auto">
                    <div className="flex justify-between items-center mb-8">
                        <div>
                            <h1 className="text-3xl font-bold text-slate-800">{tr.home.title}</h1>
                            <p className="text-slate-500 mt-1">{tr.home.welcome}</p>
                        </div>
                    </div>

                    <Card className="mb-6">
                        <h3 className="text-lg font-semibold text-slate-800 mb-4">
                            {tr.home.healthCheck}
                        </h3>
                        <div className="flex items-center gap-4 mb-4">
                            <Button
                                onClick={handleCheckHealth}
                                isLoading={isCheckingHealth}
                                disabled={isCheckingHealth}
                            >
                                {tr.home.checkHealthBtn}
                            </Button>
                            {healthStatus.status && (
                                <Badge variant={getHealthVariant(healthStatus.status)}>
                                    {healthStatus.status === 'healthy' ? tr.home.healthy : tr.home.unhealthy}
                                </Badge>
                            )}
                        </div>
                        <div className="bg-slate-50 rounded-lg p-4 w-full">
                            <pre className="text-slate-700 whitespace-pre-wrap">{healthStatus.message}</pre>
                            {healthStatus.timestamp && (
                                <p className="text-slate-500 text-sm mt-2">
                                    {tr.home.lastChecked} {new Date(healthStatus.timestamp).toLocaleString()}
                                </p>
                            )}
                        </div>
                    </Card>
                </div>
            </main>
        </div>
    );
}
