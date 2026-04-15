import { useState, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { Card, Button } from '../components/ui';
import { userService, type UserProfile } from '@/services';

export default function PersonalInformation() {
    const navigate = useNavigate();
    const [profile, setProfile] = useState<UserProfile | null>(null);
    const [isLoading, setIsLoading] = useState(true);

    useEffect(() => {
        const fetchProfile = async () => {
            try {
                const response = await userService.getProfile();
                if (response.isSuccess) {
                    setProfile(response.value);
                }
            } catch (error) {
                console.error('Failed to fetch profile:', error);
            } finally {
                setIsLoading(false);
            }
        };

        fetchProfile();
    }, []);

    const displayName = profile?.firstName
        ? `${profile.firstName} ${profile.lastName || ''}`.trim()
        : profile?.email || 'User';

    if (isLoading) {
        return (
            <div className="min-h-screen bg-slate-50 flex items-center justify-center">
                <div className="flex flex-col items-center gap-4">
                    <div className="animate-spin rounded-full h-12 w-12 border-4 border-blue-500/20 border-t-blue-500"></div>
                    <p className="text-slate-500 animate-pulse font-medium">Loading...</p>
                </div>
            </div>
        );
    }

    return (
        <div className="min-h-screen bg-[#f0f2f5] flex flex-col font-sans">
            {/* Top Navigation / Breadcrumbs */}
            <div className="bg-white border-b border-slate-200">
                <div className="max-w-7xl mx-auto px-4 h-12 flex items-center text-sm text-blue-600 font-medium">
                    <Button
                        variant="secondary"
                        onClick={() => navigate('/home')}
                        className="mr-6 h-10 px-4 flex items-center gap-2 text-sm font-semibold bg-slate-100 hover:bg-blue-600 hover:text-white border-none transition-all"
                    >
                        <svg className="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24"><path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2.5" d="M10 19l-7-7m0 0l7-7m-7 7h18" /></svg>
                        Back to Home
                    </Button>
                </div>
            </div>

            <main className="flex-1 max-w-7xl mx-auto w-full p-4 lg:p-8 flex gap-8">
                {/* Sidebar */}
                <aside className="hidden lg:flex flex-col w-72 shrink-0 gap-6">
                    {/* User Profile Mini Card */}
                    <div className="bg-gradient-to-br from-blue-500 to-indigo-600 rounded-2xl p-6 text-white shadow-lg shadow-blue-200/50">
                        <div className="flex flex-col items-center text-center">
                            <div className="w-16 h-16 rounded-full bg-white/20 p-1 mb-3">
                                <div className="w-full h-full rounded-full bg-white flex items-center justify-center text-blue-600 text-2xl font-black">
                                    {displayName[0].toUpperCase()}
                                </div>
                            </div>
                            <h3 className="font-bold text-lg truncate w-full">{displayName}</h3>
                            <p className="text-blue-100 text-xs mt-1 truncate w-full">{profile?.email}</p>
                        </div>
                    </div>

                    {/* Navigation Menu */}
                    <nav className="bg-white rounded-2xl shadow-sm border border-slate-200 overflow-hidden">
                        <MenuItem active icon={<ProfileIcon />} label="Personal Information" />
                    </nav>
                </aside>

                {/* Content Area */}
                <section className="flex-1 flex flex-col min-w-0">
                    <Card className="p-0 border-slate-200 shadow-sm overflow-hidden bg-white rounded-2xl">
                        <div className="px-8 py-5 border-b border-slate-100 bg-white">
                            <h2 className="text-xl font-bold text-slate-800 text-center">Personal Information</h2>
                        </div>

                        <div className="p-8 lg:p-12">
                            <div className="flex flex-col items-center mb-12">
                                <div className="w-32 h-32 rounded-full ring-4 ring-blue-50 bg-slate-100 flex items-center justify-center overflow-hidden">
                                    <svg className="w-20 h-20 text-blue-500" fill="currentColor" viewBox="0 0 20 20">
                                        <path fillRule="evenodd" d="M10 9a3 3 0 100-6 3 3 0 000 6zm-7 9a7 7 0 1114 0H3z" clipRule="evenodd" />
                                    </svg>
                                </div>
                            </div>

                            <div className="max-w-2xl mx-auto space-y-1">
                                <InfoRow label="Full Name" value={displayName} />
                                <InfoRow label="Email Address" value={profile?.email || '-'} />
                                <InfoRow
                                    label="Two-Factor Authentication"
                                    value={profile?.isTwoFactorEnabled ? 'Enabled' : 'Disabled'}
                                    isStatus
                                    statusActive={profile?.isTwoFactorEnabled}
                                />
                            </div>

                            <div className="mt-12 flex justify-center">
                                <Button className="px-12 py-3 bg-blue-100 hover:bg-blue-200 text-blue-700 font-bold rounded-xl border-none transition-all hover:scale-105 active:scale-95">
                                    Edit Information
                                </Button>
                            </div>
                        </div>
                    </Card>

                    <div className="mt-8 lg:hidden">
                        <Button
                            variant="secondary"
                            onClick={() => navigate('/home')}
                            className="w-full h-12 rounded-xl flex items-center justify-center gap-2"
                        >
                            Back to Home
                        </Button>
                    </div>
                </section>
            </main>

            <footer className="py-8 text-center text-slate-400 text-xs">
                © 2026 Pharma Web Application. All rights reserved.
            </footer>
        </div>
    );
}

function MenuItem({ icon, label, active = false, onClick }: { icon: React.ReactNode, label: string, active?: boolean, onClick?: () => void }) {
    return (
        <button
            onClick={onClick}
            className={`w-full flex items-center gap-4 px-6 py-4 text-sm font-semibold transition-all border-l-4 ${active
                ? 'bg-blue-50 text-blue-600 border-blue-600'
                : 'text-slate-600 border-transparent hover:bg-slate-50 hover:text-slate-900'
                }`}
        >
            <span className={active ? 'text-blue-600' : 'text-slate-400'}>{icon}</span>
            {label}
        </button>
    );
}

function InfoRow({ label, value, isStatus = false, statusActive = false }: { label: string, value: string, isStatus?: boolean, statusActive?: boolean }) {
    return (
        <div className="flex flex-col sm:flex-row sm:items-center justify-between py-6 border-b border-slate-50 last:border-0 group hover:bg-slate-50/50 px-4 -mx-4 rounded-lg transition-colors">
            <span className="text-slate-500 font-medium text-sm mb-1 sm:mb-0">{label}</span>
            <span className={`font-semibold ${isStatus ? (statusActive ? 'text-green-600' : 'text-slate-400') : 'text-slate-800'}`}>
                {value}
            </span>
        </div>
    );
}

// Icons
const ProfileIcon = () => <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24"><path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M16 7a4 4 0 11-8 0 4 4 0 018 0zM12 14a7 7 0 00-7 7h14a7 7 0 00-7-7z" /></svg>;
