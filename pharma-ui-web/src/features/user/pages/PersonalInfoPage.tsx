import { useOutletContext } from 'react-router-dom';
import { Card, Button } from '@/shared/components/ui';
import { useTranslation } from '@/shared/hooks';
import { PersonalInfoView } from '@/features/user/components/PersonalInfoView';
import { PersonalInfoForm } from '@/features/user/components/PersonalInfoForm';
import type { ProfileOutletContext } from '@/features/user/types';

export default function PersonalInfoPage() {
    const {
        profile,
        displayName,
        isEditing,
        isSaving,
        editData,
        setEditData,
        handleEdit,
        handleCancel,
        handleSave,
    } = useOutletContext<ProfileOutletContext>();
    const { t } = useTranslation();
    const tr = t().personalInfo;

    return (
        <Card className="p-0 border-slate-200 shadow-sm overflow-hidden bg-white rounded-2xl max-w-none">
            <div className="px-8 py-5 border-b border-slate-100 bg-white">
                <h2 className="text-xl font-bold text-slate-800 text-center">{tr.title}</h2>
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
                                {tr.cancel}
                            </Button>
                            <Button
                                onClick={handleSave}
                                className={`px-12 py-3 bg-blue-600 hover:bg-blue-700 text-white font-bold rounded-xl border-none transition-all hover:scale-105 active:scale-95 flex items-center gap-2 ${isSaving ? 'opacity-80' : ''}`}
                                disabled={isSaving}
                            >
                                {isSaving ? (
                                    <>
                                        <div className="w-4 h-4 border-2 border-white/30 border-t-white rounded-full animate-spin" />
                                        {tr.saving}
                                    </>
                                ) : tr.save}
                            </Button>
                        </>
                    ) : (
                        <Button
                            onClick={handleEdit}
                            className="px-12 py-3 bg-blue-100 hover:bg-blue-200 text-blue-700 font-bold rounded-xl border-none transition-all hover:scale-105 active:scale-95"
                        >
                            {tr.editButton}
                        </Button>
                    )}
                </div>
            </div>
        </Card>
    );
}
