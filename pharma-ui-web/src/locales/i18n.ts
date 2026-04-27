import { en } from './en';
import { vi } from './vi';

export type Locale = 'en' | 'vi';

export const SUPPORTED_LOCALES: Locale[] = ['en', 'vi'];

const translations: Record<Locale, typeof en> = { en, vi };

export const STORAGE_KEY = 'locale';

export const getCurrentLocale = (): Locale => {
  const stored = localStorage.getItem(STORAGE_KEY) as Locale | null;
  if (stored && SUPPORTED_LOCALES.includes(stored)) {
    return stored;
  }
  return 'en';
};

export const setLocale = (locale: Locale): void => {
  localStorage.setItem(STORAGE_KEY, locale);
};

export const getTranslation = (): typeof en => {
  const locale = getCurrentLocale();
  return translations[locale];
};

export const t = (): typeof en => getTranslation();
