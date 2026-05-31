import { useState, useEffect, useRef } from 'react';
import { useNavigate } from 'react-router-dom';
import { LanguageSwitcher } from '../components/ui';
import { userService, type UserProfile } from '@/services';
import { useAuth, useTranslation } from '@/hooks';

export default function Home() {
    const navigate = useNavigate();
    const { user, logout } = useAuth();
    const { t } = useTranslation();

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

    const handleLogout = () => {
        logout();
        navigate('/login');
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
                                <div className="px-4 py-2.5 border-b border-slate-100 mb-1">
                                    <p className="text-sm font-semibold text-slate-800 truncate">{displayName}</p>
                                    <p className="text-xs text-slate-400 truncate">{userProfile?.email ?? user.email}</p>
                                </div>

                                {[
                                    {
                                        label: tr.sidebar.personalInfo,
                                        path: '/profile',
                                        icon: <path fillRule="evenodd" d="M10 9a3 3 0 100-6 3 3 0 000 6zm-7 9a7 7 0 1114 0H3z" clipRule="evenodd" />,
                                    },
                                    {
                                        label: tr.sidebar.loginHistory,
                                        path: '/profile/login-history',
                                        icon: <path fillRule="evenodd" d="M10 18a8 8 0 100-16 8 8 0 000 16zm1-12a1 1 0 10-2 0v4a1 1 0 00.293.707l2.828 2.829a1 1 0 101.415-1.415L11 9.586V6z" clipRule="evenodd" />,
                                    },
                                    {
                                        label: tr.sidebar.twoFactorAuth,
                                        path: '/profile/two-factor-setup',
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
                    <div className="mb-8">
                        <h1 className="text-3xl font-bold text-slate-800">{tr.home.title}</h1>
                        <p className="text-slate-500 mt-1">{tr.home.welcome}</p>
                    </div>

                    <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
                        <div
                            onClick={() => navigate('/documents/upload')}
                            className="bg-white rounded-xl border border-slate-200 p-5 cursor-pointer hover:shadow-md hover:border-blue-300 transition-all group"
                        >
                            <div className="flex items-center gap-4">
                                <div className="w-11 h-11 rounded-lg bg-blue-50 flex items-center justify-center shrink-0 group-hover:bg-blue-100 transition-colors">
                                    <svg className="w-5 h-5 text-blue-500" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                                        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M7 16a4 4 0 01-.88-7.903A5 5 0 1115.9 6L16 6a5 5 0 011 9.9M15 13l-3-3m0 0l-3 3m3-3v12" />
                                    </svg>
                                </div>
                                <div>
                                    <p className="font-semibold text-slate-800 group-hover:text-blue-600 transition-colors text-sm">{tr.home.uploadDocument}</p>
                                    <p className="text-xs text-slate-500 mt-0.5">{tr.home.uploadDocumentDesc}</p>
                                </div>
                            </div>
                        </div>
                    </div>
                </div>
            </main>
        </div>
    );
}
