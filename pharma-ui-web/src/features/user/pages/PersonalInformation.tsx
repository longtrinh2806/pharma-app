import { Outlet } from 'react-router-dom';
import { useNavigate } from 'react-router-dom';
import { Button, LanguageSwitcher } from '@/shared/components/ui';
import { usePersonalInfo } from '@/features/user/hooks/usePersonalInfo';
import { useTranslation } from '@/shared/hooks';
import { ProfileCard } from '@/features/user/components/ProfileCard';
import { SidebarMenu } from '@/features/user/components/SidebarMenu';
import type { ProfileOutletContext } from '@/features/user/types';

export default function PersonalInformation() {
    const navigate = useNavigate();
    const personalInfo = usePersonalInfo();
    const { t } = useTranslation();

    if (personalInfo.isLoading) {
        return (
            <div className="min-h-screen bg-slate-50 flex items-center justify-center">
                <div className="flex flex-col items-center gap-4">
                    <div className="animate-spin rounded-full h-12 w-12 border-4 border-blue-500/20 border-t-blue-500" />
                    <p className="text-slate-500 animate-pulse font-medium">{t().personalInfo.loading}</p>
                </div>
            </div>
        );
    }

    const outletContext: ProfileOutletContext = {
        profile: personalInfo.profile,
        displayName: personalInfo.displayName,
        isEditing: personalInfo.isEditing,
        isSaving: personalInfo.isSaving,
        editData: personalInfo.editData,
        setEditData: personalInfo.setEditData,
        handleEdit: personalInfo.handleEdit,
        handleCancel: personalInfo.handleCancel,
        handleSave: personalInfo.handleSave,
    };

    return (
        <div className="min-h-screen bg-[#f0f2f5] flex flex-col font-sans">
            <div className="bg-white border-b border-slate-200">
                <div className="max-w-7xl mx-auto px-4 h-12 flex items-center gap-4">
                    <Button
                        variant="secondary"
                        onClick={() => navigate('/home')}
                        className="mr-auto h-10 px-4 flex items-center gap-2 text-sm font-semibold bg-slate-100 hover:bg-blue-600 hover:text-white border-none transition-all"
                    >
                        <svg className="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2.5" d="M10 19l-7-7m0 0l7-7m-7 7h18" />
                        </svg>
                        {t().personalInfo.backToHome}
                    </Button>
                    <LanguageSwitcher />
                </div>
            </div>

            <main className="flex-1 max-w-7xl mx-auto w-full p-4 lg:p-8 flex flex-col lg:flex-row gap-6 lg:gap-8">
                <aside className="flex flex-col w-full lg:w-72 shrink-0 gap-4 lg:gap-6">
                    <ProfileCard profile={personalInfo.profile} displayName={personalInfo.displayName} />
                    <SidebarMenu />
                </aside>

                <section className="flex-1 flex flex-col min-w-0">
                    <Outlet context={outletContext} />

                    <div className="mt-8 lg:hidden">
                        <Button
                            variant="secondary"
                            onClick={() => navigate('/home')}
                            className="w-full h-12 rounded-xl flex items-center justify-center gap-2"
                        >
                            {t().personalInfo.backToHome}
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
