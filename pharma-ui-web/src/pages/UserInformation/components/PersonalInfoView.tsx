import { type UserProfile } from '@/services/userService';
import { InfoRow } from './InfoRow';

interface PersonalInfoViewProps {
    profile: UserProfile | null;
    displayName: string;
}

export function PersonalInfoView({ profile, displayName }: PersonalInfoViewProps) {
    return (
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
    );
}
