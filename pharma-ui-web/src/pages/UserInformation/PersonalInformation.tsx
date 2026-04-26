import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Card, Button } from '@/components/ui';
import { usePersonalInfo } from '@/hooks/usePersonalInfo';
import { ProfileCard } from './components/ProfileCard';
import type { SidebarTab } from './types';
import { SidebarMenu } from './components/SidebarMenu';
import { PersonalInfoView } from './components/PersonalInfoView';
import { PersonalInfoForm } from './components/PersonalInfoForm';
import { LoginHistoryView } from './components/LoginHistoryView';

export default function PersonalInformation() {
    const navigate = useNavigate();
    const [activeTab, setActiveTab] = useState<SidebarTab>('profile');
    const {
        profile,
        isLoading,
        isEditing,
        isSaving,
        editData,
        setEditData,
        displayName,
        handleEdit,
        handleCancel,
        handleSave
    } = usePersonalInfo();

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
                    <ProfileCard profile={profile} displayName={displayName} />
                    <SidebarMenu activeTab={activeTab} onTabChange={setActiveTab} />
                </aside>

                {/* Content Area */}
                <section className="flex-1 flex flex-col min-w-0">
                    <Card className="p-0 border-slate-200 shadow-sm overflow-hidden bg-white rounded-2xl max-w-none">
                        <div className="px-8 py-5 border-b border-slate-100 bg-white">
                            <h2 className="text-xl font-bold text-slate-800 text-center">
                                {activeTab === 'profile' ? 'Personal Information' : 'Login History'}
                            </h2>
                        </div>

                        <div className="p-8 lg:p-12">
                            {activeTab === 'login-history' ? (
                                <LoginHistoryView />
                            ) : (
                                <>
                                    <div className="flex flex-col items-center mb-12">
                                        <div className="w-32 h-32 rounded-full ring-4 ring-blue-50 bg-slate-100 flex items-center justify-center overflow-hidden">
                                            <svg className="w-20 h-20 text-blue-500" fill="currentColor" viewBox="0 0 20 20">
                                                <path fillRule="evenodd" d="M10 9a3 3 0 100-6 3 3 0 000 6zm-7 9a7 7 0 1114 0H3z" clipRule="evenodd" />
                                            </svg>
                                        </div>
                                    </div>

                                    <div className="max-w-2xl mx-auto space-y-1">
                                        {isEditing ? (
                                            <PersonalInfoForm editData={editData} onChange={setEditData} />
                                        ) : (
                                            <PersonalInfoView profile={profile} displayName={displayName} />
                                        )}
                                    </div>

                                    <div className="mt-12 flex justify-center gap-4">
                                        {isEditing ? (
                                            <>
                                                <Button
                                                    onClick={handleCancel}
                                                    variant="secondary"
                                                    className="px-8 py-3 rounded-xl font-bold bg-slate-100 hover:bg-slate-200 text-slate-700 border-none transition-all"
                                                    disabled={isSaving}
                                                >
                                                    Cancel
                                                </Button>
                                                <Button
                                                    onClick={handleSave}
                                                    className={`px-12 py-3 bg-blue-600 hover:bg-blue-700 text-white font-bold rounded-xl border-none transition-all hover:scale-105 active:scale-95 flex items-center gap-2 ${isSaving ? 'opacity-80' : ''}`}
                                                    disabled={isSaving}
                                                >
                                                    {isSaving ? (
                                                        <>
                                                            <div className="w-4 h-4 border-2 border-white/30 border-t-white rounded-full animate-spin"></div>
                                                            Saving...
                                                        </>
                                                    ) : 'Save'}
                                                </Button>
                                            </>
                                        ) : (
                                            <Button
                                                onClick={handleEdit}
                                                className="px-12 py-3 bg-blue-100 hover:bg-blue-200 text-blue-700 font-bold rounded-xl border-none transition-all hover:scale-105 active:scale-95"
                                            >
                                                Edit Information
                                            </Button>
                                        )}
                                    </div>
                                </>
                            )}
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
