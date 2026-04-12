import {useState, useCallback, useEffect} from 'react';
import type {ReactNode} from 'react';
import {en} from '@/locales';
import {STORAGE_KEY, SUPPORTED_LOCALES} from '@/locales';
import type {Locale} from '@/locales';
import {I18nContext} from './I18nContext';

const translations: Record<Locale, typeof en> = {
    en,
    vi: en, // Fallback to en for now
    ja: en,
    ko: en,
    zh: en,
};

export function I18nProvider({children}: { children: ReactNode }) {
    const [locale, setLocaleState] = useState<Locale>(() => {
        const stored = localStorage.getItem(STORAGE_KEY) as Locale | null;
        return stored && SUPPORTED_LOCALES.includes(stored) ? stored : 'en';
    });

    const setLanguage = useCallback((newLocale: Locale) => {
        localStorage.setItem(STORAGE_KEY, newLocale);
        setLocaleState(newLocale);
    }, []);

    const t = useCallback(() => {
        return translations[locale];
    }, [locale]);

    // Sync state if localStorage changes from another tab
    useEffect(() => {
        const handleStorageChange = (e: StorageEvent) => {
            if (e.key === STORAGE_KEY && e.newValue) {
                const newLocale = e.newValue as Locale;
                if (SUPPORTED_LOCALES.includes(newLocale)) {
                    setLocaleState(newLocale);
                }
            }
        };
        window.addEventListener('storage', handleStorageChange);
        return () => window.removeEventListener('storage', handleStorageChange);
    }, []);

    return (
        <I18nContext.Provider value={{locale, setLanguage, t}}>
            {children}
        </I18nContext.Provider>
    );
}

