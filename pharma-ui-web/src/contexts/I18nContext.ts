import { createContext } from 'react';
import type { Translation } from '@/locales/en';
import type { Locale } from '@/locales';

export interface I18nContextType {
    locale: Locale;
    setLanguage: (locale: Locale) => void;
    t: () => Translation;
}

export const I18nContext = createContext<I18nContextType | undefined>(undefined);
