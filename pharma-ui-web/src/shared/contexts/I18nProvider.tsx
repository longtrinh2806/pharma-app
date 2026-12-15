import { useState, useCallback, useEffect } from 'react';
import type { ReactNode } from 'react';
import { en, vi } from '@/shared/locales';
import { STORAGE_KEY, SUPPORTED_LOCALES } from '@/shared/locales';
import type { Locale } from '@/shared/locales';
import type { Translation } from '@/shared/locales/en';
import { I18nContext } from './I18nContext';

const translations: Record<Locale, Translation> = { en, vi };

export function I18nProvider({ children }: { children: ReactNode }) {
    const [locale, setLocaleState] = useState<Locale>(() => {
        const stored = localStorage.getItem(STORAGE_KEY) as Locale | null;
        return stored && SUPPORTED_LOCALES.includes(stored) ? stored : 'en';
    });

    const setLanguage = useCallback((newLocale: Locale) => {
        localStorage.setItem(STORAGE_KEY, newLocale);
        setLocaleState(newLocale);
    }, []);

    const t = useCallback((): Translation => {
        return translations[locale];
    }, [locale]);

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
        <I18nContext.Provider value={{ locale, setLanguage, t }}>
            {children}
        </I18nContext.Provider>
    );
}
