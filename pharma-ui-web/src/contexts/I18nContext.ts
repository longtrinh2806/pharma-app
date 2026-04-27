import { createContext } from 'react';
import { en } from '@/locales';
import type { Locale } from '@/locales';

export interface I18nContextType {
    locale: Locale;
    setLanguage: (locale: Locale) => void;
    t: () => typeof en;
}

export const I18nContext = createContext<I18nContextType | undefined>(undefined);
