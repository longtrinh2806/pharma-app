import { type UserProfile } from '@/features/user/services/userService';

interface ProfileCardProps {
    profile: UserProfile | null;
    displayName: string;
}

export function ProfileCard({ profile, displayName }: ProfileCardProps) {
    return (
        <div className="bg-gradient-to-br from-blue-500 to-indigo-600 rounded-2xl p-6 text-white shadow-lg shadow-blue-200/50">
            <div className="flex flex-col items-center text-center">
                <div className="w-16 h-16 rounded-full bg-white/20 p-1 mb-3">
                    <div className="w-full h-full rounded-full bg-white flex items-center justify-center text-blue-600 text-2xl font-black">
                        {displayName[0]?.toUpperCase() || 'U'}
                    </div>
                </div>
                <h3 className="font-bold text-lg truncate w-full">{displayName}</h3>
                <p className="text-blue-100 text-xs mt-1 truncate w-full">{profile?.email}</p>
            </div>
        </div>
    );
}
