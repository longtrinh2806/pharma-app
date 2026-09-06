import {StrictMode} from 'react'
import {createRoot} from 'react-dom/client'
import {Toaster} from 'sonner'
import {QueryClientProvider} from '@tanstack/react-query'
import {ReactQueryDevtools} from '@tanstack/react-query-devtools'
import {GoogleOAuthProvider} from '@react-oauth/google'
import './index.css'
import App from './App.tsx'
import {AuthProvider} from '@/shared/contexts/AuthProvider';
import {I18nProvider} from '@/shared/contexts/I18nProvider';
import {queryClient} from '@/shared/api';

createRoot(document.getElementById('root')!).render(
    <StrictMode>
        <GoogleOAuthProvider clientId={import.meta.env.VITE_GOOGLE_CLIENT_ID}>
            <QueryClientProvider client={queryClient}>
                <I18nProvider>
                    <AuthProvider>
                        <App/>
                    </AuthProvider>
                </I18nProvider>
                <Toaster position="top-right" richColors />
                <ReactQueryDevtools initialIsOpen={false} />
            </QueryClientProvider>
        </GoogleOAuthProvider>
    </StrictMode>,
)
