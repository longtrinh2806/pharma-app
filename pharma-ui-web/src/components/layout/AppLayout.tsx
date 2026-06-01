import { useState, useEffect, useRef } from 'react';
import { useNavigate, useLocation } from 'react-router-dom';
import { LanguageSwitcher } from '@/components/ui';
import { userService, type UserProfile } from '@/services';
import { useAuth, useTranslation } from '@/hooks';

const NAV_ITEMS = [
    {
        key: 'home' as const,
        path: '/home',
        icon: (
            <svg className="w-4 h-4" viewBox="0 0 20 20" fill="currentColor">
                <path d="M10.707 2.293a1 1 0 00-1.414 0l-7 7a1 1 0 001.414 1.414L4 10.414V17a1 1 0 001 1h2a1 1 0 001-1v-2a1 1 0 011-1h2a1 1 0 011 1v2a1 1 0 001 1h2a1 1 0 001-1v-6.586l.293.293a1 1 0 001.414-1.414l-7-7z" />
            </svg>
        ),
    },
    {
        key: 'documents' as const,
        path: '/documents',
        icon: (
            <svg className="w-4 h-4" viewBox="0 0 20 20" fill="currentColor">
                <path fillRule="evenodd" d="M4 4a2 2 0 012-2h4.586A2 2 0 0112 2.586L15.414 6A2 2 0 0116 7.414V16a2 2 0 01-2 2H6a2 2 0 01-2-2V4zm2 6a1 1 0 011-1h6a1 1 0 110 2H7a1 1 0 01-1-1zm1 3a1 1 0 100 2h6a1 1 0 100-2H7z" clipRule="evenodd" />
            </svg>
        ),
    },
];

export default function AppLayout({ children }: { children: React.ReactNode }) {
    const navigate = useNavigate();
    const location = useLocation();
    const { user, logout } = useAuth();
    const { t } = useTranslation();

    const [userProfile, setUserProfile] = useState<UserProfile | null>(null);
    const [showProfileDropdown, setShowProfileDropdown] = useState(false);
    const [sidebarOpen, setSidebarOpen] = useState(false);
    const dropdownRef = useRef<HTMLDivElement>(null);

    const tr = t();

    useEffect(() => {
        userService.getProfile()
            .then(res => { if (res.isSuccess) setUserProfile(res.value); })
            .catch(() => {});
    }, []);

    useEffect(() => {
        const handleClickOutside = (e: MouseEvent) => {
            if (dropdownRef.current && !dropdownRef.current.contains(e.target as Node)) {
                setShowProfileDropdown(false);
            }
        };
        if (showProfileDropdown) document.addEventListener('mousedown', handleClickOutside);
        return () => document.removeEventListener('mousedown', handleClickOutside);
    }, [showProfileDropdown]);

    const getInitial = () => {
        if (userProfile?.firstName) return userProfile.firstName[0].toUpperCase();
        if (userProfile?.email) return userProfile.email[0].toUpperCase();
        if (user?.email) return user.email[0].toUpperCase();
        return '?';
    };

    const displayName = userProfile?.firstName
        ? `${userProfile.firstName} ${userProfile.lastName || ''}`.trim()
        : userProfile?.email || user?.email || 'User';

    const DROPDOWN_ITEMS = [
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
    ];

    return (
        <div className="min-h-screen bg-slate-50 flex">
            {/* Mobile overlay */}
            {sidebarOpen && (
                <div
                    className="fixed inset-0 z-30 bg-black/40 lg:hidden"
                    onClick={() => setSidebarOpen(false)}
                />
            )}

            {/* Sidebar */}
            <aside className={`fixed inset-y-0 left-0 z-40 w-60 bg-white border-r border-slate-200 flex flex-col shrink-0 transition-transform duration-200 lg:static lg:translate-x-0 ${sidebarOpen ? 'translate-x-0' : '-translate-x-full'}`}>
                <div className="h-16 flex items-center px-5 border-b border-slate-100">
                    <span className="font-bold text-slate-800 text-base tracking-tight">Pharma App</span>
                </div>

                <nav className="flex-1 p-3 flex flex-col gap-0.5 pt-4">
                    {NAV_ITEMS.map(item => {
                        const isActive = location.pathname === item.path;
                        return (
                            <button
                                key={item.path}
                                onClick={() => { navigate(item.path); setSidebarOpen(false); }}
                                className={`flex items-center gap-3 px-3 py-2.5 rounded-lg text-sm font-medium transition-colors w-full text-left ${
                                    isActive
                                        ? 'bg-blue-50 text-blue-600'
                                        : 'text-slate-600 hover:bg-slate-50 hover:text-slate-800'
                                }`}
                            >
                                <span className={isActive ? 'text-blue-500' : 'text-slate-400'}>
                                    {item.icon}
                                </span>
                                {tr.nav[item.key]}
                            </button>
                        );
                    })}
                </nav>
            </aside>

            {/* Main area */}
            <div className="flex-1 flex flex-col min-w-0">
                {/* Header */}
                <header className="h-16 bg-white border-b border-slate-200 flex items-center px-4 sm:px-6 gap-4 shrink-0">
                    <button
                        className="lg:hidden p-2 -ml-1 text-slate-600 hover:bg-slate-100 rounded-lg transition-colors"
                        onClick={() => setSidebarOpen(v => !v)}
                        aria-label="Open menu"
                    >
                        <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M4 6h16M4 12h16M4 18h16" />
                        </svg>
                    </button>

                    <div className="flex-1" />

                    <LanguageSwitcher />

                    <div ref={dropdownRef} className="relative h-full flex items-center">
                        <div
                            onClick={() => setShowProfileDropdown(v => !v)}
                            className="flex items-center gap-3 cursor-pointer group p-1 rounded-lg hover:bg-slate-50 transition-colors"
                        >
                            <div className="w-9 h-9 rounded-full bg-blue-500 flex items-center justify-center font-bold text-base text-white shadow-sm">
                                {getInitial()}
                            </div>
                            <span className="hidden sm:block font-medium text-slate-700 text-sm">{displayName}</span>
                        </div>

                        {showProfileDropdown && (
                            <div className="absolute top-full right-0 w-56 bg-white rounded-xl shadow-xl py-1.5 z-50 border border-slate-100 mt-1">
                                <div className="px-4 py-2.5 border-b border-slate-100 mb-1">
                                    <p className="text-sm font-semibold text-slate-800 truncate">{displayName}</p>
                                    <p className="text-xs text-slate-400 truncate">{userProfile?.email ?? user?.email}</p>
                                </div>

                                {DROPDOWN_ITEMS.map(({ label, path, icon }) => (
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
                                        onClick={() => { setShowProfileDropdown(false); logout(); navigate('/login'); }}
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
                </header>

                <main className="flex-1 overflow-auto">
                    {children}
                </main>
            </div>
        </div>
    );
}
