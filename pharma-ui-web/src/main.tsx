import {StrictMode} from 'react'
import {createRoot} from 'react-dom/client'
import {Toaster} from 'sonner'
import {QueryClientProvider} from '@tanstack/react-query'
import {ReactQueryDevtools} from '@tanstack/react-query-devtools'
import './index.css'
import App from './App.tsx'
import {AuthProvider} from '@/shared/contexts/AuthProvider';
import {I18nProvider} from '@/shared/contexts/I18nProvider';
import {GoogleAuthProvider} from '@/shared/contexts/GoogleAuthProvider';
import {queryClient} from '@/shared/api';

createRoot(document.getElementById('root')!).render(
    <StrictMode>
        <QueryClientProvider client={queryClient}>
            <I18nProvider>
                <GoogleAuthProvider>
                    <AuthProvider>
                        <App/>
                    </AuthProvider>
                </GoogleAuthProvider>
            </I18nProvider>
            <Toaster position="top-right" richColors />
            <ReactQueryDevtools initialIsOpen={false} />
        </QueryClientProvider>
    </StrictMode>,
)
