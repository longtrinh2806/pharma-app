import { createContext } from 'react';
import type { Translation } from '@/shared/locales/en';
import type { Locale } from '@/shared/locales';

export interface I18nContextType {
    locale: Locale;
    setLanguage: (locale: Locale) => void;
    t: () => Translation;
}

export const I18nContext = createContext<I18nContextType | undefined>(undefined);
