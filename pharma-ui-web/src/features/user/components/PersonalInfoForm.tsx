import { useTranslation } from '@/shared/hooks';
import { Input } from '@/shared/components/ui';

interface PersonalInfoFormProps {
    editData: { firstName: string; lastName: string };
    onChange: (data: { firstName: string; lastName: string }) => void;
}

export function PersonalInfoForm({ editData, onChange }: PersonalInfoFormProps) {
    const { t } = useTranslation();
    const tr = t().personalInfo;

    return (
        <div className="max-w-2xl mx-auto space-y-1">
            <div className="space-y-4 py-4 animate-in fade-in slide-in-from-top-4 duration-300">
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-6">
                    <Input
                        label={tr.firstName}
                        value={editData.firstName}
                        onChange={(e) => onChange({ ...editData, firstName: e.target.value })}
                        placeholder={tr.firstNamePlaceholder}
                        className="!mb-0"
                    />
                    <Input
                        label={tr.lastName}
                        value={editData.lastName}
                        onChange={(e) => onChange({ ...editData, lastName: e.target.value })}
                        placeholder={tr.lastNamePlaceholder}
                        className="!mb-0"
                    />
                </div>
            </div>
        </div>
    );
}
