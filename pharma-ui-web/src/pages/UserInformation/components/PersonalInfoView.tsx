import { useTranslation } from '@/hooks';
import { type UserProfile } from '@/services/userService';
import { InfoRow } from './InfoRow';

interface PersonalInfoViewProps {
    profile: UserProfile | null;
    displayName: string;
}

export function PersonalInfoView({ profile, displayName }: PersonalInfoViewProps) {
    const { t } = useTranslation();
    const tr = t().personalInfo;

    return (
        <div className="max-w-2xl mx-auto space-y-1">
            <InfoRow label={tr.fullName} value={displayName} />
            <InfoRow label={tr.emailAddress} value={profile?.email || '-'} />
            <InfoRow
                label={tr.twoFactorAuth}
                value={profile?.isTwoFactorEnabled ? tr.enabled : tr.disabled}
                isStatus
                statusActive={profile?.isTwoFactorEnabled}
            />
        </div>
    );
}
