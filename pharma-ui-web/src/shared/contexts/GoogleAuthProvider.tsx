import type { ReactNode } from 'react';
import { GoogleOAuthProvider } from '@react-oauth/google';
import { useTranslation } from '@/shared/hooks';

const CLIENT_ID = import.meta.env.VITE_GOOGLE_CLIENT_ID;

/**
 * Loads the Google Identity Services script with the app's current locale.
 * Keyed by locale so switching language re-renders the GSI button in that language.
 */
export function GoogleAuthProvider({ children }: { children: ReactNode }) {
    const { locale } = useTranslation();

    return (
        <GoogleOAuthProvider key={locale} clientId={CLIENT_ID} locale={locale}>
            {children}
        </GoogleOAuthProvider>
    );
}
