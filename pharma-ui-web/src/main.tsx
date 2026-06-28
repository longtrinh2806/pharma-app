import {StrictMode} from 'react'
import {createRoot} from 'react-dom/client'
import {Toaster} from 'sonner'
import './index.css'
import App from './App.tsx'
import {AuthProvider} from '@/shared/contexts/AuthProvider';
import {I18nProvider} from '@/shared/contexts/I18nProvider';

createRoot(document.getElementById('root')!).render(
    <StrictMode>
        <I18nProvider>
            <AuthProvider>
                <App/>
            </AuthProvider>
        </I18nProvider>
        <Toaster position="top-right" richColors />
    </StrictMode>,
)
