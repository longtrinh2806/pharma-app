import { en } from './en';
import { vi } from './vi';
import type { Translation } from './en';

export type Locale = 'en' | 'vi';

export const SUPPORTED_LOCALES: Locale[] = ['en', 'vi'];

const translations: Record<Locale, Translation> = { en, vi };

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

export const getTranslation = (): Translation => {
  const locale = getCurrentLocale();
  return translations[locale];
};

export const t = (): Translation => getTranslation();
