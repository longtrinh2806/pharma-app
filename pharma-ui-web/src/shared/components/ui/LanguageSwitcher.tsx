import { useTranslation } from '@/shared/hooks/useTranslation';
import type { Locale } from '@/shared/locales';

const USFlag = () => (
    <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 60 30" className="w-5 h-3 rounded-sm overflow-hidden">
        <rect width="60" height="30" fill="#B22234" />
        <rect y="2.31" width="60" height="2.31" fill="white" />
        <rect y="6.92" width="60" height="2.31" fill="white" />
        <rect y="11.54" width="60" height="2.31" fill="white" />
        <rect y="16.15" width="60" height="2.31" fill="white" />
        <rect y="20.77" width="60" height="2.31" fill="white" />
        <rect y="25.38" width="60" height="2.31" fill="white" />
        <rect width="24" height="16.15" fill="#3C3B6E" />
        <g fill="white">
            <circle cx="2" cy="1.5" r="1" />
            <circle cx="6" cy="1.5" r="1" />
            <circle cx="10" cy="1.5" r="1" />
            <circle cx="14" cy="1.5" r="1" />
            <circle cx="18" cy="1.5" r="1" />
            <circle cx="22" cy="1.5" r="1" />
            <circle cx="4" cy="4" r="1" />
            <circle cx="8" cy="4" r="1" />
            <circle cx="12" cy="4" r="1" />
            <circle cx="16" cy="4" r="1" />
            <circle cx="20" cy="4" r="1" />
            <circle cx="2" cy="6.5" r="1" />
            <circle cx="6" cy="6.5" r="1" />
            <circle cx="10" cy="6.5" r="1" />
            <circle cx="14" cy="6.5" r="1" />
            <circle cx="18" cy="6.5" r="1" />
            <circle cx="22" cy="6.5" r="1" />
            <circle cx="4" cy="9" r="1" />
            <circle cx="8" cy="9" r="1" />
            <circle cx="12" cy="9" r="1" />
            <circle cx="16" cy="9" r="1" />
            <circle cx="20" cy="9" r="1" />
            <circle cx="2" cy="11.5" r="1" />
            <circle cx="6" cy="11.5" r="1" />
            <circle cx="10" cy="11.5" r="1" />
            <circle cx="14" cy="11.5" r="1" />
            <circle cx="18" cy="11.5" r="1" />
            <circle cx="22" cy="11.5" r="1" />
            <circle cx="4" cy="14" r="1" />
            <circle cx="8" cy="14" r="1" />
            <circle cx="12" cy="14" r="1" />
            <circle cx="16" cy="14" r="1" />
            <circle cx="20" cy="14" r="1" />
        </g>
    </svg>
);

const VNFlag = () => (
    <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 30 20" className="w-5 h-3 rounded-sm overflow-hidden">
        <rect width="30" height="20" fill="#DA251D" />
        <polygon
            fill="#FFCD00"
            points="15,3 16.76,8.42 22.47,8.42 17.86,11.73 19.62,17.16 15,13.85 10.38,17.16 12.14,11.73 7.53,8.42 13.24,8.42"
        />
    </svg>
);

const FLAGS: Record<Locale, { Icon: () => ReturnType<typeof USFlag>; label: string }> = {
    en: { Icon: USFlag, label: 'EN' },
    vi: { Icon: VNFlag, label: 'VI' },
};

export function LanguageSwitcher() {
    const { locale, setLanguage } = useTranslation();

    return (
        <div className="flex items-center gap-1 bg-slate-100 rounded-lg p-1">
            {(Object.entries(FLAGS) as [Locale, typeof FLAGS[Locale]][]).map(([code, { Icon, label }]) => (
                <button
                    key={code}
                    onClick={() => setLanguage(code)}
                    title={label}
                    className={`flex items-center gap-1.5 px-2 py-1 rounded-md text-xs font-semibold transition-all ${
                        locale === code
                            ? 'bg-white text-slate-800 shadow-sm'
                            : 'text-slate-500 hover:text-slate-700'
                    }`}
                >
                    <Icon />
                    <span>{label}</span>
                </button>
            ))}
        </div>
    );
}
